using UnityEngine;

namespace Arena
{
    /// Flood's sounds (the Tank Elementalist's 4th choice, Core/Flood.cs). Each game plays them from the pool's own clock
    /// (FloodLook.cs `UpdateFloodSound`), so nothing is sent:
    ///   FloodCast   the fists landing: a thud, the floor cracking, jets bursting up one after another, spray falling back
    ///   FloodLap    water lapping while it floods: a soft low slosh with a couple of drips, repeated
    ///   FloodDrain  the pool running away: a throaty gurgle sinking in pitch, with bubbles, and the floor shutting on it
    /// On the Effects volume; quieter for an ally's flood and with distance.
    public partial class SoundBank
    {
        /// Water drops: `count` short sine "plips" (a fast upward sweep) scattered over `dur`.
        float[] Plips(float dur, int count, float vol, float lo, float hi)
        {
            var layers = new float[count][];
            for (int k = 0; k < count; k++)
            {
                float at = dur * k / count + (float)rng.NextDouble() * dur / count * 0.8f;
                float f = lo + (float)rng.NextDouble() * (hi - lo);
                layers[k] = Delay(Tone(0.06f, Osc.Sine, f, f * 2.6f, vol * (1f - 0.5f * k / count), attack: 0.002f, decay: 2.5f), at);
            }
            return Mix(layers);
        }

        /// Stone giving way: `count` short dry snaps over `dur`, the first the loudest.
        float[] Cracks(float dur, int count, float vol)
        {
            var layers = new float[count][];
            for (int k = 0; k < count; k++)
            {
                float at = dur * k / count + (float)rng.NextDouble() * dur / count * 0.5f, f = 900f + (float)rng.NextDouble() * 1400f;
                layers[k] = Delay(Tone(0.07f, Osc.Sine, f, f * 0.35f, vol * (1f - 0.6f * k / count), noise: 0.8f, lowpass: 0.45f, attack: 0.001f, decay: 4f), at);
            }
            return Mix(layers);
        }

        void BuildFlood()
        {
            const Osc S = Osc.Sine;
            var cast = Finish(Mix(
                Tone(0.38f, S, 105f, 36f, 0.75f, attack: 0.002f, decay: 3f),                                      // the blow
                Cracks(0.34f, 7, 0.34f),                                                                           // the floor going
                Delay(Tone(0.5f, S, 500f, 2600f, 0.24f, noise: 1f, lowpass: 0.28f, attack: 0.03f, decay: 2.2f), 0.05f),   // jets, near ones first
                Delay(Tone(0.55f, S, 400f, 2100f, 0.24f, noise: 1f, lowpass: 0.22f, attack: 0.04f, decay: 2f), 0.2f),
                Delay(Tone(0.65f, S, 320f, 1700f, 0.22f, noise: 1f, lowpass: 0.18f, attack: 0.05f, decay: 1.8f), 0.38f),
                Delay(Tone(1.1f, S, 800f, 240f, 0.2f, noise: 1f, lowpass: 0.1f, attack: 0.3f, decay: 1.5f), 0.45f),       // the water coming down
                Delay(Plips(0.9f, 14, 0.1f, 700f, 1700f), 0.6f)), 0.66f);                                          // spray
            var lap = Finish(Mix(
                Tone(0.8f, S, 320f, 170f, 0.2f, noise: 1f, lowpass: 0.05f, attack: 0.25f, decay: 1.6f),            // slosh
                Delay(Plips(0.5f, 2, 0.08f, 500f, 1100f), 0.15f)), 0.22f);
            var drain = Finish(Mix(
                Tremolo(Tone(1.1f, S, 380f, 105f, 0.3f, noise: 0.35f, lowpass: 0.18f, attack: 0.03f, decay: 1.2f), 13f, 0.75f),  // gurgle
                Plips(0.9f, 8, 0.09f, 260f, 700f),                                                                 // bubbles
                Delay(Mix(Tone(0.22f, S, 90f, 44f, 0.34f, attack: 0.002f, decay: 3f), Cracks(0.1f, 2, 0.14f)), 1.02f)), 0.42f);  // the cracks shutting
            Set(Sfx.FloodCast, cast, 0.05f);
            Set(Sfx.FloodLap, lap, 0.05f);
            Set(Sfx.FloodDrain, drain, 0.05f);
            Jitter(0.06f, Sfx.FloodCast, Sfx.FloodLap, Sfx.FloodDrain);
        }
    }
}
