namespace Arena
{
    /// The Frost Lance's sounds (Core/FrostLance.cs), sent by the host with the effects. One cold voice for all of them: glassy chimes
    /// on an E minor chord (E6, G6, B6) over airy rushes, with ice that crackles, crunches and shatters.
    ///   FrostCrescent  Shiver Crescent: an airy rush sweeping up, a glassy shimmer riding it, a chime (E then B) as it cuts
    ///   FrostBackhand  Backhand Rime: the rush sweeping down, a softer chime (G, E), a hiss of rime settling on the floor
    ///   FrostFan       Crystal Row: the point striking the floor (a low thump), five crystals cracking up out of it one after another,
    ///                  each a crunch and a high ping, the centre first
    ///   FrostSlamWind  Shatterquake, its wind-up: a deep rush rising as the lance is lifted (it lands FlHitAt later)
    ///   FrostSlam      its stamp: a heavy thud, ice crashing, a ring of spikes cracking up, glitter raining back
    ///   FrostFreeze    an enemy freezing: a creaking crackle tightening up in pitch, a glassy "tink" as it locks
    ///   FrostShatter   a shatter: a bright crack, a burst of glass shards tinkling out, a low knock under it
    ///   FrostBreak     a parry breaking the lance: a short brittle snap and a spray of small shards
    ///   FrostBloom     a planted crystal bursting: a short crack and knock, a handful of glass
    ///   WinterfallThrow  the lance whirled overhead (WfWind), let go with a rush and a chime, whistling as it falls (WfFlight)
    ///   WinterfallLand   it lands: a deep hit, the chord struck, a ring of ice cracking up
    ///   WinterfallBurst  the spire bursting: a cascade of shattering glass over a falling chime run
    ///   WinterfallBack   the lance spinning home (WfBackTime), caught on a chime
    /// The chain's steps, the stamp, the crystals and the break are on the Weapons volume; the freezes, shatters and Winterfall on Effects.
    public partial class SoundBank
    {
        const float FrE = 1318.5f, FrG = 1568f, FrB = 1975.5f;

        /// Glass breaking: `count` tiny bright pings (triangle, falling a little) scattered over `dur`, fading as they go.
        float[] Glass(float dur, int count, float vol, float lo = 2400f, float hi = 7000f)
        {
            var layers = new float[count][];
            for (int k = 0; k < count; k++)
            {
                float at = dur * k / count * (0.4f + 0.6f * (float)rng.NextDouble());
                float f = lo + (float)rng.NextDouble() * (hi - lo);
                layers[k] = Delay(Tone(0.07f + 0.08f * (float)rng.NextDouble(), Osc.Triangle, f, f * 0.93f, vol * (1f - 0.6f * k / count), attack: 0.001f, decay: 4f), at);
            }
            return Mix(layers);
        }

        /// Ice creaking: short noisy clicks getting quicker and higher over `dur`.
        float[] Crackle(float dur, int count, float vol, float lo, float hi)
        {
            var layers = new float[count][];
            for (int k = 0; k < count; k++)
            {
                float u = k / (float)count, at = dur * (1f - (1f - u) * (1f - u));
                float f = lo + (hi - lo) * u;
                layers[k] = Delay(Tone(0.018f, Osc.Sine, f, f * 0.7f, vol * (0.6f + 0.4f * (float)rng.NextDouble()), noise: 0.8f, lowpass: 0.6f, attack: 0.001f, decay: 3f), at);
            }
            return Mix(layers);
        }

        /// An airy rush: filtered noise swelling and sweeping from f0 to f1.
        float[] Rush(float dur, float f0, float f1, float vol, float attack) =>
            Tone(dur, Osc.Sine, f0, f1, vol, noise: 1f, lowpass: 0.12f, attack: attack, decay: 1.8f);

