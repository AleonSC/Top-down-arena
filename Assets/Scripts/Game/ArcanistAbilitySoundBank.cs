namespace Arena
{
    /// The Arcanist's and the Engineer's, and the card-only abilities' ability and ultimate sounds (Docs/AbilitySounds.md): abilities that used only shared cues, borrowed
    /// another weapon's or ability's, or had none. All on the Effects volume.
    ///   Arcanist (glass, sigils, telekinesis): ArcaneTetherPull; KineticGrasp Lift/Throw/Burst; Possess Take/Shot/Release;
    ///     SigilOfRuin Mark/Burst; PhaseStep Blink/Burst;
    ///     TelekineticCrush Grip/Slam/Fling/Blade; GrandSigil Inscribe/Bind/Release [U]; MyDomain Cast/Hit/Release [U];
    ///     RunicArray Open/Blade [U]; SanctumSigil Cast/Burst [U]
    ///   Engineer (machines, pylons, force fields, charges): DragPylonDeploy; MedPylon Deploy/Lock; VectorWallRaise; BastionRaise [U];
    ///     BreachCharge [U]
    ///   Cards: BlinkCast, OverdriveCast, ShockwaveCast, StunGun Draw/Bolt, RoyalDive Leap/Crash, ScytheThrow Cast/Catch
    /// Render: Tools/SoundCheck/render.sh (each prefix above)
    public partial class SoundBank
    {
        static float[] AkGain(float[] a, float g)
        {
            for (int i = 0; i < a.Length; i++)
                a[i] *= g;
            return a;
        }

        /// Clock ticks: a short click at each of `times` (seconds), each `vol` loud and `f` Hz.
        float[] AkTicks(float[] times, float f, float vol)
        {
            var layers = new float[times.Length][];
            for (int k = 0; k < times.Length; k++)
                layers[k] = Delay(Mix(
                    Tone(0.03f, Osc.Square, f, f * 0.7f, vol, noise: 0.3f, lowpass: 0.5f, attack: 0.0005f, decay: 4f),
                    Tone(0.05f, Osc.Sine, f * 2.1f, f * 2f, vol * 0.4f, attack: 0.0005f, decay: 3f)), times[k]);
            return Mix(layers);
        }

        void BuildArcanistAbilities()
        {
            const Osc S = Osc.Sine, Q = Osc.Square, W = Osc.Saw, T = Osc.Triangle;

            // --- Arcanist -------------------------------------------------------------------------

            // Arcane Tether: the cord cracks out, reels the ally in (a rising shimmer), and a warm chime for the heal.
            Set(Sfx.ArcaneTetherPull, Finish(Room(Mix(
                Tone(0.06f, S, 4200f, 1600f, 0.35f, noise: 0.8f, lowpass: 0.6f, attack: 0.001f, decay: 4f),           // the crack
                Tremolo(Tone(0.45f, T, 320f, 980f, 0.3f, lowpass: 0.5f, attack: 0.02f, decay: 1.2f), 24f, 0.5f),      // reeling in
                Delay(Tone(0.4f, S, 640f, 1280f, 0.12f, attack: 0.05f, decay: 1.5f), 0.05f),
                Delay(Bell(0.6f, 1320f, 0.16f), 0.32f),                                                                 // the heal
                Delay(Bell(0.5f, 1760f, 0.08f), 0.38f)), 0.25f), 0.6f), 0.08f);

            // Kinetic Grasp: an in-rush that clamps shut, a heavy throw, and the knot bursting.
            Set(Sfx.KineticGraspLift, Finish(Mix(
                Reverse(Tone(0.3f, S, 160f, 60f, 0.45f, noise: 0.2f, lowpass: 0.3f, attack: 0.002f, decay: 2f)),      // the pull in
                Reverse(Tone(0.3f, S, 2400f, 900f, 0.12f, noise: 0.7f, lowpass: 0.4f, decay: 2.5f)),
                Delay(Tone(0.12f, Q, 700f, 220f, 0.3f, noise: 0.5f, lowpass: 0.35f, attack: 0.001f, decay: 4f), 0.29f),  // the clamp
                Delay(Tremolo(Tone(0.45f, S, 95f, 85f, 0.25f, attack: 0.03f, decay: 1.6f), 11f, 0.5f), 0.29f)), 0.62f), 0.08f);
            Set(Sfx.KineticGraspThrow, Finish(Mix(
                Tone(0.45f, S, 500f, 1500f, 0.35f, noise: 1f, lowpass: 0.2f, attack: 0.08f, decay: 1.6f),              // the whoosh
                Tone(0.5f, S, 220f, 70f, 0.5f, attack: 0.01f, decay: 1.8f),                                             // the weight leaving
                Tremolo(Tone(0.4f, T, 180f, 110f, 0.15f, lowpass: 0.4f, attack: 0.02f, decay: 1.5f), 16f, 0.6f)), 0.6f), 0.08f);
            Set(Sfx.KineticGraspBurst, Finish(Mix(
                Tone(0.45f, S, 150f, 38f, 0.85f, attack: 0.001f, decay: 3f),                                            // the thump
                Tone(0.3f, S, 3600f, 500f, 0.4f, noise: 1f, lowpass: 0.4f, attack: 0.001f, decay: 3f),                 // the burst
                Delay(Bell(0.5f, 1870f, 0.12f), 0.02f),                                                                  // glassy shell breaking
                Delay(Bell(0.4f, 2480f, 0.07f), 0.05f)), 0.75f), 0.06f);

            // Possess: a ghostly swoop into the body, its borrowed shots (hollow violet), and snapping back.
            Set(Sfx.PossessTake, Finish(Room(Mix(
                Tremolo(Tone(0.55f, T, 1500f, 180f, 0.35f, lowpass: 0.5f, attack: 0.01f, decay: 1.2f), 9f, 0.55f),   // the swoop down
                Reverse(Tone(0.35f, S, 1800f, 600f, 0.15f, noise: 0.9f, lowpass: 0.25f, decay: 2f)),                   // a whisper
                Delay(Tone(0.3f, S, 110f, 45f, 0.5f, attack: 0.002f, decay: 3f), 0.4f)), 0.3f), 0.6f), 0.1f);          // in
            Set(Sfx.PossessShot, Takes(3, () => Finish(Mix(
                Tone(0.12f, Q, 900f + (float)rng.NextDouble() * 120f, 380f, 0.25f, lowpass: 0.25f, attack: 0.001f, decay: 3f),
                Tone(0.1f, S, 1800f, 700f, 0.2f, attack: 0.001f, decay: 2.5f),
                Tone(0.08f, S, 2800f, 1200f, 0.1f, noise: 0.6f, lowpass: 0.5f, decay: 3f)), 0.42f)), 0.04f);
            Set(Sfx.PossessRelease, Finish(Mix(
                Tone(0.25f, S, 220f, 1300f, 0.35f, attack: 0.005f, decay: 1.4f),                                       // snapping back
                Tone(0.2f, T, 440f, 2200f, 0.15f, lowpass: 0.5f, attack: 0.005f, decay: 1.6f),
                Delay(Tone(0.08f, S, 1600f, 500f, 0.35f, noise: 0.3f, attack: 0.001f, decay: 3f), 0.22f),             // the pop
                Delay(Tone(0.25f, S, 120f, 60f, 0.3f, attack: 0.002f, decay: 3f), 0.22f)), 0.55f), 0.08f);

            // Telekinetic Crush: the grip closing in on the air, the slam (an implosion), the fling, its blades.
            Set(Sfx.TelekineticCrushGrip, Finish(Mix(
                Tremolo(Tone(0.6f, W, 70f, 120f, 0.35f, lowpass: 0.08f, attack: 0.05f, decay: 1.2f), 18f, 0.6f),      // pressure building
                Reverse(Tone(0.45f, S, 2600f, 1200f, 0.12f, noise: 0.5f, lowpass: 0.4f, decay: 2f)),                   // the air drawn in
                Delay(Tone(0.08f, Q, 400f, 260f, 0.18f, noise: 0.4f, lowpass: 0.3f, attack: 0.001f, decay: 4f), 0.44f)), 0.55f), 0.08f);
            Set(Sfx.TelekineticCrushSlam, Finish(Room(Concat(
                Reverse(Tone(0.22f, S, 2200f, 300f, 0.35f, noise: 1f, lowpass: 0.3f, decay: 2f)),                     // the implosion's suck
                Mix(Tone(0.7f, S, 110f, 28f, 0.95f, attack: 0.001f, decay: 2.4f),                                      // crushed together
                    Tone(0.2f, Q, 500f, 120f, 0.35f, noise: 0.6f, lowpass: 0.3f, attack: 0.001f, decay: 3.5f),
                    AkGain(Crackle(0.4f, 22), 0.25f))), 0.2f), 0.85f), 0.08f);
            Set(Sfx.TelekineticCrushFling, Finish(Mix(
                Tone(0.4f, S, 600f, 2600f, 0.35f, noise: 1f, lowpass: 0.3f, attack: 0.06f, decay: 1.5f),              // whipped away
                Tone(0.35f, S, 300f, 900f, 0.25f, attack: 0.02f, decay: 1.6f),
                Tremolo(Tone(0.35f, W, 90f, 60f, 0.15f, lowpass: 0.1f, attack: 0.02f, decay: 1.5f), 20f, 0.6f)), 0.6f), 0.08f);
            Set(Sfx.TelekineticCrushBlade, Takes(3, () => Finish(Mix(
                Tone(0.25f, S, 2300f + (float)rng.NextDouble() * 300f, 1500f, 0.3f, attack: 0.002f, decay: 2.2f),     // spectral ring
                Tone(0.15f, S, 5000f, 2000f, 0.25f, noise: 1f, lowpass: 0.5f, attack: 0.004f, decay: 3f),              // the swish
                Delay(Tone(0.2f, S, 3400f, 2600f, 0.1f, attack: 0.002f, decay: 2.5f), 0.04f)), 0.45f)), 0.05f);

            // Grand Sigil [U]: a deep boom as the circle is inscribed in a scratching sweep, and a chord rings up from it.
            Set(Sfx.GrandSigilInscribe, Finish(Room(Mix(
                Tone(1.3f, S, 72f, 34f, 0.9f, attack: 0.003f, decay: 1.8f),                                            // the boom
                Tremolo(Tone(0.7f, S, 1200f, 3200f, 0.2f, noise: 0.9f, lowpass: 0.25f, attack: 0.05f, decay: 1.2f), 28f, 0.7f),  // the circle scratched in
                Delay(Bell(1.4f, 440f, 0.3f), 0.15f),                                                                    // the chord rising
                Delay(Bell(1.3f, 554f, 0.22f), 0.3f),
                Delay(Bell(1.2f, 659f, 0.2f), 0.45f),
                Delay(Bell(1.0f, 880f, 0.18f), 0.6f),
                Delay(Tremolo(Tone(1.1f, T, 220f, 220f, 0.12f, lowpass: 0.3f, attack: 0.3f, decay: 1.2f), 6f, 0.4f), 0.3f)), 0.35f), 0.9f), 0.2f);
            Set(Sfx.GrandSigilBind, Takes(3, () => Finish(Mix(
                Bell(0.35f, 980f + (float)rng.NextDouble() * 160f, 0.3f),                                               // the glyph snapping shut
                Tone(0.04f, Q, 1800f, 900f, 0.25f, noise: 0.4f, lowpass: 0.5f, attack: 0.0005f, decay: 4f),
                Tone(0.2f, S, 180f, 90f, 0.3f, attack: 0.002f, decay: 3f)), 0.45f)), 0.06f);
            Set(Sfx.GrandSigilRelease, Finish(Room(Mix(
                Reverse(Bell(0.5f, 1320f, 0.3f)),                                                                       // the frozen shots letting go
                Delay(Tone(0.6f, S, 3800f, 400f, 0.45f, noise: 1f, lowpass: 0.35f, attack: 0.002f, decay: 2.5f), 0.48f),  // flung out
                Delay(Tone(0.7f, S, 90f, 40f, 0.65f, attack: 0.002f, decay: 2.5f), 0.48f),
                Delay(Bell(0.8f, 660f, 0.2f), 0.5f),
                Delay(Bell(0.7f, 990f, 0.14f), 0.56f)), 0.3f), 0.8f), 0.15f);

            // My Domain [U]: time stops (a deep in-rush, a low gong and a slowing clock), stored hits land, time starts again.
            Set(Sfx.MyDomainCast, Finish(Room(Mix(
                Reverse(Tone(0.6f, S, 3000f, 200f, 0.4f, noise: 1f, lowpass: 0.25f, decay: 2f)),                       // everything drawn in
                Reverse(Tone(0.6f, S, 300f, 80f, 0.35f, decay: 2f)),
                Delay(Tone(1.6f, S, 55f, 50f, 0.75f, attack: 0.003f, decay: 1.6f), 0.6f),                              // the world stopping
                Delay(Partials(1.6f, 196f, 0.35f, new[] { 1f, 2.4f, 3.9f, 5.2f }, new[] { 1f, 0.5f, 0.3f, 0.15f }, new[] { 1f, 0.7f, 0.4f, 0.25f }, 0.004f), 0.6f),
                Delay(AkTicks(new[] { 0f, 0.28f, 0.62f, 1.05f }, 1500f, 0.3f), 0.75f)), 0.35f), 0.9f), 0.25f);  // the clock slowing
            Set(Sfx.MyDomainHit, Takes(3, () => Finish(Mix(
                Tone(0.18f, Q, 340f + (float)rng.NextDouble() * 60f, 80f, 0.35f, noise: 0.5f, lowpass: 0.3f, attack: 0.0005f, decay: 3.5f),
                Tone(0.25f, S, 130f, 40f, 0.6f, attack: 0.001f, decay: 3f),
                Tone(0.06f, S, 4000f, 1500f, 0.2f, noise: 1f, lowpass: 0.6f, attack: 0.0005f, decay: 4f)), 0.55f)), 0.035f);
            Set(Sfx.MyDomainRelease, Finish(Room(Mix(
                AkTicks(new[] { 0f, 0.2f, 0.33f, 0.42f, 0.48f, 0.53f }, 1500f, 0.25f),                                 // the clock catching up
                Tone(0.6f, S, 150f, 900f, 0.25f, attack: 0.3f, decay: 0.6f),                                            // time rushing back
                Tone(0.6f, S, 800f, 4000f, 0.2f, noise: 1f, lowpass: 0.3f, attack: 0.35f, decay: 0.8f),
                Delay(Tone(0.5f, S, 90f, 38f, 0.7f, attack: 0.002f, decay: 2.5f), 0.58f),                              // the snap
                Delay(Tone(0.4f, S, 3000f, 300f, 0.35f, noise: 1f, lowpass: 0.4f, attack: 0.001f, decay: 3f), 0.58f)), 0.3f), 0.85f), 0.2f);

            // Sigil of Ruin: a low gong struck as the glyph brands the enemy (a dark minor bell over it); its burst a cracking,
            // shattering boom with a bright falling chime.
            Set(Sfx.SigilOfRuinMark, Finish(Room(Mix(
                Tone(0.12f, S, 2600f, 900f, 0.25f, noise: 0.6f, lowpass: 0.45f, attack: 0.001f, decay: 4f),             // the brand
                Tone(0.7f, S, 98f, 90f, 0.45f, attack: 0.002f, decay: 1.3f),                                            // the gong
                Partials(0.8f, 392f, 0.18f, new[] { 1f, 1.19f, 2.4f }, new[] { 1f, 0.6f, 0.35f }, new[] { 1f, 0.8f, 0.6f }, 0.003f),  // a dark bell
                Delay(Bell(0.5f, 1568f, 0.08f), 0.06f)), 0.3f), 0.6f), 0.08f);
            Set(Sfx.SigilOfRuinBurst, Finish(Room(Mix(
                Tone(0.5f, S, 140f, 34f, 0.85f, attack: 0.001f, decay: 2.6f),                                           // the boom
                Tone(0.35f, Q, 1200f, 160f, 0.3f, noise: 0.9f, lowpass: 0.35f, attack: 0.001f, decay: 3f),              // the crack
                Tone(0.25f, S, 5000f, 1500f, 0.25f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3.5f),
                Delay(Bell(0.6f, 1760f, 0.14f), 0.03f),                                                                  // gold shards
                Delay(Bell(0.5f, 1318f, 0.1f), 0.09f)), 0.25f), 0.8f), 0.08f);

            // Phase Step: a quick hollow zip out of place (a reversed whoosh into a pop); its rune going off, a short sharp
            // implosion and a violet thump.
            Set(Sfx.PhaseStepBlink, Finish(Mix(
                Reverse(Tone(0.18f, S, 3200f, 900f, 0.3f, noise: 0.9f, lowpass: 0.35f, decay: 2.5f)),                   // the zip
                Tone(0.2f, T, 500f, 1800f, 0.25f, lowpass: 0.5f, attack: 0.002f, decay: 2f),
                Delay(Tone(0.08f, S, 1400f, 600f, 0.3f, attack: 0.001f, decay: 3f), 0.16f),                             // the pop out
                Delay(Tone(0.4f, S, 220f, 240f, 0.08f, attack: 0.01f, decay: 1.5f), 0.18f)), 0.55f), 0.06f);         // the rune humming
            Set(Sfx.PhaseStepBurst, Finish(Mix(
                Reverse(Tone(0.12f, S, 2400f, 800f, 0.2f, noise: 0.7f, lowpass: 0.4f, decay: 2f)),                      // drawn in
                Delay(Tone(0.35f, S, 160f, 45f, 0.7f, attack: 0.001f, decay: 3f), 0.11f),                               // the thump
                Delay(Tone(0.25f, S, 3000f, 600f, 0.3f, noise: 1f, lowpass: 0.4f, attack: 0.001f, decay: 3f), 0.11f),
                Delay(Bell(0.4f, 1480f, 0.08f), 0.12f)), 0.7f), 0.06f);

            // Runic Array [U]: a rift tears open behind you with a rising chord; each blade it lets out is a bright shing.
            Set(Sfx.RunicArrayOpen, Finish(Room(Mix(
                Tremolo(Tone(0.8f, W, 60f, 220f, 0.35f, noise: 0.3f, lowpass: 0.12f, attack: 0.02f, decay: 1.4f), 32f, 0.7f),  // the tear
                Tone(0.4f, S, 3500f, 900f, 0.3f, noise: 1f, lowpass: 0.4f, attack: 0.002f, decay: 2.5f),
                Delay(Partials(1.1f, 330f, 0.25f, new[] { 1f, 1.5f, 2f, 3f }, new[] { 1f, 0.7f, 0.5f, 0.3f }, new[] { 1f, 0.9f, 0.7f, 0.5f }, 0.15f), 0.15f),  // the rift's chord
                Delay(Tone(0.9f, S, 660f, 1320f, 0.1f, attack: 0.2f, decay: 1.2f), 0.2f)), 0.3f), 0.85f), 0.2f);
            Set(Sfx.RunicArrayBlade, Takes(4, () => Finish(Mix(
                Tone(0.18f, S, 1800f + (float)rng.NextDouble() * 400f, 2700f, 0.3f, attack: 0.002f, decay: 2f),
                Tone(0.12f, S, 6000f, 2500f, 0.25f, noise: 1f, lowpass: 0.55f, attack: 0.003f, decay: 3f),
                Tone(0.15f, T, 900f, 1300f, 0.1f, lowpass: 0.5f, attack: 0.002f, decay: 2.5f)), 0.38f)), 0.05f);

            // Sanctum Sigil [U]: a bright major chord swelling up as the runes rise and circle; a rune bursting is a struck chime.
            Set(Sfx.SanctumSigilCast, Finish(Room(Mix(
                Tremolo(Tone(1.5f, S, 523f, 523f, 0.25f, attack: 0.35f, decay: 1.2f), 5f, 0.25f),                     // the chord
                Tremolo(Tone(1.5f, S, 659f, 659f, 0.2f, attack: 0.4f, decay: 1.2f), 5.5f, 0.25f),
                Tremolo(Tone(1.5f, S, 784f, 784f, 0.18f, attack: 0.45f, decay: 1.2f), 6f, 0.25f),
                Tone(0.4f, S, 120f, 60f, 0.4f, attack: 0.003f, decay: 2.5f),                                            // set down
                Delay(Bell(0.6f, 1568f, 0.12f), 0.15f),                                                                  // the runes rising
                Delay(Bell(0.6f, 2093f, 0.1f), 0.35f),
                Delay(Bell(0.6f, 2637f, 0.08f), 0.55f)), 0.35f), 0.75f), 0.2f);
            Set(Sfx.SanctumSigilBurst, Takes(2, () => Finish(Mix(
                Bell(0.55f, 1175f + (float)rng.NextDouble() * 100f, 0.3f),
                Tone(0.3f, S, 140f, 50f, 0.45f, attack: 0.001f, decay: 3f),
                Tone(0.25f, S, 4000f, 900f, 0.25f, noise: 1f, lowpass: 0.4f, attack: 0.001f, decay: 3f)), 0.6f)), 0.05f);

            // --- Engineer -------------------------------------------------------------------------

            // Drag Pylon: the spike driven into the floor, a clank, and its gravity field warbling up low.
            Set(Sfx.DragPylonDeploy, Finish(Mix(
                Tone(0.3f, S, 120f, 40f, 0.75f, attack: 0.001f, decay: 3.2f),                                            // driven in
                Tone(0.18f, Q, 1100f, 450f, 0.18f, noise: 0.5f, lowpass: 0.4f, attack: 0.001f, decay: 5f),              // clank
                Delay(Tremolo(Tone(0.8f, W, 50f, 62f, 0.4f, lowpass: 0.07f, attack: 0.15f, decay: 1f), 6f, 0.7f), 0.12f),  // the field's warble
                Delay(Tone(0.7f, S, 300f, 160f, 0.1f, attack: 0.2f, decay: 1.2f), 0.12f)), 0.7f), 0.08f);

            // Med Pylon: planted, then a pleasant two-tone ready beep; its beam locking on is a quick rising chirp pair.
            Set(Sfx.MedPylonDeploy, Finish(Mix(
                Tone(0.22f, S, 150f, 55f, 0.6f, attack: 0.001f, decay: 3f),
                Tone(0.15f, Q, 1300f, 600f, 0.15f, noise: 0.4f, lowpass: 0.4f, attack: 0.001f, decay: 5f),
                Delay(Tone(0.35f, W, 200f, 600f, 0.06f, lowpass: 0.2f, attack: 0.04f, decay: 1.2f), 0.1f),           // unfolding
                Delay(Tone(0.1f, Q, 880f, 880f, 0.12f, lowpass: 0.25f, attack: 0.003f, decay: 1.5f), 0.45f),          // ready
                Delay(Tone(0.16f, Q, 1320f, 1320f, 0.12f, lowpass: 0.25f, attack: 0.003f, decay: 1.5f), 0.56f)), 0.6f), 0.08f);
            Set(Sfx.MedPylonLock, Finish(Mix(
                Tone(0.06f, S, 1200f, 1250f, 0.3f, attack: 0.002f, decay: 1.5f),
                Delay(Tone(0.08f, S, 1800f, 1850f, 0.3f, attack: 0.002f, decay: 1.5f), 0.07f),
                Delay(Tremolo(Tone(0.25f, W, 440f, 440f, 0.05f, lowpass: 0.15f, attack: 0.03f, decay: 1.5f), 30f, 0.5f), 0.06f)), 0.35f), 0.3f);

            // Vector Wall: a row of force tiles snapping up, left to right, over an electric hum.
            var snaps = new float[6][];
            for (int k = 0; k < 5; k++)
                snaps[k] = Delay(Mix(
                    Tone(0.06f, Q, 420f + k * 60f, 1000f + k * 80f, 0.2f, lowpass: 0.35f, attack: 0.001f, decay: 3f),
                    Tone(0.05f, S, 2400f, 1800f, 0.1f, noise: 0.5f, lowpass: 0.6f, attack: 0.001f, decay: 4f)), k * 0.045f);
            snaps[5] = Tremolo(Tone(0.55f, W, 110f, 120f, 0.2f, lowpass: 0.12f, attack: 0.03f, decay: 1.3f), 50f, 0.5f);
            Set(Sfx.VectorWallRaise, Finish(Mix(snaps), 0.55f), 0.08f);

            // Bastion [U]: a power-up whine, then the ring of tiles slams up all round you with a deep thump and a shield hum.
            var ring = new float[11][];
            for (int k = 0; k < 8; k++)
                ring[k] = Delay(Mix(
                    Tone(0.07f, Q, 500f + (k % 4) * 90f, 1200f, 0.18f, lowpass: 0.35f, attack: 0.001f, decay: 3f),
                    Tone(0.05f, S, 2600f, 2000f, 0.08f, noise: 0.5f, lowpass: 0.6f, attack: 0.001f, decay: 4f)), 0.42f + k * 0.03f);
            ring[8] = Tone(0.45f, W, 120f, 950f, 0.15f, lowpass: 0.2f, attack: 0.05f, decay: 0.5f);                    // the whine
            ring[9] = Delay(Tone(0.8f, S, 90f, 32f, 0.85f, attack: 0.002f, decay: 2.2f), 0.42f);                        // the thump
            ring[10] = Delay(Tremolo(Tone(1.1f, W, 130f, 135f, 0.25f, lowpass: 0.1f, attack: 0.05f, decay: 1.2f), 40f, 0.5f), 0.42f);  // the shield's hum
            Set(Sfx.BastionRaise, Finish(Room(Mix(ring), 0.25f), 0.85f), 0.2f);

            // Breach [U]: the shaped charge's sharp crack, a heavy boom, rebar ringing and the wall's rubble coming down.
            Set(Sfx.BreachCharge, Finish(Room(Mix(
                Tone(0.05f, S, 6000f, 2000f, 0.6f, noise: 1f, lowpass: 0.8f, attack: 0.0005f, decay: 3f),               // the crack
                Tone(1.1f, S, 85f, 24f, 1f, attack: 0.001f, decay: 2.2f),                                                // the boom
                Tone(0.6f, S, 3000f, 250f, 0.45f, noise: 1f, lowpass: 0.3f, attack: 0.001f, decay: 2.5f),
                Delay(Partials(0.7f, 610f, 0.1f, new[] { 1f, 2.3f, 3.7f }, new[] { 1f, 0.6f, 0.3f }, new[] { 1f, 0.6f, 0.4f }, 0.002f), 0.03f),  // rebar ringing
                Delay(AkGain(Crackle(0.9f, 40), 0.22f), 0.15f),                                                          // the rubble
                Delay(Tone(0.8f, S, 600f, 120f, 0.25f, noise: 1f, lowpass: 0.07f, attack: 0.05f, decay: 2f), 0.15f)), 0.2f), 0.95f), 0.1f);

            // --- Cards ----------------------------------------------------------------------------

            // Blink: a zip in and a pop out somewhere else.
            Set(Sfx.BlinkCast, Finish(Mix(
                Reverse(Tone(0.15f, S, 3200f, 600f, 0.35f, attack: 0.002f, decay: 2f)),
                Delay(Tone(0.14f, S, 3000f, 700f, 0.35f, attack: 0.001f, decay: 2.5f), 0.15f),
                Delay(Tone(0.1f, S, 6000f, 3000f, 0.15f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f), 0.15f),
                Delay(Bell(0.3f, 2400f, 0.08f), 0.17f)), 0.5f), 0.06f);

            // Overdrive: an engine revving up hard, a turbo whine and an exhaust pop.
            Set(Sfx.OverdriveCast, Finish(Mix(
                Tremolo(Tone(0.8f, W, 70f, 260f, 0.4f, lowpass: 0.15f, attack: 0.04f, decay: 1f), 34f, 0.6f),         // the engine
                Tone(0.75f, S, 600f, 2600f, 0.12f, attack: 0.2f, decay: 1f),                                            // the turbo
                Delay(Tone(0.08f, S, 200f, 60f, 0.5f, noise: 0.6f, lowpass: 0.4f, attack: 0.001f, decay: 3f), 0.55f),  // the pop
                Delay(Tone(0.07f, S, 180f, 60f, 0.35f, noise: 0.6f, lowpass: 0.4f, attack: 0.001f, decay: 3f), 0.68f)), 0.62f), 0.1f);

            // Shockwave: a ground stamp and a wide wave of air rolling out.
            Set(Sfx.ShockwaveCast, Finish(Mix(
                Tone(0.6f, S, 95f, 30f, 0.85f, attack: 0.001f, decay: 2.4f),                                            // the stamp
                Tone(0.9f, S, 2400f, 250f, 0.4f, noise: 1f, lowpass: 0.12f, attack: 0.02f, decay: 1.6f),               // the wave rolling out
                Tremolo(Tone(0.9f, S, 60f, 40f, 0.3f, attack: 0.05f, decay: 1.6f), 9f, 0.6f)), 0.8f), 0.1f);

            // Stun Gun: holster click, a capacitor charging up and a ready blip; each bolt is a crackling electric zap.
            Set(Sfx.StunGunDraw, Finish(Mix(
                Tone(0.05f, Q, 1600f, 900f, 0.3f, noise: 0.4f, lowpass: 0.5f, attack: 0.0005f, decay: 4f),             // the click
                Delay(Tremolo(Tone(0.4f, S, 500f, 3200f, 0.2f, attack: 0.05f, decay: 0.6f), 40f, 0.4f), 0.06f),        // charging
                Delay(Tone(0.07f, Q, 2600f, 2600f, 0.14f, lowpass: 0.3f, attack: 0.002f, decay: 1.5f), 0.47f)), 0.5f), 0.08f);
            Set(Sfx.StunGunBolt, Takes(3, () => Finish(Mix(
                Tremolo(Tone(0.14f, Q, 1900f + (float)rng.NextDouble() * 300f, 600f, 0.3f, noise: 0.5f, lowpass: 0.45f, attack: 0.001f, decay: 2.5f), 90f, 0.6f),
                AkGain(Crackle(0.12f, 8), 0.3f),
                Tone(0.1f, S, 300f, 120f, 0.25f, attack: 0.001f, decay: 3f)), 0.45f)), 0.04f);

            // Royal Dive: wings buzzing up into the leap; the crash is a heavy thump and a wet honey splat.
            Set(Sfx.RoyalDiveLeap, Finish(Mix(
                Tremolo(Tone(0.5f, W, 210f, 340f, 0.3f, lowpass: 0.25f, attack: 0.03f, decay: 1.2f), 62f, 0.7f),      // wings
                Tone(0.45f, S, 400f, 1800f, 0.25f, noise: 1f, lowpass: 0.2f, attack: 0.08f, decay: 1.5f)), 0.55f), 0.08f);  // up
            Set(Sfx.RoyalDiveCrash, Finish(Mix(
                Tone(0.5f, S, 110f, 32f, 0.9f, attack: 0.001f, decay: 2.6f),                                            // the landing
                Tone(0.4f, S, 900f, 200f, 0.4f, noise: 1f, lowpass: 0.1f, attack: 0.002f, decay: 2.2f),                // the splat
                Delay(Plips(0.45f, 7, 0.1f, 300f, 700f), 0.1f),                                                          // honey dripping
                Delay(Tremolo(Tone(0.4f, W, 260f, 220f, 0.12f, lowpass: 0.25f, attack: 0.02f, decay: 1.5f), 60f, 0.7f), 0.2f)), 0.8f), 0.08f);

            // Scythe Throw: the blade whirling out (whup-whup) with a cold ring; caught, a slap and a ringing shing.
            Set(Sfx.ScytheThrowCast, Finish(Mix(
                Tremolo(Tone(0.6f, S, 700f, 1300f, 0.4f, noise: 1f, lowpass: 0.2f, attack: 0.03f, decay: 1.2f), 13f, 0.85f),  // whirling
                Bell(0.6f, 920f, 0.1f),
                Tone(0.3f, S, 160f, 80f, 0.2f, attack: 0.01f, decay: 2f)), 0.55f), 0.08f);
            Set(Sfx.ScytheThrowCatch, Finish(Mix(
                Tone(0.15f, S, 180f, 70f, 0.5f, noise: 0.3f, lowpass: 0.4f, attack: 0.001f, decay: 3f),                // the slap of the haft
                Partials(0.5f, 1350f, 0.25f, new[] { 1f, 2.1f, 3.4f }, new[] { 1f, 0.5f, 0.25f }, new[] { 1f, 0.6f, 0.35f }, 0.002f),  // the shing
                Tone(0.12f, S, 6000f, 2500f, 0.15f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f)), 0.55f), 0.06f);

            Jitter(0.12f, Sfx.PossessShot, Sfx.TelekineticCrushBlade, Sfx.RunicArrayBlade, Sfx.StunGunBolt, Sfx.MyDomainHit, Sfx.GrandSigilBind);
        }
    }
}
