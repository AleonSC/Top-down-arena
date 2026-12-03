using System;
using UnityEngine;

namespace Arena
{
    /// Pits (Core/Pits.cs): `Sfx.PitFall` (a whoosh dropping away, then a faint thud far below), `Sfx.PitLand` (your landing back
    /// on safe ground) and `Sfx.PitWind`, a low wind loop on its own voice that swells as you near a pit's lip (PitLook.cs
    /// `TickPitWindSound`; never sent).
    public partial class SoundBank
    {
        AudioSource pitWindVoice;  // (made in the constructor)

        void BuildPit()
        {
            const Osc S = Osc.Sine;
            var whoosh = Mix(
                Tone(0.7f, S, 900f, 140f, 0.5f, noise: 0.7f, lowpass: 0.08f, attack: 0.04f, decay: 1.6f),  // air rushing past
                Tone(0.7f, S, 760f, 190f, 0.07f, attack: 0.03f, decay: 2.2f));                                // a thin falling whistle
            var thud = Tone(0.3f, S, 72f, 38f, 0.16f, noise: 0.35f, lowpass: 0.05f, attack: 0.002f, decay: 3f);  // far below
            Set(Sfx.PitFall, Concat(whoosh, new float[(int)(0.12f * Rate)], thud), 0.08f);
            Set(Sfx.PitLand, Mix(
                Tone(0.22f, S, 150f, 55f, 0.45f, noise: 0.35f, lowpass: 0.12f, attack: 0.002f, decay: 3f),
                Tone(0.05f, S, 1800f, 900f, 0.08f, noise: 0.8f, lowpass: 0.5f, attack: 0.001f, decay: 2f)), 0.1f);

            // The wind: a 2 s loop of low rushing air, swaying, made seamless by fading the take's tail back over its start.
            const float len = 2f, over = 0.3f;
            var take = Mix(
                Tone(len + over, S, 1, 1, 0.6f, noise: 1f, lowpass: 0.015f, attack: 0.0005f, decay: 0f),
                Tone(len + over, S, 1, 1, 0.12f, noise: 1f, lowpass: 0.06f, attack: 0.0005f, decay: 0f));
            int n = (int)(len * Rate), m = take.Length - n;
            var loop = new float[n];
            for (int i = 0; i < n; i++)
            {
                loop[i] = take[i];
                if (i < m)
                {
                    float w = (float)i / m;
                    loop[i] = take[i] * w + take[n + i] * (1f - w);
                }
            }
            loop = Tremolo(loop, 0.5f, 0.45f);  // (one sway per loop: whole cycles)
            float max = 0f;
            foreach (float v in loop)
                max = Math.Max(max, Math.Abs(v));
            for (int i = 0; i < loop.Length && max > 0f; i++)
                loop[i] *= 0.3f / max;
            Set(Sfx.PitWind, loop, 0f);
        }

        /// The wind up out of a pit: `level` 0 (off) to 1 (on the lip).
        public void SetPitWind(float level)
        {
            if (pitWindVoice == null)
                return;
            if (pitWindVoice.clip == null)
            {
                var c = ClipsOf(Sfx.PitWind);
                if (c == null)
                    return;
                pitWindVoice.clip = c[0];
            }
            float v = Muted || Hush ? 0f : level * Master * Effects * (Muffle ? MuffleVolume : 1f);
            if (v <= 0.002f)
            {
                if (pitWindVoice.isPlaying)
                    pitWindVoice.Stop();
                return;
            }
            pitWindVoice.volume = Mathf.Min(1f, v * 0.8f);
            pitWindVoice.pitch = 0.85f + 0.2f * level;
            if (!pitWindVoice.isPlaying)
                pitWindVoice.Play();
        }
    }
}
