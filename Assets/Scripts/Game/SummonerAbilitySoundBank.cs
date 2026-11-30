using System;
using UnityEngine;

namespace Arena
{
    /// The Summoner's ability and ultimate sounds (Docs/AbilitySounds.md): abilities that used only shared cues, borrowed
    /// another weapon's or ability's, or had none. Each creature sounds like itself. All on the Effects volume.
    ///   AlphaHowl          Alpha Call: a lone wolf's howl over a growl.
    ///   BatSwarmCall       Bat Swarm: a low bell toll, a flurry of wings and squeaks.
    ///   QuakeStomp/Burrow  Earthquake: the stomp's crunch; the burrower digging off underground.
    ///   QuakeBreach/Sink   ... it bursts out of the rock with a screech; it grinds back down.
    ///   PactChains         Force Pact: chains rattling round a dark swelling chord.
    ///   PactReturn/Break   ... the thrall pulled back up in chains; the chain snapping and a ghostly wail.
    ///   GolemWallRise      Golem Wall: three stone slabs grinding up one after another.
    ///   GolemWallCrumble   ... a golem breaking into falling rubble.
    ///   HydraRise          Hydra: a water burst and three hissing heads growling together.
    ///   LandSharkSurface   Land Shark: a swirling puddle, a fin cutting through and two low "jaws" notes.
    ///   LandSharkBite      ... the leap out of the water, the jaws' snap, the splash back.
    ///   MendingWebSpin     Mending Web: silk zipping out, a spider's skitter, a soft healing chime.
    ///   PhoenixCry         Phoenix: a fiery raptor screech and a flame whoosh.
    ///   PhoenixPulse       ... its heal every 2 s: a soft warm whoosh and chime (quiet).
    ///   PhoenixRebirth     ... trading itself for a revive: a rising flame swell into bright bells and a cry.
    ///   SoulLanternLight   Soul Lantern: a hollow ghostly chime lighting.
    ///   SoulLanternWisp    ... each wisp flame it flicks: a small breathy fwip (quiet).
    ///   StampedeGate       Stampede: a spirit horn as the gate opens.
    ///   StampedeCharge     ... the herd thundering off (and back, mastered): hooves, rumble, a snort.
    ///   PhalanxGate        Bone Phalanx: a gate creaking open, bones rattling, two war-drum beats.
    ///   PhalanxBoneBreak   ... one skeleton snapping.
    ///   PhalanxCrumble     ... the whole line collapsing in a clatter.
    ///   BroodQueenDrop     Brood Queen: a silk line zipping down, skittering legs, a hiss.
    ///   BroodQueenLand     ... a heavy landing and her chittering screech.
    ///   BroodQueenSpit     ... a wet web spit.
    ///   HoneyRaidBuzz      Honey Raid: the giant bee's drone flying in.
    ///   HoneyRaidSplash    ... the glob landing: a thick gloopy splat.
    ///   HoneyRaidSet       ... the pool setting: a sugary crystal crackle.
    ///   LegionHowl         Legion: a war drum, a choir of howls, bats shrieking and a dark blood-moon chord.
    ///   TitanRise/Stand    Titan: a deep earth groan as it rises; the huge thud as it stands.
    ///   TitanStomp/Crumble ... its slam with a cracking shockwave; its long rubble avalanche.
    ///   OracleGong         Tortoise Oracle: a deep temple gong, slow clock ticks and water shimmer.
    ///   WorldTreeGrow      World Tree: creaking wood rising, rustling leaves and a warm swelling chord.
    ///   WorldTreeButterfly ... a butterfly's heal landing: a tiny two-note twinkle.
    ///   ArmadilloCurl      Iron Armadillo: armour plates clicking shut round a roll-up whoosh.
    ///   ArmadilloRam/Bounce ... ramming an enemy (a plated thump); bouncing off a wall (a ringing clang).
    ///   ArmadilloUncurl    ... the plates flicking open into the slam.
    ///   MammothRift        Mammoth Fall: an icy rift opening, glassy shimmer and wind.
    ///   MammothSlam        ... the landing: a huge thud, ice shattering and a gritty trumpet.
    ///   OctopusPop/Slap    Octopus Familiar: a bloop out of the splash; a wet arm smack.
    ///   OctopusBurst       ... bursting into ink: a squelchy splat and bubbles.
    ///   TuskerTrumpet      Tidal Tusker: an elephant's bright trumpet over a rising water swell.
    ///   TuskerStomp        ... its stomp: a heavy thud and a big splash.
    public partial class SoundBank
    {
        /// A voice gliding through `contour` (Hz, evenly spread over dur) with vibrato (`vibHz`, `vib` a fraction of the
        /// pitch), an `attack`/`release` (s) envelope and a one-pole lowpass: howls, cries, trumpets.
        float[] SmGlide(float dur, Osc osc, float[] contour, float vol, float vibHz, float vib, float lowpass,
                        float attack, float release, float noise = 0f)
        {
            int n = (int)(dur * Rate);
            var data = new float[n];
            double phase = 0;
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, u = (float)i / n;
                float at = u * (contour.Length - 1);
                int k = Math.Min(contour.Length - 2, (int)at);
                float f = Mathf.Lerp(contour[k], contour[k + 1], at - k) * (1f + vib * Mathf.Sin(2f * Mathf.PI * vibHz * t));
                phase += f / Rate;
                float p = (float)(phase - Math.Floor(phase));
                float x;
                switch (osc)
                {
                    case Osc.Square: x = p < 0.5f ? 1f : -1f; break;
                    case Osc.Triangle: x = 4f * Mathf.Abs(p - 0.5f) - 1f; break;
                    case Osc.Saw: x = 2f * p - 1f; break;
                    default: x = Mathf.Sin(2f * Mathf.PI * p); break;
                }
                if (noise > 0f)
                    x = x * (1f - noise) + ((float)rng.NextDouble() * 2f - 1f) * noise;
                y += lowpass * (x - y);
                float env = Mathf.Min(1f, t / attack) * Mathf.Min(1f, (dur - t) / release);
                data[i] = y * env * vol;
            }
            return data;
        }

