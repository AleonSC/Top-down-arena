namespace Arena
{
    /// The melee weapons' own sounds (Docs/WeaponSounds.md, steps 2 and 4): weapons that used the shared swings or borrowed other weapons' cues.
    ///   EnemyLaunch    any heavy move throwing an enemy up in the air: a thump and air rushing up.
    ///   Hammer*        Warhammer: a slow iron whoosh with the head's weight humming, Batter Up's deep wind-up, the Slam's thunk and anvil ring.
    ///   Quarterstaff*  a whippy wooden swish with a hollow knock; the jab's tock with a soft healing shimmer.
    ///   Rapier*        a thin fwip and a needle ring, the guard's steel slide, a bright parry tink, the Flourish's swishes.
    ///   Kusari*        the sickle's hiss, the chain rattling out, the weight whipped up, its thud and jangle.
    ///   BoStaff*       hollow bamboo: a whup, a tok, a whirring spin, a wide shove.
    ///   Fuma*          a big steel star whirring, its lashes zinging, the Cyclone, the clink and ring of a catch.
    ///   Tessen*        iron-ribbed paper fans: flicks and flaps, a double snip, the fans snapping open, the Kamikaze Gust.
    ///   Wind*          Wind Clash: a palm's puff, a sweeping blade, a jet of wind, a ring bursting out, air dragged in, the Twister, the Thunderclap's crack.
    ///   IronFistPunch / VectorBladeSlash  the Engineer's robot fist (servo, piston, clank) and energy blade (a buzzing hum).
    ///   Flail*         the Heart Flail: wet whooshes and a heartbeat (lub-dub), the reel creaking back.
    ///   Ammo*          Out of Ammo's knife (swish, stab) and the rifles' spin; PistolWhipSwing the gun butt with a rattle.
    ///   Halberd*       a long polearm: the wide sweep, the overhead chop, the wheel, the blade grinding along the floor and Ground Rend's crack erupting.
    ///   Bulwark*       a kite shield: flat plate whumps, the slam, the spinning throw, Repulse's blast, the brace, soaking and Ram full.
    ///   Vow*           the Vowguard's holy sword and shield: steel with a soft bell over it.
    ///   DancingBlade*  the Arcanist's floating blades: a glassy detuned sing, several together for the crossing cut.
    ///   BearClaw, BearMaul   the Bear Totem: a ragged tearing rake with a growl under it; a Maul's or a Bear Rush's last blow, both paws into the floor.
    public partial class SoundBank
    {
        /// This bank's sounds on the Weapons volume (Categories, SoundBank.cs); everything else here is on Effects.
        static Sfx[] MeleeWeaponsVolume() => new Sfx[] {
            Sfx.EnemyLaunch, Sfx.HammerSwing, Sfx.HammerMill, Sfx.HammerSlam, Sfx.QuarterstaffSwipe, Sfx.QuarterstaffSlam, Sfx.QuarterstaffGather, Sfx.QuarterstaffHalo, Sfx.RapierThrust, Sfx.RapierGuard,
            Sfx.RapierFlourish, Sfx.KusariCut, Sfx.KusariThrow, Sfx.KusariSlam, Sfx.KusariSnap, Sfx.BoStaffSlash, Sfx.BoStaffJab, Sfx.BoStaffSpin,
            Sfx.BoStaffShove, Sfx.FumaThrow, Sfx.FumaLash, Sfx.FumaCyclone, Sfx.TessenFlick, Sfx.TessenScissor, Sfx.TessenBloom, Sfx.TessenGust,
            Sfx.WindClap, Sfx.WindPalm, Sfx.WindPull, Sfx.WindCrescent, Sfx.WindLance, Sfx.WindRing, Sfx.WindTempest, Sfx.IronFistPunch, Sfx.VectorBladeSlash, Sfx.FlailSwing, Sfx.FlailSpin,
            Sfx.FlailThrow, Sfx.FlailReel, Sfx.FlailSmash, Sfx.FlailCatch, Sfx.FlailRupture, Sfx.AmmoKnife, Sfx.AmmoStab, Sfx.AmmoSpin, Sfx.PistolWhipSwing, Sfx.HalberdSweep, Sfx.HalberdChop,
            Sfx.HalberdWheel, Sfx.HalberdDrag, Sfx.HalberdRend, Sfx.BulwarkSwing, Sfx.BulwarkSlam, Sfx.BulwarkThrow, Sfx.BulwarkRepulse,
            Sfx.BulwarkBrace, Sfx.VowCut, Sfx.VowThrust, Sfx.VowBash, Sfx.VowSpin, Sfx.VowCleave, Sfx.VowCharge, Sfx.VowSlam, Sfx.VowGuard, Sfx.VowStep,
            Sfx.DancingBladeCut, Sfx.DancingBladeCross, Sfx.BearClaw, Sfx.BearMaul };

        /// A whoosh: noise swept from f0 to f1 (lp: brighter when higher), swelling in over `attack`.
        float[] MwWhoosh(float dur, float f0, float f1, float vol, float lp, float attack = 0.03f, float decay = 1.8f) =>
            Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.85f, lowpass: lp, attack: attack, decay: decay);

        /// A short tick of metal (a chain link, a gun's rattle).
        float[] MwTick(float f, float vol) => Tone(0.018f, Osc.Square, f, f * 0.85f, vol, lowpass: 0.5f, decay: 3f);

        /// n ticks `gap` apart from `at`, wandering in pitch: a chain's links running through.
        float[] MwChain(int n, float at, float gap, float f, float vol)
        {
            var parts = new float[n][];
            for (int k = 0; k < n; k++)
                parts[k] = Delay(MwTick(f * (1f + 0.12f * ((k * 7) % 5 - 2) / 2f), vol * (1f - 0.5f * k / n)), at + gap * k);
            return Mix(parts);
        }

        /// A deep, soft knock (a heartbeat, a body of wood or iron landing).
        float[] MwThump(float dur, float f0, float f1, float vol) => Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.15f, lowpass: 0.18f, attack: 0.002f, decay: 2.5f);

        /// A hollow wooden knock.
        float[] MwWood(float f, float vol) => Tone(0.06f, Osc.Triangle, f, f * 0.9f, vol, noise: 0.1f, lowpass: 0.55f, decay: 3.2f);

        /// A heartbeat, lub-dub, from `at`.
        float[] MwBeat(float at, float vol) => Mix(Delay(MwThump(0.09f, 75f, 50f, vol), at), Delay(MwThump(0.08f, 68f, 45f, vol * 0.7f), at + 0.13f));

        void BuildMeleeWeapons()
        {
            const Osc S = Osc.Sine, Q = Osc.Square, T = Osc.Triangle, W = Osc.Saw;

            // A heavy move throwing something up in the air (Core/Launch.cs): a thump off the floor, and air rushing up after it.
            Set(Sfx.EnemyLaunch, Takes(2, () => Finish(Mix(
                MwThump(0.18f, 150f, 55f, 0.55f),
                Delay(MwWhoosh(0.34f, 160f, 1100f, 0.36f, 0.42f, attack: 0.05f, decay: 1.5f), 0.02f),
                Delay(Tone(0.3f, S, 240f, 760f, 0.12f, attack: 0.03f, decay: 1.7f), 0.03f)), 0.5f)), 0.08f);

            // ---- Warhammer: iron, slow and heavy.
            Set(Sfx.HammerSwing, Takes(2, () => Finish(Mix(
                MwWhoosh(0.32f, 170f, 90f, 0.3f, 0.2f, attack: 0.07f, decay: 1.5f),
                Tone(0.3f, T, 105f, 75f, 0.08f, lowpass: 0.3f, attack: 0.06f, decay: 1.6f),
                Tone(0.25f, S, 420f, 260f, 0.05f, noise: 1f, lowpass: 0.3f, attack: 0.08f, decay: 1.5f)), 0.5f)), 0.08f);
            Set(Sfx.HammerMill, Finish(Mix(
                Tremolo(MwWhoosh(0.6f, 140f, 280f, 0.3f, 0.18f, attack: 0.18f, decay: 1.2f), 5.5f, 0.55f),
                Tone(0.6f, T, 70f, 95f, 0.08f, lowpass: 0.25f, attack: 0.15f, decay: 1.4f)), 0.55f), 0.1f);
            Set(Sfx.HammerSlam, Finish(Room(Mix(
                MwThump(0.32f, 85f, 38f, 0.6f),  // (it plays as the Slam lands)
                Tone(0.04f, S, 1800f, 600f, 0.12f, noise: 1f, lowpass: 0.6f, decay: 3f),
                Partials(0.5f, 610f, 0.06f, new[] { 1f, 2.41f, 3.93f }, new[] { 1f, 0.5f, 0.25f }, new[] { 1f, 0.5f, 0.3f }, 0.002f)), 0.2f), 0.6f), 0.1f);

            // ---- Quarterstaff: a long whippy wooden staff, a healer's.
            Set(Sfx.QuarterstaffSwipe, Takes(2, () => Finish(Mix(
                MwWhoosh(0.2f, 330f, 720f, 0.2f, 0.5f, attack: 0.05f, decay: 1.6f),
                Tone(0.18f, S, 900f, 1400f, 0.04f, noise: 1f, lowpass: 0.6f, attack: 0.08f, decay: 2f),
                Delay(MwWood(420f, 0.05f), 0.1f)), 0.38f)), 0.06f);
            // the Lantern Slam: a heavy downward rush, the iron-shod staff cracking the floor, and the lantern's bell ringing out
            Set(Sfx.QuarterstaffSlam, Finish(Room(Mix(
                MwWhoosh(0.14f, 420f, 150f, 0.2f, 0.4f, attack: 0.08f, decay: 1.3f),
                Delay(MwThump(0.36f, 90f, 36f, 0.65f), 0.1f),
                Delay(Tone(0.06f, S, 1600f, 500f, 0.14f, noise: 1f, lowpass: 0.55f, decay: 2.6f), 0.1f),
                Delay(MwWood(300f, 0.1f), 0.1f),
                Delay(Partials(0.9f, 880f, 0.05f, new[] { 1f, 1.5f, 2.01f, 3f }, new[] { 1f, 0.6f, 0.4f, 0.2f }, new[] { 1f, 0.7f, 0.5f, 0.3f }, 0.002f), 0.11f)), 0.25f), 0.6f), 0.1f);
            // Halo: a long rising whoosh round, a clear ringing tone climbing with it, and the circle closing in a bright chord (0.5 s)
            Set(Sfx.QuarterstaffHalo, Finish(Room(Mix(
                Delay(MwWhoosh(0.42f, 260f, 900f, 0.3f, 0.55f, attack: 0.12f, decay: 1f), 0.1f),
                Delay(Tone(0.4f, S, 440f, 880f, 0.035f, attack: 0.1f, decay: 0.8f), 0.12f),
                Delay(Tone(0.16f, S, 190f, 80f, 0.2f, noise: 0.2f, lowpass: 0.25f, decay: 2.4f), 0.5f),
                Delay(Partials(0.8f, 659f, 0.05f, new[] { 1f, 1.5f, 2f, 3f }, new[] { 1f, 0.7f, 0.5f, 0.2f }, new[] { 1f, 0.8f, 0.6f, 0.3f }, 0.002f), 0.5f)), 0.25f), 0.5f), 0.1f);
            // Gathering Light: the lantern catches (0.3 s), a warm chord that swells and climbs as it fills, then all of it let go at 1.5 s: a deep thump, a rush and the chord struck
            Set(Sfx.QuarterstaffGather, Finish(Room(Mix(
                Tone(0.25f, S, 300f, 900f, 0.05f, noise: 0.6f, lowpass: 0.5f, attack: 0.15f, decay: 1.4f),
                Delay(Bell(0.7f, 1320f, 0.04f), 0.26f),
                Delay(Tremolo(Mix(
                    Tone(1.2f, S, 220f, 330f, 0.09f, attack: 0.5f, decay: 0.3f),
                    Tone(1.2f, S, 330f, 495f, 0.06f, attack: 0.6f, decay: 0.3f),
                    Tone(1.2f, T, 440f, 660f, 0.035f, lowpass: 0.4f, attack: 0.7f, decay: 0.3f),
                    Tone(1.2f, S, 900f, 2400f, 0.05f, noise: 0.8f, lowpass: 0.4f, attack: 0.9f, decay: 0.3f)), 11f, 0.3f), 0.3f),
                Delay(Tone(0.34f, S, 120f, 42f, 0.36f, noise: 0.15f, lowpass: 0.22f, decay: 2f), 1.5f),
                Delay(Tone(0.5f, S, 2800f, 700f, 0.11f, noise: 0.9f, lowpass: 0.7f, attack: 0.004f, decay: 1.7f), 1.5f),
                Delay(Partials(1.1f, 659f, 0.07f, new[] { 1f, 1.5f, 2f, 3f }, new[] { 1f, 0.7f, 0.5f, 0.25f }, new[] { 1f, 0.8f, 0.6f, 0.35f }, 0.002f), 1.505f)), 0.3f), 0.62f), 0.1f);

            // ---- Rapier: a thin, light fencing blade.
            Set(Sfx.RapierThrust, Takes(3, () => Finish(Mix(
                MwWhoosh(0.07f, 1300f, 3200f, 0.15f, 0.8f, attack: 0.003f, decay: 2.5f),
                Delay(Tone(0.12f, S, 3900f, 3800f, 0.025f, decay: 3f), 0.03f)), 0.32f)), 0.04f);
            Set(Sfx.RapierGuard, Finish(Mix(
                Tone(0.22f, S, 1800f, 3600f, 0.12f, noise: 0.95f, lowpass: 0.7f, attack: 0.08f, decay: 1.2f),
                Delay(Bell(0.4f, 2600f, 0.03f), 0.16f)), 0.35f), 0.1f);
            Set(Sfx.RapierParry, Finish(Mix(
                Tone(0.03f, Q, 3300f, 2900f, 0.06f, lowpass: 0.7f, decay: 3f),
                Bell(0.28f, 3100f, 0.05f)), 0.36f), 0.05f);
            Set(Sfx.RapierFlourish, Takes(3, () => Finish(Mix(
                MwWhoosh(0.14f, 700f, 2300f, 0.15f, 0.7f, attack: 0.02f, decay: 1.8f),
                Delay(Tone(0.1f, S, 3400f, 3300f, 0.02f, decay: 3f), 0.07f)), 0.34f)), 0.04f);

            // ---- Kusarigama: a sickle on a chain with an iron weight.
            Set(Sfx.KusariCut, Takes(2, () => Finish(Mix(
                MwWhoosh(0.11f, 900f, 2000f, 0.15f, 0.65f, attack: 0.01f, decay: 2f),
                MwChain(3, 0.02f, 0.03f, 2300f, 0.03f)), 0.32f)), 0.05f);
            Set(Sfx.KusariThrow, Finish(Mix(
                MwWhoosh(0.22f, 400f, 1200f, 0.16f, 0.5f, attack: 0.01f, decay: 1.6f),
                MwChain(8, 0.01f, 0.025f, 2400f, 0.05f)), 0.4f), 0.06f);
            Set(Sfx.KusariSlam, Finish(Mix(
                Tremolo(MwWhoosh(0.35f, 350f, 700f, 0.2f, 0.4f, attack: 0.1f, decay: 1.2f), 9f, 0.75f),
                MwChain(6, 0.03f, 0.055f, 2100f, 0.035f)), 0.38f), 0.08f);
            Set(Sfx.KusariSnap, Finish(Mix(
                MwThump(0.18f, 130f, 60f, 0.5f),
                MwChain(5, 0.0f, 0.02f, 2600f, 0.06f),
                Tone(0.15f, S, 700f, 300f, 0.1f, noise: 1f, lowpass: 0.3f, decay: 2f)), 0.48f), 0.06f);

            // ---- Bo Staff: hollow bamboo, quick.
            Set(Sfx.BoStaffSlash, Takes(2, () => Finish(Mix(
                MwWhoosh(0.16f, 420f, 850f, 0.17f, 0.5f, attack: 0.03f, decay: 1.8f),
                Tone(0.15f, T, 240f, 200f, 0.05f, lowpass: 0.4f, attack: 0.03f, decay: 2f)), 0.34f)), 0.05f);
            Set(Sfx.BoStaffJab, Finish(Mix(
                MwWhoosh(0.07f, 600f, 1400f, 0.15f, 0.55f, attack: 0.004f, decay: 2.2f),
                Delay(MwWood(880f, 0.12f), 0.04f)), 0.36f), 0.05f);
            Set(Sfx.BoStaffSpin, Finish(Mix(
                Tremolo(MwWhoosh(0.32f, 300f, 650f, 0.2f, 0.45f, attack: 0.05f, decay: 1.3f), 14f, 0.7f),
                Delay(MwWood(700f, 0.04f), 0.25f)), 0.44f), 0.06f);
            Set(Sfx.BoStaffShove, Finish(Mix(
                MwWhoosh(0.22f, 260f, 120f, 0.25f, 0.25f, attack: 0.02f, decay: 1.8f),
                Delay(MwWood(330f, 0.1f), 0.05f),
                Delay(MwThump(0.12f, 150f, 90f, 0.2f), 0.05f)), 0.5f), 0.08f);

            // ---- Fuma Shuriken: a big steel star.
            Set(Sfx.FumaThrow, Finish(Mix(
                Tremolo(MwWhoosh(0.36f, 900f, 600f, 0.15f, 0.5f, attack: 0.02f, decay: 1.5f), 22f, 0.8f),
                Tone(0.34f, W, 1300f, 1100f, 0.02f, lowpass: 0.2f, attack: 0.02f, decay: 1.5f)), 0.36f), 0.06f);
            Set(Sfx.FumaLash, Takes(2, () => Finish(Mix(
                Tremolo(MwWhoosh(0.14f, 1200f, 2100f, 0.14f, 0.6f, attack: 0.01f, decay: 1.8f), 30f, 0.6f),
                Delay(Tone(0.08f, S, 2800f, 2700f, 0.015f, decay: 3f), 0.05f)), 0.3f)), 0.05f);
            Set(Sfx.FumaCyclone, Finish(Mix(
                Tremolo(MwWhoosh(0.45f, 500f, 1100f, 0.2f, 0.45f, attack: 0.08f, decay: 1.3f), 18f, 0.7f),
                Delay(Bell(0.4f, 1900f, 0.03f), 0.1f)), 0.5f), 0.08f);
            Set(Sfx.FumaCatch, Finish(Mix(
                Tone(0.03f, Q, 2400f, 2000f, 0.08f, lowpass: 0.5f, decay: 3f),
                Bell(0.35f, 1500f, 0.05f),
                MwWhoosh(0.15f, 800f, 1500f, 0.08f, 0.6f, attack: 0.02f)), 0.38f), 0.06f);

            // ---- Twin Tessen: iron-ribbed paper fans.
            Set(Sfx.TessenFlick, Takes(2, () => Finish(Mix(
                MwWhoosh(0.13f, 800f, 1600f, 0.12f, 0.6f, attack: 0.02f, decay: 1.8f),
                Delay(Tone(0.025f, S, 1500f, 900f, 0.1f, noise: 1f, lowpass: 0.8f, decay: 3f), 0.02f),
                Delay(Tone(0.02f, S, 1300f, 800f, 0.06f, noise: 1f, lowpass: 0.8f, decay: 3f), 0.06f)), 0.3f)), 0.05f);
            Set(Sfx.TessenScissor, Finish(Mix(
                MwWhoosh(0.12f, 900f, 1800f, 0.12f, 0.6f, attack: 0.02f),
                Delay(Tone(0.04f, S, 3000f, 1800f, 0.1f, noise: 1f, lowpass: 0.9f, decay: 3f), 0.06f),
                Delay(Tone(0.04f, S, 2600f, 1500f, 0.1f, noise: 1f, lowpass: 0.9f, decay: 3f), 0.1f),
                Delay(Tone(0.03f, Q, 2900f, 2700f, 0.03f, lowpass: 0.6f, decay: 3f), 0.1f)), 0.38f), 0.06f);
            Set(Sfx.TessenBloom, Finish(Mix(
                Tremolo(Tone(0.12f, S, 1200f, 1600f, 0.15f, noise: 1f, lowpass: 0.7f, attack: 0.005f, decay: 2f), 45f, 0.9f),
                Delay(MwWhoosh(0.3f, 500f, 1300f, 0.17f, 0.45f, attack: 0.04f, decay: 1.5f), 0.06f)), 0.44f), 0.08f);
            Set(Sfx.TessenGust, Finish(Mix(
                Reverse(Tone(0.18f, S, 300f, 700f, 0.08f, noise: 1f, lowpass: 0.3f, decay: 1.2f)),
                Delay(MwWhoosh(0.6f, 300f, 900f, 0.3f, 0.3f, attack: 0.04f, decay: 1.3f), 0.15f),
                Delay(Tremolo(Tone(0.4f, S, 1000f, 1400f, 0.06f, noise: 1f, lowpass: 0.6f, attack: 0.02f, decay: 1.6f), 32f, 0.8f), 0.17f)), 0.6f), 0.15f);

            // ---- Wind Clash: waves of air.
            Set(Sfx.WindPalm, Takes(2, () => Finish(Mix(
                Tone(0.16f, S, 900f, 320f, 0.2f, noise: 1f, lowpass: 0.45f, attack: 0.004f, decay: 2f),
                MwThump(0.1f, 150f, 80f, 0.35f)), 0.36f)), 0.05f);
            Set(Sfx.WindPull, Finish(Reverse(Mix(
                Tone(0.3f, S, 300f, 900f, 0.2f, noise: 1f, lowpass: 0.35f, attack: 0.01f, decay: 1.5f),
                Tone(0.24f, S, 900f, 1700f, 0.06f, noise: 1f, lowpass: 0.7f, attack: 0.02f, decay: 1.6f))), 0.36f), 0.08f);
            Set(Sfx.WindClap, Finish(Mix(
                Tone(0.05f, S, 3200f, 900f, 0.4f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 2.5f),
                MwThump(0.3f, 130f, 38f, 0.8f),
                Delay(Tone(0.5f, S, 420f, 110f, 0.28f, noise: 1f, lowpass: 0.25f, attack: 0.005f, decay: 1.7f), 0.02f)), 0.6f), 0.12f);
            Set(Sfx.WindCrescent, Takes(2, () => Finish(Mix(
                Tone(0.3f, S, 520f, 240f, 0.22f, noise: 1f, lowpass: 0.35f, attack: 0.05f, decay: 1.4f),
                Tone(0.25f, S, 1400f, 700f, 0.05f, noise: 1f, lowpass: 0.7f, attack: 0.07f, decay: 1.6f)), 0.38f)), 0.06f);
            Set(Sfx.WindLance, Finish(Mix(
                Tone(0.28f, S, 800f, 2400f, 0.2f, noise: 1f, lowpass: 0.7f, attack: 0.01f, decay: 1.6f),
                Tone(0.25f, S, 150f, 100f, 0.15f, noise: 0.5f, lowpass: 0.1f, attack: 0.01f, decay: 1.8f)), 0.45f), 0.08f);
            Set(Sfx.WindRing, Finish(Mix(
                Tone(0.4f, S, 220f, 60f, 0.35f, noise: 0.9f, lowpass: 0.15f, attack: 0.005f, decay: 1.8f),
                Tone(0.32f, S, 1300f, 400f, 0.12f, noise: 1f, lowpass: 0.5f, attack: 0.01f, decay: 1.6f)), 0.5f), 0.08f);
            Set(Sfx.WindTempest, Finish(Tremolo(Mix(
                Reverse(Tone(0.35f, S, 200f, 600f, 0.15f, noise: 1f, lowpass: 0.25f, decay: 1.5f)),
                Delay(Tone(0.7f, S, 500f, 200f, 0.3f, noise: 1f, lowpass: 0.3f, attack: 0.03f, decay: 1.3f), 0.3f),
                Delay(Tone(0.6f, S, 90f, 60f, 0.15f, noise: 0.6f, lowpass: 0.08f, decay: 1.3f), 0.3f)), 7f, 0.35f), 0.55f), 0.15f);

            // ---- Engineer: the robot fist and the energy blade.
            Set(Sfx.IronFistPunch, Finish(Mix(
                Tone(0.12f, Q, 280f, 620f, 0.06f, lowpass: 0.15f, attack: 0.01f, decay: 1.2f),
                Delay(MwThump(0.16f, 120f, 55f, 0.5f), 0.08f),
                Delay(Tone(0.03f, Q, 1700f, 1300f, 0.1f, lowpass: 0.5f, decay: 3f), 0.08f),
                Delay(Tone(0.08f, S, 2000f, 800f, 0.08f, noise: 1f, lowpass: 0.5f, decay: 3f), 0.08f)), 0.5f), 0.1f);
            Set(Sfx.VectorBladeSlash, Takes(2, () => Finish(Mix(
                Tremolo(Tone(0.18f, W, 180f, 420f, 0.18f, lowpass: 0.15f, attack: 0.01f, decay: 1.6f), 60f, 0.5f),
                MwWhoosh(0.12f, 1500f, 3000f, 0.08f, 0.8f, attack: 0.01f, decay: 2f),
                Tone(0.15f, S, 2200f, 1800f, 0.03f, attack: 0.01f, decay: 2.5f)), 0.34f)), 0.05f);

            // ---- Heart Flail: flesh on a chain, a heartbeat in it.
            Set(Sfx.FlailSwing, Finish(Mix(
                MwWhoosh(0.28f, 220f, 480f, 0.22f, 0.3f, attack: 0.05f, decay: 1.6f),
                Tone(0.22f, S, 300f, 180f, 0.06f, noise: 1f, lowpass: 0.1f, attack: 0.05f, decay: 2f),
                MwBeat(0.12f, 0.35f)), 0.5f), 0.08f);
            Set(Sfx.FlailSpin, Finish(Mix(
                Tremolo(MwWhoosh(0.32f, 250f, 420f, 0.18f, 0.3f, attack: 0.04f, decay: 1.4f), 11f, 0.7f),
                Tremolo(Tone(0.3f, Q, 90f, 80f, 0.05f, lowpass: 0.06f, attack: 0.04f, decay: 1.5f), 17f, 0.8f)), 0.38f), 0.08f);
            Set(Sfx.FlailThrow, Finish(Mix(
                MwWhoosh(0.2f, 300f, 900f, 0.2f, 0.45f, attack: 0.02f, decay: 1.6f),
                Tone(0.2f, S, 200f, 120f, 0.12f, noise: 1f, lowpass: 0.08f, attack: 0.01f, decay: 2f),
                MwBeat(0.04f, 0.3f)), 0.42f), 0.08f);
            Set(Sfx.FlailReel, Finish(Mix(
                Reverse(MwWhoosh(0.25f, 300f, 700f, 0.15f, 0.4f, decay: 1.6f)),
                Tremolo(Tone(0.3f, W, 140f, 110f, 0.05f, lowpass: 0.12f, attack: 0.03f, decay: 1.3f), 23f, 0.85f),
                MwChain(5, 0.05f, 0.04f, 1600f, 0.025f)), 0.4f), 0.08f);
            Set(Sfx.FlailSmash, Finish(Mix(
                MwThump(0.42f, 95f, 32f, 0.75f),
                Tone(0.28f, S, 240f, 70f, 0.16f, noise: 1f, lowpass: 0.12f, attack: 0.002f, decay: 2.2f),
                Crackle(0.22f, 9),
                Delay(MwChain(4, 0.045f, 0.03f, 1300f, 0.025f), 0.04f),
                Delay(MwBeat(0.05f, 0.3f), 0.1f)), 0.62f), 0.06f);
            Set(Sfx.FlailCatch, Finish(Mix(
                MwChain(7, 0.035f, 0.05f, 1900f, 0.03f),
                Tone(0.12f, S, 420f, 160f, 0.1f, noise: 1f, lowpass: 0.2f, attack: 0.002f, decay: 2.6f),
                Delay(MwThump(0.14f, 130f, 60f, 0.3f), 0.05f)), 0.46f), 0.06f);
            Set(Sfx.FlailRupture, Finish(Mix(
                MwBeat(0.02f, 0.5f),
                Delay(MwThump(0.4f, 120f, 34f, 0.7f), 0.05f),
                Delay(Tone(0.45f, S, 700f, 90f, 0.24f, noise: 1f, lowpass: 0.16f, attack: 0.004f, decay: 1.7f), 0.05f),
                Delay(Crackle(0.3f, 12), 0.1f)), 0.62f), 0.05f);

            // ---- Out of Ammo's knife and the rifles' spin; the Pistol Whip.
            Set(Sfx.AmmoKnife, Takes(3, () => Finish(Mix(
                MwWhoosh(0.08f, 1600f, 3500f, 0.12f, 0.85f, attack: 0.005f, decay: 2.5f),
                Delay(Tone(0.06f, S, 4200f, 4100f, 0.01f, decay: 3f), 0.03f)), 0.26f)), 0.04f);
            Set(Sfx.AmmoStab, Finish(Mix(
                MwWhoosh(0.09f, 900f, 2600f, 0.14f, 0.7f, attack: 0.004f, decay: 2.2f),
                Delay(Tone(0.03f, Q, 2000f, 1700f, 0.04f, lowpass: 0.5f, decay: 3f), 0.05f)), 0.32f), 0.04f);
            Set(Sfx.AmmoSpin, Finish(Mix(
                Tremolo(MwWhoosh(0.4f, 280f, 600f, 0.22f, 0.4f, attack: 0.04f, decay: 1.3f), 10f, 0.7f),
                MwChain(6, 0.02f, 0.06f, 1500f, 0.04f)), 0.48f), 0.1f);
            Set(Sfx.PistolWhipSwing, Finish(Mix(
                MwWhoosh(0.18f, 400f, 1000f, 0.2f, 0.45f, attack: 0.02f, decay: 1.7f),
                MwChain(3, 0.0f, 0.03f, 1900f, 0.05f),
                Delay(Tone(0.02f, Q, 2500f, 2300f, 0.06f, lowpass: 0.7f, decay: 3f), 0.13f)), 0.44f), 0.08f);

            // ---- Halberd: a long polearm, an axe head and a spike.
            Set(Sfx.HalberdSweep, Takes(2, () => Finish(Mix(
                MwWhoosh(0.36f, 200f, 420f, 0.25f, 0.3f, attack: 0.08f, decay: 1.4f),
                Tone(0.32f, S, 1600f, 2400f, 0.04f, noise: 1f, lowpass: 0.7f, attack: 0.1f, decay: 1.8f)), 0.48f)), 0.08f);
            Set(Sfx.HalberdChop, Finish(Mix(
                Reverse(MwWhoosh(0.16f, 300f, 700f, 0.15f, 0.4f, decay: 1.5f)),
                Delay(MwWhoosh(0.1f, 600f, 200f, 0.2f, 0.4f, attack: 0.01f, decay: 2f), 0.15f),
                Delay(MwThump(0.22f, 110f, 45f, 0.5f), 0.2f),
                Delay(Tone(0.05f, S, 2200f, 900f, 0.12f, noise: 1f, lowpass: 0.7f, decay: 3f), 0.2f)), 0.55f), 0.08f);
            Set(Sfx.HalberdWheel, Finish(Mix(
                Tremolo(MwWhoosh(0.55f, 180f, 380f, 0.28f, 0.28f, attack: 0.12f, decay: 1.3f), 4.5f, 0.6f),
                Tone(0.5f, S, 1500f, 2200f, 0.04f, noise: 1f, lowpass: 0.6f, attack: 0.15f, decay: 1.5f)), 0.52f), 0.1f);
            Set(Sfx.HalberdDrag, Takes(2, () => Finish(Mix(
                Tremolo(Tone(0.26f, S, 900f, 700f, 0.1f, noise: 1f, lowpass: 0.35f, attack: 0.03f, decay: 1.6f), 32f, 0.6f),
                Crackle(0.22f, 5),
                Tone(0.2f, W, 120f, 100f, 0.05f, lowpass: 0.12f, attack: 0.04f, decay: 1.8f)), 0.32f)), 0.06f);
            Set(Sfx.HalberdRend, Finish(Room(Mix(
                Tremolo(Tone(0.45f, S, 160f, 60f, 0.2f, noise: 1f, lowpass: 0.2f, attack: 0.04f, decay: 1.2f), 18f, 0.5f),
                MwThump(0.3f, 90f, 38f, 0.55f),
                Delay(Tone(0.06f, S, 2400f, 800f, 0.12f, noise: 1f, lowpass: 0.7f, decay: 3f), 0.03f),
                Delay(Crackle(0.4f, 10), 0.06f)), 0.2f), 0.6f), 0.12f);

            // ---- Bulwark Barrier: a kite shield, broad and flat.
            Set(Sfx.BulwarkSwing, Takes(2, () => Finish(Mix(
                Tone(0.24f, S, 160f, 260f, 0.3f, noise: 0.7f, lowpass: 0.16f, attack: 0.05f, decay: 1.5f),
                MwWhoosh(0.2f, 500f, 900f, 0.08f, 0.4f, attack: 0.05f, decay: 1.6f),
                Delay(Bell(0.25f, 880f, 0.012f), 0.08f)), 0.46f)), 0.08f);
            Set(Sfx.BulwarkSlam, Finish(Room(Mix(
                MwThump(0.3f, 110f, 42f, 0.6f),
                Tone(0.06f, S, 1200f, 400f, 0.12f, noise: 1f, lowpass: 0.5f, decay: 3f),
                Partials(0.45f, 440f, 0.05f, new[] { 1f, 1.52f, 2.73f }, new[] { 1f, 0.6f, 0.3f }, new[] { 1f, 0.6f, 0.35f }, 0.002f)), 0.18f), 0.6f), 0.08f);
            Set(Sfx.BulwarkThrow, Finish(Mix(
                Tremolo(Tone(0.6f, S, 240f, 380f, 0.25f, noise: 0.8f, lowpass: 0.2f, attack: 0.04f, decay: 1.2f), 12f, 0.8f),
                Tone(0.6f, S, 880f, 900f, 0.02f, attack: 0.04f, decay: 1.4f)), 0.46f), 0.1f);
            Set(Sfx.BulwarkRepulse, Finish(Room(Mix(
                MwThump(0.4f, 130f, 34f, 0.6f),
                MwWhoosh(0.45f, 900f, 160f, 0.3f, 0.35f, attack: 0.004f, decay: 1.8f),
                Partials(0.6f, 330f, 0.06f, new[] { 1f, 1.5f, 2.4f }, new[] { 1f, 0.6f, 0.3f }, new[] { 1f, 0.7f, 0.4f }, 0.002f),
                Delay(Tone(0.4f, T, 90f, 60f, 0.1f, lowpass: 0.3f, decay: 1.6f), 0.05f)), 0.22f), 0.62f), 0.1f);
            Set(Sfx.BulwarkBrace, Finish(Mix(
                Tone(0.12f, S, 400f, 220f, 0.15f, noise: 0.8f, lowpass: 0.25f, attack: 0.02f, decay: 2f),
                Delay(MwThump(0.12f, 160f, 90f, 0.25f), 0.08f),
                Delay(Tone(0.35f, T, 110f, 110f, 0.05f, lowpass: 0.3f, attack: 0.05f, decay: 1.5f), 0.08f)), 0.42f), 0.1f);
            Set(Sfx.BulwarkSoak, Takes(2, () => Finish(Mix(
                MwThump(0.14f, 180f, 100f, 0.35f),
                Tone(0.25f, S, 220f, 330f, 0.06f, attack: 0.02f, decay: 2f)), 0.36f)), 0.06f);
            Set(Sfx.BulwarkFull, Finish(Room(Mix(
                Reverse(Tone(0.3f, T, 220f, 220f, 0.08f, lowpass: 0.3f, decay: 2f)),
                Delay(Partials(0.8f, 220f, 0.1f, new[] { 1f, 1.5f, 2f, 3f }, new[] { 1f, 0.6f, 0.5f, 0.25f }, new[] { 1f, 0.8f, 0.6f, 0.4f }, 0.005f), 0.28f)), 0.2f), 0.55f), 0.2f);

            // ---- Vowguard: a holy sword and shield, steel with a soft bell over it.
            const float VowRing = 1320f;
            Set(Sfx.VowCut, Takes(2, () => Finish(Mix(
                MwWhoosh(0.16f, 700f, 1800f, 0.16f, 0.6f, attack: 0.02f, decay: 1.8f),
                Delay(Bell(0.35f, VowRing, 0.02f), 0.06f)), 0.38f)), 0.05f);
            Set(Sfx.VowThrust, Finish(Mix(
                MwWhoosh(0.1f, 600f, 2200f, 0.16f, 0.7f, attack: 0.005f, decay: 2.2f),
                Delay(Bell(0.3f, VowRing * 1.5f, 0.02f), 0.05f)), 0.36f), 0.05f);
            Set(Sfx.VowBash, Finish(Mix(
                Tone(0.2f, S, 180f, 280f, 0.25f, noise: 0.7f, lowpass: 0.18f, attack: 0.03f, decay: 1.6f),
                Delay(MwThump(0.12f, 140f, 80f, 0.3f), 0.1f),
                Delay(Bell(0.3f, VowRing * 0.5f, 0.02f), 0.1f)), 0.46f), 0.07f);
            Set(Sfx.VowSpin, Finish(Mix(
                Tremolo(MwWhoosh(0.38f, 500f, 1100f, 0.2f, 0.5f, attack: 0.05f, decay: 1.3f), 10f, 0.6f),
                Delay(Bell(0.5f, VowRing, 0.03f), 0.2f)), 0.46f), 0.08f);
            Set(Sfx.VowCleave, Finish(Room(Mix(
                Reverse(MwWhoosh(0.25f, 400f, 900f, 0.1f, 0.4f, decay: 1.2f)),
                Delay(MwWhoosh(0.15f, 1000f, 300f, 0.22f, 0.5f, attack: 0.01f, decay: 2f), 0.22f),
                Delay(MwThump(0.25f, 100f, 45f, 0.4f), 0.28f),
                Delay(Partials(0.7f, VowRing * 0.75f, 0.05f, new[] { 1f, 1.5f, 2f }, new[] { 1f, 0.5f, 0.3f }, new[] { 1f, 0.7f, 0.5f }, 0.004f), 0.28f)), 0.2f), 0.6f), 0.12f);
            Set(Sfx.VowCharge, Finish(Mix(
                MwWhoosh(0.4f, 200f, 500f, 0.3f, 0.3f, attack: 0.02f, decay: 1.5f),
                Tone(0.4f, T, 90f, 120f, 0.1f, lowpass: 0.3f, attack: 0.02f, decay: 1.5f),
                Delay(Bell(0.4f, VowRing * 0.5f, 0.025f), 0.05f)), 0.54f), 0.1f);
            Set(Sfx.VowSlam, Finish(Room(Mix(
                Reverse(MwWhoosh(0.22f, 300f, 700f, 0.08f, 0.35f, decay: 1f)),
                Delay(MwThump(0.35f, 95f, 38f, 0.6f), 0.24f),
                Delay(Tone(0.06f, S, 1500f, 500f, 0.1f, noise: 1f, lowpass: 0.6f, decay: 3f), 0.24f),
                Delay(Partials(0.8f, VowRing * 0.5f, 0.06f, new[] { 1f, 1.5f, 2f, 3f }, new[] { 1f, 0.5f, 0.4f, 0.2f }, new[] { 1f, 0.7f, 0.5f, 0.3f }, 0.004f), 0.25f)), 0.22f), 0.62f), 0.12f);
            Set(Sfx.VowGuard, Finish(Mix(
                Tone(0.14f, S, 380f, 220f, 0.14f, noise: 0.8f, lowpass: 0.25f, attack: 0.02f, decay: 2f),
                Delay(MwThump(0.1f, 170f, 100f, 0.2f), 0.06f),
                Delay(Bell(0.5f, VowRing, 0.03f), 0.07f)), 0.42f), 0.1f);
            Set(Sfx.VowStep, Finish(Mix(
                MwWhoosh(0.16f, 400f, 1000f, 0.16f, 0.5f, attack: 0.01f, decay: 1.8f),
                Delay(Tone(0.05f, S, 200f, 120f, 0.12f, noise: 0.4f, lowpass: 0.2f, decay: 2.5f), 0.1f)), 0.38f), 0.08f);
            Set(Sfx.VowDome, Finish(Room(Mix(
                Reverse(Tone(0.4f, S, VowRing, VowRing, 0.05f, noise: 0.3f, lowpass: 0.5f, decay: 2f)),
                Delay(Partials(1f, VowRing * 0.5f, 0.08f, new[] { 1f, 1.25f, 1.5f, 2f }, new[] { 1f, 0.6f, 0.5f, 0.35f }, new[] { 1f, 0.9f, 0.8f, 0.6f }, 0.01f), 0.36f),
                Delay(MwThump(0.2f, 120f, 60f, 0.25f), 0.36f)), 0.25f), 0.55f), 0.2f);

            // ---- Dancing Blades: floating arcane blades, glassy and detuned.
            Set(Sfx.DancingBladeCut, Takes(3, () => Finish(Mix(
                MwWhoosh(0.1f, 1500f, 3000f, 0.1f, 0.8f, attack: 0.01f, decay: 2f),
                Tone(0.18f, S, 2100f, 2400f, 0.035f, attack: 0.01f, decay: 2f),
                Tone(0.18f, S, 2130f, 2440f, 0.035f, attack: 0.01f, decay: 2f)), 0.24f)), 0.04f);
            Set(Sfx.DancingBladeCross, Finish(Mix(
                MwWhoosh(0.18f, 900f, 2600f, 0.14f, 0.7f, attack: 0.02f, decay: 1.8f),
                Delay(Tone(0.3f, S, 1760f, 2100f, 0.04f, attack: 0.01f, decay: 2f), 0.03f),
                Delay(Tone(0.3f, S, 2217f, 2640f, 0.035f, attack: 0.01f, decay: 2f), 0.06f),
                Delay(Tone(0.3f, S, 2637f, 3140f, 0.03f, attack: 0.01f, decay: 2f), 0.09f)), 0.34f), 0.06f);

            // ---- Bear Totem: a ragged rake of claws, a growl under it.
            Set(Sfx.BearClaw, Takes(2, () => Finish(Mix(
                Tremolo(MwWhoosh(0.16f, 600f, 1500f, 0.18f, 0.55f, attack: 0.01f, decay: 1.8f), 55f, 0.7f),
                Crackle(0.12f, 6),
                Tremolo(Tone(0.18f, W, 95f, 75f, 0.07f, lowpass: 0.1f, attack: 0.02f, decay: 1.8f), 28f, 0.6f)), 0.36f)), 0.06f);
            Set(Sfx.BearMaul, Takes(2, () => Finish(Mix(
                Tone(0.34f, S, 92f, 38f, 0.3f, attack: 0.002f, decay: 2.4f),
                Tremolo(MwWhoosh(0.14f, 420f, 1100f, 0.16f, 0.5f, attack: 0.004f, decay: 2f), 48f, 0.6f),
                Crackle(0.22f, 11),
                Tremolo(Tone(0.4f, W, 82f, 58f, 0.12f, lowpass: 0.12f, attack: 0.03f, decay: 1.5f), 24f, 0.7f)), 0.5f)), 0.06f);

            Jitter(0.06f, Sfx.HammerSwing, Sfx.HammerMill, Sfx.HammerSlam, Sfx.HalberdSweep, Sfx.HalberdChop, Sfx.HalberdWheel, Sfx.HalberdRend,
                Sfx.BulwarkSwing, Sfx.BulwarkSlam, Sfx.BulwarkRepulse, Sfx.BulwarkFull, Sfx.VowCleave, Sfx.VowSlam, Sfx.VowDome, Sfx.VowGuard, Sfx.WindTempest,
                Sfx.TessenGust, Sfx.FlailSwing, Sfx.FlailSmash);
        }
    }
}
