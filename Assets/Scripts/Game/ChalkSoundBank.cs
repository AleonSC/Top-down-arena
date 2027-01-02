namespace Arena
{
    /// The Spirit Chalk's sounds (Core/SpiritChalk.cs). Drawing: ChalkDraw (a crane or a fox: the chalk down, three quick strokes), ChalkTiger (longer strokes, then a growl
    /// as it rears up), ChalkRing (Whale Breach's circle dragged round and the floor giving way). Blows: ChalkHit (the crane through someone: paper and dust), ChalkBite (a
    /// snap of chalk teeth), ChalkPounce (the tiger down: a thump and a cloud of chalk), WhaleUp (the floor bursting open, a whale's call), WhaleDown (its weight back on
    /// them, and the water falling). ChalkMend: two soft glass notes. All on the Weapons volume.
    public partial class SoundBank
    {
        static Sfx[] ChalkVolume() => new Sfx[] { Sfx.ChalkDraw, Sfx.ChalkTiger, Sfx.ChalkRing, Sfx.ChalkHit, Sfx.ChalkBite, Sfx.ChalkPounce, Sfx.ChalkMend, Sfx.WhaleUp, Sfx.WhaleDown };

        /// A stroke of chalk over stone.
        float[] ChalkStroke(float dur, float hz, float rough, float vol) => Mix(
            Tremolo(Tone(dur, Osc.Sine, hz, hz * 0.8f, vol, noise: 1f, lowpass: 0.6f, attack: 0.015f, decay: 0.9f), rough, 0.7f),
            TwGain(Crackle(dur, 10), 0.1f));

        void BuildChalk()
        {
            const Osc S = Osc.Sine;

            var draw = new float[4][];
            for (int k = 0; k < 4; k++)
                draw[k] = Finish(Mix(
                    Tone(0.03f, S, 2600f, 1500f, 0.3f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f),
                    ChalkStroke(0.07f, 3000f + 220f * k, 62f, 0.3f),
                    Delay(ChalkStroke(0.06f, 3500f + 160f * k, 74f, 0.28f), 0.07f),
                    Delay(ChalkStroke(0.09f, 2700f + 240f * k, 55f, 0.32f), 0.13f),
                    Delay(Tone(0.2f, S, 300f, 900f, 0.14f, noise: 0.8f, lowpass: 0.2f, attack: 0.06f, decay: 1.6f), 0.18f)), 0.34f);
            Set(Sfx.ChalkDraw, draw, 0.06f);

            var tiger = new float[2][];
            for (int k = 0; k < 2; k++)
                tiger[k] = Finish(Mix(
                    ChalkStroke(0.14f, 2500f + 200f * k, 46f, 0.3f),
                    Delay(ChalkStroke(0.16f, 2100f + 200f * k, 40f, 0.32f), 0.15f),
                    Delay(Tremolo(Tone(0.5f, S, 78f + 8f * k, 128f, 0.5f, noise: 0.35f, lowpass: 0.12f, attack: 0.1f, decay: 1.1f), 27f, 0.75f), 0.3f)), 0.5f);
            Set(Sfx.ChalkTiger, tiger, 0.06f);

            Set(Sfx.ChalkRing, Finish(Mix(
                ChalkStroke(0.38f, 2300f, 38f, 0.32f),
                Delay(Tone(0.3f, S, 160f, 62f, 0.34f, noise: 0.3f, lowpass: 0.15f, attack: 0.05f, decay: 1.6f), 0.3f)), 0.42f), 0.06f);

            var hit = new float[3][];
            for (int k = 0; k < 3; k++)
                hit[k] = Finish(Mix(
                    Tone(0.05f, S, 2400f + 200f * k, 1300f, 0.3f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 2.6f),
                    Tone(0.1f, S, 340f + 20f * k, 130f, 0.3f, attack: 0.001f, decay: 2.6f)), 0.36f);
            Set(Sfx.ChalkHit, hit, 0.04f);

            var bite = new float[3][];
            for (int k = 0; k < 3; k++)
                bite[k] = Finish(Mix(
                    Tone(0.025f, S, 1900f + 150f * k, 800f, 0.36f, noise: 0.8f, lowpass: 0.7f, attack: 0.001f, decay: 2.4f),
                    Delay(Tone(0.03f, S, 1400f + 150f * k, 600f, 0.4f, noise: 0.7f, lowpass: 0.6f, attack: 0.001f, decay: 2.4f), 0.03f),
                    Delay(Tone(0.11f, S, 260f - 15f * k, 90f, 0.42f, attack: 0.001f, decay: 2.4f), 0.03f)), 0.42f);
            Set(Sfx.ChalkBite, bite, 0.04f);

            var pounce = new float[2][];
            for (int k = 0; k < 2; k++)
                pounce[k] = Finish(Mix(
                    Tone(0.5f, S, 120f - 8f * k, 36f, 0.6f, attack: 0.002f, decay: 2f),
                    Tone(0.4f, S, 1700f, 500f, 0.3f, noise: 1f, lowpass: 0.32f, attack: 0.002f, decay: 2f),
                    Tremolo(Tone(0.45f, S, 150f + 10f * k, 82f, 0.34f, noise: 0.4f, lowpass: 0.14f, attack: 0.03f, decay: 1.2f), 31f, 0.7f),
                    Delay(TwGain(Crackle(0.3f, 22), 0.14f), 0.05f)), 0.62f);
            Set(Sfx.ChalkPounce, pounce, 0.05f);

            Set(Sfx.ChalkMend, Reverb(Finish(Mix(
                Tone(0.3f, S, 1046f, 1046f, 0.14f, attack: 0.004f, decay: 2f),
                Delay(Tone(0.4f, S, 1568f, 1568f, 0.12f, attack: 0.004f, decay: 2f), 0.07f)), 0.24f)), 0.08f);

            Set(Sfx.WhaleUp, Reverb(Finish(Mix(
                Tone(0.45f, S, 92f, 44f, 0.5f, attack: 0.003f, decay: 1.8f),
                Tone(0.6f, S, 1300f, 3200f, 0.28f, noise: 1f, lowpass: 0.4f, attack: 0.02f, decay: 1.7f),
                Delay(Tremolo(Tone(0.8f, S, 190f, 420f, 0.24f, attack: 0.18f, decay: 0.9f), 6f, 0.25f), 0.1f)), 0.56f)), 0.05f);

            Set(Sfx.WhaleDown, Reverb(Finish(Mix(
                Tone(0.8f, S, 86f, 26f, 0.7f, attack: 0.002f, decay: 1.7f),
                Tone(0.18f, S, 210f, 70f, 0.4f, attack: 0.001f, decay: 2.4f),
                Tone(0.9f, S, 3000f, 900f, 0.34f, noise: 1f, lowpass: 0.38f, attack: 0.004f, decay: 1.5f),
                Delay(TwGain(Crackle(0.7f, 40), 0.1f), 0.15f)), 0.72f)), 0.05f);
        }
    }
}