        /// A heavy low impact: a sine drop with a puff of crunch.
        float[] SmThud(float dur, float f0, float f1, float vol, float crunch) => Mix(
            Tone(dur, Osc.Sine, f0, f1, vol, attack: 0.002f, decay: 3f),
            Tone(dur * 0.6f, Osc.Sine, 900f, 200f, vol * crunch, noise: 1f, lowpass: 0.15f, attack: 0.002f, decay: 3f));

        /// `count` dry knocks (bone, plate, chitin) between `lo` and `hi` Hz over `span` s, randomly placed.
        float[] SmClacks(int count, float span, float lo, float hi, float vol)
        {
            var layers = new float[count][];
            for (int k = 0; k < count; k++)
            {
                float f = lo + (float)rng.NextDouble() * (hi - lo);
                layers[k] = Delay(Tone(0.035f, Osc.Triangle, f, f * 0.65f, vol * (0.6f + 0.4f * (float)rng.NextDouble()), noise: 0.5f,
                    lowpass: 0.5f, attack: 0.001f, decay: 4f), span * k / count + (float)rng.NextDouble() * span / count);
            }
            return Mix(layers);
        }

        /// Hoof beats: `count` low thumps over `span` s.
        float[] SmHooves(int count, float span, float vol)
        {
            var layers = new float[count][];
            for (int k = 0; k < count; k++)
            {
                float f = 70f + (float)rng.NextDouble() * 60f;
                layers[k] = Delay(Mix(
                    Tone(0.09f, Osc.Sine, f * 1.8f, f, vol, attack: 0.001f, decay: 3f),
                    Tone(0.05f, Osc.Sine, 1200f, 400f, vol * 0.35f, noise: 1f, lowpass: 0.25f, attack: 0.001f, decay: 3f)),
                    (float)rng.NextDouble() * span);
            }
            return Mix(layers);
        }

