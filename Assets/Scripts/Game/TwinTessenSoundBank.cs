namespace Arena
{
    /// The Twin Tessen's sounds: paper, silk and iron ribs, with the plucked notes of a koto under them, climbing step by step to the great
    /// crane. Each step is one sound sent at the press (Core/TwinTessen.cs), built from TessenMotion's own times so all of it lands with the move:
    ///   TessenUnfurl, TessenWhirl, TessenLotus, TessenCranes, TessenGreatCrane   the Paper Crane's steps.
    ///   TessenDash, TessenShut                                                   each dash of the Swallow Dance; the fans shut at its end.
    /// All on the Weapons volume.
    public partial class SoundBank
    {
        /// A koto's string plucked.
        float[] TtPluck(float f, float vol, float dur = 0.6f) =>
            Mix(Tone(dur, Osc.Triangle, f * 1.012f, f, vol, lowpass: 0.5f, attack: 0.002f, decay: 3.2f), Tone(dur * 0.5f, Osc.Sine, f * 2f, f * 2f, vol * 0.35f, attack: 0.002f, decay: 4f),
                Tone(0.014f, Osc.Sine, 2600f, 1400f, vol * 0.5f, noise: 0.8f, lowpass: 0.7f, decay: 3f));

        /// A fan's leaves snapping open (or shut) one after another.
        float[] TtRibs(int n, float over, float f, float vol)
        {
            var parts = new float[n][];
            for (int k = 0; k < n; k++)
                parts[k] = Delay(Tone(0.022f, Osc.Sine, f * (1f + 0.5f * k / n), f * 0.6f, vol * (0.6f + 0.4f * k / n), noise: 1f, lowpass: 0.75f, attack: 0.001f, decay: 3f), over * k / n);
            return Mix(parts);
        }

        /// Paper flapping: wings.
        float[] TtFlap(float dur, float beat, float lo, float hi, float vol) => Tremolo(MwWhoosh(dur, lo, hi, vol, 0.5f, attack: dur * 0.25f, decay: 1.4f), beat, 0.85f);

        void BuildTwinTessen()
        {
            const Osc S = Osc.Sine;
            {
                var h = TessenMotion.Of(TessenMotion.Unfurl).Hits;
                float open = TessenMotion.UnTo - TessenMotion.UnFrom;
                Set(Sfx.TessenUnfurl, Finish(Room(Mix(Delay(MwWhoosh(0.16f, 400f, 900f, 0.2f, 0.45f, attack: 0.06f), 0.04f), Delay(TtRibs(14, open, 1500f, 0.2f), TessenMotion.UnFrom),
                    Delay(MwWhoosh(0.34f, 240f, 1100f, 0.34f, 0.4f, attack: 0.1f, decay: 1.5f), TessenMotion.UnFrom), Delay(MwThump(0.26f, 130f, 52f, 0.5f), h[2].At), Delay(TtPluck(293.7f, 0.18f), h[0].At), Delay(TtPluck(440f, 0.14f), h[2].At),
                    Delay(TtFlap(0.34f, 30f, 1400f, 2400f, 0.1f), TessenMotion.UnBreak)), 0.2f), 0.56f), 0.04f);
            }
            {
                var h = TessenMotion.Of(TessenMotion.Whirl).Hits;
                float last = h[4].At;
                var all = Mix(Delay(Tremolo(MwWhoosh(last, 320f, 900f, 0.28f, 0.42f, attack: last * 0.6f, decay: 1f), 7f, 0.65f), 0.06f), Delay(Tremolo(Tone(last, S, 1800f, 2800f, 0.09f, noise: 0.95f, lowpass: 0.6f, attack: 0.2f, decay: 1f), 14f, 0.7f), 0.08f));
                float[] notes = { 329.6f, 392f, 440f, 493.9f };
                for (int i = 0; i < 4; i++)
                    all = Mix(all, Delay(TtPluck(notes[i], 0.1f, 0.4f), h[i].At));
                // the silks cracked like two whips
                Set(Sfx.TessenWhirl, Finish(Room(Mix(all, Delay(Mix(Tone(0.05f, S, 3600f, 1200f, 0.34f, noise: 1f, lowpass: 0.85f, attack: 0.001f, decay: 3f), MwThump(0.24f, 150f, 55f, 0.45f), MwWhoosh(0.3f, 1100f, 300f, 0.24f, 0.45f, attack: 0.01f)), last - 0.01f),
                    Delay(Tone(0.05f, S, 3100f, 1000f, 0.2f, noise: 1f, lowpass: 0.85f, attack: 0.001f, decay: 3f), last + 0.035f)), 0.2f), 0.58f), 0.04f);
            }
            {
                float at = TessenMotion.LoAt;
                Set(Sfx.TessenLotus, Finish(Room(Mix(Delay(MwWhoosh(0.34f, 300f, 800f, 0.22f, 0.4f, attack: 0.18f), 0.1f), Delay(TtRibs(6, 0.05f, 1300f, 0.16f), at - 0.05f), Delay(MwThump(0.42f, 120f, 38f, 0.7f), at), Delay(Crackle(0.2f, 8), at),
                    Delay(Tone(0.5f, S, 500f, 1300f, 0.2f, noise: 0.9f, lowpass: 0.35f, attack: 0.05f, decay: 1.4f), at + 0.01f), Delay(TtPluck(293.7f, 0.16f, 0.9f), at + 0.02f), Delay(TtPluck(440f, 0.14f, 0.9f), at + 0.07f), Delay(TtPluck(587.3f, 0.12f, 0.9f), at + 0.12f),
                    Delay(MwThump(0.2f, 160f, 70f, 0.3f), at + 0.2f)), 0.3f), 0.64f), 0.04f);
            }
            {
                // folded, a flock of wings, and a run up the strings as they come down
                var all = Mix(Delay(TtRibs(12, 0.2f, 1700f, 0.15f), 0.1f), Delay(TtFlap(0.62f, 24f, 700f, 1500f, 0.24f), 0.16f));
                float[] notes = { 440f, 493.9f, 587.3f, 659.3f, 784f, 880f, 987.8f, 1174.7f, 1318.5f, 1568f };
                for (int i = 0; i < TessenMotion.Flock; i++)
                    all = Mix(all, Delay(Mix(TtPluck(notes[i], 0.11f, 0.35f), Tone(0.05f, S, 2200f, 700f, 0.14f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f), MwThump(0.07f, 220f, 110f, 0.16f)), TessenMotion.CraneAt(i, TessenMotion.Flock)));
                Set(Sfx.TessenCranes, Finish(Room(all, 0.22f), 0.56f), 0.03f);
            }
            {
                float beat = TessenMotion.GcBeat, go = TessenMotion.GcGo, to = TessenMotion.GcTo;
                Set(Sfx.TessenGreatCrane, Finish(Room(Mix(Delay(TtRibs(18, 0.3f, 1200f, 0.17f), 0.18f), Delay(Tone(0.5f, S, 110f, 220f, 0.2f, lowpass: 0.3f, attack: 0.3f, decay: 1f), 0.16f), Delay(MwWhoosh(0.42f, 260f, 700f, 0.22f, 0.4f, attack: 0.3f), 0.2f),
                    Delay(Mix(MwThump(0.4f, 110f, 36f, 0.8f), MwWhoosh(0.24f, 900f, 260f, 0.34f, 0.4f, attack: 0.01f)), beat), Delay(MwWhoosh(to - go + 0.3f, 220f, 1300f, 0.46f, 0.42f, attack: 0.22f, decay: 1.5f), go),
                    Delay(Tone(0.36f, Osc.Triangle, 880f, 1318.5f, 0.1f, lowpass: 0.7f, attack: 0.03f, decay: 1.8f), go + 0.06f),  // its call
                    Delay(TtPluck(293.7f, 0.18f, 1.1f), go), Delay(TtPluck(440f, 0.16f, 1.1f), go + 0.05f), Delay(TtPluck(587.3f, 0.15f, 1.1f), go + 0.1f), Delay(TtPluck(880f, 0.13f, 1.2f), go + 0.15f),
                    Delay(TtFlap(0.6f, 16f, 900f, 1700f, 0.1f), to)), 0.35f), 0.78f), 0.03f);
            }
            Set(Sfx.TessenDash, Takes(3, () => Finish(Mix(MwWhoosh(0.15f, 600f, 1900f, 0.24f, 0.6f, attack: 0.03f, decay: 1.8f), Delay(Tone(0.05f, S, 3400f, 1900f, 0.2f, noise: 0.9f, lowpass: 0.85f, attack: 0.001f, decay: 3f), TessenMotion.DanceCut),
                Delay(Tone(0.16f, S, 2640f, 2600f, 0.05f, attack: 0.001f, decay: 3f), TessenMotion.DanceCut)), 0.42f)), 0.05f);
            Set(Sfx.TessenShut, Finish(Room(Mix(TtRibs(8, 0.05f, 2200f, 0.22f), Delay(Mix(Tone(0.04f, Osc.Square, 1900f, 1500f, 0.1f, lowpass: 0.5f, decay: 3.4f), MwThump(0.3f, 140f, 44f, 0.65f), Tone(0.09f, S, 4200f, 1600f, 0.3f, noise: 1f, lowpass: 0.85f, attack: 0.001f, decay: 3f)), 0.05f),
                Delay(TtPluck(587.3f, 0.16f, 1f), 0.06f), Delay(TtPluck(880f, 0.13f, 1f), 0.07f), Delay(TtFlap(0.4f, 26f, 1100f, 1900f, 0.1f), 0.12f)), 0.32f), 0.66f), 0.05f);
            Jitter(0.04f, Sfx.TessenUnfurl, Sfx.TessenWhirl, Sfx.TessenLotus, Sfx.TessenCranes, Sfx.TessenGreatCrane, Sfx.TessenDash, Sfx.TessenShut);
        }
    }
}
