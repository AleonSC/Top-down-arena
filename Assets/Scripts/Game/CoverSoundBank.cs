using UnityEngine;

namespace Arena
{
    /// Deployable Cover's sounds (the Tank Soldier's 4th choice, Core/DeployableCover.cs). The first two are sent with FxKind.CoverRise; each game
    /// plays the rest itself (DeployableCoverLook.cs `UpdateCoverSound`). Timed to the look (Game.CoverWhen):
    ///   CoverDeploy  a row raised: the swing down, a fist into the floor (0.13 s), the floor tearing open, then four clangs of steel as the plates come
    ///                up, the middle one and a pair each side after it (0.15, 0.2, 0.25, 0.3 s), and grit coming down
    ///   CoverMarch   a row marching on: a push of air, a scrape as the plates drop away, then the same four clangs, lighter and higher
    ///   CoverBreak   a plate bursting: a sharp crack, a ringing crash of plate with a low thud under it, then pieces
    ///                clattering down round it and a little grit
    ///   CoverFold    sinking away: two light clunks, a hiss as it sinks, a soft click at the end
    ///   CoverTing    a shot ringing off a plate: a short bright ping (a few takes, so a volley doesn't repeat one note)
    public partial class SoundBank
    {
        /// Struck steel plate: inharmonic partials that die away fast, the high ones first.
        static float[] Plate(float dur, float f, float vol) =>
            Partials(dur, f, vol, new[] { 1f, 1.47f, 2.09f, 2.56f, 3.91f }, new[] { 1f, 0.7f, 0.45f, 0.3f, 0.18f }, new[] { 1f, 0.7f, 0.5f, 0.35f, 0.2f }, 0.002f);

        /// The four beats of a row of plates coming up: the middle one, then a pair each side at a time.
        float[] CoverRow(float f, float vol)
        {
            var up = new float[4][];
            for (int k = 0; k < up.Length; k++)
                up[k] = Delay(Mix(Plate(0.42f - 0.05f * k, f * (1f + 0.13f * k), vol * (1f - 0.1f * k)), Tone(0.14f, Osc.Sine, 130f - 8f * k, 52f, vol * 1.1f, attack: 0.002f, decay: 3f),
                    Tone(0.09f, Osc.Sine, 2600f, 700f, vol * 0.5f, noise: 1f, lowpass: 0.35f, attack: 0.001f, decay: 3f)), 0.15f + 0.05f * k);
            return Mix(up);
        }

        void BuildCover()
        {
            const Osc S = Osc.Sine;
            var deploy = Finish(Mix(
                Reverse(Tone(0.13f, S, 700f, 2000f, 0.14f, noise: 1f, lowpass: 0.25f, attack: 0.002f, decay: 2.2f)),   // the swing down
                Delay(Tone(0.4f, S, 125f, 36f, 0.85f, attack: 0.002f, decay: 2.8f), 0.13f),                            // the fist
                Delay(Tone(0.3f, S, 1500f, 260f, 0.34f, noise: 1f, lowpass: 0.22f, attack: 0.002f, decay: 2f), 0.13f),  // the floor tearing open
                CoverRow(262f, 0.34f),
                Delay(Tone(0.5f, S, 1900f, 500f, 0.1f, noise: 1f, lowpass: 0.18f, attack: 0.02f, decay: 2f), 0.34f)),   // grit coming down
                0.72f);
            var march = Finish(Mix(
                Tone(0.2f, S, 500f, 1500f, 0.2f, noise: 1f, lowpass: 0.16f, attack: 0.05f, decay: 2f),                  // the push
                Delay(Tone(0.2f, Osc.Saw, 210f, 120f, 0.12f, noise: 0.7f, lowpass: 0.2f, attack: 0.02f, decay: 1.8f), 0.08f),  // the plates dropping away
                Delay(Tone(0.25f, S, 110f, 44f, 0.5f, attack: 0.002f, decay: 3f), 0.13f),
                CoverRow(318f, 0.28f),
                Delay(Tone(0.35f, S, 1900f, 500f, 0.08f, noise: 1f, lowpass: 0.18f, attack: 0.02f, decay: 2f), 0.34f)),
                0.6f);
            var clatter = new float[7][];
            for (int k = 0; k < clatter.Length; k++)
            {
                float at = 0.14f + 0.7f * k / clatter.Length + (float)rng.NextDouble() * 0.07f;
                float f = 480f + (float)rng.NextDouble() * 700f;
                clatter[k] = Delay(Mix(Plate(0.16f, f, 0.16f * (1f - 0.08f * k)), Tone(0.06f, S, 160f, 90f, 0.12f, decay: 3f)), at);
            }
            var brk = Finish(Mix(
                Tone(0.06f, S, 4000f, 1200f, 0.5f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f),            // the crack
                Plate(0.9f, 180f, 0.5f), Plate(0.7f, 415f, 0.3f),                                                   // the crash of plate
                Tone(0.45f, S, 95f, 38f, 0.7f, attack: 0.002f, decay: 2.6f),                                        // the thud under it
                Delay(Tone(0.6f, S, 1400f, 300f, 0.12f, noise: 1f, lowpass: 0.15f, attack: 0.01f, decay: 2f), 0.1f),  // grit
                Mix(clatter)), 0.75f);                                                                               // plates coming down
            var fold = Finish(Mix(
                Mix(Plate(0.14f, 260f, 0.22f), Tone(0.08f, S, 150f, 80f, 0.25f, decay: 3f)),                        // a clunk
                Delay(Mix(Plate(0.14f, 240f, 0.22f), Tone(0.08f, S, 140f, 75f, 0.25f, decay: 3f)), 0.07f),          // another
                Delay(Tone(0.26f, S, 1800f, 500f, 0.12f, noise: 1f, lowpass: 0.2f, attack: 0.04f, decay: 1.6f), 0.16f),  // sinking
                Delay(Mix(Tone(0.025f, Osc.Square, 1600f, 1100f, 0.1f, noise: 0.4f, lowpass: 0.5f, decay: 3f), Plate(0.06f, 900f, 0.08f)), 0.42f)),  // latched
                0.45f);
            var tings = new float[4][];
            for (int k = 0; k < tings.Length; k++)
            {
                float f = 1300f + 260f * k + (float)rng.NextDouble() * 120f;
                tings[k] = Finish(Mix(Plate(0.14f, f, 0.3f), Tone(0.012f, S, 5000f, 2500f, 0.2f, noise: 1f, lowpass: 0.7f, attack: 0.0005f, decay: 3f)), 0.22f);
            }
            Set(Sfx.CoverDeploy, deploy, 0.05f);
            Set(Sfx.CoverMarch, march, 0.05f);
            Set(Sfx.CoverFold, fold, 0.05f);
            Set(Sfx.CoverTing, tings, 0.07f);  // (at most one every 0.07 s: a volley stays a patter, not a roar)
            Set(Sfx.CoverBreak, brk, 0.05f);
            Jitter(0.04f, Sfx.CoverDeploy, Sfx.CoverMarch);  // (kept close, so its hits stay on the look's beats)
            Jitter(0.06f, Sfx.CoverBreak, Sfx.CoverFold, Sfx.CoverTing);
        }
    }
}
