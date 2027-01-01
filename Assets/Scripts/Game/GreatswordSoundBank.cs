namespace Arena
{
    /// The Greatsword's sounds (cues raised in Core/GreatswordChain.cs and GreatswordSkewer.cs): a slab of steel, lower and longer than any
    /// other blade. Swings are air pushed out of the way, hits a chop with the body under it.
    public partial class SoundBank
    {
        const float GreatRing = 1500f, GreatRoom = 0.25f;

        void BuildGreatsword()
        {
            const Osc S = Osc.Sine;
            // A swing: a deep rush of air, a groan of steel under it.
            Set(Sfx.GreatSwing, Finish(Mix(
                Tone(0.24f, S, 420f, 1300f, 0.2f, noise: 0.9f, lowpass: 0.42f, attack: 0.05f, decay: 1.7f),
                Tone(0.26f, Osc.Saw, 120f, 62f, 0.13f, lowpass: 0.16f, attack: 0.04f, decay: 1.6f),
                Bell(0.2f, GreatRing * 0.7f, 0.02f)), 0.42f), 0.06f);
            // A cut lands: a chop, a thud, a short dull ring.
            Set(Sfx.GreatHit, Finish(Mix(
                Tone(0.05f, S, 2100f, 700f, 0.26f, noise: 1f, lowpass: 0.75f, decay: 3f),
                Tone(0.16f, S, 170f, 58f, 0.42f, noise: 0.15f, lowpass: 0.25f, decay: 2.4f),
                Bell(0.22f, GreatRing, 0.06f)), 0.5f), 0.06f);
            // The big ones: the same, with the floor in it.
            Set(Sfx.GreatHitHeavy, Finish(Room(Mix(
                Tone(0.06f, S, 1800f, 500f, 0.3f, noise: 1f, lowpass: 0.8f, decay: 2.6f),
                Tone(0.3f, S, 130f, 38f, 0.5f, noise: 0.2f, lowpass: 0.2f, decay: 2f),
                Bell(0.4f, GreatRing * 0.8f, 0.07f)), GreatRoom * 0.6f), 0.6f), 0.1f);
            // The Crater: the blade buried, stone breaking, a long low boom.
            Set(Sfx.GreatCrash, Finish(Room(Mix(
                Tone(0.05f, S, 2600f, 900f, 0.28f, noise: 1f, lowpass: 0.9f, decay: 3f),
                Tone(0.55f, S, 100f, 30f, 0.55f, noise: 0.25f, lowpass: 0.14f, decay: 1.6f),
                Delay(Tone(0.3f, S, 900f, 260f, 0.12f, noise: 1f, lowpass: 0.45f, decay: 1.8f), 0.04f),
                Bell(0.7f, GreatRing * 0.6f, 0.08f)), GreatRoom), 0.72f), 0.2f);
            // The stab: a scrape down the blade that stops dead.
            Set(Sfx.GreatSkewer, Finish(Mix(
                Tone(0.12f, S, 900f, 3000f, 0.2f, noise: 0.85f, lowpass: 0.8f, attack: 0.02f, decay: 1.2f),
                Tone(0.18f, S, 190f, 70f, 0.32f, lowpass: 0.3f, decay: 2.4f),
                Bell(0.35f, GreatRing * 1.3f, 0.06f)), 0.5f), 0.12f);
            // The throw: they come off it, a long heave of air.
            Set(Sfx.GreatHurl, Finish(Mix(
                Tone(0.34f, S, 300f, 1500f, 0.28f, noise: 0.9f, lowpass: 0.5f, attack: 0.03f, decay: 1.5f),
                Tone(0.3f, Osc.Saw, 160f, 60f, 0.16f, lowpass: 0.2f, decay: 1.6f),
                Bell(0.4f, GreatRing * 1.1f, 0.05f)), 0.5f), 0.15f);
            // Wrenched out of something big: steel grinding up out of it, then let go, ringing.
            Set(Sfx.GreatWrench, Finish(Room(Mix(
                Tone(0.1f, Osc.Saw, 90f, 260f, 0.22f, noise: 0.6f, lowpass: 0.4f, attack: 0.01f, decay: 1f),
                Delay(Tone(0.06f, S, 2800f, 900f, 0.3f, noise: 1f, lowpass: 0.9f, decay: 2.6f), 0.05f),
                Delay(Tone(0.4f, S, 120f, 34f, 0.5f, noise: 0.2f, lowpass: 0.18f, decay: 1.8f), 0.05f),
                Delay(Bell(0.8f, GreatRing * 1.2f, 0.09f), 0.06f)), GreatRoom), 0.66f), 0.15f);
        }
    }
}
