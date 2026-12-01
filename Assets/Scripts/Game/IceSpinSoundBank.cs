using System;
using UnityEngine;

namespace Arena
{
    /// Ice Shards' Shard Spin (Core/IceShardSpin.cs): a looping icy whirl on its own voice while a shard ring spins. Each screen
    /// plays it from what it sees (`Player.ShardSpin`, IceShardSpinLook.cs `TickIceSpinSound`), so nothing is sent; an ally's
    /// is quieter. The loop: bright air chopped by the shards whipping past (20 a second), a low whoosh under it and a faint
    /// glassy ring on top; SetIceSpin raises its pitch with the shards in the ring.
    public partial class SoundBank
    {
        AudioSource iceSpinVoice;  // (made in the constructor)

        void BuildIceSpin()
        {
            const Osc S = Osc.Sine;
            // Whole cycles in the 0.5 s loop (10 of the 20 Hz chop, 1047 of 2094 Hz, 1568 of 3136 Hz), made seamless by fading
            // the take's extra tail back over its start (as Gale Wall's howl).
            const float len = 0.5f, over = 0.12f;
            var take = Mix(
                Tone(len + over, S, 1, 1, 0.5f, noise: 1f, lowpass: 0.3f, attack: 0.0005f, decay: 0f),    // the bright air
                Tone(len + over, S, 1, 1, 0.5f, noise: 1f, lowpass: 0.04f, attack: 0.0005f, decay: 0f));  // the whoosh under it
            int n = (int)(len * Rate), m = take.Length - n;
            var whirl = new float[n];
            for (int i = 0; i < n; i++)
            {
                whirl[i] = take[i];
                if (i < m)
                {
                    float w = (float)i / m;
                    whirl[i] = take[i] * w + take[n + i] * (1f - w);
                }
            }
            whirl = Tremolo(whirl, 20f, 0.65f);  // the shards whipping past
            var ring = Tremolo(Mix(
                Tone(len, S, 2094f, 2094f, 0.05f, attack: 0.0005f, decay: 0f),
                Tone(len, S, 3136f, 3136f, 0.03f, attack: 0.0005f, decay: 0f)), 4f, 0.5f);  // the glassy ring, shimmering
            var loop = Mix(whirl, ring);
            float max = 0f;
            foreach (float v in loop)
                max = Math.Max(max, Math.Abs(v));
            for (int i = 0; i < loop.Length && max > 0f; i++)
                loop[i] *= 0.22f / max;
            Set(Sfx.IceSpinWhirl, loop, 0f);
        }

        /// The whirl: `level` 0 (off) to 1; `shards` 0..1 (how full the ring is) raises its pitch and volume.
        public void SetIceSpin(float level, float shards)
        {
            if (iceSpinVoice == null)
                return;
            if (iceSpinVoice.clip == null)
            {
                var c = ClipsOf(Sfx.IceSpinWhirl);
                if (c == null)
                    return;
                iceSpinVoice.clip = c[0];
            }
            float v = Muted || Hush ? 0f : level * Master * Effects * (Muffle ? MuffleVolume : 1f);
            if (v <= 0.002f)
            {
                if (iceSpinVoice.isPlaying)
                    iceSpinVoice.Stop();
                return;
            }
            iceSpinVoice.volume = Mathf.Min(1f, v * (0.75f + 0.4f * shards));
            iceSpinVoice.pitch = 0.9f + 0.3f * shards;
            if (!iceSpinVoice.isPlaying)
                iceSpinVoice.Play();
        }
    }
}
