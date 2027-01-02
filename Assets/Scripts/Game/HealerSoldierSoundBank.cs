namespace Arena
{
    /// The Healer Soldier's Mend Pulse, Pill Mortar and Adrenaline Shot (Docs/HealerSoldierRework.md; the Decoy Dummy's: DecoyDummySoundBank.cs).
    /// MendPulseThump, PillMortarToss, AdrenalineThrow and AdrenalineShot are played by each game itself, timed to the look (UpdateHealerSoldierSounds); the
    /// rest come with their effects.
    public partial class SoundBank
    {
        void BuildHealerSoldier()
        {
            const Osc S = Osc.Sine, Q = Osc.Square, T = Osc.Triangle;

            // Mend Pulse: two thumps on the chest; a fist in the floor and the line humming out of it; a monitor's beep as it beats somebody; as it closes,
            // one great heartbeat under a major triad.
            var thump = Finish(Mix(
                Delay(SolThump(0.16f, 95f, 50f, 0.9f), 0.03f), Delay(SolThump(0.18f, 85f, 42f, 1f), 0.19f),
                Delay(Tone(0.03f, S, 500f, 250f, 0.25f, noise: 0.8f, lowpass: 0.25f, attack: 0.001f, decay: 2f), 0.03f),
                Delay(Tone(0.03f, S, 500f, 250f, 0.25f, noise: 0.8f, lowpass: 0.25f, attack: 0.001f, decay: 2f), 0.19f)), 0.5f);
            var wave = Finish(Room(Mix(
                SolThump(0.35f, 120f, 34f, 1.1f),
                Crackle(0.25f, 30),
                Delay(Tremolo(Tone(1.1f, S, 392f, 523f, 0.14f, lowpass: 0.4f, attack: 0.05f, decay: 0.8f), 15f, 0.5f), 0.03f),
                Delay(Tone(0.5f, S, 262f, 392f, 0.3f, attack: 0.02f, decay: 1.6f), 0.02f)), 0.25f), 0.7f);
            var beat = Takes(3, () => Finish(Mix(
                Tone(0.1f, S, 1046f, 1046f, 0.4f, lowpass: 0.6f, attack: 0.002f, decay: 0.7f),
                Tone(0.1f, T, 2093f, 2093f, 0.08f, lowpass: 0.6f, attack: 0.002f, decay: 1f),
                SolThump(0.1f, 110f, 60f, 0.5f)), 0.4f));
            var close = Finish(Room(Mix(
                SolThump(0.5f, 88f, 28f, 1.1f), Delay(SolThump(0.4f, 76f, 30f, 0.8f), 0.16f),
                Partials(1.1f, 523f, 0.34f, new[] { 1f, 1.26f, 1.5f, 2f }, new[] { 1f, 0.8f, 0.7f, 0.4f }, new[] { 1f, 0.9f, 0.8f, 0.6f }, 0.01f),
                Tone(0.4f, S, 900f, 300f, 0.3f, noise: 1f, lowpass: 0.14f, attack: 0.005f, decay: 1.6f),
                Delay(Plips(0.4f, 6, 0.12f, 1300f, 2200f), 0.12f)), 0.35f), 0.8f);
            Set(Sfx.MendPulseThump, thump, 0.05f);
            Set(Sfx.MendPulseWave, wave, 0.05f);
            Set(Sfx.MendPulseBeat, beat, 0.06f);
            Set(Sfx.MendPulseClose, close, 0.05f);

            // Pill Mortar: the case swung down and slammed, latches popping, the tube running out; each pill out of it with a hollow cork's pop; bursting, a crack of
            // plaster and a chime; the giant one's deep boom, and its burst.
            var toss = Finish(Mix(
                Tone(0.17f, S, 400f, 900f, 0.3f, noise: 1f, lowpass: 0.2f, attack: 0.03f, decay: 1f),
                Delay(Mix(SolThump(0.2f, 130f, 50f, 1f), SolPlate(0.25f, 300f, 0.25f)), 0.18f),
                Delay(Tone(0.03f, Q, 1500f, 900f, 0.25f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 2f), 0.22f),
                Delay(Tone(0.03f, Q, 1700f, 1000f, 0.25f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 2f), 0.26f),
                Delay(Tone(0.14f, S, 300f, 700f, 0.3f, noise: 0.4f, lowpass: 0.3f, attack: 0.01f, decay: 0.8f), 0.26f),
                Delay(SolPlate(0.2f, 620f, 0.2f), 0.38f)), 0.55f);
            var fire = Takes(3, () => Finish(Mix(
                Tone(0.13f, S, 240f, 520f, 0.8f, attack: 0.001f, decay: 2.4f),
                SolThump(0.12f, 170f, 70f, 0.6f),
                Tone(0.1f, S, 900f, 300f, 0.35f, noise: 1f, lowpass: 0.3f, attack: 0.001f, decay: 2f)), 0.5f));
            var popped = Takes(3, () => Finish(Mix(
                Tone(0.05f, S, 2400f, 900f, 0.4f, noise: 1f, lowpass: 0.5f, attack: 0.001f, decay: 2.6f),
                SolThump(0.14f, 150f, 60f, 0.6f),
                Delay(Bell(0.5f, 1318f, 0.16f), 0.02f),
                Plips(0.25f, 4, 0.16f, 1000f, 1900f)), 0.45f));
            var fireBig = Finish(Room(Mix(
                SolThump(0.5f, 130f, 30f, 1.2f),
                Tone(0.25f, S, 150f, 420f, 0.6f, attack: 0.001f, decay: 2f),
                Tone(0.3f, S, 700f, 200f, 0.5f, noise: 1f, lowpass: 0.2f, attack: 0.001f, decay: 1.8f),
                SolPlate(0.4f, 190f, 0.3f)), 0.2f), 0.8f);
            var burst = Finish(Room(Mix(
                SolThump(0.6f, 90f, 26f, 1.2f),
                Tone(0.08f, S, 2400f, 700f, 0.6f, noise: 1f, lowpass: 0.5f, attack: 0.001f, decay: 2.4f),
                Crackle(0.45f, 60),
                Delay(Partials(1f, 659f, 0.28f, new[] { 1f, 1.26f, 1.5f, 2f }, new[] { 1f, 0.8f, 0.7f, 0.4f }, new[] { 1f, 0.9f, 0.8f, 0.6f }, 0.01f), 0.03f),
                Delay(Plips(0.5f, 9, 0.2f, 900f, 2000f), 0.06f)), 0.3f), 0.85f);
            Set(Sfx.PillMortarToss, toss, 0.05f);
            Set(Sfx.PillMortarFire, fire, 0.05f);
            Set(Sfx.PillMortarPop, popped, 0.05f);
            Set(Sfx.PillMortarFireBig, fireBig, 0.05f);
            Set(Sfx.PillMortarBurst, burst, 0.05f);

            // Adrenaline Shot: injectors flicked through the air; one going in: its click and hiss, two racing heartbeats, a rising whine.
            var flick = Finish(Mix(
                Tone(0.17f, S, 700f, 1900f, 0.4f, noise: 1f, lowpass: 0.3f, attack: 0.01f, decay: 1.3f),
                Tremolo(Tone(0.17f, S, 1500f, 1900f, 0.1f, attack: 0.01f, decay: 1f), 34f, 0.8f)), 0.4f);
            var adren = Finish(Mix(
                Tone(0.025f, Q, 2200f, 1600f, 0.4f, noise: 0.6f, lowpass: 0.6f, attack: 0.001f, decay: 2f),
                Delay(SolHiss(0.14f, 0.3f, 0.45f, attack: 0.005f, decay: 1.5f), 0.02f),
                Delay(SolThump(0.11f, 75f, 45f, 0.9f), 0.13f),
                Delay(SolThump(0.11f, 80f, 48f, 0.75f), 0.25f),
                Delay(Tone(0.45f, S, 440f, 1760f, 0.14f, attack: 0.12f, decay: 1.2f), 0.05f),
                Delay(Partials(0.5f, 880f, 0.12f, new[] { 1f, 1.5f, 2f }, new[] { 1f, 0.6f, 0.4f }, new[] { 1f, 0.8f, 0.6f }, 0.01f), 0.3f)), 0.65f);
            Set(Sfx.AdrenalineThrow, flick, 0.05f);
            Set(Sfx.AdrenalineShot, adren, 0.1f);

            Jitter(0.06f, Sfx.MendPulseThump, Sfx.MendPulseWave, Sfx.PillMortarToss, Sfx.PillMortarFire, Sfx.PillMortarPop, Sfx.PillMortarBurst, Sfx.AdrenalineThrow, Sfx.AdrenalineShot);
            Jitter(0.02f, Sfx.MendPulseBeat, Sfx.MendPulseClose, Sfx.PillMortarFireBig);
        }
    }
}
