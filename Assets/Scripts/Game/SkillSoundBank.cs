namespace Arena
{
    /// The timing payoffs' sounds (Docs/SkillRewards.md), kin to the perfect parry's ping (ParrySoundBank.cs) so all three read as
    /// "you timed that". A perfect dodge: air rushing past, then two glassy notes a fifth apart, rising. A counter hit: a hard dry
    /// crack with a low knock under it and one bright ring on top. On the Effects volume. Render: Tools/SoundCheck/render.sh Perfect, Counter.
    public partial class SoundBank
    {
        void BuildSkill()
        {
            const Osc S = Osc.Sine;
            Set(Sfx.PerfectDodge, Finish(Room(Mix(
                Tone(0.2f, S, 900f, 3600f, 0.16f, noise: 1f, lowpass: 0.55f, attack: 0.05f, decay: 2.2f),
                Delay(Bell(0.35f, 1760f, 0.12f), 0.05f),
                Delay(Bell(0.5f, 2640f, 0.12f), 0.11f)), 0.12f), 0.45f), 0.1f);
            Set(Sfx.CounterHit, Finish(Room(Mix(
                Tone(0.03f, S, 3800f, 1400f, 0.4f, noise: 1f, lowpass: 0.85f, decay: 4f),
                Tone(0.14f, S, 190f, 70f, 0.5f, attack: 0.001f, decay: 3f),
                Delay(Bell(0.4f, 1980f, 0.1f), 0.015f)), 0.1f), 0.5f), 0.08f);
        }
    }
}
