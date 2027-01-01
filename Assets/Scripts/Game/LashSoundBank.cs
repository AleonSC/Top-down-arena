namespace Arena
{
    /// The Blood Lash's sounds (cues raised in Core/BloodLash.cs), one for each move, its cracks where the move has them (BloodLashMotion): leather and wet air on the way,
    /// a hard crack as the tip goes faster than sound, blood after it.
    ///   LashFlay (one long sweep and a crack), LashViper (six quick bites, each a little higher), LashCross (two cracks, the second harder), LashUndertow (a low rush scraping
    ///   round the floor), LashSpine (wound up overhead, then the floor splitting and thorns coming up), LashThousand (ten, and the one that ends it), LashRip (chains torn
    ///   out: links snapping, a wet tear). On the Weapons volume (Categories, SoundBank.cs).
    public partial class SoundBank
    {
        static Sfx[] LashVolume() => new[] { Sfx.LashFlay, Sfx.LashViper, Sfx.LashCross, Sfx.LashUndertow, Sfx.LashSpine, Sfx.LashThousand, Sfx.LashRip };

        /// The crack itself, `at` s in: `hard` 0..1 how loud, `pitch` against the usual.
        float[] LashTip(float at, float hard, float pitch)
        {
            const Osc S = Osc.Sine;
            return Delay(Mix(
                Tone(0.022f, S, 3300f * pitch, 1000f * pitch, 0.62f * hard, noise: 1f, lowpass: 0.95f, attack: 0.001f, decay: 3.4f),
                Delay(Tone(0.05f, S, 900f * pitch, 260f, 0.26f * hard, noise: 0.8f, lowpass: 0.5f, attack: 0.001f, decay: 2.6f), 0.004f),
                Delay(Tone(0.13f, S, 320f, 110f, 0.2f * hard, noise: 0.6f, lowpass: 0.24f, decay: 2f), 0.01f)), at);
        }

        /// The lash through the air, swelling until `end`.
        float[] LashRush(float end, float dur, float low, float high, float vol) =>
            Delay(Reverse(Tone(dur, Osc.Sine, high, low, vol, noise: 0.9f, lowpass: 0.45f, decay: 1.3f)), System.Math.Max(0f, end - dur));

        void BuildLash()
        {
            const Osc S = Osc.Sine;
            Set(Sfx.LashFlay, Finish(Room(Mix(LashRush(0.25f, 0.2f, 320f, 1500f, 0.2f), LashTip(0.25f, 1f, 1f), Delay(Tone(0.16f, S, 190f, 80f, 0.2f, noise: 0.5f, lowpass: 0.2f, decay: 2f), 0.26f)), 0.1f), 0.55f), 0.08f);

            var bites = new float[BloodLashMotion.Bites * 2][];
            for (int i = 0; i < BloodLashMotion.Bites; i++)
            {
                float at = BloodLashMotion.BiteAt + BloodLashMotion.BiteEvery * i;
                bites[2 * i] = LashTip(at, 0.62f + 0.05f * i, 1.05f + 0.07f * i);
                bites[2 * i + 1] = LashRush(at, 0.07f, 600f, 1900f, 0.12f);
            }
            Set(Sfx.LashViper, Finish(Mix(bites), 0.5f), 0.08f);

            Set(Sfx.LashCross, Finish(Room(Mix(LashRush(0.21f, 0.15f, 360f, 1500f, 0.18f), LashTip(0.215f, 0.85f, 1.08f), LashRush(0.48f, 0.19f, 300f, 1600f, 0.22f), LashTip(0.485f, 1.1f, 0.9f)), 0.1f), 0.58f), 0.08f);

            Set(Sfx.LashUndertow, Finish(Room(Mix(
                Tremolo(Tone(0.5f, S, 150f, 420f, 0.26f, noise: 0.9f, lowpass: 0.24f, attack: 0.16f, decay: 1.2f), 26f, 0.4f),
                Delay(Tone(0.34f, S, 1400f, 700f, 0.08f, noise: 1f, lowpass: 0.6f, attack: 0.05f, decay: 1.3f), 0.16f),
                Delay(Tone(0.22f, S, 120f, 50f, 0.34f, noise: 0.4f, lowpass: 0.16f, decay: 2f), 0.3f)), 0.12f), 0.55f), 0.1f);

            var thorns = new float[9][];
            for (int i = 0; i < thorns.Length; i++)
                thorns[i] = Delay(Tone(0.03f, S, 2100f + 190f * (i * 5 % 7), 900f, 0.14f, noise: 0.7f, lowpass: 0.7f, attack: 0.001f, decay: 3f), 0.44f + 0.017f * i);
            Set(Sfx.LashSpine, Finish(Room(Mix(Mix(thorns), LashRush(0.41f, 0.3f, 180f, 1300f, 0.24f), LashTip(0.415f, 1.2f, 0.75f),
                Delay(Tone(0.34f, S, 110f, 36f, 0.6f, noise: 0.3f, lowpass: 0.14f, attack: 0.002f, decay: 2f), 0.42f)), 0.16f), 0.66f), 0.1f);

            var ten = new float[BloodLashMotion.Lashes * 2][];
            for (int i = 0; i < BloodLashMotion.Lashes; i++)
            {
                float at = BloodLashMotion.LashesAt + BloodLashMotion.LashesEvery * i;
                ten[2 * i] = LashTip(at, 0.55f + 0.025f * i, (i % 2 == 0 ? 1f : 1.14f) + 0.015f * i);
                ten[2 * i + 1] = LashRush(at, 0.075f, 420f, 1700f, 0.12f);
            }
            Set(Sfx.LashThousand, Finish(Room(Mix(Mix(ten), LashRush(BloodLashMotion.FinaleAt, 0.34f, 120f, 1400f, 0.3f), LashTip(BloodLashMotion.FinaleAt, 1.5f, 0.68f),
                Delay(Tone(0.42f, S, 100f, 32f, 0.75f, noise: 0.35f, lowpass: 0.14f, attack: 0.002f, decay: 1.9f), BloodLashMotion.FinaleAt + 0.005f),
                Delay(Tremolo(Tone(0.3f, S, 420f, 130f, 0.22f, noise: 0.8f, lowpass: 0.3f, decay: 1.8f), 24f, 0.5f), BloodLashMotion.FinaleAt + 0.05f)), 0.16f), 0.68f), 0.08f);

            var links = new float[6][];
            for (int i = 0; i < links.Length; i++)
                links[i] = Delay(Bell(0.08f, 2500f + 330f * (i * 3 % 5), 0.07f), 0.016f * i);
            Set(Sfx.LashRip, Finish(Room(Mix(Mix(links),
                Tremolo(Tone(0.2f, S, 700f, 180f, 0.34f, noise: 0.9f, lowpass: 0.35f, attack: 0.004f, decay: 1.8f), 38f, 0.6f),
                Delay(Reverse(Tone(0.26f, S, 380f, 120f, 0.24f, noise: 0.5f, lowpass: 0.22f, decay: 1.5f)), 0.1f),
                Delay(Tone(0.1f, S, 130f, 62f, 0.32f, lowpass: 0.2f, decay: 2.4f), 0.35f)), 0.12f), 0.55f), 0.1f);
        }
    }
}
