namespace Arena
{
    /// The Vein Tether's sounds (Core/VeinTether.cs, Core/Lamprey.cs), all sent: HeartlineBeat (a lub-dub down the beam) and HeartlineBurst, over the beam's own
    /// VeinTetherHum and VeinTetherDrain (SpellWeaponSoundBank.cs); LampreyLunge (from the press: the blood gathering, then out of both arms at LampreyBurst),
    /// LampreyGulp and LampreyPour. On the Weapons volume (the Categories() table in SoundBank.cs). WetSlap: SanguineSoundBank.cs.
    public partial class SoundBank
    {
        void BuildVeins()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            Set(Sfx.HeartlineBeat, Takes(3, () => Finish(Mix(
                Tone(0.13f, S, SwRand(92f, 100f), 46f, 0.6f, noise: 0.08f, lowpass: 0.2f, attack: 0.004f, decay: 2.4f),
                Delay(Tone(0.11f, S, SwRand(118f, 128f), 58f, 0.42f, noise: 0.08f, lowpass: 0.2f, attack: 0.004f, decay: 2.8f), 0.12f),
                Delay(Plips(0.14f, 2, 0.05f, 220f, 420f), 0.05f)), 0.34f)), 0.2f);
            // Everything it drank going off: a thump, a wet crack, spatter coming down.
            Set(Sfx.HeartlineBurst, Takes(3, () => Finish(Room(Mix(
                Tone(0.3f, S, SwRand(140f, 156f), 40f, 0.62f, noise: 0.3f, lowpass: 0.22f, attack: 0.001f, decay: 2.1f),
                Tone(0.06f, T, 1300f, 360f, 0.28f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                WetSlap(1f),
                Hiss(0.3f, 400f, 2800f, 0.28f, 0.003f, 2f),
                Delay(Plips(0.42f, 9, 0.07f, 240f, 760f), 0.1f)), 0.14f), 0.56f)), 0.08f);
            // Blood winding up both arms, then flesh tearing out of them, and teeth at the end of it.
            Set(Sfx.LampreyLunge, Finish(Room(Mix(
                Tremolo(Tone(0.28f, S, 80f, 210f, 0.42f, noise: 0.45f, lowpass: 0.1f, attack: 0.05f, decay: 1f), 22f, 0.75f),
                Plips(0.26f, 6, 0.05f, 200f, 520f),
                Delay(Mix(
                    WetSlap(1f),
                    Tone(0.34f, S, 210f, 62f, 0.55f, noise: 0.5f, lowpass: 0.24f, attack: 0.002f, decay: 1.8f),
                    Hiss(0.26f, 500f, 3400f, 0.34f, 0.01f, 1.9f)), Game.LampreyBurst),
                Delay(Mix(
                    Tone(0.05f, T, 2000f, 620f, 0.32f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                    Tone(0.2f, S, 120f, 42f, 0.5f, noise: 0.3f, lowpass: 0.22f, attack: 0.001f, decay: 2.2f)), Game.LampreyFull)), 0.12f), 0.62f), 0.05f);
            Set(Sfx.LampreyGulp, Takes(3, () => Finish(Mix(
                Tone(0.17f, S, SwRand(84f, 96f), 220f, 0.55f, noise: 0.14f, lowpass: 0.14f, attack: 0.02f, decay: 2.1f),
                Delay(Tone(0.09f, S, 190f, 80f, 0.42f, attack: 0.004f, decay: 3f), 0.11f),
                WetSlap(0.35f)), 0.48f)), 0.08f);
            // Up again: a retch, a heavy fall of blood, and a soft chord in it for whoever it mends.
            Set(Sfx.LampreyPour, Finish(Reverb(Mix(
                Tone(0.16f, S, 180f, 70f, 0.45f, noise: 0.5f, lowpass: 0.26f, attack: 0.002f, decay: 2f),
                Hiss(0.55f, 300f, 2200f, 0.36f, 0.02f, 1.3f),
                WetSlap(0.9f),
                Delay(Plips(0.6f, 12, 0.07f, 260f, 820f), 0.08f),
                Delay(Tone(0.6f, S, 392f, 394f, 0.13f, attack: 0.05f, decay: 1.5f), 0.08f),
                Delay(Tone(0.6f, S, 587f, 589f, 0.1f, attack: 0.05f, decay: 1.5f), 0.14f))), 0.58f), 0.05f);
        }
    }
}
