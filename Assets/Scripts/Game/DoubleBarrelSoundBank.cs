namespace Arena
{
    /// The Double Barrel's own sounds beside its shot (cues raised in Core/DoubleBarrel.cs and Core/BothBarrels.cs): the reload snapped shut on
    /// time, a dragon's breath shell, and both barrels at once. All on the Weapons volume (the Categories() table in SoundBank.cs).
    public partial class SoundBank
    {
        void BuildDoubleBarrel()
        {
            const Osc S = Osc.Sine, Q = Osc.Square;
            // Snapped shut on time: a hard steel clack and a bright ring over it.
            Set(Sfx.DoubleBarrelSnap, Finish(Mix(
                Tone(0.03f, Q, 900f, 500f, 0.25f, noise: 0.6f, lowpass: 0.6f, decay: 3f),
                Tone(0.07f, S, 200f, 110f, 0.3f, lowpass: 0.3f, decay: 2.5f),
                Delay(Ping(0.35f, 1760f, 0.16f), 0.015f)), 0.5f), 0.05f);
            // Dragon's breath: the shell's boom, then the fire rushing out after it.
            Set(Sfx.DragonBreath, Finish(Room(Mix(
                Tone(0.2f, S, 120f, 45f, 0.45f, noise: 0.35f, lowpass: 0.25f, decay: 2f),
                Hiss(0.5f, 300f, 2600f, 0.5f, 0.03f, 1.6f),
                Tone(0.45f, S, 180f, 70f, 0.2f, noise: 1f, lowpass: 0.12f, attack: 0.02f, decay: 1.6f)), 0.15f), 0.6f), 0.06f);
            // Both barrels: a crack, a deep boom with a second a hair behind it, and a long rumble.
            Set(Sfx.BothBarrels, Finish(Room(Mix(
                Tone(0.045f, S, 3200f, 1200f, 0.3f, noise: 1f, lowpass: 0.9f, decay: 3f),
                Tone(0.4f, S, 105f, 34f, 0.55f, noise: 0.35f, lowpass: 0.2f, decay: 1.8f),
                Delay(Tone(0.35f, S, 88f, 30f, 0.45f, noise: 0.35f, lowpass: 0.2f, decay: 1.8f), 0.022f),
                Tone(0.8f, S, 200f, 55f, 0.28f, noise: 1f, lowpass: 0.08f, attack: 0.01f, decay: 1.5f)), 0.22f), 0.8f), 0.05f);
        }
    }
}