        void BuildSummonerAbilities()
        {
            const Osc S = Osc.Sine, Sq = Osc.Square, Tri = Osc.Triangle, Saw = Osc.Saw;

            // --- Alpha Call: one wolf's howl, a growl under its start.
            Set(Sfx.AlphaHowl, Finish(Room(Mix(
                Tremolo(Tone(0.35f, Saw, 95f, 80f, 0.35f, noise: 0.3f, lowpass: 0.06f, attack: 0.03f, decay: 1.5f), 24f, 0.6f),
                Delay(SmGlide(1.3f, Tri, new[] { 360f, 520f, 600f, 590f, 520f, 400f }, 0.45f, 5f, 0.012f, 0.25f, 0.2f, 0.45f), 0.1f),
                Delay(SmGlide(1.3f, S, new[] { 720f, 1040f, 1200f, 1180f, 1040f, 800f }, 0.12f, 5f, 0.012f, 0.6f, 0.25f, 0.45f), 0.1f)), 0.35f), 0.5f), 0.5f);

            // --- Bat Swarm: a low bell toll, wings and squeaks.
            var squeaks = new float[7][];
            for (int k = 0; k < squeaks.Length; k++)
            {
                float f = 3200f + 1800f * (float)rng.NextDouble();
                squeaks[k] = Delay(Tone(0.05f, S, f, f * 1.35f, 0.18f, attack: 0.003f, decay: 2f), 0.1f + 0.09f * k + 0.04f * (float)rng.NextDouble());
            }
            Set(Sfx.BatSwarmCall, Finish(Mix(
                Bell(1.3f, 196f, 0.45f),
                Delay(Tremolo(Tone(0.85f, S, 900f, 600f, 0.4f, noise: 1f, lowpass: 0.12f, attack: 0.1f, decay: 1.4f), 26f, 0.9f), 0.08f),
                Mix(squeaks)), 0.5f), 0.3f);

            // --- Earthquake: the stomp, the dig, the breach and the sinking.
            Set(Sfx.QuakeStomp, Finish(Mix(
                SmThud(0.45f, 85f, 32f, 0.9f, 0.4f),
                Crackle(0.35f, 14),
                Delay(Tremolo(Tone(0.6f, S, 55f, 40f, 0.35f, noise: 0.5f, lowpass: 0.04f, attack: 0.05f, decay: 1.6f), 18f, 0.5f), 0.1f)), 0.6f), 0.2f);
            Set(Sfx.QuakeBurrow, Finish(Mix(
                Tremolo(Tone(0.9f, S, 60f, 90f, 0.6f, noise: 0.7f, lowpass: 0.05f, attack: 0.15f, decay: 1.3f), 13f, 0.7f),
                Delay(Crackle(0.7f, 10), 0.1f)), 0.38f), 0.2f);
            Set(Sfx.QuakeBreach, Finish(Room(Mix(
                SmThud(0.5f, 110f, 40f, 0.8f, 0.7f),
                Crackle(0.5f, 22),
                Delay(Tremolo(SmGlide(0.4f, Saw, new[] { 260f, 420f, 300f, 180f }, 0.3f, 7f, 0.02f, 0.18f, 0.03f, 0.2f, noise: 0.2f), 32f, 0.5f), 0.08f)), 0.2f), 0.6f), 0.2f);
            Set(Sfx.QuakeSink, Finish(Mix(
                Tremolo(Tone(0.7f, S, 90f, 45f, 0.6f, noise: 0.6f, lowpass: 0.05f, attack: 0.04f, decay: 1.5f), 16f, 0.6f),
                Crackle(0.5f, 8)), 0.4f), 0.2f);

            // --- Force Pact: chains and a dark chord; the thrall's return; the snap.
            var links = new float[9][];
            for (int k = 0; k < links.Length; k++)
                links[k] = Delay(Partials(0.12f, 1900f + 900f * (float)rng.NextDouble(), 0.18f, new[] { 1f, 1.52f, 2.3f }, new[] { 1f, 0.6f, 0.4f },
                    new[] { 1f, 0.7f, 0.5f }, 0.001f), 0.05f + 0.07f * k + 0.03f * (float)rng.NextDouble());
            Set(Sfx.PactChains, Finish(Room(Mix(
                Mix(links),
                SmGlide(1.1f, Saw, new[] { 110f, 110f }, 0.25f, 0f, 0f, 0.05f, 0.35f, 0.4f),
                SmGlide(1.1f, Saw, new[] { 130.8f, 123.5f }, 0.2f, 0f, 0f, 0.05f, 0.35f, 0.4f),
                Tone(0.8f, S, 1400f, 600f, 0.12f, noise: 1f, lowpass: 0.2f, attack: 0.3f, decay: 1.2f)), 0.3f), 0.5f), 0.3f);
            var relinks = new float[5][];
            for (int k = 0; k < relinks.Length; k++)
                relinks[k] = Delay(Partials(0.1f, 2100f + 700f * (float)rng.NextDouble(), 0.15f, new[] { 1f, 1.52f }, new[] { 1f, 0.5f },
                    new[] { 1f, 0.6f }, 0.001f), 0.3f + 0.05f * k);
            Set(Sfx.PactReturn, Finish(Mix(
                Reverse(Tone(0.4f, S, 1600f, 300f, 0.35f, noise: 1f, lowpass: 0.15f, decay: 2f)),
                Mix(relinks),
                Delay(SmThud(0.25f, 100f, 50f, 0.5f, 0.3f), 0.4f)), 0.45f), 0.3f);
            Set(Sfx.PactBreak, Finish(Room(Mix(
                Partials(0.25f, 2400f, 0.4f, new[] { 1f, 1.52f, 2.3f, 3.1f }, new[] { 1f, 0.7f, 0.5f, 0.3f }, new[] { 1f, 0.6f, 0.4f, 0.3f }, 0.001f),
                Tone(0.05f, S, 5000f, 2000f, 0.3f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Delay(SmGlide(0.7f, S, new[] { 700f, 560f, 380f }, 0.18f, 6f, 0.03f, 0.3f, 0.1f, 0.4f, noise: 0.3f), 0.08f)), 0.3f), 0.45f), 0.2f);

            // --- Golem Wall: three slabs up in turn; a golem crumbling.
            var slabs = new float[3][];
            for (int k = 0; k < 3; k++)
                slabs[k] = Delay(Mix(
                    Tremolo(Tone(0.3f, S, 65f + 8f * k, 95f, 0.4f, noise: 0.6f, lowpass: 0.06f, attack: 0.05f, decay: 1.5f), 20f, 0.4f),
                    Delay(SmThud(0.25f, 95f - 10f * k, 38f, 0.75f, 0.45f), 0.2f)), 0.14f * k);
            Set(Sfx.GolemWallRise, Finish(Room(Mix(Mix(slabs), Delay(Crackle(0.5f, 10), 0.1f)), 0.2f), 0.6f), 0.3f);
            Set(Sfx.GolemWallCrumble, Finish(Mix(
                SmThud(0.3f, 120f, 45f, 0.6f, 0.6f),
                Crackle(0.7f, 26),
                Tone(0.7f, S, 700f, 150f, 0.25f, noise: 1f, lowpass: 0.1f, attack: 0.02f, decay: 1.6f)), 0.5f), 0.15f);

            // --- Hydra: a water burst, then three heads hissing and growling together.
            var heads = new float[3][];
            for (int k = 0; k < 3; k++)
                heads[k] = Delay(Mix(
                    Tone(0.35f, S, 6000f, 3500f, 0.18f, noise: 1f, lowpass: 0.6f, attack: 0.03f, decay: 1.6f),
                    Tremolo(SmGlide(0.5f, Saw, new[] { 110f + 30f * k, 150f + 35f * k, 120f + 25f * k }, 0.25f, 0f, 0f, 0.12f, 0.05f, 0.2f, noise: 0.2f), 30f + 6f * k, 0.6f)),
                    0.12f + 0.12f * k);
            Set(Sfx.HydraRise, Finish(Room(Mix(
                Tone(0.4f, S, 3000f, 600f, 0.4f, noise: 1f, lowpass: 0.3f, attack: 0.003f, decay: 2.5f),
                Plips(0.4f, 6, 0.1f, 500f, 1200f),
                Mix(heads)), 0.2f), 0.55f), 0.3f);

            // --- Land Shark: the puddle and fin with the two low notes; the leap and bite.
            Set(Sfx.LandSharkSurface, Finish(Mix(
                Tone(0.6f, S, 380f, 160f, 0.3f, noise: 1f, lowpass: 0.06f, attack: 0.1f, decay: 1.5f),
                Plips(0.5f, 5, 0.08f, 300f, 800f),
                Delay(Tone(0.4f, S, 2500f, 1200f, 0.12f, noise: 1f, lowpass: 0.4f, attack: 0.15f, decay: 1.5f), 0.15f),
                SmGlide(0.32f, Saw, new[] { 82.4f, 82.4f }, 0.4f, 0f, 0f, 0.05f, 0.01f, 0.12f),
                Delay(SmGlide(0.4f, Saw, new[] { 87.3f, 87.3f }, 0.45f, 0f, 0f, 0.05f, 0.01f, 0.2f), 0.38f)), 0.5f), 0.4f);
            Set(Sfx.LandSharkBite, Finish(Mix(
                Tone(0.35f, S, 3500f, 700f, 0.45f, noise: 1f, lowpass: 0.35f, attack: 0.003f, decay: 2.4f),
                Delay(Tone(0.03f, Sq, 400f, 120f, 0.7f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 3f), 0.16f),
                Delay(Tone(0.04f, Sq, 300f, 90f, 0.7f, noise: 0.5f, lowpass: 0.4f, attack: 0.001f, decay: 3f), 0.2f),
                Delay(SmThud(0.2f, 120f, 50f, 0.4f, 0.2f), 0.18f),
                Delay(Mix(Tone(0.45f, S, 1800f, 300f, 0.35f, noise: 1f, lowpass: 0.2f, attack: 0.01f, decay: 2f), Plips(0.4f, 7, 0.09f, 400f, 1200f)), 0.32f)), 0.6f), 0.2f);

            // --- Mending Web: silk, a skitter and a soft chime.
            var zips = new float[3][];
            for (int k = 0; k < 3; k++)
                zips[k] = Delay(Tone(0.12f, S, 7000f, 3000f, 0.2f, noise: 1f, lowpass: 0.7f, attack: 0.01f, decay: 2f), 0.11f * k);
            Set(Sfx.MendingWebSpin, Finish(Mix(
                Mix(zips),
                Delay(SmClacks(10, 0.4f, 2500f, 4000f, 0.1f), 0.05f),
                Delay(Bell(0.6f, 1318f, 0.15f), 0.3f),
                Delay(Bell(0.6f, 1760f, 0.1f), 0.38f)), 0.36f), 0.2f);

            // --- Phoenix: the cry, the pulse, the rebirth.
            Set(Sfx.PhoenixCry, Finish(Room(Mix(
                Reverse(Tone(0.4f, S, 2400f, 500f, 0.35f, noise: 1f, lowpass: 0.2f, decay: 2f)),
                Delay(SmGlide(0.55f, Saw, new[] { 1500f, 2300f, 2200f, 1500f }, 0.28f, 18f, 0.02f, 0.3f, 0.02f, 0.25f, noise: 0.15f), 0.3f),
                Delay(Crackle(0.5f, 10), 0.35f),
                Delay(Bell(0.6f, 2093f, 0.1f), 0.32f)), 0.25f), 0.5f), 0.3f);
            Set(Sfx.PhoenixPulse, Finish(Mix(
                Tone(0.5f, S, 300f, 900f, 0.4f, noise: 1f, lowpass: 0.08f, attack: 0.12f, decay: 1.5f),
                Delay(Bell(0.5f, 1175f, 0.15f), 0.08f)), 0.2f), 0.5f);
            Set(Sfx.PhoenixRebirth, Finish(Room(Mix(
                Reverse(Tone(0.7f, S, 3000f, 200f, 0.5f, noise: 1f, lowpass: 0.15f, decay: 2f)),
                Delay(Mix(Bell(1.2f, 1047f, 0.25f), Bell(1.2f, 1319f, 0.2f), Bell(1.2f, 1568f, 0.18f)), 0.65f),
                Delay(SmGlide(0.5f, Saw, new[] { 1800f, 2600f, 2000f }, 0.2f, 18f, 0.02f, 0.3f, 0.02f, 0.25f, noise: 0.15f), 0.7f),
                Delay(Crackle(0.8f, 14), 0.6f)), 0.3f), 0.55f), 0.4f);

            // --- Soul Lantern: a hollow ghost chime; its wisp flames.
            Set(Sfx.SoulLanternLight, Finish(Room(Mix(
                Tone(0.7f, S, 240f, 480f, 0.35f, noise: 0.7f, lowpass: 0.1f, attack: 0.3f, decay: 1.2f),
                Tremolo(Delay(Bell(1f, 880f, 0.3f), 0.2f), 6f, 0.5f),
                Tremolo(Delay(Bell(1f, 1318f, 0.2f), 0.28f), 6f, 0.5f)), 0.35f), 0.4f), 0.3f);
            Set(Sfx.SoulLanternWisp, Takes(3, () => Finish(Mix(
                Tone(0.14f, S, 1400f, 600f, 0.4f, noise: 1f, lowpass: 0.18f, attack: 0.02f, decay: 2f),
                Tone(0.14f, S, 600f + 80f * (float)rng.NextDouble(), 900f, 0.15f, attack: 0.02f, decay: 2f)), 0.16f)), 0.1f);

            // --- Stampede: the spirit horn at the gate; the herd's charge.
            Set(Sfx.StampedeGate, Finish(Room(Mix(
                SmGlide(0.9f, Saw, new[] { 147f, 165f, 165f, 160f }, 0.4f, 4.5f, 0.008f, 0.08f, 0.12f, 0.35f),
                SmGlide(0.9f, Saw, new[] { 220f, 247f, 247f, 240f }, 0.15f, 4.5f, 0.008f, 0.08f, 0.15f, 0.35f),
                Delay(Tone(0.7f, S, 2000f, 3500f, 0.08f, noise: 0.6f, lowpass: 0.4f, attack: 0.3f, decay: 1.2f), 0.2f)), 0.4f), 0.5f), 0.3f);
            Set(Sfx.StampedeCharge, Finish(Mix(
                SmHooves(26, 1.1f, 0.4f),
                Tremolo(Tone(1.3f, S, 50f, 45f, 0.4f, noise: 0.6f, lowpass: 0.04f, attack: 0.15f, decay: 1.2f), 11f, 0.4f),
                Delay(Tone(0.22f, S, 900f, 300f, 0.18f, noise: 1f, lowpass: 0.2f, attack: 0.02f, decay: 2f), 0.15f)), 0.55f), 0.3f);

            // --- Bone Phalanx: the gate, a bone snapping, the line collapsing.
            Set(Sfx.PhalanxGate, Finish(Room(Mix(
                Tremolo(SmGlide(0.7f, Saw, new[] { 180f, 140f, 210f, 160f }, 0.18f, 0f, 0f, 0.1f, 0.05f, 0.2f, noise: 0.2f), 9f, 0.7f),
                Delay(SmClacks(18, 0.6f, 700f, 1500f, 0.35f), 0.2f),
                Delay(SmThud(0.3f, 90f, 45f, 0.7f, 0.25f), 0.5f),
                Delay(SmThud(0.3f, 90f, 45f, 0.7f, 0.25f), 0.8f)), 0.25f), 0.55f), 0.3f);
            Set(Sfx.PhalanxBoneBreak, Takes(3, () => Finish(Mix(
                Tone(0.03f, Tri, 2400f, 1200f, 0.7f, noise: 0.6f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                SmClacks(4, 0.15f, 800f, 1400f, 0.35f)), 0.32f)), 0.08f);
            Set(Sfx.PhalanxCrumble, Finish(Room(Mix(
                SmClacks(40, 0.9f, 600f, 1600f, 0.35f),
                Tone(0.9f, S, 900f, 200f, 0.18f, noise: 1f, lowpass: 0.1f, attack: 0.05f, decay: 1.4f),
                SmThud(0.3f, 80f, 40f, 0.4f, 0.3f)), 0.2f), 0.5f), 0.3f);

            // --- Brood Queen: the drop, the landing, the web spit.
            Set(Sfx.BroodQueenDrop, Finish(Mix(
                Tone(0.5f, S, 4000f, 900f, 0.25f, noise: 1f, lowpass: 0.5f, attack: 0.02f, decay: 1.6f),
                Delay(SmClacks(14, 0.4f, 1800f, 3000f, 0.18f), 0.25f),
                Delay(Tone(0.4f, S, 5000f, 3000f, 0.18f, noise: 1f, lowpass: 0.7f, attack: 0.1f, decay: 1.6f), 0.4f)), 0.45f), 0.3f);
            Set(Sfx.BroodQueenLand, Finish(Room(Mix(
                SmThud(0.4f, 100f, 38f, 0.9f, 0.5f),
                SmClacks(8, 0.15f, 1200f, 2200f, 0.3f),
                Delay(Tremolo(SmGlide(0.55f, Sq, new[] { 900f, 1150f, 800f }, 0.15f, 0f, 0f, 0.25f, 0.02f, 0.25f, noise: 0.25f), 42f, 0.8f), 0.12f)), 0.2f), 0.6f), 0.3f);
            Set(Sfx.BroodQueenSpit, Takes(2, () => Finish(Mix(
                Tone(0.12f, S, 1500f, 400f, 0.5f, noise: 1f, lowpass: 0.3f, attack: 0.002f, decay: 2.5f),
                Tone(0.1f, S, 260f, 520f, 0.35f, attack: 0.003f, decay: 2f),
                Delay(Tone(0.15f, S, 700f, 250f, 0.2f, noise: 1f, lowpass: 0.12f, attack: 0.005f, decay: 2f), 0.12f)), 0.3f)), 0.2f);

            // --- Honey Raid: the giant bee's drone, the glob's splat, the pool setting.
            Set(Sfx.HoneyRaidBuzz, Finish(Mix(
                Tremolo(SmGlide(1.2f, Saw, new[] { 105f, 125f, 135f, 115f }, 0.45f, 0f, 0f, 0.12f, 0.4f, 0.35f), 32f, 0.55f),
                Tremolo(SmGlide(1.2f, Saw, new[] { 210f, 250f, 270f, 230f }, 0.15f, 0f, 0f, 0.2f, 0.4f, 0.35f), 32f, 0.55f)), 0.45f), 0.3f);
            var gloops = new float[5][];
            for (int k = 0; k < gloops.Length; k++)
                gloops[k] = Delay(Tone(0.12f, S, 140f + 60f * k, 380f + 50f * k, 0.25f, attack: 0.01f, decay: 2f), 0.12f + 0.08f * k + 0.03f * (float)rng.NextDouble());
            Set(Sfx.HoneyRaidSplash, Finish(Mix(
                SmThud(0.3f, 90f, 40f, 0.6f, 0.2f),
                Tone(0.45f, S, 900f, 200f, 0.4f, noise: 1f, lowpass: 0.08f, attack: 0.005f, decay: 2f),
                Mix(gloops)), 0.55f), 0.3f);
            Set(Sfx.HoneyRaidSet, Finish(Mix(
                Crackle(0.5f, 18),
                Delay(Bell(0.4f, 2637f, 0.08f), 0.1f),
                Delay(Bell(0.4f, 3136f, 0.06f), 0.22f),
                Tone(0.5f, S, 3000f, 5000f, 0.06f, noise: 1f, lowpass: 0.6f, attack: 0.1f, decay: 1.5f)), 0.3f), 0.3f);

            // --- Legion: the blood moon rising.
            var howls = new float[4][];
            float[] base_ = { 330f, 440f, 392f, 294f };
            for (int k = 0; k < howls.Length; k++)
            {
                float b = base_[k];
                howls[k] = Delay(SmGlide(1.5f, Tri, new[] { b, b * 1.4f, b * 1.55f, b * 1.5f, b * 1.25f, b * 0.95f }, 0.3f, 4.5f + k, 0.012f, 0.25f, 0.2f, 0.5f), 0.15f + 0.2f * k);
            }
            var shrieks = new float[8][];
            for (int k = 0; k < shrieks.Length; k++)
            {
                float f = 3500f + 2500f * (float)rng.NextDouble();
                shrieks[k] = Delay(Tone(0.06f, S, f, f * 1.3f, 0.12f, attack: 0.003f, decay: 2f), 0.6f + 0.1f * k + 0.05f * (float)rng.NextDouble());
            }
            Set(Sfx.LegionHowl, Finish(Room(Mix(
                SmThud(0.6f, 70f, 30f, 0.9f, 0.3f),
                Delay(SmThud(0.5f, 65f, 30f, 0.6f, 0.2f), 0.45f),
                SmGlide(2.2f, Saw, new[] { 73.4f, 73.4f }, 0.2f, 0f, 0f, 0.04f, 0.5f, 0.6f),
                SmGlide(2.2f, Saw, new[] { 87.3f, 87.3f }, 0.17f, 0f, 0f, 0.04f, 0.5f, 0.6f),
                SmGlide(2.2f, Saw, new[] { 110f, 103.8f }, 0.15f, 0f, 0f, 0.04f, 0.5f, 0.6f),
                Mix(howls),
                Mix(shrieks)), 0.4f), 0.62f), 0.5f);

            // --- Titan: the rise, standing, its slam, its crumble.
            Set(Sfx.TitanRise, Finish(Room(Mix(
                Tremolo(Tone(1.4f, S, 38f, 70f, 0.8f, noise: 0.5f, lowpass: 0.04f, attack: 0.4f, decay: 1.1f), 9f, 0.5f),
                Tone(1.2f, S, 300f, 600f, 0.2f, noise: 1f, lowpass: 0.06f, attack: 0.5f, decay: 1.2f),
                Delay(Crackle(1f, 20), 0.2f)), 0.3f), 0.6f), 0.5f);
            Set(Sfx.TitanStand, Finish(Room(Mix(
                SmThud(0.8f, 70f, 25f, 1f, 0.5f),
                Delay(Tremolo(Tone(0.8f, S, 45f, 35f, 0.4f, noise: 0.5f, lowpass: 0.04f, attack: 0.05f, decay: 1.4f), 12f, 0.5f), 0.1f),
                Crackle(0.4f, 12)), 0.3f), 0.7f), 0.3f);
            Set(Sfx.TitanStomp, Finish(Room(Mix(
                SmThud(0.7f, 90f, 28f, 1f, 0.7f),
                Crackle(0.5f, 24),
                Delay(Tone(0.6f, S, 1500f, 250f, 0.3f, noise: 1f, lowpass: 0.1f, attack: 0.02f, decay: 1.6f), 0.05f)), 0.3f), 0.7f), 0.25f);
            Set(Sfx.TitanCrumble, Finish(Room(Mix(
                SmThud(0.5f, 80f, 30f, 0.7f, 0.5f),
                Crackle(1.4f, 45),
                Tone(1.4f, S, 800f, 120f, 0.3f, noise: 1f, lowpass: 0.06f, attack: 0.05f, decay: 1.3f),
                Delay(SmThud(0.4f, 70f, 30f, 0.5f, 0.4f), 0.5f),
                Delay(SmThud(0.4f, 60f, 30f, 0.4f, 0.4f), 0.9f)), 0.25f), 0.6f), 0.4f);

            // --- Tortoise Oracle: a deep gong, slow clock ticks, water shimmer.
            var ticks = new float[5][];
            for (int k = 0; k < ticks.Length; k++)
                ticks[k] = Delay(Tone(0.025f, Tri, k % 2 == 0 ? 2200f : 1800f, 1400f, 0.25f, noise: 0.3f, lowpass: 0.6f, attack: 0.001f, decay: 4f), 0.35f + 0.4f * k);
            Set(Sfx.OracleGong, Finish(Room(Mix(
                Partials(2.6f, 98f, 0.6f, new[] { 1f, 1.48f, 2.03f, 2.74f, 3.6f }, new[] { 1f, 0.6f, 0.45f, 0.3f, 0.18f }, new[] { 1f, 0.8f, 0.6f, 0.4f, 0.3f }, 0.01f),
                Mix(ticks),
                Delay(Plips(1.2f, 6, 0.05f, 1200f, 2400f), 0.4f)), 0.3f), 0.55f), 0.5f);

            // --- World Tree: wood creaking up, leaves and a warm chord; a butterfly's twinkle.
            Set(Sfx.WorldTreeGrow, Finish(Room(Mix(
                Tremolo(Tone(1.1f, Saw, 90f, 150f, 0.3f, lowpass: 0.07f, attack: 0.15f, decay: 1.4f), 7f, 0.7f),
                Delay(Tone(0.9f, S, 3500f, 2200f, 0.2f, noise: 1f, lowpass: 0.35f, attack: 0.2f, decay: 1.4f), 0.2f),
                Delay(SmGlide(1.6f, S, new[] { 262f, 262f }, 0.2f, 0f, 0f, 1f, 0.5f, 0.7f), 0.3f),
                Delay(SmGlide(1.5f, S, new[] { 330f, 330f }, 0.17f, 0f, 0f, 1f, 0.5f, 0.7f), 0.4f),
                Delay(SmGlide(1.4f, S, new[] { 392f, 392f }, 0.15f, 0f, 0f, 1f, 0.5f, 0.7f), 0.5f),
                Delay(SmGlide(1.3f, S, new[] { 523f, 523f }, 0.12f, 0f, 0f, 1f, 0.5f, 0.7f), 0.6f)), 0.3f), 0.5f), 0.5f);
            Set(Sfx.WorldTreeButterfly, Takes(3, () => Finish(Mix(
                Bell(0.25f, 2349f + 200f * (float)rng.NextDouble(), 0.2f),
                Delay(Bell(0.25f, 3136f, 0.15f), 0.06f)), 0.14f)), 0.12f);

            // --- Iron Armadillo: the curl, a ram, a wall bounce, the uncurl.
            var plates = new float[8][];
            for (int k = 0; k < plates.Length; k++)
                plates[k] = Delay(Partials(0.06f, 1100f + 120f * k, 0.3f, new[] { 1f, 2.4f }, new[] { 1f, 0.4f }, new[] { 1f, 0.5f }, 0.001f), 0.045f * k);
            Set(Sfx.ArmadilloCurl, Finish(Mix(
                Mix(plates),
                Tone(0.45f, S, 300f, 1200f, 0.25f, noise: 1f, lowpass: 0.12f, attack: 0.1f, decay: 1.5f),
                Delay(SmThud(0.2f, 140f, 70f, 0.5f, 0.2f), 0.36f)), 0.45f), 0.3f);
            Set(Sfx.ArmadilloRam, Takes(3, () => Finish(Mix(
                SmThud(0.2f, 130f, 55f, 0.8f, 0.4f),
                Partials(0.15f, 700f + 100f * (float)rng.NextDouble(), 0.25f, new[] { 1f, 2.1f, 3.3f }, new[] { 1f, 0.5f, 0.3f }, new[] { 1f, 0.6f, 0.4f }, 0.001f)), 0.45f)), 0.06f);
            Set(Sfx.ArmadilloBounce, Finish(Mix(
                SmThud(0.25f, 110f, 45f, 0.8f, 0.5f),
                Partials(0.5f, 420f, 0.35f, new[] { 1f, 2.76f, 4.1f }, new[] { 1f, 0.5f, 0.3f }, new[] { 1f, 0.5f, 0.3f }, 0.001f),
                Tone(0.3f, S, 220f, 520f, 0.2f, attack: 0.005f, decay: 2f)), 0.55f), 0.1f);
            var unplates = new float[6][];
            for (int k = 0; k < unplates.Length; k++)
                unplates[k] = Delay(Partials(0.06f, 1900f - 130f * k, 0.25f, new[] { 1f, 2.4f }, new[] { 1f, 0.4f }, new[] { 1f, 0.5f }, 0.001f), 0.035f * k);
            Set(Sfx.ArmadilloUncurl, Finish(Room(Mix(
                Mix(unplates),
                Delay(SmThud(0.6f, 85f, 30f, 1f, 0.6f), 0.18f),
                Delay(Crackle(0.4f, 14), 0.2f)), 0.25f), 0.65f), 0.3f);

            // --- Mammoth Fall: the icy rift; the landing with its trumpet.
            Set(Sfx.MammothRift, Finish(Room(Mix(
                Reverse(Mix(Bell(1f, 1568f, 0.2f), Bell(1f, 2349f, 0.15f))),
                Tone(1.1f, S, 600f, 1400f, 0.25f, noise: 1f, lowpass: 0.08f, attack: 0.4f, decay: 1.2f),
                Tremolo(Tone(1.1f, S, 45f, 55f, 0.4f, noise: 0.4f, lowpass: 0.04f, attack: 0.3f, decay: 1.2f), 7f, 0.5f)), 0.35f), 0.5f), 0.5f);
            var shards = new float[6][];
            for (int k = 0; k < shards.Length; k++)
                shards[k] = Delay(Bell(0.25f, 2500f + 2000f * (float)rng.NextDouble(), 0.1f), 0.04f + 0.05f * k);
            Set(Sfx.MammothSlam, Finish(Room(Mix(
                SmThud(0.8f, 75f, 25f, 1f, 0.7f),
                Crackle(0.5f, 24),
                Mix(shards),
                Delay(SmGlide(0.9f, Saw, new[] { 280f, 400f, 420f, 360f, 300f }, 0.35f, 9f, 0.02f, 0.14f, 0.06f, 0.3f, noise: 0.15f), 0.25f)), 0.3f), 0.7f), 0.3f);

            // --- Octopus Familiar: the pop, a slap, the ink burst.
            Set(Sfx.OctopusPop, Finish(Mix(
                Tone(0.2f, S, 180f, 700f, 0.5f, attack: 0.005f, decay: 1.8f),
                Tone(0.25f, S, 1500f, 400f, 0.3f, noise: 1f, lowpass: 0.2f, attack: 0.003f, decay: 2.5f),
                Delay(Plips(0.35f, 5, 0.12f, 400f, 1000f), 0.1f)), 0.45f), 0.3f);
            Set(Sfx.OctopusSlap, Takes(3, () => Finish(Mix(
                Tone(0.08f, S, 2000f, 600f, 0.6f, noise: 1f, lowpass: 0.35f, attack: 0.001f, decay: 3f),
                Tone(0.1f, S, 180f + 40f * (float)rng.NextDouble(), 90f, 0.5f, attack: 0.002f, decay: 3f)), 0.3f)), 0.06f);
            Set(Sfx.OctopusBurst, Finish(Mix(
                Tone(0.4f, S, 1200f, 200f, 0.5f, noise: 1f, lowpass: 0.12f, attack: 0.003f, decay: 2f),
                SmThud(0.25f, 150f, 60f, 0.4f, 0.2f),
                Delay(Plips(0.6f, 10, 0.1f, 250f, 700f), 0.08f)), 0.5f), 0.3f);

            // --- Tidal Tusker: the trumpet over a water swell; the stomp and splash.
            Set(Sfx.TuskerTrumpet, Finish(Room(Mix(
                Reverse(Tone(0.6f, S, 1800f, 300f, 0.35f, noise: 1f, lowpass: 0.15f, decay: 2f)),
                Delay(SmGlide(0.8f, Saw, new[] { 480f, 700f, 720f, 680f, 560f }, 0.4f, 11f, 0.025f, 0.22f, 0.04f, 0.3f, noise: 0.1f), 0.45f),
                Delay(SmGlide(0.8f, Saw, new[] { 960f, 1400f, 1440f, 1360f, 1120f }, 0.1f, 11f, 0.025f, 0.3f, 0.04f, 0.3f), 0.45f),
                Delay(Plips(0.5f, 6, 0.08f, 500f, 1200f), 0.3f)), 0.3f), 0.55f), 0.4f);
            Set(Sfx.TuskerStomp, Finish(Mix(
                SmThud(0.5f, 85f, 30f, 1f, 0.4f),
                Delay(Tone(0.55f, S, 3000f, 500f, 0.5f, noise: 1f, lowpass: 0.3f, attack: 0.005f, decay: 2.2f), 0.03f),
                Delay(Plips(0.6f, 10, 0.1f, 500f, 1400f), 0.15f)), 0.65f), 0.25f);

            Jitter(0.06f, Sfx.AlphaHowl, Sfx.BatSwarmCall, Sfx.QuakeStomp, Sfx.QuakeBurrow, Sfx.QuakeBreach, Sfx.QuakeSink, Sfx.PactChains,
                Sfx.PactReturn, Sfx.PactBreak, Sfx.GolemWallRise, Sfx.GolemWallCrumble, Sfx.HydraRise, Sfx.LandSharkSurface, Sfx.LandSharkBite,
                Sfx.MendingWebSpin, Sfx.PhoenixCry, Sfx.PhoenixPulse, Sfx.PhoenixRebirth, Sfx.SoulLanternLight, Sfx.StampedeGate,
                Sfx.StampedeCharge, Sfx.PhalanxGate, Sfx.PhalanxCrumble, Sfx.BroodQueenDrop, Sfx.BroodQueenLand, Sfx.HoneyRaidBuzz,
                Sfx.HoneyRaidSplash, Sfx.HoneyRaidSet, Sfx.LegionHowl, Sfx.TitanRise, Sfx.TitanStand, Sfx.TitanStomp, Sfx.TitanCrumble,
                Sfx.OracleGong, Sfx.WorldTreeGrow, Sfx.ArmadilloCurl, Sfx.ArmadilloBounce, Sfx.ArmadilloUncurl, Sfx.MammothRift,
                Sfx.MammothSlam, Sfx.OctopusPop, Sfx.OctopusBurst, Sfx.TuskerTrumpet, Sfx.TuskerStomp);
        }
    }
}
