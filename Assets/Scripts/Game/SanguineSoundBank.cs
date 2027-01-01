namespace Arena
{
    /// The Sanguine Orb's sounds (Core/BloodVolley.cs, Core/CrimsonMaw.cs), all sent: a wet slap at every touch, heavier at each step of the chain, a heart's
    /// lub-dub under the Spike. CrimsonMaw is the whole move in one (the slam, the floor running, the jaws up, three bites, the spit), at the times CrimsonMaw.cs
    /// has; CrimsonMawClot the clot splashing on an ally. All on the Weapons volume (the Categories() table in SoundBank.cs).
    public partial class SoundBank
    {
        /// Flesh on blood: a low slap and the splash off it, `big` 0 to 1.
        float[] WetSlap(float big)
        {
            const Osc S = Osc.Sine;
            return Mix(
                Tone(0.06f + 0.05f * big, S, 260f - 90f * big, 110f - 45f * big, 0.4f + 0.15f * big, noise: 0.5f, lowpass: 0.35f, attack: 0.001f, decay: 2.6f),
                Hiss(0.1f + 0.12f * big, 500f, 2600f - 600f * big, 0.22f + 0.1f * big, 0.002f, 2.4f),
                Delay(Plips(0.16f + 0.12f * big, 3 + (int)(4f * big), 0.07f, 320f, 760f), 0.03f));
        }

        void BuildSanguine()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // The serve: an arm whipped over and the ball off it.
            Set(Sfx.VolleyServe, Finish(Mix(Hiss(0.16f, 700f, 3200f, 0.16f, 0.03f, 2f), Delay(WetSlap(0.15f), 0.02f)), 0.4f), 0.07f);
            // The return: a round slap, a whirl before it.
            Set(Sfx.VolleyReturn, Finish(Room(Mix(WetSlap(0.5f), Hiss(0.24f, 500f, 3800f, 0.16f, 0.01f, 2f)), 0.1f), 0.5f), 0.07f);
            // The Spike's smack: hard, and the ball whistling down.
            Set(Sfx.VolleySmack, Finish(Mix(
                WetSlap(0.7f),
                Tone(0.05f, S, 700f, 180f, 0.35f, noise: 0.8f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Tone(0.13f, T, 1300f, 360f, 0.12f, attack: 0.002f, decay: 2f)), 0.52f), 0.06f);
            // Off an enemy: three takes.
            Set(Sfx.VolleyBounce, Takes(3, () => Finish(WetSlap(SwRand(0.1f, 0.3f)), 0.36f)), 0.08f);
            // It landing: a deep burst, a sheet of blood thrown up and raining back, two beats of a heart under it.
            Set(Sfx.VolleyBurst, Finish(Room(Mix(
                Tone(0.36f, S, 120f, 38f, 0.58f, noise: 0.3f, lowpass: 0.22f, attack: 0.001f, decay: 2f),
                Hiss(0.5f, 320f, 2800f, 0.36f, 0.004f, 1.8f),
                WetSlap(1f),
                Delay(Plips(0.55f, 12, 0.07f, 260f, 800f), 0.16f),
                Delay(Tone(0.1f, S, 90f, 56f, 0.34f, attack: 0.003f, decay: 3f), 0.3f), Delay(Tone(0.1f, S, 104f, 64f, 0.26f, attack: 0.003f, decay: 3f), 0.43f)), 0.18f), 0.7f), 0.05f);
            // The Crimson Maw: everything at its own time.
            System.Func<float, float[]> bite = at => Delay(Mix(
                Tone(0.035f, T, 1700f, 600f, 0.34f, noise: 0.9f, lowpass: 0.7f, attack: 0.001f, decay: 3f),  // teeth
                Tone(0.16f, S, 150f, 48f, 0.5f, noise: 0.4f, lowpass: 0.25f, attack: 0.001f, decay: 2.2f),
                WetSlap(0.8f)), at);
            Set(Sfx.CrimsonMaw, Finish(Room(Mix(
                Hiss(0.24f, 300f, 2200f, 0.14f, 0.12f, 1.4f),
                Delay(Mix(WetSlap(0.8f), Tone(0.22f, S, 120f, 44f, 0.45f, noise: 0.3f, lowpass: 0.22f, attack: 0.001f, decay: 2f)), Game.CrimsonMawSlam),
                Delay(Hiss(0.26f, 260f, 1400f, 0.2f, 0.04f, 1.4f), 0.3f),
                Delay(Tremolo(Tone(0.34f, T, 62f, 150f, 0.4f, noise: 0.35f, lowpass: 0.2f, attack: 0.06f, decay: 1.2f), 22f, 0.5f), 0.5f),  // a growl as they rise
                bite(Game.CrimsonMawBites[0]), bite(Game.CrimsonMawBites[1]), bite(Game.CrimsonMawBites[2]),
                Delay(Mix(Tone(0.3f, S, 170f, 60f, 0.45f, noise: 0.5f, lowpass: 0.3f, attack: 0.004f, decay: 1.8f), Hiss(0.42f, 400f, 3000f, 0.32f, 0.006f, 1.8f), Delay(Plips(0.5f, 10, 0.07f, 260f, 800f), 0.1f)), Game.CrimsonMawSpit)), 0.16f), 0.68f), 0.04f);
            // Its clot landing on an ally: a soft splash, and two notes rising.
            Set(Sfx.CrimsonMawClot, Finish(Reverb(Mix(
                WetSlap(0.35f),
                Tone(0.22f, S, 784f, 784f, 0.12f, attack: 0.005f, decay: 2.2f),
                Delay(Tone(0.3f, S, 1175f, 1175f, 0.11f, attack: 0.005f, decay: 2.2f), 0.07f))), 0.4f), 0.06f);
        }
    }
}
