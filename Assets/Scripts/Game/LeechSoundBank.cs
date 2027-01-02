namespace Arena
{
    /// The Leech Tendrils' sounds (Core/LeechTendrils.cs, Core/SwallowWhole.cs), all sent: wet whips and mouths, and bodies landing. LeechLash (the tendrils lashing
    /// out) and SwallowLunge (them winding into one, and its lunge) run from the press at those files' times; LeechDrive is also the cannonball landing.
    /// On the Weapons volume (the Categories() table in SoundBank.cs). WetSlap: SanguineSoundBank.cs.
    public partial class SoundBank
    {
        void BuildLeech()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // A squirm as the arm goes back, then three whips.
            Set(Sfx.LeechLash, Takes(3, () => Finish(Mix(
                Tremolo(Tone(0.2f, S, 150f, 250f, 0.24f, noise: 0.4f, lowpass: 0.12f, attack: 0.03f, decay: 1.6f), 30f, 0.6f),
                Delay(Hiss(0.14f, 900f, 4200f, 0.22f, 0.02f, 2.4f), 0.1f),
                Delay(Hiss(0.12f, 1200f, 5200f, 0.16f, 0.015f, 2.6f), 0.125f),
                Delay(Tone(0.12f, T, SwRand(620f, 700f), 240f, 0.13f, noise: 0.5f, lowpass: 0.4f, attack: 0.004f, decay: 2.4f), 0.13f)), 0.42f)), 0.1f);
            // Mouths shutting on them: a snap, and a suck upward.
            Set(Sfx.LeechGrab, Takes(3, () => Finish(Mix(
                WetSlap(0.3f),
                Tone(0.05f, S, 2200f, 600f, 0.35f, noise: 1f, lowpass: 0.5f, attack: 0.001f, decay: 3f),
                Delay(Tone(0.2f, S, SwRand(130f, 150f), 340f, 0.5f, noise: 0.25f, lowpass: 0.15f, attack: 0.003f, decay: 2.2f), 0.04f),
                Delay(Tremolo(Tone(0.24f, S, 300f, 190f, 0.25f, noise: 0.6f, lowpass: 0.08f, decay: 2f), 40f, 0.6f), 0.05f)), 0.44f)), 0.1f);
            // Somebody brought down flat on the floor: a thump, a crunch of stone, a splash.
            Set(Sfx.LeechSlam, Takes(3, () => Finish(Room(Mix(
                Tone(0.24f, S, SwRand(125f, 140f), 42f, 0.62f, noise: 0.3f, lowpass: 0.24f, attack: 0.001f, decay: 2.3f),
                Tone(0.07f, T, 900f, 260f, 0.26f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                WetSlap(0.9f),
                Delay(Plips(0.34f, 7, 0.07f, 260f, 760f), 0.1f)), 0.13f), 0.58f)), 0.07f);
            // All of them together: a boom, stones thrown up and raining back, blood coming down after.
            Set(Sfx.LeechDrive, Finish(Room(Mix(
                Tone(0.55f, S, 105f, 30f, 0.72f, noise: 0.3f, lowpass: 0.2f, attack: 0.001f, decay: 1.9f),
                Tone(0.1f, T, 1100f, 220f, 0.32f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 2.8f),
                Hiss(0.6f, 260f, 2400f, 0.38f, 0.004f, 1.7f),
                WetSlap(1f),
                Delay(WetSlap(0.5f), 0.05f),
                Delay(Plips(0.7f, 15, 0.08f, 240f, 800f), 0.18f)), 0.22f), 0.74f), 0.05f);
            // The great leech: flesh wringing round itself, then its lunge, breathing in on the way.
            Set(Sfx.SwallowLunge, Finish(Mix(
                Tremolo(Tone(0.32f, S, 90f, 190f, 0.44f, noise: 0.45f, lowpass: 0.1f, attack: 0.06f, decay: 1.1f), 19f, 0.75f),
                Plips(0.3f, 6, 0.06f, 200f, 480f),
                Delay(Hiss(0.24f, 300f, 2600f, 0.3f, 0.08f, 1.8f), Game.SwallowBite - 0.2f),
                Delay(Reverse(Tone(0.14f, S, 520f, 160f, 0.3f, noise: 0.8f, lowpass: 0.2f, decay: 2f)), Game.SwallowSuck - 0.02f)), 0.5f), 0.06f);
            // The bite, and the lumps going down one after another.
            System.Func<float, float, float[]> gulp = (at, low) => Delay(Mix(
                Tone(0.15f, S, low, low * 2.3f, 0.5f, noise: 0.12f, lowpass: 0.14f, attack: 0.02f, decay: 2.2f),
                Delay(Tone(0.08f, S, low * 2.1f, low * 0.9f, 0.4f, attack: 0.004f, decay: 3f), 0.1f)), at);
            Set(Sfx.SwallowGulp, Finish(Room(Mix(
                WetSlap(1f),
                Tone(0.2f, S, 130f, 44f, 0.55f, noise: 0.35f, lowpass: 0.24f, attack: 0.001f, decay: 2.2f),
                Tone(0.04f, T, 1700f, 600f, 0.3f, noise: 0.9f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                gulp(0.13f, 92f), gulp(0.24f, 82f), gulp(0.35f, 74f)), 0.12f), 0.62f), 0.05f);
            // Up again and out: a retch, and the ball leaving with a wet crack.
            Set(Sfx.SwallowSpit, Finish(Mix(
                Tone(0.2f, S, 190f, 62f, 0.55f, noise: 0.5f, lowpass: 0.28f, attack: 0.002f, decay: 2f),
                Hiss(0.26f, 500f, 3600f, 0.36f, 0.004f, 2f),
                WetSlap(0.9f),
                Delay(Plips(0.3f, 7, 0.06f, 280f, 760f), 0.06f)), 0.6f), 0.06f);
        }
    }
}
