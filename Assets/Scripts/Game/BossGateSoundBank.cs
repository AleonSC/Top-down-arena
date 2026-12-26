using System;
using UnityEngine;

namespace Arena
{
    /// The boss gate corrupting the arena round it (Views/Arena/GateCorrupt.cs `TickGateGlitch`; each screen plays its own, never sent):
    /// `Sfx.GateStatic`, a bed of bad signal on its own looping voice, louder and higher as it spreads; `Sfx.GateGlitch`, short bursts of
    /// broken data as its edge moves; `Sfx.GateCrash`, the hub going down as it takes the team; `Sfx.GateMend`, the hub rendering back in.
    public partial class SoundBank
    {
        AudioSource gateStaticVoice;  // (made in the constructor)

        void BuildBossGate()
        {
            Set(Sfx.GateStatic, GateStaticLoop(), 0f);

            var bursts = new float[7][];
            for (int k = 0; k < bursts.Length; k++)
                bursts[k] = Finish(GateData(0.09f + 0.03f * k, 0.011f + 0.004f * (k % 3), k % 2 == 0 ? 210f : 340f, 0.3f), 0.3f);
            Set(Sfx.GateGlitch, bursts, 0.05f);
            Jitter(0.3f, Sfx.GateGlitch);

            // Down: a tone falling through the floor and torn data, its steps coarser and further apart until there's nothing.
            var fall = Mix(
                Tone(0.95f, Osc.Saw, 420f, 34f, 0.4f, lowpass: 0.12f, attack: 0.002f, decay: 1.4f),
                Tone(0.95f, Osc.Sine, 150f, 30f, 0.8f, attack: 0.002f, decay: 1.2f),
                Tone(0.6f, Osc.Square, 1250f, 90f, 0.16f, noise: 0.55f, lowpass: 0.4f, attack: 0.002f, decay: 1.6f),
                GateData(0.42f, 0.016f, 260f, 0.3f));
            Set(Sfx.GateCrash, Finish(GateStutter(GateCrush(fall, 2f, 46f), 34f, 9f), 0.5f), 0.5f);

            // Back: coarse steps climbing and coming clean, then two soft notes as the lamps come on.
            var climb = Mix(
                Reverse(Tone(0.42f, Osc.Saw, 760f, 95f, 0.3f, lowpass: 0.2f, attack: 0.004f, decay: 1.3f)),
                Reverse(GateData(0.42f, 0.02f, 300f, 0.2f)));
            var clean = Mix(
                Tone(0.5f, Osc.Triangle, 587f, 587f, 0.2f, attack: 0.004f, decay: 2.4f),
                Concat(new float[(int)(0.07f * Rate)], Tone(0.5f, Osc.Triangle, 880f, 880f, 0.17f, attack: 0.004f, decay: 2.4f)));
            Set(Sfx.GateMend, Finish(Concat(GateStutter(GateCrush(climb, 34f, 1f), 14f, 34f), clean), 0.3f), 0.5f);
        }

        /// The bed: 3 s of thin crushed noise in uneven steps over a mains hum, with a few pops, joined up by fading its tail over its start.
        float[] GateStaticLoop()
        {
            const float len = 3f, over = 0.25f;
            int n = (int)(len * Rate), m = (int)(over * Rate), step = Rate / 22;
            var hiss = GateCrush(Tone(len + over, Osc.Sine, 1f, 1f, 0.5f, noise: 1f, lowpass: 0.3f, attack: 0.0005f, decay: 0f), 7f, 7f);
            float level = 0.4f, to = 0.4f;
            for (int i = 0; i < hiss.Length; i++)
            {
                if (i % step == 0)
                    to = rng.NextDouble() < 0.16 ? 1f : 0.12f + 0.4f * (float)rng.NextDouble();
                level += (to - level) * 0.004f;
                hiss[i] *= level;
            }
            var pops = new float[hiss.Length];
            for (int c = 0; c < 26; c++)
            {
                int at = rng.Next(pops.Length - 400), wide = rng.Next(40, 220);
                float amp = 0.15f + 0.35f * (float)rng.NextDouble();
                for (int i = 0; i < wide; i++)
                    pops[at + i] += (i / 9 % 2 == 0 ? amp : -amp) * (1f - (float)i / wide);
            }
            var take = Mix(hiss, pops);
            var loop = new float[n];
            for (int i = 0; i < n; i++)
                loop[i] = i < m ? take[i] * i / m + take[n + i] * (1f - (float)i / m) : take[i];
            loop = Mix(loop,  // (whole cycles in the loop: it joins up without a click)
                Tone(len, Osc.Saw, 55f, 55f, 0.16f, lowpass: 0.05f, attack: 0.0005f, decay: 0f),
                Tremolo(Tone(len, Osc.Sine, 110f, 110f, 0.1f, attack: 0.0005f, decay: 0f), 1f, 0.6f));
            float max = 0f;
            foreach (float v in loop)
                max = Math.Max(max, Math.Abs(v));
            for (int i = 0; i < n && max > 0f; i++)
                loop[i] *= 0.24f / max;
            return loop;
        }

