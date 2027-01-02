using System;

namespace Arena
{
    /// The guns' own sounds (Docs/WeaponSounds.md, steps 1, 4 and 6): guns that shared a gunshot or borrowed another weapon's cue.
    ///   RevolverShot     Revolver: a heavy single-action boom with a long room, and the cylinder clicking round after it.
    ///   TwinPistolsShot  Twin Pistols: a light, snappy crack; the takes alternate between two slightly detuned guns (left, right).
    ///   RivetShot        Rivet Gun: a pneumatic thunk (a puff of air and a dull knock) and the rivet's metallic ping.
    ///   RivetFan         its Rivet Fan (RivetGun.cs): three thunks in a ripple, a bigger blow of air, pings scattering.
    ///   DoubleBarrelShot Double Barrel: a huge double-throated boom, two low throats a hair apart.
    ///   SlugShot         Slug Breacher: one deep, punchy slug: a hard chest thump, little crack, a short heavy tail.
    ///   SlugPing         its slug off somebody: a short bright ping over a knock.
    ///   SlugBat          the stock batting it back out: a hard wooden crack and a ringing slug.
    ///   SiegeShot        Siege Cannon: an enormous low boom, a sub-bass shove and a long rolling tail.
    ///   MittCatch/Wind/Throw   the Flak Mount: a bullet sucked in and clicked home; the lot wound up; and let go.
    ///   SiegeBat         its barrel batting someone away: an iron bong over a thump.
    ///   RailspikeShot    Railspike: an electric whine released into a hard crack, the spike's fizz and a steel ring.
    ///   BumbleSting      Bumble Remote: the robot bee's tiny buzzy zap (BumbleRemote.cs).
    ///   RocketPodShot    Rocket Pod: a ripple of ignition pops and the salvo's whoosh away.
    ///   GrenadeSkip      Grenade Launcher: a grenade going off as it touches the floor: a short, tight crack and thump, a ping as it skips on.
    ///   GrenadeThump     Grenade Launcher: a hollow tube "thoomp", a puff, and the drum ratcheting round.
    ///   NanoSpray        Nano Sprayer: a soft aerosol hiss with a faint sparkle, raised every NanoHissEvery while it sprays.
    ///   WireShock        Live Wire (the Lifeline Tether): a short sharp zap; RopeSwing: its jump rope coming round.
    ///   TailRise/Stab/Fling  Scorpion (the Shoulder Minigun): its arm goes up, in and drilling, and flings them off.
    ///   CircusMark/Up/Land  Missile Circus (the Rocket Pod): the laser marks one; the rockets climb; one comes down.
    ///   SpikeStick/Rip/Fan  Nailed Down (the Railspike): a spike goes in; the Magnet tears them all out; they go out again.
    ///   StatueSet/Snap   its swarm setting into crystal, and the crystal shattering.
    ///   DefibShot        Defib Cannon: a capacitor thump and a crackling zap.
    ///   DefibFull        its 5th, full-charge shot (on top of DefibShot): a charged whine, a deeper discharge and a ring.
    ///   PaddleRub/Slam   its paddles rubbed together, and into the floor.
    ///   StasisShot       Stasis Gun: an icy, glassy humming pulse, raised every StasisPulseEvery while the field is held.
    /// Render: Tools/SoundCheck/render.sh <name prefix>
    public partial class SoundBank
    {
        /// This bank's sounds on the Weapons volume (Categories, SoundBank.cs); everything else here is on Effects.
        static Sfx[] GunWeaponsVolume() => new Sfx[]
        {
            Sfx.RevolverShot, Sfx.TwinPistolsShot, Sfx.RivetShot, Sfx.RivetFan, Sfx.DoubleBarrelShot, Sfx.SlugShot, Sfx.SlugPing, Sfx.SlugBat, Sfx.MittCatch, Sfx.MittWind, Sfx.MittThrow, Sfx.SiegeShot, Sfx.SiegeBat,
            Sfx.RailspikeShot, Sfx.BumbleSting, Sfx.RocketPodShot, Sfx.GrenadeSkip, Sfx.GrenadeThump, Sfx.NanoSpray, Sfx.StatueSet, Sfx.StatueSnap, Sfx.WireShock, Sfx.RopeSwing, Sfx.TailRise, Sfx.TailStab, Sfx.TailFling, Sfx.CircusMark, Sfx.CircusUp, Sfx.CircusLand, Sfx.SpikeStick, Sfx.SpikeRip, Sfx.SpikeFan, Sfx.DefibShot, Sfx.DefibFull, Sfx.PaddleRub, Sfx.PaddleSlam,
            Sfx.StasisShot,
        };

