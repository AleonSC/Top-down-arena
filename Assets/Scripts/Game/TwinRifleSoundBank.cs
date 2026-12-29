namespace Arena
{
    /// The Twin Rifle's Blowback (cues raised in Core/TwinBlowback.cs): a pump-style clack-clack as hits load a charge, and a crack, deep boom and
    /// rumble as the tubes go off into the floor. All on the Weapons volume (the Categories() table in SoundBank.cs).
    public partial class SoundBank
    {
        void BuildTwinRifle()
        {
            const Osc S = Osc.Sine, Q = Osc.Square;
            // A charge loaded: two quick clicks, each with a small metal body.
            Set(Sfx.TwinBlastLoad, Finish(Mix(
                Tone(0.03f, Q, 1300f, 1000f, 0.18f, noise: 0.4f, lowpass: 0.5f, decay: 3f),
                Tone(0.05f, S, 240f, 150f, 0.18f, lowpass: 0.3f, decay: 2.5f),
                Delay(Tone(0.03f, Q, 1700f, 1300f, 0.2f, noise: 0.4f, lowpass: 0.55f, decay: 3f), 0.07f),
                Delay(Tone(0.06f, S, 280f, 170f, 0.2f, lowpass: 0.3f, decay: 2.5f), 0.07f)), 0.38f), 0.05f);
            // Blowback: a crack, a deep boom and a long rumble.
            Set(Sfx.TwinBlast, Finish(Room(Mix(
                Tone(0.04f, S, 3500f, 1500f, 0.25f, noise: 1f, lowpass: 0.9f, decay: 3f),
                Tone(0.35f, S, 110f, 38f, 0.5f, noise: 0.3f, lowpass: 0.2f, decay: 1.8f),
                Tone(0.7f, S, 220f, 60f, 0.25f, noise: 1f, lowpass: 0.08f, attack: 0.01f, decay: 1.6f)), 0.2f), 0.7f), 0.05f);
        }
    }
}
