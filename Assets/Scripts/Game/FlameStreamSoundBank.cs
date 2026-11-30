using System;
using UnityEngine;

namespace Arena
{
    /// The Flamethrower's, the Water Gun's and the Gale Gun's sounds (Core/FlameStream.cs). Each screen plays them from what it
    /// sees (FlameStreamLook.cs `TickFlameStreamSounds`), so nothing is sent. On the Weapons volume; an ally's are quieter.
    ///   FtFireLoop    the fire stream (a loop): a dark roar with a low rumble and a few crackles
    ///   FtWaterLoop   the water jet (a loop): a bright hiss with a quick gurgle running through it
    ///   FtGaleLoop    the gale (a loop): wind noise surging three times a second, a faint whistle on top
    ///   FtFireWave    a tap's burst of fire (also the stream lighting, softer): a whoomp, a thump under it
    ///   FtWaterWave   a tap's wave of water: a slosh and a falling bloop
    ///   FtGaleWave    a tap's gust: a quick rising whoosh
    ///   FtBallForm    the stream breaking off into a ball: a short swell drawn in, and a rising note
    ///   FtFireBurst   the fireball bursting: a soft boom, a roar rolling away
    ///   FtWaterBurst  the water orb bursting: a heavy splash, drops pattering after it
    ///   FtGaleBurst   the whirlwind bursting: air sucked in, then a gust blowing out with a flutter
    public partial class SoundBank
    {
        AudioSource ftLoopVoice;  // (made in the constructor)
        Sfx ftLoopNow = Sfx.None;

        /// A seamless loop `len` long out of a take a little longer: its extra tail fades back over its start.
        static float[] FtLoop(float[] take, float len, float peak)
        {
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
            float max = 0f;
            foreach (float v in loop)
                max = Math.Max(max, Math.Abs(v));
            for (int i = 0; i < loop.Length && max > 0f; i++)
                loop[i] *= peak / max;
            return loop;
        }

