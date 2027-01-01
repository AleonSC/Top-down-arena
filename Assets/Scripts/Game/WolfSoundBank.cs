namespace Arena
{
    /// The Wolf Whistle's sounds (cues raised in Core/WolfWhistle.cs, MoonHowl.cs and WolfPack.cs): a chirp for every mark, the blast that calls them, a wolf
    /// landing on a mark, one biting as it hunts, one joining the pack, and Moon Howl. All on the Weapons volume (the Categories() table in SoundBank.cs).
    public partial class SoundBank
    {
        void BuildWolves()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle, W = Osc.Saw;
            // A mark: one quick wet chirp through the teeth, three takes.
            var marks = new float[3][];
            float[] notes = { 2093f, 2217f, 1976f };
            for (int k = 0; k < 3; k++)
                marks[k] = Finish(Mix(
                    Tone(0.07f, S, notes[k] * 0.78f, notes[k] * 1.12f, 0.24f, noise: 0.05f, lowpass: 0.9f, attack: 0.006f, decay: 1.6f),
                    Tone(0.05f, S, 3100f, 3600f, 0.05f, noise: 1f, lowpass: 0.6f, attack: 0.004f, decay: 2f)), 0.24f);
            Set(Sfx.WolfMark, marks, 0.05f);
            // The call: a wolf whistle's two notes run together, up and then up and over, loud.
            Set(Sfx.WolfWhistleShot, Finish(Room(Mix(
                Tone(0.12f, S, 1250f, 2500f, 0.42f, noise: 0.05f, lowpass: 0.9f, attack: 0.008f, decay: 0.6f),
                Delay(Tone(0.09f, S, 1500f, 2750f, 0.44f, noise: 0.05f, lowpass: 0.9f, attack: 0.008f, decay: 0.2f), 0.13f),
                Delay(Tone(0.2f, S, 2750f, 1150f, 0.44f, noise: 0.05f, lowpass: 0.9f, attack: 0.001f, decay: 1.5f), 0.22f),
                Tone(0.3f, S, 2600f, 3200f, 0.06f, noise: 1f, lowpass: 0.6f, attack: 0.02f, decay: 1.4f)), 0.16f), 0.46f), 0.1f);
            // A wolf on its mark: a snarl, the jaws shutting, and its weight behind them. Three takes.
            var bites = new float[3][];
            for (int k = 0; k < 3; k++)
            {
                float up = 1f + 0.09f * (k - 1);
                bites[k] = Finish(Mix(
                    Tremolo(Tone(0.2f, W, 190f * up, 110f, 0.34f, noise: 0.45f, lowpass: 0.24f, attack: 0.004f, decay: 1.7f), 34f, 0.6f),
                    Tone(0.035f, T, 1500f * up, 620f, 0.34f, noise: 0.7f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                    Tone(0.17f, S, 150f * up, 46f, 0.5f, noise: 0.2f, lowpass: 0.24f, attack: 0.001f, decay: 2.1f)), 0.52f);
            }
            Set(Sfx.WolfPounce, bites, 0.03f);
            // One as it hunts: a snap and a short growl.
            var nips = new float[3][];
            for (int k = 0; k < 3; k++)
            {
                float up = 1f + 0.1f * (k - 1);
                nips[k] = Finish(Mix(
                    Tremolo(Tone(0.11f, W, 250f * up, 160f, 0.24f, noise: 0.4f, lowpass: 0.26f, attack: 0.003f, decay: 1.9f), 38f, 0.6f),
                    Tone(0.03f, T, 1750f * up, 760f, 0.3f, noise: 0.7f, lowpass: 0.7f, attack: 0.001f, decay: 3f)), 0.32f);
            }
            Set(Sfx.WolfNip, nips, 0.06f);
            // Moon Howl: a breath in, your whistle climbing, and the pack coming in under it, one after another, all sliding down together.
            Set(Sfx.MoonHowl, Finish(Room(Mix(
                Hiss(0.4f, 500f, 2400f, 0.16f, 0.3f, 1.2f),
                Delay(Howl(1.1f, 330f, 622f, 415f, 0.3f), 0.46f),
                Delay(Howl(1f, 262f, 494f, 330f, 0.24f), 0.56f),
                Delay(Howl(0.95f, 392f, 740f, 494f, 0.16f), 0.66f),
                Delay(Howl(0.9f, 196f, 370f, 262f, 0.2f), 0.74f),
                Delay(Tone(0.5f, S, 130f, 62f, 0.3f, attack: 0.01f, decay: 1.8f), 0.48f)), 0.34f), 0.66f), 0.2f);
        }

        /// One throat: up to its note, held with a waver, and down.
        float[] Howl(float s, float from, float top, float to, float vol)
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            return Tremolo(Mix(
                Concat(Tone(s * 0.28f, T, from, top, vol, noise: 0.05f, lowpass: 0.45f, attack: 0.07f, decay: 0.05f), Tone(s * 0.72f, T, top, to, vol, noise: 0.05f, lowpass: 0.45f, attack: 0.001f, decay: 1.2f)),
                Concat(Tone(s * 0.28f, S, from * 2f, top * 2f, vol * 0.2f, lowpass: 0.5f, attack: 0.07f, decay: 0.05f), Tone(s * 0.72f, S, top * 2f, to * 2f, vol * 0.2f, lowpass: 0.5f, attack: 0.001f, decay: 1.3f))), 6f, 0.25f);
        }
    }
}
