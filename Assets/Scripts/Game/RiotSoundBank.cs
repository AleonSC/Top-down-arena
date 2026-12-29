namespace Arena
{
    /// The Riot Repeater (cues raised in Core/RiotRepeater.cs), all on the Weapons volume (the Categories() table in SoundBank.cs):
    ///   RiotBall     a rubber ball fired: a round, hollow thump, then the lever whirled round (a rattle) and snapped shut.
    ///   RiotBounce   a ball springing off someone: a short rubber boing.
    ///   RiotBagLoad  a fat shell pushed into the breech: a slide, a deep click and the lever.
    ///   RiotBag      the Beanbag fired: a deep cannon thump and a rush of air.
    ///   RiotBagHit   it lands: a heavy, dull whump of a stuffed bag.
    public partial class SoundBank
    {
        void BuildRiot()
        {
            const Osc S = Osc.Sine, Q = Osc.Square;
            Set(Sfx.RiotBall, Takes(3, () => Finish(Mix(
                Tone(0.16f, S, 210f, 70f, 0.5f, noise: 0.2f, lowpass: 0.3f, decay: 2.4f),
                Tone(0.05f, S, 1000f, 380f, 0.18f, noise: 1f, lowpass: 0.5f, decay: 3f),
                Delay(Tone(0.03f, Q, 1500f, 1000f, 0.05f, noise: 0.4f, lowpass: 0.5f, decay: 3f), 0.15f),  // the lever goes round
                Delay(Tone(0.035f, Q, 1150f, 760f, 0.09f, noise: 0.4f, lowpass: 0.5f, decay: 3f), 0.42f),  // and shuts
                Delay(Tone(0.05f, S, 260f, 150f, 0.1f, lowpass: 0.3f, decay: 3f), 0.42f)), 0.55f)), 0.06f);
            Set(Sfx.RiotBounce, Takes(3, () => Finish(Mix(
                Tone(0.11f, S, 190f, 460f, 0.35f, noise: 0.05f, lowpass: 0.5f, attack: 0.003f, decay: 2.6f),
                Tone(0.05f, S, 130f, 70f, 0.25f, noise: 0.4f, lowpass: 0.25f, decay: 3f)), 0.32f)), 0.04f);
            Set(Sfx.RiotBagLoad, Finish(Mix(
                Delay(Tone(0.1f, S, 900f, 1900f, 0.06f, noise: 0.9f, lowpass: 0.5f, attack: 0.02f, decay: 2f), 0.22f),
                Delay(Tone(0.05f, Q, 900f, 600f, 0.1f, noise: 0.4f, lowpass: 0.45f, decay: 3f), 0.34f),
                Delay(Tone(0.08f, S, 200f, 110f, 0.2f, lowpass: 0.3f, decay: 3f), 0.34f),
                Delay(Tone(0.035f, Q, 1300f, 850f, 0.08f, noise: 0.4f, lowpass: 0.5f, decay: 3f), 0.46f)), 0.42f), 0.1f);
            Set(Sfx.RiotBag, Finish(Room(Mix(
                Tone(0.34f, S, 125f, 40f, 0.55f, noise: 0.2f, lowpass: 0.25f, decay: 2f),
                Tone(0.06f, S, 1600f, 500f, 0.22f, noise: 1f, lowpass: 0.6f, decay: 3f),
                Delay(Tone(0.3f, S, 700f, 300f, 0.1f, noise: 1f, lowpass: 0.2f, attack: 0.04f, decay: 1.6f), 0.03f)), 0.2f), 0.8f), 0.1f);
            Set(Sfx.RiotBagHit, Finish(Mix(
                Tone(0.2f, S, 150f, 46f, 0.6f, noise: 0.35f, lowpass: 0.18f, decay: 2.2f),
                Tone(0.07f, S, 700f, 200f, 0.25f, noise: 1f, lowpass: 0.35f, decay: 3f)), 0.75f), 0.06f);
        }
    }
}