        void BuildFlameStream()
        {
            const Osc S = Osc.Sine;
            const float len = 0.6f, over = 0.15f;
            // The loops: whole cycles in 0.6 s so they repeat cleanly.
            var crackle = new float[(int)((len + over) * Rate)];
            var rng = new System.Random(7);
            for (int k = 0; k < 9; k++)
            {
                int at = rng.Next(crackle.Length - 400);
                for (int i = 0; i < 300; i++)
                    crackle[at + i] += (float)(rng.NextDouble() * 2 - 1) * 0.5f * (1f - i / 300f);
            }
            Set(Sfx.FtFireLoop, FtLoop(Mix(
                Tone(len + over, S, 1, 1, 0.8f, noise: 1f, lowpass: 0.06f, attack: 0.0005f, decay: 0f),   // the roar
                Tone(len + over, S, 70f, 70f, 0.25f, attack: 0.0005f, decay: 0f),                         // the rumble (42 cycles)
                crackle), len, 0.22f), 0f);
            Set(Sfx.FtWaterLoop, FtLoop(Tremolo(Mix(
                Tone(len + over, S, 1, 1, 0.7f, noise: 1f, lowpass: 0.3f, attack: 0.0005f, decay: 0f),    // the hiss
                Tone(len + over, S, 1, 1, 0.4f, noise: 1f, lowpass: 0.05f, attack: 0.0005f, decay: 0f)),  // the body
                10f, 0.25f), len, 0.18f), 0f);                                                             // the gurgle (6 a loop)
            Set(Sfx.FtGaleLoop, FtLoop(Tremolo(Mix(
                Tone(len + over, S, 1, 1, 0.8f, noise: 1f, lowpass: 0.1f, attack: 0.0005f, decay: 0f),    // the wind
                Tone(len + over, S, 700f, 700f, 0.04f, attack: 0.0005f, decay: 0f)),                      // the whistle (420 cycles)
                5f, 0.4f), len, 0.2f), 0f);                                                                // the surges (3 a loop)

            Set(Sfx.FtFireWave, Takes(3, () => Finish(Mix(
                Tone(0.4f, S, 1, 1, 0.8f, noise: 1f, lowpass: 0.08f, attack: 0.01f, decay: 2.6f),        // the whoomp
                Tone(0.22f, S, 120f, 50f, 0.5f, attack: 0.004f, decay: 2.4f)), 0.45f)), 0.05f);          // the thump
            Set(Sfx.FtWaterWave, Takes(3, () => Finish(Mix(
                Tone(0.3f, S, 1, 1, 0.6f, noise: 1f, lowpass: 0.25f, attack: 0.006f, decay: 2.8f),       // the slosh
                Tone(0.18f, S, 520f, 210f, 0.35f, attack: 0.003f, decay: 2.6f)), 0.4f)), 0.05f);         // the bloop
            Set(Sfx.FtGaleWave, Takes(3, () => Finish(Rush(0.35f, 400f, 2200f, 0.7f, 0.06f), 0.4f)), 0.05f);
            Set(Sfx.FtBallForm, Finish(Mix(
                Reverse(Rush(0.22f, 1800f, 500f, 0.5f, 0.01f)),                                            // drawn in
                Delay(Tone(0.3f, S, 220f, 440f, 0.3f, noise: 0.2f, attack: 0.02f, decay: 2.5f), 0.18f)), 0.45f), 0.1f);
            Set(Sfx.FtFireBurst, Finish(Room(Mix(
                Tone(0.6f, S, 85f, 32f, 0.8f, attack: 0.004f, decay: 2f),                                // the boom
                Tone(1f, S, 1, 1, 0.7f, noise: 1f, lowpass: 0.07f, attack: 0.01f, decay: 1.6f)), 0.2f), 0.6f), 0.1f);
            var drops = Tone(0.01f, S, 1, 1, 0f);
            for (int k = 0; k < 5; k++)
                drops = Mix(drops, Delay(Tone(0.06f, S, 1400f - 150f * k, 700f, 0.18f, attack: 0.002f, decay: 3f), 0.12f + 0.07f * k));
            Set(Sfx.FtWaterBurst, Finish(Mix(
                Tone(0.55f, S, 1, 1, 0.9f, noise: 1f, lowpass: 0.2f, attack: 0.005f, decay: 2.2f),       // the splash
                Tone(0.3f, S, 160f, 70f, 0.4f, attack: 0.004f, decay: 2.4f), drops), 0.6f), 0.1f);
            Set(Sfx.FtGaleBurst, Finish(Room(Mix(
                Reverse(Rush(0.15f, 2000f, 600f, 0.3f, 0.01f)),                                            // sucked in
                Delay(Tone(0.7f, S, 1, 1, 0.8f, noise: 1f, lowpass: 0.1f, attack: 0.01f, decay: 1.8f), 0.13f),
                Delay(Tremolo(Rush(0.6f, 2400f, 500f, 0.25f, 0.02f), 13f, 0.7f), 0.18f)), 0.15f), 0.55f), 0.1f);
            Jitter(0.08f, Sfx.FtFireWave, Sfx.FtWaterWave, Sfx.FtGaleWave, Sfx.FtBallForm, Sfx.FtFireBurst, Sfx.FtWaterBurst, Sfx.FtGaleBurst);
        }

        /// A stream weapon's one-shot: yours at full volume, an ally's quieter, both quieter with distance.
        public void PlayFt(Sfx s, float now, bool mine, float quiet, float volume = 1f)
            => Play(s, volume * (mine ? 1f : 0.4f) * (1f - quiet), now);

        /// The stream's loop: `loop` the element's (None: off), `level` 0-1, `pitch` (a ball runs it a little higher).
        public void SetFtLoop(Sfx loop, float level, float pitch)
        {
            if (ftLoopVoice == null)
                return;
            float v = loop == Sfx.None || Muted || Hush ? 0f : level * Master * Weapons * (Muffle ? MuffleVolume : 1f);
            if (v <= 0.002f)
            {
                if (ftLoopVoice.isPlaying)
                    ftLoopVoice.Stop();
                return;
            }
            if (loop != ftLoopNow || ftLoopVoice.clip == null)
            {
                var c = ClipsOf(loop);
                if (c == null)
                    return;
                ftLoopVoice.Stop();
                ftLoopVoice.clip = c[0];
                ftLoopNow = loop;
            }
            ftLoopVoice.volume = Mathf.Min(1f, v);
            ftLoopVoice.pitch = pitch;
            if (!ftLoopVoice.isPlaying)
                ftLoopVoice.Play();
        }
    }
}