        void BuildFrost()
        {
            const Osc S = Osc.Sine;
            var crescent = Finish(Mix(
                Rush(0.32f, 700f, 2600f, 0.42f, 0.05f),                                                            // the sweep
                Tremolo(Tone(0.3f, S, FrB * 1.5f, FrB * 2f, 0.05f, attack: 0.04f, decay: 2f), 17f, 0.6f),          // shimmer riding it
                Delay(Chime(0.35f, FrE, 0.16f), 0.07f), Delay(Chime(0.3f, FrB, 0.12f), 0.11f),                     // the cut's chime
                Delay(Glass(0.2f, 5, 0.05f), 0.09f)), 0.5f);
            var backhand = Finish(Mix(
                Rush(0.32f, 2400f, 650f, 0.42f, 0.04f),
                Delay(Chime(0.35f, FrG, 0.13f), 0.07f), Delay(Chime(0.32f, FrE, 0.1f), 0.11f),
                Delay(Tone(0.5f, S, 5000f, 3000f, 0.06f, noise: 1f, lowpass: 0.5f, attack: 0.08f, decay: 2f), 0.1f)), 0.48f);  // rime settling
            var fanLayers = new float[12][];
            fanLayers[0] = Tone(0.18f, S, 140f, 60f, 0.55f, attack: 0.002f, decay: 3f);                               // the point strikes the floor
            fanLayers[1] = Tone(0.12f, S, 2500f, 900f, 0.2f, noise: 1f, lowpass: 0.4f, attack: 0.002f, decay: 3f);
            for (int i = 0; i < 5; i++)
            {
                float at = 0.06f + System.Math.Abs(i - 2) * 0.03f + i * 0.004f, f = new[] { FrE, FrG, FrB, FrG * 2f, FrE * 2f }[i];
                fanLayers[2 + i] = Delay(Tone(0.09f, S, 1800f, 500f, 0.22f, noise: 0.9f, lowpass: 0.35f, attack: 0.002f, decay: 3f), at);  // crunch
                fanLayers[7 + i] = Delay(Chime(0.25f, f, 0.07f), at + 0.01f);                                      // ping
            }
            var fan = Finish(Mix(fanLayers), 0.55f);
            float land = Game.FlHitAt(3);
            var slamWind = Finish(Mix(
                Rush(land + 0.05f, 220f, 1400f, 0.5f, land * 0.8f),                                               // up and over
                Tone(land, S, 90f, 180f, 0.12f, attack: land * 0.7f, decay: 0.6f)), 0.5f);
            var slam = Finish(Mix(
                Tone(0.45f, S, 95f, 38f, 0.8f, attack: 0.002f, decay: 2.6f),                                       // the thud
                Tone(0.4f, S, 3800f, 900f, 0.4f, noise: 1f, lowpass: 0.45f, attack: 0.002f, decay: 2.8f),          // ice crashing
                Delay(Crackle(0.12f, 9, 0.18f, 900f, 2400f), 0.01f),                                              // spikes cracking up
                Delay(Chime(0.6f, FrE * 0.5f, 0.14f), 0.01f), Delay(Chime(0.5f, FrB * 0.5f, 0.1f), 0.02f),
                Delay(Glass(0.6f, 14, 0.06f), 0.08f)), 0.66f);                                                     // glitter raining back
            var freeze = Finish(Mix(
                Crackle(0.26f, 12, 0.2f, 700f, 2600f),                                                            // creaking tighter
                Tone(0.3f, S, 4500f, 6500f, 0.07f, noise: 1f, lowpass: 0.5f, attack: 0.15f, decay: 1.5f),
                Delay(Chime(0.35f, FrB * 2f, 0.1f), 0.25f)), 0.45f);                                               // locked: tink
            var shatter = Finish(Mix(
                Tone(0.05f, S, 6000f, 2000f, 0.5f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f),          // the crack
                Tone(0.25f, S, 180f, 70f, 0.4f, attack: 0.002f, decay: 3f),                                        // the knock
                Glass(0.45f, 18, 0.11f),                                                                           // shards
                Delay(Chime(0.4f, FrE * 2f, 0.07f), 0.02f)), 0.6f);
            var brk = Finish(Mix(
                Tone(0.04f, S, 5000f, 1800f, 0.4f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f),
                Glass(0.22f, 8, 0.08f, 2000f, 5500f)), 0.42f);
            var bloom = Finish(Mix(
                Tone(0.04f, S, 5200f, 1900f, 0.4f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f),
                Tone(0.2f, S, 210f, 80f, 0.4f, attack: 0.002f, decay: 3f),
                Glass(0.32f, 10, 0.09f), Delay(Chime(0.3f, FrG * 2f, 0.06f), 0.01f)), 0.42f);
            float wind = Game.WfWind, fly = Game.WfFlight, home = Game.WfBackTime;
            var hurl = Finish(Mix(
                Tremolo(Rush(wind + 0.05f, 420f, 1500f, 0.4f, wind * 0.7f), 13f, 0.6f),                             // whirled overhead
                Sparkle(wind, 7, 0.05f, 3000f, 6000f),
                Delay(Mix(Rush(0.3f, 900f, 3200f, 0.55f, 0.03f), Chime(0.5f, FrE, 0.12f), Tone(0.12f, S, 190f, 80f, 0.4f, attack: 0.002f, decay: 3f)), wind),  // let go, up
                Delay(Tone(fly * 0.55f, S, 2600f, 700f, 0.16f, noise: 0.5f, lowpass: 0.4f, attack: fly * 0.4f, decay: 0.8f), wind + fly * 0.45f)), 0.56f);     // whistling down
            var fall = Finish(Mix(
                Tone(0.7f, S, 105f, 34f, 0.85f, attack: 0.002f, decay: 2.2f),                                      // it hits
                Tone(0.45f, S, 4200f, 800f, 0.42f, noise: 1f, lowpass: 0.45f, attack: 0.002f, decay: 2.6f),
                Chime(1.1f, FrE, 0.11f), Chime(1.1f, FrB, 0.09f), Chime(1.2f, FrE * 0.5f, 0.1f),                    // the chord struck
                Delay(Crackle(0.4f, 18, 0.16f, 600f, 2400f), 0.04f),                                               // the ring of ice cracking up
                Delay(Glass(0.6f, 12, 0.05f), 0.1f)), 0.68f);
            var burst = Finish(Mix(
                Tone(0.06f, S, 6000f, 2000f, 0.5f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f),
                Tone(0.5f, S, 150f, 48f, 0.55f, attack: 0.002f, decay: 2.4f),
                Glass(0.9f, 30, 0.1f),
                Delay(Chime(0.35f, FrB * 2f, 0.08f), 0.02f), Delay(Chime(0.35f, FrG * 2f, 0.08f), 0.1f),            // a falling run
                Delay(Chime(0.4f, FrE * 2f, 0.08f), 0.18f), Delay(Chime(0.6f, FrB, 0.08f), 0.26f)), 0.66f);
            var back = Finish(Mix(
                Tremolo(Rush(home, 700f, 2300f, 0.45f, home * 0.6f), 20f, 0.7f),                                   // spinning home
                Delay(Mix(Tone(0.1f, S, 260f, 120f, 0.4f, attack: 0.002f, decay: 3f), Chime(0.5f, FrE, 0.12f), Chime(0.5f, FrG, 0.1f), Glass(0.2f, 6, 0.05f)), home)), 0.5f);  // caught
            Set(Sfx.FrostCrescent, crescent, 0.05f);
            Set(Sfx.FrostBackhand, backhand, 0.05f);
            Set(Sfx.FrostFan, fan, 0.05f);
            Set(Sfx.FrostSlamWind, slamWind, 0.05f);
            Set(Sfx.FrostSlam, slam, 0.05f);
            Set(Sfx.FrostFreeze, freeze, 0.06f);
            Set(Sfx.FrostShatter, shatter, 0.05f);
            Set(Sfx.FrostBreak, brk, 0.05f);
            Set(Sfx.FrostBloom, bloom, 0.04f);
            Set(Sfx.WinterfallThrow, hurl, 0.1f);
            Set(Sfx.WinterfallLand, fall, 0.1f);
            Set(Sfx.WinterfallBurst, burst, 0.1f);
            Set(Sfx.WinterfallBack, back, 0.1f);
            Jitter(0.06f, Sfx.FrostCrescent, Sfx.FrostBackhand, Sfx.FrostBloom, Sfx.FrostFan, Sfx.FrostFreeze, Sfx.FrostShatter, Sfx.FrostBreak);
            Jitter(0.03f, Sfx.FrostSlamWind, Sfx.FrostSlam, Sfx.WinterfallThrow, Sfx.WinterfallLand, Sfx.WinterfallBurst, Sfx.WinterfallBack);  // (kept close: they're timed to the look)
        }
    }
}
