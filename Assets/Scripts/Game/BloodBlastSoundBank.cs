using UnityEngine;

namespace Arena
{
    /// The Blood Blast's sounds (Core/BloodBlast.cs): blood shaped into a blade, so every cut is a whoosh with a wet, low slosh
    /// under it and a spatter of drops at its end.
    ///   BlastHook, BlastTalons, BlastSaws, BlastBriar, BlastMoon   each step of the chain, sent at the press: its beats are BlastMotion's.
    ///   BlastTide                                                  Crimson Tide, from the pool to where it breaks.
    ///   BlastHit                                                   a hit landing (once a press that hits something).
    ///   BlastDrink                                                 a gob of blood reaching its owner.
    ///   BlastReturn                                                the Blood Vortex: a rising swirl, a heartbeat as it lands (0.97 s in).
    /// The steps and the Tide use the Weapons volume; BlastHit, BlastDrink and BlastReturn the Effects volume.
    public partial class SoundBank
    {
        /// Air torn by a blade of liquid: filtered noise sliding f0 to f1.
        float[] BlbWhoosh(float dur, float f0, float f1, float vol, float lp = 0.45f, float att = 0.02f) =>
            Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.85f, lowpass: lp, attack: att, decay: 1.6f);

        /// The wet body under a cut: a low gurgle that wobbles.
        float[] BlbSlosh(float dur, float f, float vol) => Tremolo(Tone(dur, Osc.Sine, f * 1.4f, f, vol, noise: 0.2f, lowpass: 0.2f, attack: 0.01f, decay: 1.4f), 22f, 0.5f);

        /// Drops spattering: a few tiny, bright ticks.
        float[] BlbSpatter(float vol, int n = 4, float over = 0.12f)
        {
            var mix = Tone(0.02f, Osc.Sine, 2600f, 1800f, vol, noise: 1f, lowpass: 0.7f, attack: 0.0005f, decay: 4f);
            for (int i = 1; i < n; i++)
                mix = Mix(mix, Delay(Tone(0.018f, Osc.Sine, 2200f + 400f * i, 1500f, vol * (1f - 0.15f * i), noise: 1f, lowpass: 0.65f, attack: 0.0005f, decay: 4f), over * i / n));
            return mix;
        }

        /// A wet splat: a soft low thump and a smack of noise.
        float[] BlbSplat(float vol, float f = 140f) =>
            Mix(Tone(0.14f, Osc.Sine, f, f * 0.45f, vol, noise: 0.3f, lowpass: 0.25f, attack: 0.001f, decay: 2.6f),
                Tone(0.06f, Osc.Sine, 900f, 300f, vol * 0.6f, noise: 1f, lowpass: 0.4f, attack: 0.0008f, decay: 3f));

        /// Blood setting hard: a short wet creak up to a glassy tick.
        float[] BlbForge(float dur, float vol) =>
            Mix(Tremolo(Tone(dur, Osc.Sine, 160f, 420f, vol, noise: 0.5f, lowpass: 0.3f, attack: dur * 0.6f, decay: 0.8f), 26f, 0.5f),
                Delay(Tone(0.07f, Osc.Sine, 2900f, 2500f, vol * 0.35f, attack: 0.0005f, decay: 4f), dur * 0.9f));

        /// Something heavy of it coming down.
        float[] BlbFall(float vol, float f) => Mix(BlbSplat(vol, f * 1.7f), Tone(0.5f, Osc.Sine, f, f * 0.45f, vol * 0.8f, noise: 0.2f, lowpass: 0.2f, attack: 0.002f, decay: 2f));

