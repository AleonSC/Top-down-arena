namespace Arena
{
    /// The Gore Mortar's sounds (Core/GoreMortar.cs, Core/RedLeap.cs), all sent; the mortar going off is GoreMortarLob (SpellWeaponSoundBank.cs). GoreRib and
    /// GoreHeartOut: torn out of himself. GoreSplat: a shell of blood landing. GoreBones: bursting overhead, then the bones coming down one after another.
    /// GoreHeartLand, GoreHeartBeat, GoreHeartBurst: the heart. RedLeapSwell, RedLeapBlast, RedLeapLand: filling, off the floor, down on them.
    /// All on the Weapons volume (the Categories() table in SoundBank.cs). WetSlap is SanguineSoundBank.cs's.
    public partial class SoundBank
    {
        /// Something torn out of a body: a ripping run of wet snaps, `len` s.
        float[] WetTear(float len)
        {
            var rip = Tremolo(Hiss(len, 380f, 2100f, 0.34f, len * 0.3f, 1.5f), 46f, 0.85f);
            return Mix(rip, Tone(len, Osc.Triangle, 92f, 210f, 0.2f, noise: 0.6f, lowpass: 0.25f, attack: len * 0.25f, decay: 1.6f), Delay(WetSlap(0.3f), len * 0.8f));
        }

        /// One bone into the floor: a dry knock and a short hollow ring.
        float[] BoneKnock(float pitch) => Mix(
            Tone(0.03f, Osc.Triangle, 1500f * pitch, 520f * pitch, 0.34f, noise: 0.8f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
            Tone(0.09f, Osc.Triangle, 430f * pitch, 300f * pitch, 0.22f, noise: 0.1f, attack: 0.001f, decay: 3f));

        void BuildGore()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // A rib: it cracks, then tears free.
            Set(Sfx.GoreRib, Takes(2, () => Finish(Mix(BoneKnock(SwRand(0.75f, 0.9f)), Delay(WetTear(0.2f), 0.02f), Delay(BoneKnock(1.25f), 0.17f)), 0.4f)), 0.07f);
            // His heart: a longer, lower tear, and it beats twice in his hand.
            Set(Sfx.GoreHeartOut, Finish(Mix(WetTear(0.24f), Tone(0.2f, S, 130f, 62f, 0.34f, noise: 0.3f, lowpass: 0.3f, attack: 0.002f, decay: 2f),
                Delay(Tone(0.08f, S, 96f, 58f, 0.42f, attack: 0.003f, decay: 3f), 0.16f), Delay(Tone(0.08f, S, 110f, 66f, 0.32f, attack: 0.003f, decay: 3f), 0.27f)), 0.48f), 0.05f);
            // A shell of blood landing: three takes.
            Set(Sfx.GoreSplat, Takes(3, () => Finish(Room(Mix(
                Tone(0.24f, S, SwRand(128f, 146f), 44f, 0.55f, noise: 0.35f, lowpass: 0.24f, attack: 0.001f, decay: 2.2f),
                WetSlap(0.85f), Hiss(0.32f, 340f, 2400f, 0.24f, 0.003f, 2f), Delay(Plips(0.4f, 8, 0.07f, 280f, 820f), 0.1f)), 0.1f), 0.56f)), 0.08f);
            // Overhead: a wet pop, a whistle down, and the bones in one after another.
            var bones = new System.Collections.Generic.List<float[]>
            {
                WetSlap(0.6f), Hiss(0.2f, 600f, 3000f, 0.24f, 0.002f, 2f),
                Delay(Tone(0.14f, T, 1500f, 520f, 0.1f, noise: 0.4f, attack: 0.03f, decay: 1.6f), 0.03f),
            };
            for (int i = 0; i < Game.GoreBones; i++)
                bones.Add(Delay(SwGain(BoneKnock(0.8f + 0.5f * ((i * 5) % 7) / 6f), i % 3 == 0 ? 0.9f : 0.55f), GoreMotion.BoneFall + GoreMotion.BoneEach * i));
            bones.Add(Delay(Tone(0.24f, S, 120f, 50f, 0.34f, noise: 0.3f, lowpass: 0.24f, attack: 0.004f, decay: 2f), GoreMotion.BoneFall));
            Set(Sfx.GoreBones, Finish(Room(Mix(bones.ToArray()), 0.12f), 0.56f), 0.06f);
            // The heart down: a heavy, soft slap.
            Set(Sfx.GoreHeartLand, Finish(Mix(WetSlap(0.7f), Tone(0.2f, S, 104f, 48f, 0.45f, noise: 0.25f, lowpass: 0.22f, attack: 0.002f, decay: 2.2f)), 0.46f), 0.06f);
            // A beat of it, drinking: lub, and the blood drawn in under it.
            Set(Sfx.GoreHeartBeat, Finish(Mix(
                Tone(0.13f, S, 92f, 50f, 0.6f, attack: 0.004f, decay: 2.6f), Delay(Tone(0.1f, S, 116f, 66f, 0.34f, attack: 0.004f, decay: 3f), 0.11f),
                Hiss(0.2f, 1700f, 380f, 0.14f, 0.09f, 1.6f), Tone(0.18f, T, 120f, 250f, 0.1f, noise: 0.5f, lowpass: 0.25f, attack: 0.05f, decay: 1.6f)), 0.5f), 0.04f);
            // And it bursts: the deepest of them, a column of blood up and raining back.
            Set(Sfx.GoreHeartBurst, Finish(Room(Mix(
                Tone(0.46f, S, 110f, 32f, 0.66f, noise: 0.3f, lowpass: 0.2f, attack: 0.001f, decay: 1.9f),
                Tone(0.05f, S, 620f, 150f, 0.3f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Hiss(0.6f, 300f, 2900f, 0.4f, 0.004f, 1.7f), WetSlap(1f),
                Delay(Plips(0.7f, 16, 0.07f, 240f, 800f), 0.2f)), 0.2f), 0.72f), 0.05f);
            // The leap: blood wound in, gulping faster as it fills.
            Set(Sfx.RedLeapSwell, Finish(Mix(
                Tremolo(Tone(0.33f, S, 90f, 260f, 0.42f, noise: 0.35f, lowpass: 0.16f, attack: 0.12f, decay: 0.9f), 24f, 0.75f),
                Hiss(0.33f, 260f, 1900f, 0.16f, 0.24f, 0.9f), Plips(0.3f, 6, 0.1f, 240f, 560f)), 0.4f), 0.05f);
            // Off the floor: the mortar into the ground, and a rush of air up after him.
            Set(Sfx.RedLeapBlast, Finish(Room(Mix(
                Tone(0.34f, S, 128f, 36f, 0.64f, noise: 0.35f, lowpass: 0.22f, attack: 0.001f, decay: 2f), WetSlap(0.9f),
                Hiss(0.55f, 420f, 3400f, 0.3f, 0.02f, 1.5f), Delay(Plips(0.4f, 8, 0.06f, 300f, 800f), 0.14f)), 0.14f), 0.64f), 0.05f);
            // Down: the floor giving, bones breaking up through it, the blood coming back down.
            Set(Sfx.RedLeapLand, Finish(Room(Mix(
                Tone(0.5f, S, 96f, 28f, 0.72f, noise: 0.35f, lowpass: 0.2f, attack: 0.001f, decay: 1.8f),
                Tone(0.07f, S, 480f, 110f, 0.34f, noise: 1f, lowpass: 0.5f, attack: 0.001f, decay: 2.8f), WetSlap(1f),
                Delay(BoneKnock(0.62f), 0.03f), Delay(BoneKnock(0.78f), 0.055f), Delay(BoneKnock(0.7f), 0.085f), Delay(BoneKnock(0.9f), 0.12f),
                Hiss(0.6f, 260f, 2500f, 0.38f, 0.003f, 1.7f), Delay(Plips(0.7f, 14, 0.07f, 240f, 760f), 0.22f)), 0.2f), 0.74f), 0.04f);
        }
    }
}
