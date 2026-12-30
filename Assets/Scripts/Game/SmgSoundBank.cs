namespace Arena
{
    /// The Burst SMG's sounds beside its shots (Sfx.ShotSmg; cues raised in Core/BurstSmg.cs and Core/MagDump.cs), all on the Weapons volume (the
    /// Categories() table in SoundBank.cs):
    ///   SmgPop   Stitch's last round popping an enemy: a snap, a bright pluck, a puff of air.
    ///   SmgGrab  Mag Dump's hand shutting on a collar: cloth, a dull knock.
    ///   SmgBoot  ... and the boot: a heavy thump and a rush of air.
    public partial class SoundBank
    {
        void BuildSmg()
        {
            const Osc S = Osc.Sine;
            Set(Sfx.SmgPop, Takes(3, () => Finish(Room(Mix(
                Tone(0.05f, S, 900f, 260f, 0.35f, noise: 0.7f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Tone(0.12f, S, 180f, 80f, 0.35f, lowpass: 0.3f, attack: 0.001f, decay: 2.6f),
                Ping(0.35f, 1047f, 0.16f), Delay(Ping(0.3f, 1568f, 0.12f), 0.05f),
                Hiss(0.18f, 900f, 4500f, 0.12f, 0.004f, 2f)), 0.12f), 0.5f)), 0.06f);
            Set(Sfx.SmgGrab, Finish(Mix(
                Hiss(0.09f, 500f, 2600f, 0.22f, 0.006f, 2.2f),
                Tone(0.09f, S, 170f, 80f, 0.4f, noise: 0.3f, lowpass: 0.25f, attack: 0.002f, decay: 2.6f)), 0.42f), 0.08f);
            Set(Sfx.SmgBoot, Finish(Mix(
                Tone(0.24f, S, 150f, 42f, 0.6f, noise: 0.3f, lowpass: 0.2f, attack: 0.001f, decay: 2.1f),
                Tone(0.06f, S, 900f, 240f, 0.3f, noise: 1f, lowpass: 0.45f, attack: 0.001f, decay: 3f),
                Delay(Hiss(0.28f, 400f, 2400f, 0.16f, 0.02f, 1.8f), 0.03f)), 0.75f), 0.08f);
        }
    }
}
