namespace Arena
{
    /// The Acupuncture Needles' sounds (cues raised in Core/AcupunctureNeedles.cs and Core/StrawDoll.cs; a thrown needle's tick, NeedleFlick, is in
    /// ThrowWeaponSoundBank.cs): five needles out of a spin, the palm's thud and a rush of breath, a jade chime for the healed; straw and a taut thread for
    /// the doll, a stab, and the nail. All on the Weapons volume (ThrowWeaponsVolume).
    public partial class SoundBank
    {
        void BuildNeedles()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // The leap: cloth whipped round, and five ticks out of it.
            var ticks = new float[5][];
            for (int i = 0; i < 5; i++)
                ticks[i] = Delay(Tone(0.016f, S, 5200f - i * 260f, 2900f, 0.26f, noise: 1f, lowpass: 0.95f, attack: 0.001f, decay: 3f), 0.03f + i * 0.014f);
            Set(Sfx.NeedleFan, Finish(Mix(
                Hiss(0.2f, 700f, 3200f, 0.16f, 0.03f, 1.8f), Mix(ticks),
                Delay(Tone(0.12f, S, 3400f, 2500f, 0.08f, attack: 0.004f, decay: 2f), 0.05f)), 0.36f), 0.07f);
            // The palm: a deep soft thud, breath rushing out, and steel singing through.
            Set(Sfx.NeedlePalm, Finish(Room(Mix(
                Tone(0.26f, S, 150f, 46f, 0.55f, noise: 0.3f, lowpass: 0.25f, attack: 0.001f, decay: 2f),
                Hiss(0.34f, 500f, 4200f, 0.28f, 0.006f, 2f),
                Delay(Bell(0.4f, 3520f, 0.05f), 0.03f), Delay(Bell(0.35f, 4700f, 0.035f), 0.05f)), 0.16f), 0.6f), 0.06f);
            // Healed: two jade chimes, rising.
            Set(Sfx.NeedleHeal, Finish(Room(Mix(
                Bell(0.6f, 1320f, 0.09f), Delay(Bell(0.6f, 1980f, 0.07f), 0.07f)), 0.18f), 0.3f), 0.1f);
            // The doll out and everyone bound: dry straw, then a thread pulled taut.
            Set(Sfx.DollBind, Finish(Mix(
                Tremolo(Tone(0.18f, S, 1500f, 900f, 0.2f, noise: 1f, lowpass: 0.4f, attack: 0.01f, decay: 1.6f), 42f, 0.7f),
                Delay(Tone(0.24f, T, 180f, 560f, 0.2f, attack: 0.02f, decay: 1.5f), 0.2f),
                Delay(Tone(0.05f, T, 900f, 620f, 0.2f, attack: 0.001f, decay: 3f), 0.42f)), 0.42f), 0.07f);
            // A stab: a dry punch into straw, and steel striking where the great needles land.
            Set(Sfx.DollStab, Finish(Room(Mix(
                Tone(0.05f, S, 520f, 150f, 0.45f, noise: 0.9f, lowpass: 0.5f, attack: 0.001f, decay: 3f),
                Tone(0.14f, S, 170f, 70f, 0.35f, noise: 0.2f, lowpass: 0.3f, attack: 0.001f, decay: 2.4f),
                Delay(Bell(0.3f, 2350f, 0.07f), 0.01f)), 0.12f), 0.5f), 0.07f);
            // The nail: a hammer blow, a low boom, and a long ring.
            Set(Sfx.DollNail, Finish(Room(Mix(
                Tone(0.05f, S, 2600f, 700f, 0.35f, noise: 1f, lowpass: 0.85f, attack: 0.001f, decay: 3f),
                Tone(0.45f, S, 120f, 34f, 0.6f, noise: 0.25f, lowpass: 0.22f, attack: 0.001f, decay: 1.9f),
                Hiss(0.4f, 350f, 3000f, 0.24f, 0.005f, 2f),
                Bell(0.8f, 1175f, 0.1f), Delay(Bell(0.7f, 1760f, 0.06f), 0.015f)), 0.22f), 0.74f), 0.05f);
        }
    }
}
