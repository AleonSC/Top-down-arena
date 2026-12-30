namespace Arena
{
    /// The Flak Cannon (cues raised in Core/FlakCannon.cs), all on the Weapons volume (the Categories() table in SoundBank.cs). Its shot is ShotCannon, a shell
    /// going up TankMineLaunch (TankAltSoundBank.cs), one landing Explode.
    ///   FlakSkip   a skipping shell going off: a hard crack, a short boom and grit thrown over the floor.
    ///   FlakPlant  Fire for Effect: the gun swung upright and stood on its butt: a scrape, a heavy clunk, and the first shell scraping into the barrel.
    ///   FlakFall   a shell coming down: a falling whistle.
    public partial class SoundBank
    {
        void BuildFlak()
        {
            const Osc S = Osc.Sine, Q = Osc.Square;
            Set(Sfx.FlakSkip, Takes(3, () => Finish(Mix(
                Tone(0.05f, S, 2600f, 700f, 0.3f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3.5f),
                Tone(0.24f, S, 150f, 48f, 0.55f, noise: 0.35f, lowpass: 0.24f, decay: 2.2f),
                Delay(Crackle(0.22f, 9), 0.03f)), 0.6f)), 0.04f);
            Set(Sfx.FlakPlant, Finish(Mix(
                Tone(0.14f, S, 500f, 900f, 0.05f, noise: 0.9f, lowpass: 0.4f, attack: 0.03f, decay: 2f),
                Delay(Tone(0.16f, S, 150f, 60f, 0.45f, noise: 0.35f, lowpass: 0.25f, decay: 2.4f), 0.27f),
                Delay(Tone(0.05f, Q, 700f, 460f, 0.1f, noise: 0.4f, lowpass: 0.45f, decay: 3f), 0.27f),
                Delay(Bell(0.2f, 620f, 0.04f), 0.28f),
                Delay(Tone(0.1f, S, 1500f, 800f, 0.07f, noise: 0.8f, lowpass: 0.55f, attack: 0.01f, decay: 2f), 0.55f)), 0.55f), 0.2f);
            Set(Sfx.FlakFall, Takes(3, () => Finish(Tone(0.42f, S, 1900f, 620f, 0.16f, noise: 0.15f, lowpass: 0.8f, attack: 0.12f, decay: 1.1f), 0.24f)), 0.08f);
        }
    }
}
