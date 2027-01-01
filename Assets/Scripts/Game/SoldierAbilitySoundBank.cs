namespace Arena
{
    /// The Soldier's ability and ultimate sounds (Docs/AbilitySounds.md): abilities that used only shared cues, borrowed
    /// another weapon's or ability's, or had none. All on the Effects volume. Military kit: radios, steel, hydraulics,
    /// field medicine. The Engineer's Safe Room shares the Field Hospital's cast (FieldHospital.cs), so its cues are here.
    public partial class SoundBank
    {
        // --- Shared pieces (this kit only) ---

        /// A field radio: a squelch of static, then `beeps` short tones at `f`.
        float[] SolRadio(int beeps, float f, float gap)
        {
            var parts = new float[beeps + 2][];
            parts[0] = Tone(0.07f, Osc.Square, 900f, 700f, 0.35f, noise: 0.85f, lowpass: 0.45f, attack: 0.002f, decay: 1.2f);
            for (int k = 0; k < beeps; k++)
                parts[k + 1] = Delay(Tone(0.055f, Osc.Square, f, f, 0.18f, lowpass: 0.35f, attack: 0.002f, decay: 0.4f), 0.08f + gap * k);
            parts[beeps + 1] = Delay(Tone(0.05f, Osc.Square, 900f, 600f, 0.2f, noise: 0.9f, lowpass: 0.4f, decay: 1.5f), 0.08f + gap * beeps);
            return Mix(parts);
        }

        /// A struck steel plate (low, inharmonic, long-ish ring).
        static float[] SolPlate(float dur, float f, float vol) =>
            Partials(dur, f, vol, new[] { 1f, 1.58f, 2.42f, 3.9f }, new[] { 1f, 0.6f, 0.4f, 0.2f }, new[] { 1f, 0.7f, 0.45f, 0.25f }, 0.002f);

        /// A heavy body thump (a crate, a boot, a heartbeat at low f).
        float[] SolThump(float dur, float f0, float f1, float vol) =>
            Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.25f, lowpass: 0.18f, attack: 0.002f, decay: 2.4f);

        /// Hissing gas or air: dark-ish noise with a soft start.
        float[] SolHiss(float dur, float vol, float lowpass, float attack = 0.01f, float decay = 1.4f) =>
            Tone(dur, Osc.Sine, 3000f, 2000f, vol, noise: 1f, lowpass: lowpass, attack: attack, decay: decay);

        /// Velcro: noise chopped fast.
        float[] SolVelcro(float dur, float vol) =>
            Tremolo(Tone(dur, Osc.Sine, 2000f, 1500f, vol, noise: 1f, lowpass: 0.55f, attack: 0.004f, decay: 0.8f), 75f, 0.85f);

        /// A beast's roar: a fluttering throat over a deep chest, from `hi` down.
        float[] SolBellow(float len, float hi) => Mix(
            Tremolo(Tone(len, Osc.Saw, hi, hi * 0.5f, 0.6f, noise: 0.22f, lowpass: 0.14f, attack: 0.05f, decay: 1.2f), 27f, 0.55f),
            Tremolo(Tone(len, Osc.Square, hi * 1.5f, hi * 0.8f, 0.16f, lowpass: 0.24f, attack: 0.05f, decay: 1.4f), 41f, 0.4f),
            Tone(len, Osc.Sine, 900f, 320f, 0.34f, noise: 1f, lowpass: 0.12f, attack: 0.06f, decay: 1.4f),
            Tone(len, Osc.Sine, 62f, 36f, 0.55f, attack: 0.03f, decay: 1.2f));

        void BuildSoldierAbilities()
        {
            const Osc S = Osc.Sine, Q = Osc.Square, W = Osc.Saw, T = Osc.Triangle;

            // Barrier: a glassy energy bubble swelling up round you; going off, the plates are blown out: a blast, steel ringing, safety glass.
            var barrier = Finish(Room(Mix(
                Reverse(Tone(0.3f, S, 1400f, 500f, 0.35f, noise: 0.2f, lowpass: 0.3f, decay: 2f)),
                Delay(Partials(0.7f, 660f, 0.35f, new[] { 1f, 1.5f, 2.01f, 3f }, new[] { 1f, 0.5f, 0.35f, 0.2f }, new[] { 1f, 0.8f, 0.6f, 0.4f }, 0.02f), 0.25f),
                Delay(Tremolo(Tone(0.6f, T, 110f, 110f, 0.4f, lowpass: 0.2f, attack: 0.05f, decay: 1.5f), 14f, 0.4f), 0.22f)), 0.25f), 0.6f);
            var blast = Finish(Room(Mix(
                SolThump(0.5f, 95f, 30f, 1f),
                Delay(SolPlate(0.6f, 210f, 0.3f), 0.02f),
                Crackle(0.45f, 60),
                Tone(0.3f, S, 4000f, 2500f, 0.5f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                Partials(0.5f, 1760f, 0.25f, new[] { 1f, 1.33f, 2.1f, 2.9f }, new[] { 1f, 0.7f, 0.5f, 0.3f }, new[] { 0.6f, 0.5f, 0.4f, 0.3f }, 0.001f),
                SolThump(0.2f, 140f, 70f, 0.5f)), 0.25f), 0.8f);
            Set(Sfx.BarrierRaise, barrier, 0.05f);
            Set(Sfx.BarrierBlast, blast, 0.05f);

            // Roar, the Iron Lion: a breath dragged in over a rising growl; then a great beast's roar, a fluttering throat over a deep chest, iron ringing in it, the two
            // waves behind it swelling up again, falling away.
            var breath = Finish(Mix(
                Reverse(Tone(0.42f, S, 2600f, 500f, 0.55f, noise: 1f, lowpass: 0.22f, decay: 2.2f)),
                Delay(Tremolo(Tone(0.34f, W, 48f, 82f, 0.35f, noise: 0.15f, lowpass: 0.1f, attack: 0.12f, decay: 0.8f), 24f, 0.6f), 0.06f)), 0.5f);
            var lion = Finish(Room(Mix(
                SolThump(0.35f, 110f, 38f, 0.8f),
                SolBellow(1.15f, 165f),
                Delay(SolBellow(0.6f, 145f), 0.34f),
                Delay(SolBellow(0.75f, 120f), 0.62f),
                Delay(Partials(1.1f, 233f, 0.14f, new[] { 1f, 1.51f, 2.3f, 3.1f }, new[] { 1f, 0.7f, 0.5f, 0.3f }, new[] { 1f, 0.8f, 0.6f, 0.4f }, 0.02f), 0.03f),
                Delay(Crackle(0.9f, 50), 0.1f)), 0.35f), 0.85f);
            Set(Sfx.RoarBreath, breath, 0.05f);
            Set(Sfx.RoarLion, lion, 0.1f);

            // The Bulldozer bot's taunt: a drill sergeant's bellow through a megaphone (growled saw, a nasal band), not a beast's.
            var roar = Finish(Room(Mix(
                Tremolo(Tone(0.75f, W, 150f, 120f, 0.6f, noise: 0.1f, lowpass: 0.14f, attack: 0.05f, decay: 1.3f), 28f, 0.35f),
                Tremolo(Tone(0.75f, Q, 300f, 240f, 0.18f, lowpass: 0.3f, attack: 0.06f, decay: 1.3f), 6f, 0.3f),
                Tone(0.08f, Q, 1200f, 900f, 0.15f, noise: 0.8f, lowpass: 0.5f, attack: 0.002f, decay: 1.5f)), 0.35f), 0.75f);
            Set(Sfx.RoarTaunt, roar, 0.1f);

            // Bulldoze: boots and an engine-like rev rushing in, then the crash as you plough through.
            var bulldoze = Finish(Mix(
                Tremolo(Tone(0.4f, W, 60f, 150f, 0.45f, lowpass: 0.1f, attack: 0.02f, decay: 0.6f), 22f, 0.5f),
                Reverse(SolHiss(0.35f, 0.3f, 0.2f, decay: 2f)),
                Delay(SolThump(0.35f, 110f, 35f, 1f), 0.32f),
                Delay(Crackle(0.25f, 25), 0.33f),
                Delay(SolPlate(0.3f, 190f, 0.2f), 0.33f)), 0.8f);
            Set(Sfx.BulldozeCharge, bulldoze, 0.05f);

            // ...its clothesline: the gun whistling right round, steel on whoever is there; its dropkick: a rush of air, then both boots and the floor.
            var swing = Finish(Mix(
                Tone(0.3f, S, 420f, 1500f, 0.4f, noise: 0.9f, lowpass: 0.35f, attack: 0.08f, decay: 1.6f),
                Delay(SolPlate(0.4f, 260f, 0.35f), 0.1f),
                Delay(SolThump(0.25f, 130f, 55f, 0.8f), 0.1f)), 0.8f);
            var kick = Finish(Room(Mix(
                Reverse(SolHiss(0.38f, 0.45f, 0.3f, decay: 1.6f)),
                Delay(SolThump(0.2f, 150f, 70f, 0.7f), 0.12f),
                Delay(SolThump(0.6f, 95f, 26f, 1.1f), 0.4f),
                Delay(Crackle(0.5f, 70), 0.41f),
                Delay(SolPlate(0.4f, 150f, 0.25f), 0.4f)), 0.2f), 0.85f);
            Set(Sfx.BullSwing, swing, 0.05f);
            Set(Sfx.BullKick, kick, 0.05f);

            // Adrenaline Shot: the auto-injector's click and hiss, two racing heartbeats, a rising whine.
            var adren = Finish(Mix(
                Tone(0.025f, Q, 2200f, 1600f, 0.4f, noise: 0.6f, lowpass: 0.6f, attack: 0.001f, decay: 2f),
                Delay(SolHiss(0.14f, 0.3f, 0.45f, attack: 0.005f, decay: 1.5f), 0.02f),
                Delay(SolThump(0.11f, 75f, 45f, 0.9f), 0.17f),
                Delay(SolThump(0.11f, 80f, 48f, 0.75f), 0.29f),
                Delay(Tone(0.4f, S, 500f, 1500f, 0.1f, attack: 0.15f, decay: 1.2f), 0.15f)), 0.65f);
            Set(Sfx.AdrenalineShot, adren, 0.05f);

            // Medkit: a plastic case tumbling through the air; bursting open, latches pop and the orbs plip out with a soft chime.
            var toss = Finish(Mix(
                Tone(0.25f, S, 500f, 200f, 0.4f, noise: 1f, lowpass: 0.18f, attack: 0.03f, decay: 1.6f),
                Tremolo(Tone(0.2f, T, 900f, 800f, 0.08f, noise: 0.5f, lowpass: 0.4f, attack: 0.01f, decay: 1.5f), 16f, 0.8f)), 0.45f);
            var burst = Finish(Mix(
                Tone(0.04f, Q, 900f, 500f, 0.35f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 2f),
                Delay(Tone(0.04f, Q, 1000f, 600f, 0.3f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 2f), 0.035f),
                Plips(0.3f, 7, 0.3f, 900f, 1700f),
                Delay(Bell(0.7f, 1046f, 0.18f), 0.05f)), 0.6f);
            Set(Sfx.MedkitToss, toss, 0.05f);
            Set(Sfx.MedkitBurst, burst, 0.05f);

            // Airstrike: a radio call-in and the flare's pop and fizz; then the jet screaming over (a Doppler swell and fall).
            var call = Finish(Mix(
                SolRadio(2, 1400f, 0.09f),
                Delay(Tremolo(Tone(0.3f, W, 300f, 260f, 0.15f, noise: 0.4f, lowpass: 0.3f, attack: 0.01f, decay: 0.6f), 9f, 0.7f), 0.3f),
                Delay(Tone(0.05f, S, 400f, 200f, 0.4f, noise: 0.6f, lowpass: 0.3f, attack: 0.001f, decay: 2f), 0.55f),
                Delay(Tremolo(SolHiss(0.45f, 0.2f, 0.5f, decay: 1.2f), 30f, 0.4f), 0.57f)), 0.6f);
            var jet = Finish(Room(Mix(
                Reverse(Tone(0.8f, S, 900f, 300f, 0.8f, noise: 1f, lowpass: 0.16f, decay: 2.2f)),
                Delay(Tone(0.9f, S, 600f, 200f, 0.8f, noise: 1f, lowpass: 0.12f, attack: 0.005f, decay: 1.8f), 0.8f),
                Reverse(Tone(0.8f, W, 2200f, 1700f, 0.07f, lowpass: 0.3f, decay: 2.5f)),
                Delay(Tone(0.7f, W, 1500f, 800f, 0.07f, lowpass: 0.3f, attack: 0.005f, decay: 2f), 0.8f),
                Delay(Tone(1f, W, 70f, 45f, 0.3f, lowpass: 0.06f, attack: 0.2f, decay: 1.5f), 0.4f)), 0.2f), 0.8f);
            Set(Sfx.AirstrikeCall, call, 0.05f);
            Set(Sfx.AirstrikeJet, jet, 0.2f);

            // Claymore: set down with a thunk and its legs clicking open; armed, a two-tone chirp; tripped, a fast high beep-beep.
            var plant = Finish(Mix(
                SolThump(0.12f, 170f, 80f, 0.8f),
                Delay(Tone(0.02f, Q, 3200f, 2600f, 0.25f, noise: 0.4f, lowpass: 0.7f, attack: 0.001f, decay: 2f), 0.07f),
                Delay(Tone(0.02f, Q, 3000f, 2400f, 0.25f, noise: 0.4f, lowpass: 0.7f, attack: 0.001f, decay: 2f), 0.12f),
                Delay(SolPlate(0.18f, 420f, 0.15f), 0.07f)), 0.5f);
            var ready = Finish(Mix(
                Tone(0.025f, Q, 2000f, 1800f, 0.3f, noise: 0.5f, lowpass: 0.6f, attack: 0.001f, decay: 2f),
                Delay(Tone(0.05f, Q, 1600f, 1600f, 0.2f, lowpass: 0.35f, decay: 0.5f), 0.04f),
                Delay(Tone(0.07f, Q, 2400f, 2400f, 0.2f, lowpass: 0.35f, decay: 0.6f), 0.1f)), 0.35f);
            var beep = Finish(Mix(
                Tone(0.045f, Q, 2900f, 2900f, 0.3f, lowpass: 0.4f, decay: 0.3f),
                Delay(Tone(0.045f, Q, 2900f, 2900f, 0.3f, lowpass: 0.4f, decay: 0.3f), 0.07f)), 0.5f);
            Set(Sfx.ClaymorePlant, plant, 0.05f);
            Set(Sfx.ClaymoreReady, ready, 0.05f);
            Set(Sfx.ClaymoreBeep, beep, 0.05f);

            // Tactical Vest: the vest's velcro ripped open, its gadgets clattering out; a dropped gadget fizzles with a small hiss.
            var strip = Finish(Mix(
                SolVelcro(0.28f, 0.5f),
                Delay(SolPlate(0.2f, 700f, 0.2f), 0.18f),
                Delay(SolPlate(0.2f, 560f, 0.16f), 0.25f),
                Delay(SolPlate(0.2f, 880f, 0.12f), 0.31f),
                Delay(Tone(0.25f, S, 600f, 250f, 0.25f, noise: 1f, lowpass: 0.2f, attack: 0.01f, decay: 1.6f), 0.15f)), 0.6f);
            var expire = Finish(Mix(
                Tone(0.25f, S, 2500f, 700f, 0.4f, noise: 0.9f, lowpass: 0.35f, attack: 0.005f, decay: 1.6f),
                Tone(0.08f, Q, 900f, 400f, 0.12f, lowpass: 0.4f, decay: 2f)), 0.3f);
            Set(Sfx.VestStrip, strip, 0.05f);
            Set(Sfx.VestExpire, expire, 0.08f);

            // Poison Dart: a blowgun's breathy puff, a thin whistle and the dart's tick into flesh; spreading, a wet bubbling burst.
            var puff = Finish(Mix(
                Tone(0.1f, S, 700f, 350f, 0.6f, noise: 1f, lowpass: 0.22f, attack: 0.008f, decay: 1.8f),
                Delay(Tone(0.14f, S, 2600f, 1800f, 0.12f, attack: 0.01f, decay: 1.4f), 0.03f),
                Delay(Tone(0.035f, S, 600f, 250f, 0.4f, noise: 0.4f, lowpass: 0.4f, attack: 0.001f, decay: 2.5f), 0.15f)), 0.55f);
            var spread = Finish(Mix(
                Tone(0.18f, S, 220f, 80f, 0.6f, noise: 0.6f, lowpass: 0.1f, attack: 0.002f, decay: 2f),
                Plips(0.35f, 9, 0.35f, 180f, 520f),
                Tremolo(Tone(0.4f, S, 170f, 110f, 0.3f, noise: 0.3f, lowpass: 0.06f, attack: 0.02f, decay: 1.4f), 13f, 0.7f)), 0.55f);
            Set(Sfx.PoisonDartPuff, puff, 0.05f);
            Set(Sfx.PoisonDartSpread, spread, 0.08f);

            // Mend Pulse: a warm wave rolling out: a soft low swell, a major triad blooming, sparkles rising.
            var mend = Finish(Room(Mix(
                Tone(0.6f, S, 196f, 262f, 0.5f, attack: 0.08f, decay: 1.6f),
                Delay(Partials(0.8f, 523f, 0.3f, new[] { 1f, 1.26f, 1.5f, 2f }, new[] { 1f, 0.8f, 0.7f, 0.4f }, new[] { 1f, 0.9f, 0.8f, 0.6f }, 0.04f), 0.05f),
                Tone(0.4f, S, 800f, 300f, 0.2f, noise: 1f, lowpass: 0.12f, attack: 0.04f, decay: 1.5f),
                Delay(Plips(0.4f, 6, 0.12f, 1300f, 2200f), 0.15f)), 0.35f), 0.6f);
            Set(Sfx.MendPulseWave, mend, 0.05f);

            // Fortress [U]: the dome slamming down round you: a sub-bass boom, steel ringing, a shimmering hum swelling over it.
            var fortress = Finish(Room(Mix(
                Tone(1.1f, S, 70f, 28f, 1f, noise: 0.15f, lowpass: 0.12f, attack: 0.002f, decay: 2f),
                SolPlate(1.4f, 98f, 0.5f),
                Reverse(Tone(0.5f, S, 1200f, 400f, 0.25f, noise: 0.5f, lowpass: 0.2f, decay: 2f)),
                Delay(Tremolo(Partials(1.3f, 392f, 0.25f, new[] { 1f, 1.5f, 2f, 3f }, new[] { 1f, 0.6f, 0.5f, 0.3f }, new[] { 1f, 0.9f, 0.7f, 0.5f }, 0.15f), 7f, 0.35f), 0.1f),
                Delay(Tremolo(Tone(1.4f, W, 55f, 55f, 0.25f, lowpass: 0.05f, attack: 0.2f, decay: 1.5f), 5f, 0.3f), 0.05f)), 0.4f), 0.9f);
            Set(Sfx.FortressRaise, fortress, 0.1f);

            // Juggernaut Suit [U]: servos whining up, three heavy plates clamping shut, a hydraulic hiss; each flak shard a sharp
            // ricochet ping; coming off, a pressure release and the plates clattering to the floor.
            var suit = Finish(Room(Mix(
                Tone(0.45f, W, 260f, 900f, 0.12f, lowpass: 0.2f, attack: 0.05f, decay: 0.8f),
                Delay(Mix(SolThump(0.25f, 120f, 50f, 0.9f), SolPlate(0.4f, 150f, 0.45f)), 0.15f),
                Delay(Mix(SolThump(0.25f, 110f, 45f, 0.9f), SolPlate(0.4f, 135f, 0.45f)), 0.32f),
                Delay(Mix(SolThump(0.35f, 100f, 38f, 1f), SolPlate(0.6f, 120f, 0.55f)), 0.5f),
                Delay(SolHiss(0.35f, 0.25f, 0.35f, decay: 1.6f), 0.6f)), 0.25f), 0.9f);
            var ping = Finish(Mix(
                Partials(0.2f, 1900f, 0.4f, new[] { 1f, 1.47f, 2.3f }, new[] { 1f, 0.5f, 0.3f }, new[] { 1f, 0.6f, 0.4f }, 0.001f),
                Tone(0.14f, S, 3500f, 1100f, 0.25f, noise: 0.4f, lowpass: 0.6f, attack: 0.001f, decay: 2f)), 0.4f);
            var shed = Finish(Room(Mix(
                SolHiss(0.45f, 0.5f, 0.4f, attack: 0.003f, decay: 1.8f),
                Delay(SolPlate(0.35f, 170f, 0.4f), 0.15f),
                Delay(SolPlate(0.3f, 150f, 0.35f), 0.27f),
                Delay(SolPlate(0.3f, 190f, 0.3f), 0.36f),
                Delay(SolThump(0.2f, 100f, 50f, 0.6f), 0.15f),
                Delay(SolThump(0.2f, 90f, 45f, 0.5f), 0.3f)), 0.2f), 0.7f);
            Set(Sfx.JuggSuitOn, suit, 0.1f);
            Set(Sfx.JuggFlakPing, Takes(3, () => Finish(Mix(ping, Tone(0.05f, S, 2500f + (float)rng.NextDouble() * 800f, 1500f, 0.15f, decay: 2f)), 0.4f)), 0.06f);
            Set(Sfx.JuggShed, shed, 0.1f);

            // Lifeline [U]: a defibrillator charging up, the zap and thump, a heartbeat coming back, a bright chord swelling.
            var lifeline = Finish(Room(Mix(
                Tone(0.55f, S, 700f, 3200f, 0.12f, attack: 0.2f, decay: 0.2f),
                Delay(Mix(Tone(0.12f, S, 4000f, 1500f, 0.6f, noise: 0.9f, lowpass: 0.8f, attack: 0.001f, decay: 2.5f),
                          SolThump(0.3f, 90f, 35f, 1f)), 0.55f),
                Delay(SolThump(0.12f, 70f, 45f, 0.7f), 0.95f),
                Delay(SolThump(0.12f, 75f, 48f, 0.55f), 1.1f),
                Delay(Partials(1.2f, 523f, 0.35f, new[] { 1f, 1.26f, 1.5f, 2f, 2.52f }, new[] { 1f, 0.8f, 0.7f, 0.5f, 0.3f }, new[] { 1f, 0.95f, 0.9f, 0.8f, 0.6f }, 0.25f), 0.6f)), 0.35f), 0.85f);
            Set(Sfx.LifelineSurge, lifeline, 0.1f);

            // Field Hospital [U]: canvas flapping open, poles clanking into place, a thud; opening, a three-note medical chime;
            // the shrine's blessing a warm chord; packing up, the canvas folding and a door buzzer.
            var raise = Finish(Room(Mix(
                Tremolo(Tone(0.45f, S, 700f, 250f, 0.5f, noise: 1f, lowpass: 0.15f, attack: 0.02f, decay: 1.3f), 11f, 0.6f),
                Delay(SolPlate(0.3f, 520f, 0.25f), 0.12f),
                Delay(SolPlate(0.3f, 610f, 0.22f), 0.24f),
                Delay(SolThump(0.3f, 120f, 45f, 0.9f), 0.35f)), 0.25f), 0.75f);
            var chime = Finish(Room(Mix(
                Bell(0.7f, 784f, 0.35f),
                Delay(Bell(0.7f, 988f, 0.32f), 0.12f),
                Delay(Bell(0.9f, 1175f, 0.3f), 0.24f)), 0.3f), 0.5f);
            var shrine = Finish(Room(Mix(
                Tone(1.1f, W, 262f, 262f, 0.18f, lowpass: 0.08f, attack: 0.15f, decay: 1.2f),
                Tone(1.1f, W, 330f, 330f, 0.15f, lowpass: 0.08f, attack: 0.18f, decay: 1.2f),
                Tone(1.1f, W, 392f, 392f, 0.14f, lowpass: 0.08f, attack: 0.2f, decay: 1.2f),
                Delay(Bell(0.9f, 1046f, 0.18f), 0.1f),
                Delay(Plips(0.5f, 5, 0.1f, 1500f, 2400f), 0.2f)), 0.4f), 0.6f);
            var pack = Finish(Mix(
                Tone(0.45f, S, 300f, 700f, 0.4f, noise: 1f, lowpass: 0.14f, attack: 0.05f, decay: 1f),
                Tremolo(Tone(0.35f, Q, 180f, 180f, 0.18f, lowpass: 0.25f, attack: 0.01f, decay: 0.5f), 50f, 0.5f),
                Delay(SolThump(0.2f, 110f, 55f, 0.5f), 0.35f)), 0.55f);
            Set(Sfx.HospitalRaise, raise, 0.1f);
            Set(Sfx.HospitalOpen, chime, 0.1f);
            Set(Sfx.HospitalShrine, shrine, 0.15f);
            Set(Sfx.HospitalPack, pack, 0.1f);

            // Safe Room [U] (the Healer Engineer's): a steel blast door hissing and slamming shut; its keypad lock and generator
            // humming up; opening again, the bolts clunking back and a descending pair of beeps.
            var seal = Finish(Room(Mix(
                SolHiss(0.35f, 0.4f, 0.35f, attack: 0.08f, decay: 1f),
                Delay(SolThump(0.5f, 85f, 30f, 1f), 0.3f),
                Delay(SolPlate(1f, 82f, 0.6f), 0.3f),
                Delay(Crackle(0.12f, 10), 0.31f)), 0.45f), 0.85f);
            var lockHum = Finish(Mix(
                Tone(0.06f, Q, 1320f, 1320f, 0.15f, lowpass: 0.35f, decay: 0.5f),
                Delay(Tone(0.06f, Q, 1760f, 1760f, 0.15f, lowpass: 0.35f, decay: 0.5f), 0.08f),
                Delay(Tone(0.03f, Q, 600f, 300f, 0.3f, noise: 0.5f, lowpass: 0.4f, attack: 0.001f, decay: 2f), 0.17f),
                Delay(Tremolo(Tone(0.8f, W, 60f, 60f, 0.4f, lowpass: 0.07f, attack: 0.25f, decay: 1.2f), 8f, 0.25f), 0.17f),
                Delay(Tone(0.8f, S, 120f, 120f, 0.15f, attack: 0.25f, decay: 1.2f), 0.17f)), 0.5f);
            var unseal = Finish(Room(Mix(
                SolThump(0.15f, 150f, 70f, 0.7f),
                Delay(SolPlate(0.4f, 110f, 0.4f), 0.02f),
                Delay(SolHiss(0.4f, 0.35f, 0.35f, attack: 0.005f, decay: 1.6f), 0.08f),
                Delay(Tone(0.06f, Q, 1760f, 1760f, 0.12f, lowpass: 0.35f, decay: 0.5f), 0.15f),
                Delay(Tone(0.08f, Q, 1320f, 1320f, 0.12f, lowpass: 0.35f, decay: 0.5f), 0.24f)), 0.3f), 0.7f);
            Set(Sfx.SafeRoomSeal, seal, 0.1f);
            Set(Sfx.SafeRoomLock, lockHum, 0.1f);
            Set(Sfx.SafeRoomUnseal, unseal, 0.1f);

            // Supply Drop [U]: a radio call and a red flare popping and fizzing; the crate thudding down, wood and straps
            // rattling; each health pack a soft cork-like pop.
            var supFlare = Finish(Mix(
                SolRadio(1, 1100f, 0.1f),
                Delay(Tone(0.05f, S, 500f, 180f, 0.5f, noise: 0.5f, lowpass: 0.35f, attack: 0.001f, decay: 2f), 0.22f),
                Delay(Mix(Tremolo(SolHiss(0.9f, 0.3f, 0.55f, attack: 0.03f, decay: 1f), 23f, 0.35f), Crackle(0.9f, 25)), 0.24f)), 0.6f);
            var supLand = Finish(Room(Mix(
                SolThump(0.45f, 110f, 32f, 1f),
                Delay(Crackle(0.3f, 30), 0.01f),
                Delay(Tone(0.25f, T, 240f, 200f, 0.2f, noise: 0.4f, lowpass: 0.2f, attack: 0.005f, decay: 2f), 0.02f),
                Delay(SolPlate(0.25f, 640f, 0.12f), 0.08f),
                Delay(Tone(0.5f, S, 400f, 150f, 0.25f, noise: 1f, lowpass: 0.1f, attack: 0.02f, decay: 1.6f), 0.03f)), 0.3f), 0.85f);
            var supPack = Finish(Mix(
                Tone(0.05f, S, 700f, 280f, 0.5f, noise: 0.2f, lowpass: 0.4f, attack: 0.001f, decay: 2f),
                Delay(Tone(0.08f, S, 1100f, 1600f, 0.2f, attack: 0.002f, decay: 2f), 0.02f)), 0.35f);
            Set(Sfx.SupplyFlare, supFlare, 0.1f);
            Set(Sfx.SupplyLand, supLand, 0.1f);
            Set(Sfx.SupplyPack, supPack, 0.1f);

            // Armor Drop [U]: a smoke canister's pin clink and long gray hiss, a low two-beep radio; the steel crate landing with
            // a heavy metal clang; the lid banging open as vests flap out; a vest strapped on (velcro and a plate snap); its
            // plates cracking off.
            var armFlare = Finish(Mix(
                SolPlate(0.18f, 1500f, 0.25f),
                Delay(SolHiss(1f, 0.35f, 0.3f, attack: 0.08f, decay: 0.9f), 0.12f),
                Delay(SolRadio(2, 700f, 0.11f), 0.35f)), 0.6f);
            var armLand = Finish(Room(Mix(
                SolThump(0.5f, 95f, 28f, 1f),
                SolPlate(0.9f, 118f, 0.6f),
                Delay(SolPlate(0.4f, 260f, 0.25f), 0.06f),
                Delay(Crackle(0.2f, 18), 0.01f)), 0.4f), 0.9f);
            var flaps = new float[4][];
            for (int k = 0; k < 4; k++)
                flaps[k] = Delay(Tone(0.14f, S, 900f, 400f, 0.3f, noise: 1f, lowpass: 0.25f, attack: 0.01f, decay: 1.8f), 0.12f + 0.06f * k);
            var vestsOut = Finish(Mix(
                Mix(SolThump(0.2f, 140f, 60f, 0.7f), SolPlate(0.35f, 210f, 0.35f)),
                Mix(flaps)), 0.65f);
            var don = Finish(Mix(
                SolVelcro(0.14f, 0.45f),
                Delay(Tone(0.03f, S, 900f, 600f, 0.5f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 2.5f), 0.14f),
                Delay(SolPlate(0.2f, 820f, 0.18f), 0.14f)), 0.55f);
            var crack = Finish(Mix(
                Crackle(0.3f, 45),
                Tone(0.15f, S, 260f, 90f, 0.6f, noise: 0.6f, lowpass: 0.25f, attack: 0.001f, decay: 2.5f),
                SolPlate(0.25f, 640f, 0.2f)), 0.6f);
            Set(Sfx.ArmorFlare, armFlare, 0.1f);
            Set(Sfx.ArmorLand, armLand, 0.1f);
            Set(Sfx.ArmorVestsOut, vestsOut, 0.1f);
            Set(Sfx.ArmorDon, don, 0.05f);
            Set(Sfx.ArmorCrack, crack, 0.05f);

            // Rocket Drop [U]: a target lock (beeps quickening to a held tone) and the pod's falling whistle; the pod slamming
            // in and venting; the launcher shouldered (rack clacks, an armed chirp); each rocket an ignition thump and a
            // tearing thruster rush; the empty tube clattering hollow on the floor.
            var lockOn = new float[6][];
            float[] lockAt = { 0f, 0.16f, 0.29f, 0.39f, 0.47f, 0.54f };
            for (int k = 0; k < 6; k++)
                lockOn[k] = Delay(Tone(k == 5 ? 0.2f : 0.045f, Q, 1900f, 1900f, 0.16f, lowpass: 0.35f, decay: 0.4f), lockAt[k]);
            var rocketCall = Finish(Mix(
                Mix(lockOn),
                Delay(Tone(0.45f, S, 2400f, 700f, 0.15f, attack: 0.2f, decay: 0.3f), 0.6f)), 0.55f);
            var podLand = Finish(Room(Mix(
                Tone(0.8f, S, 75f, 25f, 1f, noise: 0.25f, lowpass: 0.12f, attack: 0.002f, decay: 2f),
                SolPlate(0.8f, 105f, 0.5f),
                Crackle(0.35f, 40),
                Delay(SolHiss(0.6f, 0.4f, 0.3f, attack: 0.02f, decay: 1.4f), 0.2f)), 0.35f), 0.9f);
            var take = Finish(Mix(
                Mix(Tone(0.03f, Q, 700f, 400f, 0.4f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 2f), SolPlate(0.15f, 480f, 0.2f)),
                Delay(Mix(Tone(0.03f, Q, 650f, 380f, 0.4f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 2f), SolPlate(0.15f, 430f, 0.2f)), 0.11f),
                Delay(Tone(0.12f, Q, 1400f, 2100f, 0.12f, lowpass: 0.35f, decay: 0.5f), 0.22f)), 0.55f);
            var launch = Takes(3, () => Finish(Mix(
                SolThump(0.14f, 130f, 50f, 0.9f),
                Tone(0.55f, S, 1800f, 700f, 0.7f, noise: 1f, lowpass: 0.35f, attack: 0.004f, decay: 1.8f),
                Tremolo(Tone(0.5f, W, 160f + (float)rng.NextDouble() * 30f, 90f, 0.25f, lowpass: 0.15f, attack: 0.01f, decay: 1.6f), 35f, 0.5f)), 0.7f));
            var tube = Finish(Mix(
                Partials(0.45f, 310f, 0.4f, new[] { 1f, 2.02f, 2.98f, 4.1f }, new[] { 1f, 0.5f, 0.3f, 0.15f }, new[] { 1f, 0.7f, 0.5f, 0.3f }, 0.002f),
                Delay(Partials(0.3f, 315f, 0.25f, new[] { 1f, 2.02f, 2.98f }, new[] { 1f, 0.5f, 0.3f }, new[] { 1f, 0.7f, 0.5f }, 0.002f), 0.18f),
                Delay(Partials(0.2f, 318f, 0.12f, new[] { 1f, 2.02f }, new[] { 1f, 0.5f }, new[] { 1f, 0.7f }, 0.002f), 0.29f)), 0.5f);
            Set(Sfx.RocketCall, rocketCall, 0.1f);
            Set(Sfx.RocketPodLand, podLand, 0.1f);
            Set(Sfx.RocketTake, take, 0.1f);
            Set(Sfx.RocketLaunch, launch, 0.05f);
            Set(Sfx.RocketTubeDrop, tube, 0.1f);

            // Hazard Foam [U]: the sprayer pumped up (two chuffs, a rising hiss, a valve click); the spray a wet, bubbly squirt
            // (sixteen globs a second: the gap thins it to a steady rush); a lump crumbling a soft squelch; the tank running dry
            // in coughing sputters.
            var strap = Finish(Mix(
                Tone(0.08f, S, 600f, 300f, 0.5f, noise: 1f, lowpass: 0.2f, attack: 0.005f, decay: 2f),
                Delay(Tone(0.08f, S, 650f, 320f, 0.5f, noise: 1f, lowpass: 0.2f, attack: 0.005f, decay: 2f), 0.14f),
                Delay(Reverse(SolHiss(0.35f, 0.3f, 0.45f, decay: 1.5f)), 0.25f),
                Delay(Tone(0.025f, Q, 1500f, 1000f, 0.3f, noise: 0.4f, lowpass: 0.6f, attack: 0.001f, decay: 2f), 0.6f)), 0.55f);
            var spray = Takes(4, () => Finish(Mix(
                Tone(0.17f, S, 500f, 250f, 0.6f, noise: 0.85f, lowpass: 0.2f, attack: 0.01f, decay: 1.4f),
                Plips(0.16f, 3, 0.2f, 300f, 700f)), 0.4f));
            var foamBreak = Finish(Mix(
                Tone(0.3f, S, 320f, 100f, 0.6f, noise: 0.8f, lowpass: 0.12f, attack: 0.003f, decay: 1.8f),
                Plips(0.3f, 7, 0.25f, 150f, 450f)), 0.5f);
            var sputter = Finish(Mix(
                Tone(0.07f, S, 500f, 250f, 0.6f, noise: 1f, lowpass: 0.25f, attack: 0.003f, decay: 2f),
                Delay(Tone(0.06f, S, 450f, 230f, 0.45f, noise: 1f, lowpass: 0.22f, attack: 0.003f, decay: 2f), 0.13f),
                Delay(Tone(0.05f, S, 400f, 200f, 0.3f, noise: 1f, lowpass: 0.2f, attack: 0.003f, decay: 2f), 0.24f),
                Delay(Mix(SolThump(0.12f, 160f, 80f, 0.5f), SolPlate(0.2f, 380f, 0.15f)), 0.36f)), 0.5f);
            Set(Sfx.FoamStrap, strap, 0.1f);
            Set(Sfx.FoamSpray, spray, 0.12f);
            Set(Sfx.FoamBreak, foamBreak, 0.08f);
            Set(Sfx.FoamSputter, sputter, 0.1f);

            Jitter(0.06f, Sfx.BarrierRaise, Sfx.BarrierBlast, Sfx.RoarBreath, Sfx.RoarLion, Sfx.RoarTaunt, Sfx.BulldozeCharge, Sfx.BullSwing, Sfx.BullKick, Sfx.AdrenalineShot, Sfx.MedkitToss,
                Sfx.MedkitBurst, Sfx.AirstrikeCall, Sfx.ClaymorePlant, Sfx.VestStrip, Sfx.PoisonDartPuff, Sfx.PoisonDartSpread,
                Sfx.MendPulseWave, Sfx.HospitalRaise, Sfx.HospitalPack, Sfx.SafeRoomSeal, Sfx.SafeRoomUnseal, Sfx.SupplyLand,
                Sfx.SupplyPack, Sfx.ArmorLand, Sfx.ArmorVestsOut, Sfx.ArmorDon, Sfx.ArmorCrack, Sfx.RocketPodLand, Sfx.RocketTubeDrop,
                Sfx.FoamBreak, Sfx.FoamSputter, Sfx.JuggShed);
            Jitter(0.1f, Sfx.JuggFlakPing, Sfx.RocketLaunch, Sfx.FoamSpray, Sfx.VestExpire);
            Jitter(0.03f, Sfx.AirstrikeJet, Sfx.FortressRaise, Sfx.JuggSuitOn, Sfx.LifelineSurge, Sfx.HospitalOpen, Sfx.HospitalShrine,
                Sfx.SafeRoomLock, Sfx.SupplyFlare, Sfx.ArmorFlare, Sfx.RocketCall, Sfx.RocketTake, Sfx.FoamStrap, Sfx.ClaymoreReady,
                Sfx.ClaymoreBeep);
        }
    }
}
