namespace Arena
{
    /// Arriving rooms (Core/ArrivingRooms.cs): played by each screen from what it sees (ArrivingRoomLook.cs, ArrivalTour.cs), never sent.
    ///   ArrivalBurst  the clamps let go (two metal clacks), the plates grind and slam into the wall, a deep boom with a rumble tail
    ///   ArrivalSeal   a heavy clamp locking shut, then a low electric hum dropping away
    /// On the Effects volume. Render: Tools/SoundCheck/render.sh Arrival
    public partial class SoundBank
    {
        void BuildArrivingRooms()
        {
            Set(Sfx.ArrivalBurst, Finish(Reverb(Mix(
                Tone(0.05f, Osc.Square, 2400f, 1200f, 0.12f, noise: 0.6f, lowpass: 0.5f, attack: 0.001f, decay: 9f),                    // clack
                Delay(Tone(0.05f, Osc.Square, 2100f, 1000f, 0.11f, noise: 0.6f, lowpass: 0.5f, attack: 0.001f, decay: 9f), 0.06f),      // clack
                Delay(Tone(0.22f, Osc.Saw, 140f, 70f, 0.22f, noise: 0.5f, lowpass: 0.18f, attack: 0.02f, decay: 2.5f), 0.1f),          // the grind
                Delay(Tone(0.9f, Osc.Sine, 85f, 32f, 0.85f, attack: 0.002f, decay: 3.2f), 0.28f),                                    // the boom
                Delay(Tone(0.7f, Osc.Square, 400f, 60f, 0.22f, noise: 0.9f, lowpass: 0.12f, attack: 0.002f, decay: 3f), 0.28f))),     // the rubble
                0.75f), 0.05f);
            Set(Sfx.ArrivalSeal, Finish(Mix(
                Tone(0.08f, Osc.Square, 900f, 300f, 0.3f, noise: 0.5f, lowpass: 0.3f, attack: 0.001f, decay: 7f),                     // the clamp
                Tone(0.18f, Osc.Sine, 120f, 60f, 0.6f, attack: 0.002f, decay: 4f),                                                   // its weight
                Delay(Tone(0.5f, Osc.Saw, 60f, 52f, 0.12f, lowpass: 0.15f, attack: 0.05f, decay: 2.5f), 0.06f)),                      // the hum
                0.6f), 0.05f);
        }
    }
}