        /// Broken data: short steps of `each` seconds or so, each a square tone, crushed noise, the one before again, or nothing.
        float[] GateData(float dur, float each, float f, float vol)
        {
            var data = new float[(int)(dur * Rate)];
            int had = -1, hadLong = 0;
            for (int at = 0; at < data.Length;)
            {
                int wide = Math.Min(data.Length - at, (int)(each * (0.5 + 1.2 * rng.NextDouble()) * Rate));
                double what = rng.NextDouble();
                float hz = f * new[] { 0.5f, 1f, 1.5f, 2f, 3f, 4f, 6f }[rng.Next(7)], held = 0f, amp = vol * (0.5f + 0.5f * (float)rng.NextDouble());
                int hold = rng.Next(4, 26), edge = Math.Min(40, wide / 3 + 1);
                for (int i = 0; i < wide; i++)
                {
                    float x;
                    if (what < 0.2)
                        x = 0f;
                    else if (what < 0.42 && had >= 0)
                        x = data[had + i % hadLong];
                    else
                    {
                        if (what < 0.68)
                        {
                            if (i % hold == 0) held = (float)rng.NextDouble() * 2f - 1f;
                            x = held * amp;
                        }
                        else
                            x = (i * hz / Rate % 1f < 0.5f ? 1f : -1f) * amp * 0.7f;
                        x *= Math.Min(1f, Math.Min(i, wide - 1 - i) / (float)edge);
                    }
                    data[at + i] = x;
                }
                if (what >= 0.42)
                {
                    had = at;
                    hadLong = Math.Max(1, wide);
                }
                at += Math.Max(1, wide);
            }
            return data;
        }

        /// Fewer samples and steps: each held for `from` samples at the start to `to` at the end.
        static float[] GateCrush(float[] data, float from, float to)
        {
            var outp = new float[data.Length];
            float held = 0f, next = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                if (i >= next)
                {
                    held = Mathf.Round(data[i] * 24f) / 24f;
                    next = i + Mathf.Lerp(from, to, (float)i / data.Length);
                }
                outp[i] = held;
            }
            return outp;
        }

        /// Cut on and off, `from` times a second at the start to `to` at the end.
        static float[] GateStutter(float[] data, float from, float to)
        {
            float phase = 0f, on = 1f;
            for (int i = 0; i < data.Length; i++)
            {
                phase += Mathf.Lerp(from, to, (float)i / data.Length) / Rate;
                on += ((phase % 1f < 0.62f ? 1f : 0.12f) - on) * 0.02f;
                data[i] *= on;
            }
            return data;
        }

        /// The bed of static: `level` 0 (off) to 1, `spread` 0 to 1 how far the corruption has got.
        public void SetGateStatic(float level, float spread)
        {
            if (gateStaticVoice == null)
                return;
            float v = Muted || Hush ? 0f : level * Master * Effects * (Muffle ? MuffleVolume : 1f);
            if (v <= 0.002f)
            {
                if (gateStaticVoice.isPlaying)
                    gateStaticVoice.Stop();
                return;
            }
            if (gateStaticVoice.clip == null)
            {
                var c = ClipsOf(Sfx.GateStatic);
                if (c == null)
                    return;
                gateStaticVoice.clip = c[0];
            }
            gateStaticVoice.volume = Mathf.Min(1f, v);
            gateStaticVoice.pitch = 0.85f + 0.35f * spread;
            if (!gateStaticVoice.isPlaying)
                gateStaticVoice.Play();
        }
    }
}