        /// Band-limited noise (highpass, then lowpass) with a linear attack and a decay curve: hiss, air, whoosh.
        float[] Hiss(float dur, float hp, float lp, float vol, float attack, float decay)
        {
            int n = (int)(dur * Rate);
            var data = new float[n];
            var h = Biquad.Highpass(hp);
            var l = Biquad.Lowpass(lp);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, u = (float)i / n;
                float x = l.Process(h.Process((float)rng.NextDouble() * 2f - 1f));
                data[i] = x * vol * Math.Min(1f, t / attack) * (float)Math.Pow(1f - u, decay);
            }
            return data;
        }

        /// A small struck piece of metal: two partials (a high Bell's upper ones would fold back down past the sample rate).
        static float[] Ping(float dur, float f, float vol) =>
            Partials(dur, f, vol, new[] { 1f, 2.76f }, new[] { 1f, 0.35f }, new[] { 1f, 0.5f }, 0.002f);

        void BuildGunWeapons()
        {
            const Osc S = Osc.Sine;

            // --- Revolver: a heavy single-action boom, then the cylinder clicking round to the next chamber.
            var revolver = new Gun
            {
                Crack = 0.95f, CrackDecay = 0.003f, CrackHighpass = 2000f,
                Body = 1f, BodyDecay = 0.07f, BodyLowpass = 2200f,
                Thump = 0.95f, ThumpFrom = 150f, ThumpTo = 48f, ThumpDecay = 0.1f,
                Tail = 0.35f, TailDecay = 0.45f, TailLowpass = 900f,
                Reverb = 0.3f, Duration = 0.75f, Peak = 0.62f,
            };
            var rev = new float[Variants][];
            for (int v = 0; v < Variants; v++)
                rev[v] = Finish(Mix(
                    Gunshot(revolver, 4100 + v),
                    Delay(Tone(0.025f, Osc.Square, 2600f, 1900f, 0.05f, noise: 0.4f, lowpass: 0.6f, decay: 3f), 0.13f),  // the cylinder turning
                    Delay(Tone(0.02f, Osc.Square, 3400f, 2600f, 0.06f, noise: 0.3f, lowpass: 0.7f, decay: 3.5f), 0.16f),  // and locking
                    Delay(Ping(0.08f, 4300f, 0.015f), 0.16f)), 0.54f);
            Set(Sfx.RevolverShot, rev, 0.08f);

            // --- Twin Pistols: lighter and snappier than a pistol; the takes alternate between the two guns, a little detuned.
            var pistols = new float[4][];
            for (int v = 0; v < 4; v++)
            {
                bool right = v % 2 == 1;
                pistols[v] = Finish(Mix(
                    Gunshot(new Gun
                    {
                        Crack = 0.9f, CrackDecay = 0.0016f, CrackHighpass = right ? 3300f : 3000f,
                        Body = 0.6f, BodyDecay = 0.025f, BodyLowpass = right ? 3900f : 3500f,
                        Thump = 0.4f, ThumpFrom = right ? 270f : 245f, ThumpTo = right ? 125f : 112f, ThumpDecay = 0.035f,
                        Tail = 0.12f, TailDecay = 0.14f, TailLowpass = 1600f,
                        Reverb = 0.12f, Duration = 0.28f, Peak = 0.42f,
                    }, 4200 + v),
                    Tone(0.03f, Osc.Square, right ? 1750f : 1650f, right ? 1300f : 1220f, 0.035f, lowpass: 0.5f, decay: 3f)), 0.42f);  // the slide
            }
            Set(Sfx.TwinPistolsShot, pistols, 0.06f);

            // --- Rivet Gun: a pneumatic thunk (a blow of air, a dull knock) and the rivet's metallic ping.
            Set(Sfx.RivetShot, Takes(Variants, () => Finish(Mix(
                Hiss(0.07f, 500f, 3500f, 0.5f, 0.002f, 2.5f),                                    // the air
                Tone(0.09f, S, 190f, 75f, 0.55f, lowpass: 0.35f, decay: 2.5f),                  // the knock
                Tone(0.025f, Osc.Square, 900f, 500f, 0.12f, noise: 0.5f, lowpass: 0.5f, decay: 3f),
                Delay(Ping(0.22f, 2850f + (float)rng.NextDouble() * 300f, 0.07f), 0.012f)), 0.44f)), 0.07f);  // the ping
            // The Rivet Fan: three thunks in a quick ripple, a bigger blow of air, pings scattering.
            Set(Sfx.RivetFan, Finish(Room(Mix(
                Hiss(0.2f, 400f, 3000f, 0.7f, 0.003f, 2f),
                Tone(0.1f, S, 180f, 70f, 0.55f, lowpass: 0.35f, decay: 2.5f),
                Delay(Tone(0.1f, S, 200f, 75f, 0.5f, lowpass: 0.35f, decay: 2.5f), 0.03f),
                Delay(Tone(0.1f, S, 170f, 65f, 0.5f, lowpass: 0.35f, decay: 2.5f), 0.06f),
                Delay(Ping(0.25f, 2700f, 0.06f), 0.02f),
                Delay(Ping(0.25f, 3150f, 0.06f), 0.05f),
                Delay(Ping(0.25f, 2950f, 0.06f), 0.08f)), 0.12f), 0.6f), 0.2f);

            // --- Double Barrel: a huge double-throated boom: two low throats a hair apart.
            var throat1 = new Gun
            {
                Crack = 0.35f, CrackDecay = 0.003f, CrackHighpass = 1600f,
                Body = 1f, BodyDecay = 0.07f, BodyLowpass = 1000f,
                Thump = 1f, ThumpFrom = 105f, ThumpTo = 42f, ThumpDecay = 0.12f,
                Tail = 0.3f, TailDecay = 0.4f, TailLowpass = 600f,
                Reverb = 0.25f, Duration = 0.7f, Peak = 0.8f,
            };
            var throat2 = new Gun
            {
                Crack = 0.2f, CrackDecay = 0.003f, CrackHighpass = 1400f,
                Body = 0.9f, BodyDecay = 0.09f, BodyLowpass = 750f,
                Thump = 1f, ThumpFrom = 80f, ThumpTo = 33f, ThumpDecay = 0.15f,
                Tail = 0.3f, TailDecay = 0.45f, TailLowpass = 500f,
                Reverb = 0.25f, Duration = 0.7f, Peak = 0.8f,
            };
            var dbl = new float[Variants][];
            for (int v = 0; v < Variants; v++)
                dbl[v] = Finish(Mix(Gunshot(throat1, 4300 + v), Delay(Gunshot(throat2, 4310 + v), 0.012f)), 0.58f);
            Set(Sfx.DoubleBarrelShot, dbl, 0.1f);

            // --- Slug Breacher: one deep, punchy slug: a hard chest thump, a dull crack and a short heavy tail.
            var slug = new Gun
            {
                Crack = 0.45f, CrackDecay = 0.0025f, CrackHighpass = 1500f,
                Body = 1f, BodyDecay = 0.05f, BodyLowpass = 800f,
                Thump = 1f, ThumpFrom = 125f, ThumpTo = 36f, ThumpDecay = 0.14f,
                Tail = 0.25f, TailDecay = 0.35f, TailLowpass = 500f,
                Reverb = 0.22f, Duration = 0.65f, Peak = 0.7f,
            };
            var slugs = new float[Variants][];
            for (int v = 0; v < Variants; v++)
                slugs[v] = Finish(Mix(
                    Gunshot(slug, 4400 + v),
                    Tone(0.16f, S, 75f, 45f, 0.5f, lowpass: 0.2f, attack: 0.002f, decay: 2.5f)), 0.68f);  // the punch
            Set(Sfx.SlugShot, slugs, 0.15f);

            // --- Siege Cannon: an enormous low boom, a sub-bass shove and a long rolling tail.
            var siege = new Gun
            {
                Crack = 0.35f, CrackDecay = 0.004f, CrackHighpass = 1200f,
                Body = 1f, BodyDecay = 0.2f, BodyLowpass = 800f,
                Thump = 1f, ThumpFrom = 72f, ThumpTo = 26f, ThumpDecay = 0.35f,
                Tail = 0.55f, TailDecay = 1.1f, TailLowpass = 350f,
                Reverb = 0.4f, Duration = 1.8f, Peak = 0.95f,
            };
            var sieges = new float[2][];
            for (int v = 0; v < 2; v++)
                sieges[v] = Finish(Mix(
                    Gunshot(siege, 4500 + v),
                    Tone(1.4f, S, 48f, 28f, 0.45f, noise: 0.25f, lowpass: 0.04f, attack: 0.01f, decay: 2f),  // the rumble rolling away
                    Delay(Hiss(1.2f, 60f, 260f, 0.4f, 0.15f, 2f), 0.15f)), 0.95f);
            Set(Sfx.SiegeShot, sieges, 0.3f);

            // --- Slug Breacher: the slug off somebody, and off the stock.
            var pings = new float[3][];
            for (int i = 0; i < pings.Length; i++)
                pings[i] = Finish(Mix(
                    Tone(0.1f, S, 260f, 90f, 0.6f, noise: 0.3f, lowpass: 0.4f, attack: 0.001f, decay: 16f),
                    Tone(0.26f, S, 1480f + 190f * i, 1400f + 190f * i, 0.3f, attack: 0.001f, decay: 15f)), 0.6f);
            Set(Sfx.SlugPing, pings, 0.03f);
            Set(Sfx.SlugBat, Finish(Mix(
                Tone(0.07f, S, 900f, 240f, 0.9f, noise: 0.5f, lowpass: 0.7f, attack: 0.0005f, decay: 34f),
                Tone(0.25f, S, 190f, 60f, 0.8f, attack: 0.001f, decay: 9f),
                Tone(0.7f, S, 2090f, 2060f, 0.26f, attack: 0.001f, decay: 6f),
                Tone(0.5f, S, 3140f, 3110f, 0.12f, attack: 0.001f, decay: 8f)), 0.9f));

            // --- Flak Mount, the Catcher's Mitt: a bullet sucked in and clicked home; the lot wound up; and let go.
            Set(Sfx.MittCatch, Takes(4, () => Finish(Mix(
                Tone(0.11f, S, 420f, 1250f + (float)rng.NextDouble() * 260f, 0.4f, attack: 0.02f, decay: 2f),
                Delay(Tone(0.05f, S, 300f, 120f, 0.5f, noise: 0.35f, lowpass: 0.4f, attack: 0.001f, decay: 18f), 0.09f),
                Delay(Ping(0.3f, 1760f + (float)rng.NextDouble() * 500f, 0.07f), 0.09f)), 0.3f)), 0.05f);
            Set(Sfx.MittWind, Finish(Mix(
                Tremolo(Tone(0.5f, Osc.Saw, 110f, 520f, 0.3f, lowpass: 0.3f, attack: 0.15f, decay: 0.4f), 31f, 0.5f),
                Tone(0.5f, S, 300f, 1900f, 0.22f, attack: 0.2f, decay: 0.3f),
                Crackle(0.45f, 10)), 0.5f), 0.1f);
            Set(Sfx.MittThrow, Finish(Room(Mix(
                Hiss(0.32f, 260f, 2600f, 0.8f, 0.03f, 1.8f),
                Tone(0.35f, S, 170f, 42f, 0.9f, attack: 0.002f, decay: 4f),
                Tone(0.3f, Osc.Saw, 1900f, 240f, 0.22f, noise: 0.3f, lowpass: 0.5f, attack: 0.002f, decay: 2.4f),
                Delay(Crackle(0.3f, 14), 0.03f)), 0.18f), 0.85f), 0.1f);

            // --- Siege Cannon's barrel batting someone away: a dull iron bong over a thump.
            Set(Sfx.SiegeBat, Finish(Mix(
                Tone(0.3f, S, 150f, 52f, 0.8f, noise: 0.2f, lowpass: 0.2f, attack: 0.001f, decay: 6f),
                Tone(0.5f, S, 318f, 300f, 0.35f, attack: 0.001f, decay: 7f),
                Tone(0.4f, S, 741f, 720f, 0.16f, attack: 0.001f, decay: 9f)), 0.85f));

            // --- Railspike: an electric whine released into a hard crack, the spike's fizz and a ring of steel.
            var spike = new Gun
            {
                Crack = 1f, CrackDecay = 0.002f, CrackHighpass = 3500f,
                Body = 0.6f, BodyDecay = 0.03f, BodyLowpass = 5000f,
                Thump = 0.6f, ThumpFrom = 170f, ThumpTo = 60f, ThumpDecay = 0.07f,
                Tail = 0.35f, TailDecay = 0.6f, TailLowpass = 2000f,
                Reverb = 0.3f, Duration = 0.9f, Peak = 0.85f,
            };
            var spikes = new float[Variants][];
            for (int v = 0; v < Variants; v++)
                spikes[v] = Finish(Mix(
                    Tone(0.05f, Osc.Saw, 1800f, 5200f, 0.22f, lowpass: 0.45f, attack: 0.01f, decay: 0.5f),              // the release whine
                    Delay(Gunshot(spike, 4600 + v), 0.04f),
                    Delay(Tremolo(Tone(0.3f, Osc.Square, 1900f, 650f, 0.12f, noise: 0.3f, lowpass: 0.35f, decay: 2f), 70f, 0.7f), 0.04f),  // the fizz
                    Delay(Bell(0.6f, 1450f, 0.08f), 0.04f)), 0.86f);
            Set(Sfx.RailspikeShot, spikes, 0.2f);

            // --- Bumble Remote: the robot bee's sting, a tiny buzzy zap.
            Set(Sfx.BumbleSting, Takes(4, () => Finish(Mix(
                Tremolo(Tone(0.07f, Osc.Saw, 1300f + (float)rng.NextDouble() * 200f, 2300f, 0.2f, lowpass: 0.55f, attack: 0.003f, decay: 1.5f), 170f, 0.8f),
                Tone(0.012f, Osc.Square, 3800f, 2600f, 0.08f, noise: 0.5f, lowpass: 0.8f, decay: 3f)), 0.26f)), 0.06f);

            // --- Rocket Pod: a ripple of ignition pops, then the salvo's whoosh away with a fizzing exhaust.
            Set(Sfx.RocketPodShot, Takes(2, () => Finish(Room(Mix(
                Tone(0.05f, S, 260f, 90f, 0.5f, noise: 0.6f, lowpass: 0.3f, decay: 2.5f),
                Delay(Tone(0.05f, S, 240f, 85f, 0.4f, noise: 0.6f, lowpass: 0.3f, decay: 2.5f), 0.035f),
                Delay(Tone(0.05f, S, 280f, 95f, 0.4f, noise: 0.6f, lowpass: 0.3f, decay: 2.5f), 0.07f),
                Delay(Tone(0.05f, S, 250f, 90f, 0.35f, noise: 0.6f, lowpass: 0.3f, decay: 2.5f), 0.1f),
                Tone(0.6f, S, 350f, 1100f, 0.7f, noise: 0.9f, lowpass: 0.3f, attack: 0.04f, decay: 1.4f),           // the whoosh
                Hiss(0.55f, 2500f, 7000f, 0.35f, 0.03f, 1.6f),                                                       // the exhaust's fizz
                Crackle(0.4f, 10)), 0.15f), 0.6f)), 0.08f);

            // --- Grenade Launcher: a hollow tube "thoomp", a puff of gas, and the drum ratcheting round.
            Set(Sfx.GrenadeThump, Takes(Variants, () => Finish(Mix(
                Tone(0.28f, S, 170f, 62f, 0.6f, lowpass: 0.25f, attack: 0.004f, decay: 2.4f),
                Partials(0.22f, 290f + (float)rng.NextDouble() * 20f, 0.12f, new[] { 1f, 2.3f, 3.9f }, new[] { 1f, 0.4f, 0.15f }, new[] { 1f, 0.5f, 0.3f }, 0.006f),  // the tube
                Hiss(0.12f, 300f, 1800f, 0.35f, 0.005f, 2.5f),                                                                                                   // the puff
                Delay(Tone(0.02f, Osc.Square, 1500f, 1100f, 0.05f, noise: 0.4f, lowpass: 0.6f, decay: 3f), 0.17f),                                            // the drum
                Delay(Tone(0.02f, Osc.Square, 1700f, 1200f, 0.04f, noise: 0.4f, lowpass: 0.6f, decay: 3f), 0.2f)), 0.6f)), 0.08f);

            // ... and going off at a touch, on its way past: shorter and tighter than the last one's Explode.
            Set(Sfx.GrenadeSkip, Takes(Variants, () => Finish(Mix(
                Tone(0.2f, S, 190f + (float)rng.NextDouble() * 30f, 52f, 0.6f, noise: 0.5f, lowpass: 0.24f, attack: 0.001f, decay: 2.8f),
                Hiss(0.09f, 900f, 5200f, 0.4f, 0.001f, 3f),
                Delay(Partials(0.12f, 1150f + (float)rng.NextDouble() * 160f, 0.05f, new[] { 1f, 2.7f }, new[] { 1f, 0.4f }, new[] { 1f, 0.5f }, 0.001f), 0.03f)), 0.55f)), 0.05f);

            // --- Nano Sprayer: a soft aerosol hiss with a faint sparkle of nanites. Raised every NanoHissEvery (0.3 s) while
            // it sprays, so the takes overlap into one steady mist.
            Set(Sfx.NanoSpray, Takes(Variants, () => Finish(Mix(
                Tremolo(Hiss(0.5f, 3000f, 9000f, 1f, 0.08f, 1.3f), 23f, 0.25f),
                Hiss(0.45f, 900f, 2500f, 0.35f, 0.06f, 1.5f),
                Tremolo(Tone(0.48f, Osc.Saw, 210f + (float)rng.NextDouble() * 50f, 230f, 0.5f, noise: 0.2f, lowpass: 0.3f, attack: 0.08f, decay: 1.2f), 31f, 0.6f),  // the swarm's buzz
                Crackle(0.4f, 6)), 0.17f)), 0.25f);

            // --- Live Wire (the Lifeline Tether): a short sharp zap, and the rope whipping round.
            Set(Sfx.WireShock, Takes(Variants, () => Finish(Mix(
                Tremolo(Tone(0.14f, Osc.Saw, 900f + (float)rng.NextDouble() * 200f, 240f, 0.5f, noise: 0.35f, lowpass: 0.5f, attack: 0.001f, decay: 2f), 70f, 0.7f),
                Hiss(0.03f, 2500f, 9000f, 0.6f, 0.0005f, 3f),
                Crackle(0.14f, 10)), 0.4f)), 0.08f);
            Set(Sfx.RopeSwing, Finish(Mix(
                Hiss(0.34f, 300f, 1700f, 0.9f, 0.14f, 1.2f),
                Tremolo(Tone(0.34f, Osc.Saw, 90f, 150f, 0.35f, lowpass: 0.3f, attack: 0.12f, decay: 1.2f), 44f, 0.5f)), 0.45f), 0.08f);

            // --- Scorpion (the Shoulder Minigun): the arm's servo whining up, the barrels in and drilling, and the fling.
            Set(Sfx.TailRise, Finish(Mix(
                Tremolo(Tone(0.28f, Osc.Saw, 240f, 760f, 0.4f, lowpass: 0.35f, attack: 0.02f, decay: 0.6f), 55f, 0.4f),
                Hiss(0.14f, 1500f, 5000f, 0.25f, 0.01f, 1.5f)), 0.34f), 0.1f);
            Set(Sfx.TailStab, Finish(Mix(
                MwThump(0.2f, 170f, 48f, 1f),
                Delay(Tremolo(Tone(0.58f, Osc.Saw, 130f, 210f, 0.55f, noise: 0.4f, lowpass: 0.45f, attack: 0.01f, decay: 0.5f), 38f, 0.85f), 0.03f),
                Delay(Hiss(0.56f, 1800f, 7000f, 0.3f, 0.02f, 0.7f), 0.03f)), 0.55f), 0.1f);
            Set(Sfx.TailFling, Finish(Mix(
                Hiss(0.34f, 250f, 2400f, 0.9f, 0.06f, 1.5f),
                Tone(0.24f, Osc.Saw, 700f, 220f, 0.3f, lowpass: 0.35f, attack: 0.01f, decay: 1.4f)), 0.46f), 0.1f);

            // --- Missile Circus (the Rocket Pod): the laser's blip on a mark, a ladder of whooshes going up, and one coming down.
            Set(Sfx.CircusMark, Finish(Mix(
                Tone(0.05f, Osc.Square, 1700f, 2100f, 0.3f, lowpass: 0.5f, attack: 0.001f, decay: 1.5f),
                Ping(0.1f, 2600f, 0.25f)), 0.28f), 0.02f);
            var climb = new float[6][];
            for (int i = 0; i < climb.Length; i++)
                climb[i] = Delay(Mix(Tone(0.5f, S, 300f + 50f * i, 1100f + 130f * i, 0.4f, noise: 0.9f, lowpass: 0.35f, attack: 0.02f, decay: 1.6f), Hiss(0.4f, 2400f, 7000f, 0.22f, 0.01f, 1.8f)), 0.075f * i);
            Set(Sfx.CircusUp, Finish(Mix(climb), 0.55f), 0.2f);
            Set(Sfx.CircusLand, Takes(Variants, () => Finish(Mix(
                MwThump(0.2f, 130f + (float)rng.NextDouble() * 40f, 42f, 1f),
                Hiss(0.22f, 300f, 4200f, 0.7f, 0.001f, 2.2f),
                Crackle(0.2f, 7)), 0.42f)), 0.03f);

            // --- Nailed Down (the Railspike): a spike driven in; the coils pulling, and every spike tearing out; the volley.
            Set(Sfx.SpikeStick, Takes(Variants, () => Finish(Mix(
                MwThump(0.09f, 190f, 70f, 0.9f),
                Ping(0.2f, 1900f + (float)rng.NextDouble() * 500f, 0.35f)), 0.5f)), 0.06f);
            Set(Sfx.SpikeRip, Finish(Mix(
                Tremolo(Tone(0.5f, Osc.Saw, 70f, 190f, 0.5f, lowpass: 0.3f, attack: 0.03f, decay: 1f), 60f, 0.5f),
                Hiss(0.22f, 1200f, 6500f, 0.7f, 0.002f, 1.6f),
                Delay(Ping(0.3f, 1500f, 0.4f), 0.3f), Delay(Ping(0.3f, 1860f, 0.35f), 0.35f), Delay(Ping(0.3f, 2240f, 0.3f), 0.39f)), 0.6f), 0.15f);
            Set(Sfx.SpikeFan, Finish(Mix(
                MwThump(0.2f, 150f, 45f, 1.1f),
                Tone(0.24f, Osc.Saw, 1500f, 180f, 0.5f, noise: 0.25f, lowpass: 0.55f, attack: 0.001f, decay: 2f),
                Hiss(0.2f, 1800f, 7500f, 0.6f, 0.001f, 2f)), 0.65f), 0.1f);

            // --- ... its swarm setting into crystal, and the crystal shattering.
            Set(Sfx.StatueSet, Finish(Room(Mix(
                Partials(0.6f, 1320f, 0.3f, new[] { 1f, 1.5f, 2.02f, 2.7f }, new[] { 1f, 0.7f, 0.5f, 0.4f }, new[] { 1f, 0.8f, 0.6f, 0.5f }, 0.04f),
                Hiss(0.35f, 4000f, 11000f, 0.35f, 0.12f, 1.2f),
                Crackle(0.4f, 18)), 0.3f), 0.5f), 0.1f);
            Set(Sfx.StatueSnap, Finish(Room(Mix(
                Tone(0.25f, S, 170f, 45f, 0.9f, noise: 0.3f, lowpass: 0.3f, attack: 0.001f, decay: 2.6f),
                Hiss(0.14f, 2500f, 12000f, 0.9f, 0.0005f, 2.4f),
                Partials(0.55f, 2100f, 0.35f, new[] { 1f, 1.41f, 1.93f, 2.6f, 3.3f }, new[] { 1f, 0.8f, 0.7f, 0.5f, 0.4f }, new[] { 1f, 0.8f, 0.6f, 0.5f, 0.4f }, 0.001f),
                Delay(Crackle(0.6f, 40), 0.03f)), 0.25f), 0.85f), 0.1f);

            // --- Defib Cannon: a capacitor thump and a crackling zap; the full charge adds a charged whine, a deeper discharge
            // and a ring (DefibFull plays on top of DefibShot).
            Set(Sfx.DefibShot, Takes(Variants, () => Finish(Mix(
                Tone(0.18f, S, 120f, 50f, 0.6f, lowpass: 0.3f, attack: 0.002f, decay: 2.5f),
                Hiss(0.02f, 3000f, 9000f, 0.6f, 0.0005f, 3f),
                Tremolo(Tone(0.16f, Osc.Saw, 1200f, 420f, 0.3f, noise: 0.25f, lowpass: 0.55f, decay: 1.8f), 95f, 0.6f),
                Crackle(0.15f, 6)), 0.5f)), 0.1f);
            Set(Sfx.DefibFull, Finish(Room(Mix(
                Tone(0.1f, S, 900f, 3600f, 0.12f, lowpass: 0.7f, attack: 0.01f, decay: 0.6f),                     // the capacitor's whine
                Delay(Tone(0.4f, S, 95f, 32f, 0.75f, lowpass: 0.2f, attack: 0.002f, decay: 2.2f), 0.06f),         // the discharge
                Delay(Tremolo(Tone(0.4f, Osc.Saw, 900f, 250f, 0.3f, noise: 0.3f, lowpass: 0.45f, decay: 1.6f), 60f, 0.7f), 0.06f),
                Delay(Crackle(0.35f, 14), 0.06f),
                Delay(Bell(0.5f, 2200f, 0.06f), 0.07f)), 0.2f), 0.62f), 0.2f);

            // --- ... its paddles rubbed together, and into the floor.
            Set(Sfx.PaddleRub, Finish(Mix(
                Tremolo(Hiss(0.46f, 1800f, 7000f, 0.5f, 0.05f, 0.5f), 9f, 0.8f),
                Tone(0.48f, S, 260f, 1500f, 0.24f, attack: 0.1f, decay: 0.3f),
                Crackle(0.45f, 22)), 0.5f), 0.1f);
            Set(Sfx.PaddleSlam, Finish(Room(Mix(
                Tone(0.6f, S, 120f, 30f, 1f, lowpass: 0.25f, attack: 0.001f, decay: 2.6f),
                Hiss(0.05f, 1500f, 9000f, 0.8f, 0.0005f, 3f),
                Tremolo(Tone(0.7f, Osc.Saw, 1100f, 160f, 0.3f, noise: 0.35f, lowpass: 0.5f, attack: 0.002f, decay: 1.6f), 52f, 0.7f),
                Delay(Crackle(0.7f, 30), 0.04f)), 0.3f), 0.95f), 0.1f);

            // --- Stasis Gun: an icy, glassy humming pulse. Raised every StasisPulseEvery (0.45 s) while the field is held.
            Set(Sfx.StasisShot, Takes(2, () => Finish(Room(Mix(
                Partials(0.55f, 880f + (float)rng.NextDouble() * 15f, 0.25f, new[] { 1f, 2.01f, 3.98f, 6.7f }, new[] { 1f, 0.45f, 0.2f, 0.1f }, new[] { 1f, 0.7f, 0.45f, 0.3f }, 0.04f),
                Tremolo(Tone(0.5f, S, 110f, 104f, 0.3f, attack: 0.05f, decay: 1.2f), 8f, 0.5f),                 // the hum
                Delay(Ping(0.4f, 3520f, 0.03f), 0.02f),                                                         // a glint of ice
                Hiss(0.35f, 5000f, 11000f, 0.08f, 0.05f, 2f)), 0.25f), 0.2f)), 0.3f);
        }
    }
}