        void BuildBloodBlast()
        {
            const float one = BlastMotion.RakeOne, two = BlastMotion.RakeTwo, pop = BlastMotion.RakePop, go = BlastMotion.SawGo, end = BlastMotion.SawEnd, up = BlastMotion.BriarAt,
                moon = BlastMotion.MoonAt, ride = BlastMotion.TideFrom, crash = BlastMotion.TideCrash;
            Set(Sfx.BlastHook, Finish(Mix(BlbForge(0.16f, 0.12f), Delay(Mix(BlbWhoosh(0.22f, 500f, 1500f, 0.3f), BlbSlosh(0.26f, 95f, 0.12f)), BlastMotion.HookFrom - 0.06f),
                Delay(BlbSpatter(0.06f, 6, 0.2f), BlastMotion.HookTo)), 0.5f), 0.03f);
            Set(Sfx.BlastTalons, Finish(Mix(BlbForge(0.1f, 0.08f), Delay(BlbWhoosh(0.11f, 900f, 1900f, 0.24f, 0.55f, 0.01f), one - 0.05f), Delay(BlbSlosh(0.12f, 130f, 0.07f), one),
                Delay(BlbWhoosh(0.11f, 1900f, 800f, 0.24f, 0.55f, 0.01f), two - 0.05f), Delay(BlbSlosh(0.12f, 115f, 0.07f), two),
                Delay(Mix(BlbSplat(0.42f, 130f), BlbSpatter(0.08f, 8, 0.22f)), pop)), 0.52f), 0.03f);
            Set(Sfx.BlastSaws, Finish(Mix(BlbForge(0.24f, 0.12f),
                Delay(Tremolo(Tone(end - go, Osc.Saw, 190f, 330f, 0.1f, noise: 0.55f, lowpass: 0.35f, attack: 0.05f, decay: 0.5f), 34f, 0.7f), go),
                Delay(BlbWhoosh(end - go, 500f, 1400f, 0.13f, 0.45f, 0.08f), go), Delay(BlbSpatter(0.04f, 12, end - go), go),
                Delay(Mix(BlbSplat(0.5f, 120f), BlbSpatter(0.09f, 8, 0.24f)), end)), 0.55f), 0.03f);
            var briar = Mix(BlbForge(0.22f, 0.08f), Delay(BlbFall(0.45f, 75f), up));
            for (int i = 0; i < BlastMotion.BriarRanks; i++)
                briar = Mix(briar, Delay(Mix(BlbWhoosh(0.07f, 700f + 130f * i, 2000f + 160f * i, 0.13f, 0.6f, 0.004f), BlbSplat(0.1f + 0.02f * i, 190f - 12f * i)), BlastMotion.BriarWhen(i)));
            Set(Sfx.BlastBriar, Finish(Mix(briar, Delay(BlbSpatter(0.06f, 9, 0.22f), 0.84f)), 0.58f), 0.03f);
            Set(Sfx.BlastMoon, Finish(Room(Mix(Reverse(BlbSlosh(0.44f, 75f, 0.12f)), BlbForge(0.4f, 0.12f), Delay(BlbWhoosh(0.34f, 260f, 1300f, 0.3f, 0.4f, 0.14f), moon - 0.34f),
                Delay(Mix(BlbFall(0.75f, 62f), BlbSpatter(0.11f, 12, 0.45f)), moon), Delay(BlbSlosh(0.5f, 60f, 0.12f), moon + 0.04f)), 0.25f), 0.74f), 0.03f);
            Set(Sfx.BlastTide, Finish(Room(Mix(BlbSlosh(0.4f, 70f, 0.1f), Delay(Mix(BlbWhoosh(crash - ride, 260f, 900f, 0.28f, 0.35f, 0.25f),
                    Tremolo(Tone(crash - ride, Osc.Saw, 52f, 78f, 0.09f, noise: 0.25f, lowpass: 0.14f, attack: 0.25f, decay: 0.5f), 15f, 0.5f), BlbSpatter(0.04f, 14, crash - ride)), ride),
                Delay(Mix(BlbFall(0.8f, 58f), BlbWhoosh(0.55f, 1100f, 220f, 0.26f, 0.35f, 0.005f), BlbSpatter(0.1f, 14, 0.5f)), crash)), 0.3f), 0.76f), 0.03f);
            Set(Sfx.BlastHit, Finish(Mix(BlbSplat(0.32f), Delay(BlbSpatter(0.04f, 3, 0.06f), 0.02f)), 0.4f), 0.03f);
            Set(Sfx.BlastDrink, Finish(Mix(Tone(0.12f, Osc.Sine, 260f, 620f, 0.16f, noise: 0.25f, lowpass: 0.3f, attack: 0.01f, decay: 2f),
                Delay(Tone(0.14f, Osc.Sine, 92f, 55f, 0.3f, lowpass: 0.2f, attack: 0.002f, decay: 2.5f), 0.05f)), 0.32f), 0.03f);
            Set(Sfx.BlastReturn, Finish(Mix(Tremolo(Tone(0.9f, Osc.Sine, 300f, 900f, 0.07f, noise: 0.6f, lowpass: 0.4f, attack: 0.3f, decay: 0.8f), 12f, 0.6f),
                Delay(Mix(Tone(0.12f, Osc.Sine, 75f, 45f, 0.5f, lowpass: 0.2f, attack: 0.002f, decay: 2.5f), Delay(Tone(0.12f, Osc.Sine, 70f, 42f, 0.35f, lowpass: 0.2f, attack: 0.002f, decay: 2.5f), 0.16f)), 0.95f)), 0.5f), 0.03f);
            Jitter(0.05f, Sfx.BlastHook, Sfx.BlastTalons, Sfx.BlastSaws, Sfx.BlastBriar, Sfx.BlastMoon, Sfx.BlastTide, Sfx.BlastHit, Sfx.BlastDrink);
        }
    }
}
