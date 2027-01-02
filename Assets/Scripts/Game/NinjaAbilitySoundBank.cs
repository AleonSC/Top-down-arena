using System;

namespace Arena
{
    /// The Ninja's ability and ultimate sounds (Docs/AbilitySounds.md): abilities that used only shared cues, borrowed
    /// another weapon's or ability's, or had none. All on the Effects volume. Render: `Tools/SoundCheck/render.sh <id prefix>`.
    ///   Tank    ShadowCloneSeal, SmokeBombPop, BambooGroveBurst/Block, ThousandClonesCast, SpiritAvatarRise/Cleave/Release,
    ///           ShadowGongDrop/Strike/Smoke/Cut/Sheathe (Five Shadow Gong)
    ///   Healer  HealingDashMist, SubstitutionLog, SpiritWardSeal/Break, ChakraReservesThread/Refresh, BlossomStormCast/Wind,
    ///           AstralProjectionOut/Swap/Bolt/Return, PressurePointMark/Jab/Seal, CloneMedicsCast/Block/Pop (Shadow Clone Medics)
    ///   DPS     SenbonSeekersReady/Launch, ForbiddenPathShed/Claw/Bite/Gate, HundredCranesCast/Launch/Scatter, OniMaskRoar/Feed/Off
    public partial class SoundBank
    {
        void BuildNinjaAbilities()
        {
            const Osc S = Osc.Sine, Tri = Osc.Triangle, Saw = Osc.Saw;
            Func<float, float, float> R = (a, b) => a + (float)rng.NextDouble() * (b - a);

            // A puff of ninja smoke: a soft crack, a breath of air and a low thump (the kit's shared "poof" grammar).
            Func<float, float, float[]> Puff = (vol, pitch) => Mix(
                Tone(0.03f, S, 2400f * pitch, 900f * pitch, 0.5f * vol, noise: 1f, lowpass: 0.75f, decay: 3.5f),
                Tone(0.32f, S, 500f * pitch, 140f * pitch, 0.45f * vol, noise: 1f, lowpass: 0.18f, attack: 0.01f, decay: 1.6f),
                Tone(0.14f, S, 150f * pitch, 55f * pitch, 0.6f * vol, lowpass: 0.25f, decay: 2.4f));
            // A hand seal: two palms meeting, a dry clap with a short slap of skin.
            Func<float, float[]> Clap = vol => Mix(
                Tone(0.025f, S, 3000f, 1500f, 0.7f * vol, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 4f),
                Tone(0.06f, S, 900f, 500f, 0.35f * vol, noise: 0.8f, lowpass: 0.45f, attack: 0.001f, decay: 3f));
            // Paper fluttering: a few quick tremolo'd rustles (cranes, talismans).
            Func<float, int, float, float[]> Flutter = (dur, count, vol) =>
            {
                var bits = new float[count][];
                for (int k = 0; k < count; k++)
                    bits[k] = Delay(Tremolo(Tone(R(0.06f, 0.12f), S, 2000f, 1500f, vol * R(0.5f, 1f), noise: 1f, lowpass: R(0.35f, 0.6f), attack: 0.01f, decay: 1.5f), R(28f, 45f), 0.8f),
                        R(0f, dur));
                return Mix(bits);
            };

            // ---- Tank ----

            // Shadow Clone: a hand seal, two clones stepping out of smoke either side, a low shadowy hum under it.
            Set(Sfx.ShadowCloneSeal, Finish(Room(Mix(
                Clap(1f),
                Delay(Puff(0.9f, 1f), 0.08f),
                Delay(Puff(0.8f, 1.2f), 0.16f),
                Tremolo(Tone(0.55f, S, 98f, 110f, 0.18f, lowpass: 0.3f, attack: 0.15f, decay: 1.5f), 7f, 0.5f),
                Delay(Bell(0.4f, 1480f, 0.04f), 0.1f)), 0.2f), 0.55f), 0.1f);

            // Smoke Bomb: a pellet cracks on the floor, a pop, and the cloud hisses out and spreads.
            var crack = Crackle(0.5f, 14);
            for (int i = 0; i < crack.Length; i++)
                crack[i] *= 0.08f;
            Set(Sfx.SmokeBombPop, Finish(Room(Mix(
                Tone(0.02f, S, 5000f, 3000f, 0.3f, noise: 1f, lowpass: 0.95f, attack: 0.001f, decay: 4f),        // the pellet cracks
                Tone(0.12f, S, 180f, 60f, 0.7f, noise: 0.2f, lowpass: 0.3f, attack: 0.001f, decay: 2.5f),        // the pop
                Tone(0.9f, S, 1200f, 300f, 0.5f, noise: 1f, lowpass: 0.3f, attack: 0.04f, decay: 1.4f),          // the hiss
                Tone(1.0f, S, 400f, 120f, 0.25f, noise: 1f, lowpass: 0.08f, attack: 0.1f, decay: 1.2f),          // the cloud rolling out
                Delay(crack, 0.03f)), 0.25f), 0.6f), 0.08f);

            // Bamboo Grove: a palm slaps the ground and it cracks open under the wind-up, then six rings of hollow
            // bamboo knock up one after another (lower as they race out), and the leaves rustle.
            var stalks = new float[Game.BgRings][];
            for (int k = 0; k < Game.BgRings; k++)
            {
                float f = 980f - k * 85f, at = Game.BgWindup + k * Game.BgRingGap;
                stalks[k] = Delay(Mix(
                    Tone(0.09f, Tri, f, f * 0.8f, 0.42f, attack: 0.001f, decay: 3.5f),                           // hollow tok
                    Tone(0.05f, S, f * 2.1f, f * 1.7f, 0.12f, attack: 0.001f, decay: 4f),
                    Tone(0.03f, S, 3500f, 2000f, 0.18f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 4f),     // the stalk splitting the floor
                    Tone(0.1f, S, 130f, 70f, 0.3f, lowpass: 0.3f, decay: 2.5f)), at);
            }
            var ground = Crackle(Game.BgWindup, 18);
            for (int i = 0; i < ground.Length; i++)
                ground[i] *= 0.18f;
            Set(Sfx.BambooGroveBurst, Finish(Room(Mix(
                Tone(0.05f, S, 900f, 400f, 0.4f, noise: 0.9f, lowpass: 0.5f, attack: 0.001f, decay: 3f),          // the palm on the ground
                Tone(0.25f, S, 90f, 45f, 0.55f, lowpass: 0.2f, decay: 2f),
                ground,
                Mix(stalks),
                Delay(Tremolo(Tone(0.7f, S, 3000f, 2000f, 0.12f, noise: 1f, lowpass: 0.5f, attack: 0.08f, decay: 1.3f), 18f, 0.6f), Game.BgWindup)), 0.2f), 0.7f), 0.1f);

            // Bamboo Grove's fence stops a shot: a small hollow knock.
            Set(Sfx.BambooGroveBlock, Takes(3, () => Finish(Mix(
                Tone(0.07f, Tri, R(700f, 900f), 560f, 0.4f, attack: 0.001f, decay: 3.5f),
                Tone(0.02f, S, 3000f, 1500f, 0.2f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 4f)), 0.3f)), 0.06f);

            // Thousand Clones: two hand seals, a swell of shadow, then a dozen clones popping out of smoke all round the arena,
            // and a deep boom as the last one lands.
            var poofs = new float[14][];
            for (int k = 0; k < poofs.Length; k++)
                poofs[k] = Delay(Puff(R(0.45f, 0.8f), R(0.8f, 1.5f)), 0.22f + k * 0.055f + R(0f, 0.03f));
            Set(Sfx.ThousandClonesCast, Finish(Room(Mix(
                Clap(1f),
                Delay(Clap(0.9f), 0.11f),
                Reverse(Tone(0.4f, S, 600f, 120f, 0.2f, noise: 1f, lowpass: 0.2f, decay: 1.2f)),
                Tone(1.4f, S, 55f, 48f, 0.3f, lowpass: 0.15f, attack: 0.25f, decay: 1.2f),                      // the shadow's drone
                Mix(poofs),
                Delay(Tone(0.5f, S, 90f, 35f, 0.7f, noise: 0.1f, lowpass: 0.2f, attack: 0.002f, decay: 2.2f), 1.0f),
                Delay(Bell(0.9f, 740f, 0.06f), 1.0f)), 0.3f), 0.8f), 0.3f);

            // Spirit Avatar rises: ink pulls in round you (a long in-rush), a deep drone climbs, and a giant taiko boom as it forms.
            float rise = Game.SpRise;
            Set(Sfx.SpiritAvatarRise, Finish(Room(Mix(
                Reverse(Tone(rise, S, 1400f, 180f, 0.3f, noise: 1f, lowpass: 0.25f, decay: 1.4f)),
                Tone(rise + 0.4f, Saw, 42f, 65f, 0.22f, lowpass: 0.06f, attack: 0.3f, decay: 1f),
                Tremolo(Tone(rise, S, 220f, 330f, 0.08f, lowpass: 0.3f, attack: 0.4f, decay: 0.6f), 6f, 0.5f),
                Delay(Mix(
                    Tone(0.7f, S, 85f, 38f, 0.9f, noise: 0.08f, lowpass: 0.25f, attack: 0.002f, decay: 2.2f),     // the taiko
                    Tone(0.06f, S, 1200f, 500f, 0.3f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                    Tone(0.6f, S, 700f, 200f, 0.2f, noise: 1f, lowpass: 0.15f, attack: 0.01f, decay: 1.5f),       // an ink splash
                    Bell(1.2f, 196f, 0.1f)), rise)), 0.35f), 0.9f), 0.5f);

            // Spirit Avatar's Moon Cleave: a giant brush sweeps through the air and slaps ink across the floor.
            Set(Sfx.SpiritAvatarCleave, Takes(2, () => Finish(Room(Mix(
                Tone(0.32f, S, 220f, 900f, 0.4f, noise: 1f, lowpass: 0.18f, attack: 0.06f, decay: 1.2f),          // the sweep
                Tone(0.28f, S, 900f, 300f, 0.2f, noise: 1f, lowpass: 0.45f, attack: 0.1f, decay: 1.5f),
                Delay(Tone(0.3f, S, 600f, 160f, 0.45f, noise: 1f, lowpass: 0.3f, attack: 0.002f, decay: 2f), 0.14f),  // the ink slap
                Delay(Tone(0.3f, S, 110f * R(0.95f, 1.05f), 45f, 0.65f, lowpass: 0.25f, attack: 0.002f, decay: 2.3f), 0.14f)), 0.25f), 0.8f)), 0.2f);

            // Spirit Avatar released: the giant bursts into ink: a boom, a wide splash raining down, a fading low bell.
            var drops = new float[10][];
            for (int k = 0; k < drops.Length; k++)
                drops[k] = Delay(Tone(0.08f, S, R(250f, 500f), 120f, R(0.1f, 0.2f), noise: 0.7f, lowpass: 0.25f, attack: 0.002f, decay: 2.5f), 0.15f + R(0f, 0.6f));
            Set(Sfx.SpiritAvatarRelease, Finish(Room(Mix(
                Tone(0.8f, S, 75f, 30f, 0.9f, noise: 0.1f, lowpass: 0.2f, attack: 0.002f, decay: 2f),
                Tone(0.08f, S, 2000f, 600f, 0.4f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                Tone(0.9f, S, 900f, 150f, 0.35f, noise: 1f, lowpass: 0.2f, attack: 0.01f, decay: 1.4f),
                Mix(drops),
                Delay(Bell(1.4f, 147f, 0.12f), 0.02f)), 0.35f), 0.9f), 0.3f);

            // Five Shadow Gong drops in: a falling rush, then the bronze lands (Game.FsgLand) with a heavy thud and a low hum.
            float land = Game.FsgLand;
            Set(Sfx.ShadowGongDrop, Finish(Room(Mix(
                Reverse(Tone(land, S, 2400f, 300f, 0.22f, noise: 1f, lowpass: 0.35f, decay: 1.5f)),
                Puff(0.5f, 0.9f),
                Delay(Mix(
                    Tone(0.35f, S, 95f, 50f, 0.8f, noise: 0.08f, lowpass: 0.25f, attack: 0.002f, decay: 2.2f),
                    Tone(0.04f, S, 1500f, 700f, 0.3f, noise: 0.8f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                    Partials(0.9f, 98f, 0.12f, new[] { 1f, 1.52f, 2.09f, 2.91f }, new[] { 1f, 0.6f, 0.4f, 0.3f }, new[] { 1f, 0.7f, 0.5f, 0.35f }, 0.01f)), land)), 0.25f), 0.7f), 0.3f);

            // Five Shadow Gong struck: a padded mallet, then the great bronze blooms (a gong's partials swelling and beating) and rings on.
            var gong = Partials(3.2f, 82f, 0.5f, new[] { 1f, 1.47f, 2.02f, 2.53f, 3.07f, 3.89f, 4.75f, 6.2f },
                new[] { 1f, 0.75f, 0.6f, 0.45f, 0.35f, 0.25f, 0.18f, 0.12f }, new[] { 1f, 0.85f, 0.7f, 0.55f, 0.45f, 0.35f, 0.25f, 0.18f }, 0.008f);
            var bloom = Tremolo(Partials(2.6f, 83.5f, 0.25f, new[] { 2.02f, 3.07f, 4.75f }, new[] { 1f, 0.7f, 0.5f }, new[] { 1f, 0.8f, 0.6f }, 0.25f), 4.5f, 0.4f);
            Set(Sfx.ShadowGongStrike, Finish(Room(Mix(
                gong,
                bloom,
                Tone(0.2f, S, 120f, 50f, 0.7f, lowpass: 0.2f, attack: 0.002f, decay: 2.5f),                       // the mallet
                Tone(1.6f, S, 4000f, 2500f, 0.05f, noise: 1f, lowpass: 0.35f, attack: 0.12f, decay: 1.5f)), 0.45f), 0.95f), 0.4f);

            // The shadow ninjas appear (and later vanish) in smoke: five puffs round the ring.
            var shadows = new float[5][];
            for (int k = 0; k < shadows.Length; k++)
                shadows[k] = Delay(Puff(R(0.6f, 0.85f), R(0.9f, 1.3f)), k * 0.035f + R(0f, 0.02f));
            Set(Sfx.ShadowGongSmoke, Finish(Room(Mix(Mix(shadows),
                Tone(0.4f, S, 70f, 55f, 0.15f, lowpass: 0.2f, attack: 0.05f, decay: 1.5f)), 0.25f), 0.55f), 0.2f);

            // A shadow's cut: a flash of air and a thin steel tick (the damage waits for the sheathe).
            Set(Sfx.ShadowGongCut, Takes(3, () => Finish(Mix(
                Tone(0.1f, S, 800f, 3200f, 0.3f, noise: 1f, lowpass: 0.55f, attack: 0.015f, decay: 2.2f),
                Delay(Tone(0.03f, S, R(4200f, 5000f), 3800f, 0.18f, noise: 0.3f, lowpass: 0.9f, attack: 0.001f, decay: 4f), 0.06f),
                Delay(Bell(0.25f, R(2900f, 3300f), 0.05f), 0.06f)), 0.4f)), 0.07f);

            // The sheathe: blades slide home and click shut, then every cut lands at once: a ripping volley of slices and a low boom.
            var slices = new float[7][];
            for (int k = 0; k < slices.Length; k++)
                slices[k] = Delay(Tone(0.08f, S, R(2600f, 3600f), R(700f, 1000f), R(0.18f, 0.3f), noise: 0.9f, lowpass: 0.85f, attack: 0.002f, decay: 2.8f), 0.12f + k * 0.022f + R(0f, 0.01f));
            Set(Sfx.ShadowGongSheathe, Finish(Room(Mix(
                Reverse(Tone(0.1f, S, 3000f, 1800f, 0.12f, noise: 0.6f, lowpass: 0.7f, decay: 1.5f)),           // the blades sliding home
                Delay(Tone(0.02f, Tri, 2600f, 2200f, 0.6f, attack: 0.001f, decay: 5f), 0.1f),                      // the click
                Delay(Tone(0.015f, S, 6000f, 4000f, 0.3f, noise: 1f, lowpass: 0.95f, attack: 0.001f, decay: 5f), 0.1f),
                Mix(slices),
                Delay(Tone(0.5f, S, 80f, 32f, 0.75f, noise: 0.08f, lowpass: 0.2f, attack: 0.002f, decay: 2.2f), 0.12f),
                Delay(Bell(0.9f, 1245f, 0.07f), 0.14f)), 0.3f), 0.85f), 0.3f);

            // ---- Healer ----

            // Healing Dash: a rush of cool air at your heels, misty dew falling and a soft chime.
            Set(Sfx.HealingDashMist, Finish(Room(Mix(
                Tone(0.45f, S, 500f, 1800f, 0.3f, noise: 1f, lowpass: 0.25f, attack: 0.05f, decay: 1.5f),
                Tone(0.5f, S, 300f, 200f, 0.18f, noise: 1f, lowpass: 0.08f, attack: 0.08f, decay: 1.3f),
                Delay(Plips(0.4f, 6, 0.1f, 1800f, 3200f), 0.08f),
                Delay(Bell(0.6f, 1568f, 0.07f), 0.05f),
                Delay(Bell(0.5f, 2349f, 0.04f), 0.12f)), 0.3f), 0.55f), 0.15f);

            // Substitution: a poof where you were, a hollow log knocking to the floor in your place, a small poof where you land.
            Set(Sfx.SubstitutionLog, Finish(Room(Mix(
                Puff(0.9f, 1.1f),
                Delay(Tone(0.12f, Tri, 420f, 300f, 0.5f, attack: 0.001f, decay: 3.2f), 0.07f),                     // the log, hollow
                Delay(Tone(0.08f, Tri, 650f, 480f, 0.25f, attack: 0.001f, decay: 3.5f), 0.07f),
                Delay(Tone(0.15f, S, 140f, 70f, 0.5f, lowpass: 0.3f, decay: 2.5f), 0.07f),
                Delay(Tone(0.08f, Tri, 380f, 290f, 0.25f, attack: 0.001f, decay: 3.5f), 0.19f),                    // a little bounce
                Delay(Puff(0.55f, 1.4f), 0.1f),
                Delay(Bell(0.35f, 1760f, 0.05f), 0.12f)), 0.2f), 0.55f), 0.1f);

            // Spirit Ward: a paper talisman slapped into place, a temple bell, and the ward's low sacred hum blooming.
            Set(Sfx.SpiritWardSeal, Finish(Room(Mix(
                Tone(0.05f, S, 1800f, 900f, 0.4f, noise: 1f, lowpass: 0.55f, attack: 0.001f, decay: 3f),          // the talisman's slap
                Tremolo(Mix(
                    Tone(1.1f, S, 220f, 220f, 0.2f, attack: 0.15f, decay: 1.5f),
                    Tone(1.1f, S, 330f, 330f, 0.12f, attack: 0.2f, decay: 1.6f),
                    Tone(1.1f, S, 441f, 441f, 0.06f, attack: 0.25f, decay: 1.8f)), 5f, 0.35f),
                Delay(Bell(1.1f, 660f, 0.2f), 0.03f),
                Delay(Bell(0.8f, 990f, 0.08f), 0.1f)), 0.3f), 0.55f), 0.1f);

            // Spirit Ward broken: the talisman tears, a glassy crack, and the ward's notes fall away.
            Set(Sfx.SpiritWardBreak, Takes(2, () => Finish(Room(Mix(
                Tremolo(Tone(0.22f, S, 2400f, 1200f, 0.4f, noise: 1f, lowpass: 0.6f, attack: 0.005f, decay: 1.4f), R(55f, 75f), 0.9f),  // tearing paper
                Tone(0.04f, S, 6000f, 3000f, 0.5f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 4f),
                Delay(Bell(0.5f, 990f, 0.12f), 0.03f),
                Delay(Bell(0.5f, 880f, 0.1f), 0.1f),
                Delay(Bell(0.6f, 660f, 0.1f), 0.17f),
                Tone(0.3f, S, 160f, 60f, 0.4f, lowpass: 0.3f, decay: 2.5f)), 0.25f), 0.6f)), 0.08f);

            // Chakra Reserves: a stream of chakra rises along the thread, and a lotus opens on the teammate (Game.CrFxReach).
            float reach = Game.CrFxReach;
            Func<bool, float[]> chakra = refresh =>
            {
                var parts = new[]
                {
                    Tone(reach + 0.1f, S, 300f, 1400f, 0.25f, noise: 0.35f, lowpass: 0.35f, attack: 0.04f, decay: 0.8f),
                    Tremolo(Tone(reach + 0.1f, S, 600f, 2400f, 0.08f, attack: 0.04f, decay: 0.8f), 22f, 0.6f),
                    Delay(Bell(0.9f, 1175f, 0.16f), reach),                                                        // D6
                    Delay(Bell(0.9f, 1760f, 0.1f), reach + 0.03f),                                                 // A6
                    Delay(Tone(0.7f, S, 587f, 587f, 0.12f, attack: 0.05f, decay: 2f), reach),
                    refresh ? Delay(Notes(new[] { 2349f, 2637f, 3136f, 3520f }, 0.06f, S, 0.1f, 0.7f), reach + 0.12f) : new float[0],  // the cooldowns refilled
                    refresh ? Delay(Tone(0.02f, Tri, 2200f, 1900f, 0.25f, attack: 0.001f, decay: 5f), reach + 0.36f) : new float[0],
                };
                return Finish(Room(Mix(parts), 0.3f), 0.5f);
            };
            Set(Sfx.ChakraReservesThread, chakra(false), 0.05f);
            Set(Sfx.ChakraReservesRefresh, chakra(true), 0.05f);

            // Blossom Storm: a great gust swirls up, a koto arpeggio climbs the pentatonic scale, and a soft bell under the petals.
            var koto = new[] { 294f, 330f, 440f, 494f, 587f, 659f, 880f, 988f };
            var plucks = new float[koto.Length][];
            for (int k = 0; k < koto.Length; k++)
                plucks[k] = Delay(Mix(
                    Tone(0.6f, Tri, koto[k], koto[k], 0.22f, lowpass: 0.5f, attack: 0.002f, decay: 3f),
                    Tone(0.3f, S, koto[k] * 2f, koto[k] * 2f, 0.06f, attack: 0.002f, decay: 3.5f)), 0.1f + k * 0.075f);
            Set(Sfx.BlossomStormCast, Finish(Room(Mix(
                Tremolo(Tone(1.6f, S, 400f, 1600f, 0.35f, noise: 1f, lowpass: 0.15f, attack: 0.3f, decay: 1.4f), 3f, 0.45f),  // the gust
                Mix(plucks),
                Tone(1.4f, S, 147f, 147f, 0.15f, attack: 0.2f, decay: 1.5f),
                Delay(Bell(1.2f, 1175f, 0.1f), 0.7f),
                Delay(Flutter(1.0f, 10, 0.08f), 0.3f)), 0.35f), 0.75f), 0.3f);

            // Blossom Storm held (HeldCue every BlossomWindEvery s, Core/BlossomStorm.cs): petals swirling on a soft wind, a faint chime now and then.
            Set(Sfx.BlossomStormWind, Takes(2, () => Finish(Mix(
                Tremolo(Tone(1.4f, S, 600f, 900f, 0.3f, noise: 1f, lowpass: 0.12f, attack: 0.35f, decay: 1f), R(2.5f, 3.5f), 0.5f),
                Flutter(1.1f, 5, 0.06f),
                Delay(Bell(0.6f, koto[4 + rng.Next(4)] * 2f, 0.04f), R(0.2f, 0.7f))), 0.3f)), 0.8f);

            // Astral Projection: the spirit leaves the body: a reversed breath, a ghostly glissando climbing, a glassy open fifth.
            Set(Sfx.AstralProjectionOut, Finish(Room(Mix(
                Reverse(Tone(0.35f, S, 800f, 200f, 0.18f, noise: 0.9f, lowpass: 0.3f, decay: 1.2f)),
                Tremolo(Tone(0.9f, S, 280f, 1120f, 0.25f, attack: 0.1f, decay: 1.2f), 6f, 0.35f),
                Tremolo(Tone(0.9f, S, 283f, 1130f, 0.15f, attack: 0.15f, decay: 1.2f), 7f, 0.35f),
                Delay(Bell(1.0f, 1319f, 0.12f), 0.3f),
                Delay(Bell(1.0f, 1976f, 0.08f), 0.36f)), 0.4f), 0.55f), 0.2f);

            // The spirit hops to another teammate: a quick ghostly shimmer.
            Set(Sfx.AstralProjectionSwap, Finish(Room(Mix(
                Tone(0.16f, S, 900f, 1800f, 0.25f, noise: 0.2f, lowpass: 0.6f, attack: 0.01f, decay: 1.5f),
                Delay(Bell(0.4f, 2637f, 0.08f), 0.06f)), 0.25f), 0.45f), 0.1f);

            // An astral bolt: a soft ethereal zap from the spirit (six a second, so short, quiet and varied).
            Set(Sfx.AstralProjectionBolt, Takes(3, () => Finish(Mix(
                Tone(0.12f, S, R(1400f, 1600f), 650f, 0.3f, noise: 0.15f, lowpass: 0.5f, attack: 0.003f, decay: 2.5f),
                Tone(0.08f, S, R(2900f, 3200f), 2400f, 0.08f, attack: 0.003f, decay: 3f)), 0.25f)), 0.07f);

            // Astral Projection ends: the spirit falls back into the body: a descending glissando into a soft thump.
            Set(Sfx.AstralProjectionReturn, Finish(Room(Mix(
                Tremolo(Tone(0.4f, S, 1120f, 280f, 0.25f, attack: 0.02f, decay: 1.2f), 6f, 0.3f),
                Delay(Tone(0.18f, S, 140f, 60f, 0.5f, lowpass: 0.3f, decay: 2.5f), 0.32f),
                Delay(Tone(0.25f, S, 500f, 150f, 0.15f, noise: 1f, lowpass: 0.2f, decay: 1.8f), 0.3f),
                Delay(Bell(0.5f, 659f, 0.08f), 0.33f)), 0.3f), 0.5f), 0.2f);

            // Pressure Point Press: the Mark: a jade chime rings out, a heart thumps twice (lub-dub), a soft hum holds them.
            Set(Sfx.PressurePointMark, Finish(Room(Mix(
                Bell(0.9f, 2093f, 0.14f),
                Delay(Bell(0.8f, 3136f, 0.06f), 0.02f),
                Tone(0.18f, S, 75f, 50f, 0.55f, lowpass: 0.25f, attack: 0.005f, decay: 2.5f),
                Delay(Tone(0.16f, S, 65f, 45f, 0.45f, lowpass: 0.25f, attack: 0.005f, decay: 2.5f), 0.22f),
                Tremolo(Tone(0.8f, S, 392f, 392f, 0.08f, attack: 0.15f, decay: 1.5f), 9f, 0.5f)), 0.35f), 0.5f), 0.2f);

            // A Press: a finger jabs a pressure point: a dry knuckle tok, a muted thump and a small jade ping (varied pitch).
            Set(Sfx.PressurePointJab, Takes(4, () =>
            {
                float ping = new[] { 1568f, 1760f, 2093f, 2349f }[rng.Next(4)];
                return Finish(Room(Mix(
                    Reverse(Tone(0.06f, S, 400f, 1600f, 0.1f, noise: 0.8f, lowpass: 0.5f, decay: 1f)),              // the blink in
                    Delay(Tone(0.03f, Tri, 1700f, 900f, 0.5f, attack: 0.001f, decay: 4f), 0.05f),
                    Delay(Tone(0.12f, S, 160f, 80f, 0.5f, lowpass: 0.3f, attack: 0.002f, decay: 2.5f), 0.05f),
                    Delay(Bell(0.45f, ping, 0.1f), 0.06f)), 0.2f), 0.5f);
            }), 0.04f);

            // The Seal: back home, two wood-block clacks and a jade chord (A5, E6) over a closing hum.
            Set(Sfx.PressurePointSeal, Finish(Room(Mix(
                Tone(0.05f, Tri, 1250f, 1000f, 0.45f, attack: 0.001f, decay: 3.5f),
                Delay(Tone(0.05f, Tri, 1500f, 1200f, 0.45f, attack: 0.001f, decay: 3.5f), 0.12f),
                Delay(Bell(1.1f, 880f, 0.14f), 0.13f),
                Delay(Bell(1.1f, 1319f, 0.11f), 0.15f),
                Delay(Bell(1.0f, 1760f, 0.06f), 0.17f),
                Reverse(Tone(0.3f, S, 500f, 150f, 0.12f, noise: 0.9f, lowpass: 0.3f, decay: 1.2f)),
                Delay(Tone(0.8f, S, 110f, 110f, 0.2f, attack: 0.05f, decay: 2f), 0.12f)), 0.35f), 0.55f), 0.2f);

            // Shadow Clone Medics: a hand seal, a jade bell, clones stepping out of ink smoke beside everyone, a healing shimmer.
            Set(Sfx.CloneMedicsCast, Finish(Room(Mix(
                Clap(0.9f),
                Delay(Bell(0.9f, 1175f, 0.12f), 0.03f),
                Delay(Puff(0.7f, 1f), 0.1f),
                Delay(Puff(0.6f, 1.25f), 0.17f),
                Delay(Puff(0.55f, 0.85f), 0.24f),
                Delay(Tremolo(Tone(0.6f, S, 1760f, 2637f, 0.06f, attack: 0.15f, decay: 1.5f), 14f, 0.6f), 0.15f)), 0.3f), 0.55f), 0.2f);

            // A clone steps into a shot: a smoky thock as it takes it.
            Set(Sfx.CloneMedicsBlock, Takes(3, () => Finish(Mix(
                Tone(0.1f, S, R(170f, 210f), 80f, 0.6f, lowpass: 0.3f, attack: 0.001f, decay: 2.5f),
                Tone(0.04f, S, 1500f, 700f, 0.3f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Tone(0.18f, S, 500f, 160f, 0.2f, noise: 1f, lowpass: 0.2f, attack: 0.005f, decay: 1.8f)), 0.4f)), 0.05f);

            // A clone goes: it pops back into smoke with a little rising breath.
            Set(Sfx.CloneMedicsPop, Finish(Room(Mix(
                Puff(0.8f, 1.2f),
                Tone(0.25f, S, 600f, 1400f, 0.08f, noise: 0.8f, lowpass: 0.4f, attack: 0.05f, decay: 1.5f),
                Delay(Bell(0.35f, 2349f, 0.04f), 0.05f)), 0.2f), 0.4f), 0.08f);

            // ---- DPS ----

            // Senbon Seekers readied: three thin needles slide out and shing into the ring.
            Set(Sfx.SenbonSeekersReady, Finish(Room(Mix(
                Tone(0.18f, S, 600f, 1800f, 0.12f, noise: 0.9f, lowpass: 0.5f, attack: 0.02f, decay: 1.3f),
                Delay(Mix(Tone(0.12f, S, 4200f, 4000f, 0.12f, attack: 0.002f, decay: 3f), Bell(0.3f, 4186f, 0.05f)), 0.04f),
                Delay(Mix(Tone(0.12f, S, 4700f, 4500f, 0.12f, attack: 0.002f, decay: 3f), Bell(0.3f, 4699f, 0.05f)), 0.09f),
                Delay(Mix(Tone(0.12f, S, 5300f, 5000f, 0.12f, attack: 0.002f, decay: 3f), Bell(0.3f, 5274f, 0.05f)), 0.14f)), 0.2f), 0.45f), 0.08f);

            // A senbon leaves the ring: a tiny thin whistle zipping off.
            Set(Sfx.SenbonSeekersLaunch, Takes(3, () => Finish(Mix(
                Tone(0.09f, S, R(2800f, 3300f), 5200f, 0.25f, noise: 0.25f, lowpass: 0.8f, attack: 0.004f, decay: 2.2f),
                Tone(0.06f, S, 1200f, 3000f, 0.1f, noise: 1f, lowpass: 0.5f, attack: 0.005f, decay: 2f)), 0.28f)), 0.05f);

            // Forbidden Path: the skin is shed: a seal cracks, a hiss rushes in, and the shadow beast's growl rises from the floor
            // (also when it sheds back).
            Set(Sfx.ForbiddenPathShed, Finish(Room(Mix(
                Tone(0.05f, S, 3500f, 1200f, 0.4f, noise: 1f, lowpass: 0.85f, attack: 0.001f, decay: 3.5f),       // the seal cracks
                Reverse(Tone(0.4f, S, 1500f, 300f, 0.25f, noise: 1f, lowpass: 0.4f, decay: 1.2f)),
                Tremolo(Tone(1.0f, Saw, 62f, 85f, 0.45f, noise: 0.25f, lowpass: 0.08f, attack: 0.15f, decay: 1.3f), 23f, 0.55f),  // the growl
                Tremolo(Tone(0.8f, S, 600f, 300f, 0.15f, noise: 1f, lowpass: 0.15f, attack: 0.2f, decay: 1.4f), 31f, 0.7f),       // the snarl
                Tone(0.3f, S, 90f, 40f, 0.5f, lowpass: 0.25f, decay: 2.2f),
                Delay(Bell(1.0f, 233f, 0.08f), 0.02f),
                Delay(Bell(1.0f, 247f, 0.06f), 0.02f)), 0.3f), 0.85f), 0.3f);

            // A claw stage (Rending Pounce, the Crescent Rakes, a Shadow Rend shade): three quick rakes of claws and a heavy thump.
            Set(Sfx.ForbiddenPathClaw, Takes(3, () => Finish(Room(Mix(
                Tone(0.08f, S, 900f, 3000f, 0.3f, noise: 1f, lowpass: 0.6f, attack: 0.01f, decay: 2f),
                Delay(Tone(0.08f, S, 1000f, 3300f, 0.3f, noise: 1f, lowpass: 0.6f, attack: 0.01f, decay: 2f), 0.035f),
                Delay(Tone(0.08f, S, 1100f, 3600f, 0.3f, noise: 1f, lowpass: 0.6f, attack: 0.01f, decay: 2f), 0.07f),
                Delay(Tone(0.18f, S, R(120f, 150f), 55f, 0.6f, noise: 0.1f, lowpass: 0.25f, attack: 0.002f, decay: 2.5f), 0.06f),
                Delay(Tremolo(Tone(0.25f, Saw, 90f, 70f, 0.18f, lowpass: 0.1f, attack: 0.02f, decay: 1.8f), 26f, 0.6f), 0.04f)), 0.2f), 0.7f)), 0.05f);

            // Gnashing Spiral's bite: teeth clack shut on a crunch, a short snarl.
            Set(Sfx.ForbiddenPathBite, Takes(3, () => Finish(Mix(
                Tone(0.02f, Tri, R(1500f, 1800f), 1200f, 0.5f, attack: 0.001f, decay: 5f),
                Delay(Tone(0.02f, Tri, R(1300f, 1500f), 1000f, 0.4f, attack: 0.001f, decay: 5f), 0.025f),
                Delay(Tone(0.1f, S, 700f, 200f, 0.4f, noise: 1f, lowpass: 0.35f, attack: 0.001f, decay: 2.5f), 0.025f),  // the crunch
                Tone(0.15f, S, 140f, 60f, 0.5f, lowpass: 0.25f, attack: 0.002f, decay: 2.5f),
                Tremolo(Tone(0.2f, Saw, 110f, 80f, 0.2f, noise: 0.2f, lowpass: 0.1f, attack: 0.01f, decay: 1.8f), 30f, 0.6f)), 0.6f)), 0.05f);

            // Forbidden Gate: the black sun slams down: a huge low boom, a crackling dark drone and a clashing, dissonant toll.
            var embers = Crackle(1.0f, 24);
            for (int i = 0; i < embers.Length; i++)
                embers[i] *= 0.15f;
            Set(Sfx.ForbiddenPathGate, Finish(Room(Mix(
                Tone(0.9f, S, 70f, 26f, 1f, noise: 0.08f, lowpass: 0.2f, attack: 0.002f, decay: 2f),
                Tone(0.08f, S, 2500f, 700f, 0.45f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                Tone(1.3f, Saw, 55f, 52f, 0.25f, lowpass: 0.05f, attack: 0.02f, decay: 1.5f),
                Tone(0.9f, S, 800f, 120f, 0.3f, noise: 1f, lowpass: 0.15f, attack: 0.005f, decay: 1.5f),
                embers,
                Delay(Bell(1.6f, 196f, 0.18f), 0.01f),
                Delay(Bell(1.6f, 208f, 0.14f), 0.01f)), 0.4f), 0.95f), 0.3f);

            // Hundred Paper Cranes: a flurry of paper wings folding up and taking off round you, an airy swell and two chimes.
            Set(Sfx.HundredCranesCast, Finish(Room(Mix(
                Flutter(1.0f, 22, 0.14f),
                Tone(1.2f, S, 500f, 1500f, 0.2f, noise: 1f, lowpass: 0.15f, attack: 0.4f, decay: 1.2f),
                Tone(0.04f, S, 2200f, 1500f, 0.3f, noise: 1f, lowpass: 0.5f, attack: 0.001f, decay: 3f),           // the first fold snapping open
                Delay(Bell(1.0f, 1175f, 0.1f), 0.05f),
                Delay(Bell(1.0f, 1568f, 0.08f), 0.45f)), 0.3f), 0.6f), 0.3f);

            // A crane peels off the ring: a soft paper flick and swish (dozens of them: quiet and throttled).
            Set(Sfx.HundredCranesLaunch, Takes(4, () => Finish(Mix(
                Tremolo(Tone(0.07f, S, 1800f, 2400f, 0.3f, noise: 1f, lowpass: R(0.4f, 0.6f), attack: 0.005f, decay: 1.8f), R(35f, 50f), 0.7f),
                Tone(0.12f, S, 800f, 2000f, 0.15f, noise: 1f, lowpass: 0.3f, attack: 0.02f, decay: 2f)), 0.22f)), 0.06f);

            // The cranes left in the ring scatter: the flutter breaking up and drifting away.
            var away = Flutter(0.8f, 16, 0.12f);
            Set(Sfx.HundredCranesScatter, Finish(Room(Mix(
                away,
                Tone(0.8f, S, 1500f, 500f, 0.12f, noise: 1f, lowpass: 0.2f, attack: 0.02f, decay: 1.6f)), 0.3f), 0.4f), 0.3f);

            // Oni Mask: the lacquered mask claps onto your face, a taiko boom, and a demon's roar swells up.
            Set(Sfx.OniMaskRoar, Finish(Room(Mix(
                Tone(0.05f, Tri, 900f, 700f, 0.5f, attack: 0.001f, decay: 3.5f),                                  // the mask's clack
                Tone(0.03f, S, 4000f, 2000f, 0.25f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 4f),
                Delay(Tone(0.6f, S, 80f, 36f, 0.9f, noise: 0.06f, lowpass: 0.25f, attack: 0.002f, decay: 2.2f), 0.05f),  // the taiko
                Delay(Tremolo(Tone(0.95f, Saw, 105f, 70f, 0.5f, noise: 0.3f, lowpass: 0.1f, attack: 0.12f, decay: 1.3f), 28f, 0.5f), 0.12f),  // the roar
                Delay(Tremolo(Tone(0.8f, Saw, 158f, 104f, 0.2f, noise: 0.4f, lowpass: 0.12f, attack: 0.15f, decay: 1.4f), 33f, 0.6f), 0.14f),
                Delay(Tone(0.8f, S, 900f, 300f, 0.15f, noise: 1f, lowpass: 0.2f, attack: 0.15f, decay: 1.5f), 0.12f)), 0.3f), 0.95f), 0.4f);

            // A kill feeds the mask more time: a short taiko hit and a hungry growl.
            Set(Sfx.OniMaskFeed, Takes(2, () => Finish(Mix(
                Tone(0.25f, S, R(95f, 110f), 48f, 0.8f, noise: 0.05f, lowpass: 0.25f, attack: 0.002f, decay: 2.5f),
                Tone(0.02f, S, 2000f, 1000f, 0.2f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 4f),
                Delay(Tremolo(Tone(0.25f, Saw, 120f, 90f, 0.25f, noise: 0.2f, lowpass: 0.1f, attack: 0.03f, decay: 1.6f), 30f, 0.6f), 0.03f)), 0.45f)), 0.08f);

            // Oni Mask comes off: a wooden clatter and the demon's breath sinking away.
            Set(Sfx.OniMaskOff, Finish(Room(Mix(
                Tone(0.05f, Tri, 800f, 600f, 0.4f, attack: 0.001f, decay: 3.5f),
                Delay(Tone(0.04f, Tri, 650f, 500f, 0.3f, attack: 0.001f, decay: 3.5f), 0.09f),
                Tone(0.7f, S, 700f, 150f, 0.22f, noise: 1f, lowpass: 0.15f, attack: 0.04f, decay: 1.4f),
                Tremolo(Tone(0.6f, Saw, 90f, 55f, 0.2f, lowpass: 0.08f, attack: 0.03f, decay: 1.5f), 20f, 0.5f)), 0.25f), 0.55f), 0.3f);

            Jitter(0.05f, Sfx.BambooGroveBurst, Sfx.ShadowGongDrop, Sfx.ShadowGongSheathe, Sfx.SpiritAvatarRise, Sfx.ChakraReservesThread,
                Sfx.ChakraReservesRefresh, Sfx.BlossomStormCast, Sfx.PressurePointSeal, Sfx.ThousandClonesCast);  // (timed to their looks)
            Jitter(0.03f, Sfx.ShadowGongStrike);  // (a gong keeps its note)
            Jitter(0.12f, Sfx.ShadowGongCut, Sfx.HundredCranesLaunch, Sfx.SenbonSeekersLaunch, Sfx.AstralProjectionBolt, Sfx.ForbiddenPathClaw,
                Sfx.ForbiddenPathBite, Sfx.CloneMedicsBlock, Sfx.BambooGroveBlock);
        }
    }
}
