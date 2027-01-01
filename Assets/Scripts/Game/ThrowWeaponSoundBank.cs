namespace Arena
{
    /// The thrown weapons' and Summoner staffs' own sounds (Docs/WeaponSounds.md, steps 1 and 3): weapons that used the shared throw, summon and swing cues, or none.
    ///   Ninja        ShurikenThrow (a steel whirr and tick), ShurikenSkip (a bright ting and a cut), ShurikenCatch (a star slapped back into the hand),
    ///                ShurikenGrind (the Great Star grinding along the floor under you), ShurikenRecall (the stars ripping back in), ShurikenStance (to the
    ///                Great Star and back);
    ///                SpiritFanGust (a paper fan's flap, a breath of wind, a faint chime); NeedleFlick (a tiny bright tick), NeedleBloodlet
    ///                (three wet flicks), NeedleMeridian (a jade chime chord); OfudaThrow (paper fluttering, a small bell), OfudaBlastThrow
    ///                (a paper snap and a fizzing fuse), OfudaBurst (a soft whoomp and a temple bell).
    ///   Hemomancer   DartThrow (a wet thwip); EmbolusThrow (a heavy wet whoosh), EmbolusRecall (a slurp drawing them home);
    ///                LashCrack (a whip of blood cracking), LashSnap (a longer lash, a double crack, chain clinks), LashReap (chains reeled in).
    ///   Summoner     ChalkTap, ChalkScratch (chalk on stone, every 40 px drawn); GolemHurl (a stone growl and a heavy scrape);
    ///                BoneClubSwing, BoneClubCrush (the femur club's whooshes), BoneClubHit, BoneClubSmash (its hits),
    ///                SkeletonSlash, BoneCrumble (a skeleton falls apart), BoneFuse (Ossuary Fusion), BoneColossusSlam;
    ///                SpriteShot (a fairy's three-note twinkle); WolfWhistleShot (a short whistle), WolfBark (a wolf joins), WolfHowl (the alpha);
    ///                ImpSend (an imp's cackle and a flame whoosh), ImpLatch (a squeal and a chomp), ImpSnap (fingers snapped), ImpBurst (a fire pop with a cackle in it), RingDance (a giggling jig), RingDanceBat (a bonk); BeeHatch (a buzz), BeeHarvest (a swarm
    ///                bursting out), HoneySpray (a sticky squirt); HiveCenserPour (censer clinks and a rising swarm), HiveCenserCall (a swarm surge).
    public partial class SoundBank
    {
        /// This bank's sounds on the Weapons volume (Categories, SoundBank.cs); everything else here is on Effects.
        static Sfx[] ThrowWeaponsVolume() => new Sfx[]
        {
            Sfx.ShurikenThrow, Sfx.ShurikenSkip, Sfx.ShurikenGrind, Sfx.SpiritFanGust, Sfx.NeedleFlick, Sfx.NeedleBloodlet, Sfx.OfudaThrow, Sfx.OfudaBlastThrow,
            Sfx.DartThrow, Sfx.EmbolusThrow, Sfx.EmbolusRecall, Sfx.LashCrack, Sfx.LashSnap, Sfx.ChalkScratch, Sfx.GolemHurl,
            Sfx.BoneClubSwing, Sfx.BoneClubCrush, Sfx.BoneClubHit, Sfx.BoneClubSmash, Sfx.SpriteShot, Sfx.WolfWhistleShot, Sfx.ImpSend, Sfx.ImpLatch, Sfx.ImpSnap, Sfx.ImpBurst, Sfx.RingDance, Sfx.RingDanceBat, Sfx.BeeHatch, Sfx.HoneySpray, Sfx.HiveCenserPour,
        };

        /// A layer made louder or quieter (in place).
        static float[] TwGain(float[] d, float g)
        {
            for (int i = 0; i < d.Length; i++)
                d[i] *= g;
            return d;
        }

        /// An insect buzz: a sawtooth wobbling fast in loudness.
        float[] TwBuzz(float dur, float f0, float f1, float vol, float hz, float attack = 0.03f, float decay = 1.2f) =>
            Tremolo(Tone(dur, Osc.Saw, f0, f1, vol, noise: 0.15f, lowpass: 0.18f, attack: attack, decay: decay), hz, 0.55f);

        /// A dry bone knock: a hollow triangle click.
        float[] TwKnock(float f, float vol) => Tone(0.035f, Osc.Triangle, f, f * 0.75f, vol, noise: 0.35f, lowpass: 0.6f, attack: 0.001f, decay: 3f);

        void BuildThrowWeapons()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle, Q = Osc.Square, W = Osc.Saw;

            // --- Ninja ---------------------------------------------------------------------------

            // Shuriken: a throw every 0.35 s, so short and light: a thin steel whirr and a tick.
            Set(Sfx.ShurikenThrow, Finish(Mix(
                Tremolo(Tone(0.14f, S, 1800f, 1100f, 0.12f, noise: 0.75f, lowpass: 0.5f, attack: 0.008f, decay: 1.6f), 48f, 0.6f),
                Tone(0.02f, S, 4200f, 3000f, 0.25f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3f),
                Delay(Bell(0.12f, 4300f, 0.035f), 0.01f)), 0.3f), 0.06f);

            // A star cutting one and skipping on: a short cut, and a ting that rings a little.
            Set(Sfx.ShurikenSkip, Finish(Mix(
                Tone(0.045f, S, 2400f, 700f, 0.32f, noise: 0.85f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Tone(0.05f, T, 320f, 130f, 0.22f, noise: 0.2f, lowpass: 0.35f, attack: 0.001f, decay: 2.6f),
                Bell(0.2f, 3480f, 0.07f),
                Delay(Bell(0.14f, 5220f, 0.03f), 0.006f)), 0.34f), 0.045f);

            // One home in the hand: the whirr stopping dead on a slap of leather, a small ring.
            Set(Sfx.ShurikenCatch, Finish(Mix(
                Reverse(Tone(0.06f, S, 900f, 1700f, 0.12f, noise: 0.8f, lowpass: 0.5f, decay: 1.4f)),
                Delay(Tone(0.03f, S, 900f, 320f, 0.35f, noise: 0.9f, lowpass: 0.45f, attack: 0.001f, decay: 3f), 0.055f),
                Delay(Bell(0.18f, 2960f, 0.05f), 0.058f)), 0.32f), 0.08f);

            // The Great Star under your feet: a rough steel scrape round and round, one turn of it (played over and over while the ride lasts).
            Set(Sfx.ShurikenGrind, Finish(Mix(
                Tremolo(Tone(0.3f, W, 210f, 190f, 0.1f, noise: 0.85f, lowpass: 0.3f, attack: 0.03f, decay: 0.7f), 33f, 0.7f),
                Tremolo(Tone(0.28f, S, 2600f, 2300f, 0.08f, noise: 0.9f, lowpass: 0.75f, attack: 0.02f, decay: 0.9f), 33f, 0.8f),
                Tone(0.3f, S, 88f, 80f, 0.16f, lowpass: 0.2f, attack: 0.03f, decay: 0.8f)), 0.3f), 0.1f);

            // The stuck stars rip out and fly back: a rushing whirr swells in, then three clicks into the hand.
            var catches = new float[3][];
            for (int i = 0; i < 3; i++)
                catches[i] = Delay(Tone(0.025f, S, 2600f + i * 300f, 1500f, 0.3f, noise: 0.9f, lowpass: 0.85f, attack: 0.001f, decay: 3f), 0.2f + i * 0.03f);
            Set(Sfx.ShurikenRecall, Finish(Room(Mix(Mix(catches),
                Reverse(Tremolo(Tone(0.22f, S, 600f, 1600f, 0.2f, noise: 0.8f, lowpass: 0.45f, decay: 1.4f), 36f, 0.55f)),
                Delay(Bell(0.25f, 3720f, 0.05f), 0.22f)), 0.12f), 0.45f), 0.1f);

            // Fan to Great Star and back: a cloth swish and a low steel ring.
            Set(Sfx.ShurikenStance, Finish(Room(Mix(
                Tone(0.16f, S, 500f, 1200f, 0.2f, noise: 0.9f, lowpass: 0.35f, attack: 0.02f, decay: 1.5f),
                Delay(Tone(0.03f, S, 2200f, 1200f, 0.25f, noise: 1f, lowpass: 0.8f, decay: 3f), 0.08f),
                Delay(Bell(0.35f, 1240f, 0.08f), 0.08f)), 0.15f), 0.4f), 0.1f);

            // Spirit Fan: five puffs a gust; one cue: the fan's flap, a soft breath of wind and a faint wind chime.
            Set(Sfx.SpiritFanGust, Finish(Mix(
                Tone(0.06f, S, 190f, 90f, 0.35f, noise: 0.5f, lowpass: 0.3f, attack: 0.002f, decay: 2.5f),
                Tone(0.32f, S, 700f, 380f, 0.22f, noise: 1f, lowpass: 0.12f, attack: 0.04f, decay: 1.3f),
                Tone(0.25f, S, 1800f, 1200f, 0.05f, noise: 1f, lowpass: 0.5f, attack: 0.06f, decay: 1.5f),
                Delay(Bell(0.35f, 2960f, 0.03f), 0.05f),
                Delay(Bell(0.3f, 3950f, 0.02f), 0.09f)), 0.38f), 0.1f);

            // Acupuncture Needles: fast (0.18 s), so tiny: a bright tick and a thin whistle.
            Set(Sfx.NeedleFlick, Finish(Mix(
                Tone(0.015f, S, 5200f, 3000f, 0.3f, noise: 1f, lowpass: 0.95f, attack: 0.001f, decay: 3f),
                Tone(0.07f, S, 3300f, 2600f, 0.07f, attack: 0.004f, decay: 2f)), 0.2f), 0.07f);

            // Bloodletting: three quick wet flicks and a low splat.
            var flicks = new float[3][];
            for (int i = 0; i < 3; i++)
                flicks[i] = Delay(Tone(0.045f, S, 2600f - i * 250f, 900f, 0.25f, noise: 0.8f, lowpass: 0.6f, attack: 0.001f, decay: 2.5f), i * 0.03f);
            Set(Sfx.NeedleBloodlet, Finish(Mix(Mix(flicks),
                Delay(Tremolo(Tone(0.1f, S, 300f, 150f, 0.2f, noise: 0.5f, lowpass: 0.2f, decay: 2f), 40f, 0.6f), 0.06f)), 0.4f), 0.08f);

            // Meridian opened: a reversed shimmer into a soft jade chime chord.
            Set(Sfx.NeedleMeridian, Finish(Room(Mix(
                Reverse(Tone(0.2f, S, 1500f, 3500f, 0.06f, noise: 0.7f, lowpass: 0.5f, decay: 1.2f)),
                Delay(Bell(0.8f, 1320f, 0.1f), 0.18f),
                Delay(Bell(0.8f, 1980f, 0.07f), 0.2f),
                Delay(Bell(0.7f, 2640f, 0.04f), 0.22f)), 0.2f), 0.45f), 0.15f);

            // Ofuda: a paper charm fluttering away, a small bell on its string.
            Set(Sfx.OfudaThrow, Finish(Mix(
                Tremolo(Tone(0.24f, S, 1000f, 600f, 0.22f, noise: 1f, lowpass: 0.35f, attack: 0.01f, decay: 1.4f), 34f, 0.8f),
                Tone(0.04f, S, 260f, 140f, 0.2f, noise: 0.4f, lowpass: 0.3f, decay: 2.5f),
                Delay(Bell(0.4f, 2093f, 0.04f), 0.02f)), 0.38f), 0.1f);

            // Blast Ofuda: a sharp paper snap and a fizzing fuse.
            Set(Sfx.OfudaBlastThrow, Finish(Mix(
                Tone(0.02f, S, 3000f, 1500f, 0.5f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3f),
                Delay(Finish(Crackle(0.28f, 16), 0.18f), 0.02f),
                Delay(Tone(0.3f, S, 4200f, 3000f, 0.07f, noise: 1f, lowpass: 0.7f, attack: 0.02f, decay: 1f), 0.02f),
                Tone(0.08f, S, 220f, 120f, 0.2f, lowpass: 0.3f, decay: 2f)), 0.45f), 0.1f);

            // A talisman bursts: a soft whoomp, a rustle of paper and a temple bell.
            Set(Sfx.OfudaBurst, Finish(Room(Mix(
                Tone(0.25f, S, 170f, 70f, 0.4f, lowpass: 0.2f, decay: 2.2f),
                Tone(0.3f, S, 1200f, 600f, 0.15f, noise: 1f, lowpass: 0.4f, attack: 0.005f, decay: 1.6f),
                Bell(0.9f, 784f, 0.12f),
                Delay(Bell(0.8f, 1176f, 0.06f), 0.01f)), 0.25f), 0.5f), 0.12f);

            // --- Hemomancer ---------------------------------------------------------------------

            // Transfusion Darts: fast (0.2 s): a wet little thwip and a bubble rising.
            Set(Sfx.DartThrow, Finish(Mix(
                Tone(0.06f, S, 1700f, 500f, 0.25f, noise: 0.6f, lowpass: 0.6f, attack: 0.002f, decay: 2.5f),
                Delay(Tone(0.05f, S, 450f, 950f, 0.12f, lowpass: 0.4f, attack: 0.004f, decay: 1.5f), 0.015f)), 0.25f), 0.07f);

            // Embolus Spear thrown: a heavy whoosh, a low push and a wet squelch as it leaves the hand.
            Set(Sfx.EmbolusThrow, Finish(Mix(
                Tone(0.3f, S, 420f, 140f, 0.35f, noise: 1f, lowpass: 0.2f, attack: 0.03f, decay: 1.6f),
                Tone(0.1f, S, 120f, 60f, 0.4f, lowpass: 0.25f, decay: 2.5f),
                Delay(Tremolo(Tone(0.12f, S, 230f, 140f, 0.25f, noise: 0.3f, lowpass: 0.3f, decay: 2f), 30f, 0.7f), 0.01f)), 0.5f), 0.08f);

            // Spears called home: a reversed slurp swells in, then a wet catch.
            Set(Sfx.EmbolusRecall, Finish(Mix(
                Reverse(Tone(0.3f, S, 650f, 150f, 0.3f, noise: 0.7f, lowpass: 0.25f, decay: 1.5f)),
                Delay(Tremolo(Tone(0.16f, S, 180f, 330f, 0.25f, lowpass: 0.3f, attack: 0.01f, decay: 1.6f), 25f, 0.6f), 0.18f),
                Delay(Tone(0.08f, S, 140f, 70f, 0.3f, lowpass: 0.25f, decay: 2.5f), 0.29f)), 0.45f), 0.1f);

            // Blood Lash, steps 1-2 (and an empty Reap): a swish rising into a crack at the tip, a spatter of blood.
            Set(Sfx.LashCrack, Finish(Mix(
                Reverse(Tone(0.12f, S, 450f, 1600f, 0.16f, noise: 0.9f, lowpass: 0.5f, decay: 1.2f)),
                Delay(Tone(0.025f, S, 3200f, 1000f, 0.6f, noise: 1f, lowpass: 0.95f, attack: 0.001f, decay: 3f), 0.11f),
                Delay(Tone(0.12f, S, 320f, 120f, 0.22f, noise: 0.6f, lowpass: 0.25f, decay: 2f), 0.115f)), 0.5f), 0.08f);

            // The Snap (step 3): a longer, heavier lash, a double crack and the chain links clinking.
            var clinks = new float[4][];
            for (int i = 0; i < 4; i++)
                clinks[i] = Delay(Bell(0.09f, 2900f + i * 410f, 0.05f), 0.2f + i * 0.028f);
            Set(Sfx.LashSnap, Finish(Room(Mix(Mix(clinks),
                Reverse(Tone(0.18f, S, 300f, 1300f, 0.2f, noise: 0.9f, lowpass: 0.4f, decay: 1.2f)),
                Delay(Tone(0.03f, S, 2800f, 900f, 0.6f, noise: 1f, lowpass: 0.95f, attack: 0.001f, decay: 3f), 0.17f),
                Delay(Tone(0.025f, S, 3400f, 1100f, 0.45f, noise: 1f, lowpass: 0.95f, attack: 0.001f, decay: 3f), 0.21f),
                Delay(Tone(0.18f, S, 160f, 60f, 0.35f, noise: 0.4f, lowpass: 0.2f, decay: 2f), 0.17f)), 0.12f), 0.6f), 0.1f);

            // Reap: the chains reeled in: a ratchet of clinks speeding up, a low pull and a wet thud as they arrive.
            var ratchet = new float[7][];
            float at = 0f;
            for (int i = 0; i < 7; i++)
            {
                ratchet[i] = Delay(Tone(0.02f, T, 2400f + (i % 2) * 500f, 1600f, 0.22f, noise: 0.5f, lowpass: 0.8f, attack: 0.001f, decay: 3f), at);
                at += 0.065f - i * 0.006f;
            }
            Set(Sfx.LashReap, Finish(Room(Mix(Mix(ratchet),
                Reverse(Tone(0.35f, S, 90f, 55f, 0.4f, noise: 0.3f, lowpass: 0.1f, decay: 1.6f)),
                Delay(Tone(0.18f, S, 140f, 55f, 0.45f, noise: 0.4f, lowpass: 0.2f, decay: 2.2f), 0.33f),
                Delay(Tremolo(Tone(0.12f, S, 260f, 140f, 0.2f, noise: 0.4f, lowpass: 0.3f, decay: 2f), 30f, 0.6f), 0.34f)), 0.15f), 0.6f), 0.15f);

            // --- Summoner -----------------------------------------------------------------------

            // Spirit Chalk: the chalk meets the floor, then scratches along as you draw (quiet: up to nine a second).
            Set(Sfx.ChalkTap, Finish(Mix(
                Tone(0.03f, S, 2600f, 1500f, 0.3f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f),
                Tone(0.05f, S, 320f, 200f, 0.2f, lowpass: 0.4f, decay: 2.5f)), 0.3f), 0.1f);
            var scratches = new float[4][];
            for (int v = 0; v < 4; v++)
                scratches[v] = Finish(Mix(
                    Tremolo(Tone(0.13f, S, 3000f + v * 250f, 2400f, 0.3f, noise: 1f, lowpass: 0.55f + v * 0.08f, attack: 0.02f, decay: 0.9f), 55f + v * 9f, 0.75f),
                    TwGain(Crackle(0.13f, 8 + v * 2), 0.12f)), 0.2f);
            Set(Sfx.ChalkScratch, scratches, 0.08f);

            // Golem Staff: the boulder heaved: a stony growl, a heavy scrape and a deep whoosh.
            Set(Sfx.GolemHurl, Finish(Room(Mix(
                Tremolo(Tone(0.35f, W, 72f, 52f, 0.3f, lowpass: 0.08f, attack: 0.04f, decay: 1.2f), 14f, 0.45f),
                Tone(0.3f, S, 500f, 180f, 0.25f, noise: 1f, lowpass: 0.12f, attack: 0.02f, decay: 1.6f),
                Delay(Tone(0.3f, S, 300f, 110f, 0.3f, noise: 1f, lowpass: 0.18f, attack: 0.03f, decay: 1.6f), 0.08f),
                Delay(Tone(0.12f, S, 110f, 50f, 0.4f, lowpass: 0.2f, decay: 2.5f), 0.08f)), 0.15f), 0.6f), 0.1f);

            // Bone Guard, the femur club: a sweep (a low whoosh with a bone creak), the Crush (a heavier, longer whoosh with a grunt of air).
            Set(Sfx.BoneClubSwing, Finish(Mix(
                Tone(0.16f, S, 520f, 210f, 0.3f, noise: 1f, lowpass: 0.22f, attack: 0.03f, decay: 1.5f),
                Delay(TwKnock(620f, 0.12f), 0.02f)), 0.3f), 0.08f);
            Set(Sfx.BoneClubCrush, Finish(Mix(
                Tone(0.26f, S, 380f, 120f, 0.38f, noise: 1f, lowpass: 0.16f, attack: 0.08f, decay: 1.4f),
                Tone(0.2f, W, 95f, 60f, 0.2f, lowpass: 0.1f, attack: 0.06f, decay: 1.6f),
                Delay(TwKnock(520f, 0.14f), 0.05f)), 0.36f), 0.1f);
            // A club hit (a dull bone thock) and the Crush landing (a deep crack and splintering).
            Set(Sfx.BoneClubHit, Finish(Mix(
                TwKnock(420f, 0.5f),
                Tone(0.08f, W, 160f, 90f, 0.35f, lowpass: 0.25f, decay: 2.5f),
                TwGain(Crackle(0.06f, 6), 0.15f)), 0.4f), 0.06f);
            var splinter = new float[4][];
            for (int i = 0; i < 4; i++)
                splinter[i] = Delay(TwKnock(900f + i * 230f, 0.18f), 0.03f + i * 0.03f);
            Set(Sfx.BoneClubSmash, Finish(Room(Mix(Mix(splinter),
                TwKnock(300f, 0.6f),
                Tone(0.18f, W, 120f, 48f, 0.5f, noise: 0.2f, lowpass: 0.15f, decay: 2.2f),
                TwGain(Crackle(0.18f, 20), 0.25f)), 0.1f), 0.5f), 0.1f);
            // A Skeleton Guard's slash: a short rib-blade swish and a click.
            Set(Sfx.SkeletonSlash, Finish(Mix(
                Tone(0.09f, S, 1400f, 600f, 0.18f, noise: 1f, lowpass: 0.45f, attack: 0.01f, decay: 1.8f),
                Delay(TwKnock(1100f, 0.2f), 0.04f)), 0.24f), 0.05f);
            // A skeleton falling apart: a clatter of bones tumbling to the floor.
            var tumble = new float[7][];
            for (int i = 0; i < 7; i++)
                tumble[i] = Delay(TwKnock(650f + (i * 211) % 700, 0.26f - i * 0.02f), 0.02f + i * 0.05f + (i % 3) * 0.012f);
            Set(Sfx.BoneCrumble, Finish(Room(Mix(Mix(tumble),
                Tone(0.12f, W, 140f, 70f, 0.3f, lowpass: 0.2f, decay: 2.4f)), 0.12f), 0.55f), 0.12f);
            // Ossuary Fusion: bones rattling in on a rising rush, then a low crunching knit and a hollow boom.
            var rattleIn = new float[8][];
            for (int i = 0; i < 8; i++)
                rattleIn[i] = Delay(TwKnock(700f + (i * 157) % 650, 0.18f + i * 0.015f), 0.03f + i * 0.045f);
            Set(Sfx.BoneFuse, Finish(Room(Mix(Mix(rattleIn),
                Tone(0.45f, S, 180f, 700f, 0.18f, noise: 1f, lowpass: 0.2f, attack: 0.3f, decay: 0.8f),
                Delay(Tone(0.4f, W, 70f, 42f, 0.5f, noise: 0.2f, lowpass: 0.12f, decay: 1.8f), 0.42f),
                Delay(TwGain(Crackle(0.3f, 30), 0.3f), 0.4f)), 0.2f), 0.6f), 0.2f);
            // The Bone Colossus's fist: a heavy thud into the floor, bones rattling with it.
            Set(Sfx.BoneColossusSlam, Finish(Room(Mix(
                Tone(0.3f, W, 85f, 38f, 0.7f, noise: 0.25f, lowpass: 0.12f, decay: 2f),
                TwKnock(380f, 0.4f),
                Delay(TwKnock(760f, 0.2f), 0.05f),
                Delay(TwKnock(980f, 0.16f), 0.09f),
                TwGain(Crackle(0.25f, 18), 0.25f)), 0.15f), 0.55f), 0.14f);

            // Sprite Staff: a firefly: a fairy's quick three-note twinkle over a shimmer.
            Set(Sfx.SpriteShot, Finish(Mix(
                Bell(0.25f, 2093f, 0.08f),
                Delay(Bell(0.25f, 2637f, 0.07f), 0.035f),
                Delay(Bell(0.3f, 3136f, 0.07f), 0.07f),
                Tone(0.2f, S, 6000f, 8000f, 0.04f, noise: 1f, lowpass: 0.9f, attack: 0.03f, decay: 1.5f)), 0.35f), 0.1f);

            // Wolf Whistle: a short rising whistle with a breath on it.
            Set(Sfx.WolfWhistleShot, Finish(Mix(
                Tone(0.13f, S, 1700f, 2700f, 0.3f, noise: 0.06f, lowpass: 0.9f, attack: 0.012f, decay: 1.3f),
                Tone(0.1f, S, 2500f, 3000f, 0.04f, noise: 1f, lowpass: 0.6f, attack: 0.01f, decay: 1.5f)), 0.3f), 0.06f);

            // A wolf joins the pack: a short gruff bark.
            Set(Sfx.WolfBark, Finish(Room(Mix(
                Tone(0.13f, W, 430f, 250f, 0.4f, noise: 0.3f, lowpass: 0.22f, attack: 0.006f, decay: 1.6f),
                Tone(0.09f, S, 950f, 500f, 0.15f, noise: 0.6f, lowpass: 0.4f, attack: 0.004f, decay: 2f),
                Tone(0.06f, S, 160f, 110f, 0.2f, lowpass: 0.3f, decay: 2f)), 0.15f), 0.45f), 0.12f);

            // The pack merges into an alpha: a howl rising and falling.
            var howl = Concat(
                Tone(0.3f, T, 360f, 620f, 0.3f, noise: 0.05f, lowpass: 0.45f, attack: 0.1f, decay: 0.05f),
                Tone(0.55f, T, 620f, 430f, 0.3f, noise: 0.05f, lowpass: 0.45f, attack: 0.001f, decay: 1.4f));
            Set(Sfx.WolfHowl, Finish(Room(Mix(Tremolo(howl, 6f, 0.25f),
                Tremolo(Concat(
                    Tone(0.3f, S, 720f, 1240f, 0.06f, lowpass: 0.5f, attack: 0.1f, decay: 0.05f),
                    Tone(0.55f, S, 1240f, 860f, 0.06f, lowpass: 0.5f, attack: 0.001f, decay: 1.4f)), 6f, 0.3f)), 0.3f), 0.5f), 0.3f);

            // Imp Caller: an imp sent off: a squeaky three-note cackle and a whoosh of hellfire.
            var cackle = new float[3][];
            for (int i = 0; i < 3; i++)
                cackle[i] = Delay(Tone(0.05f, Q, 760f - i * 70f, 560f - i * 50f, 0.12f, lowpass: 0.3f, attack: 0.003f, decay: 1.5f), i * 0.06f);
            Set(Sfx.ImpSend, Finish(Mix(Mix(cackle),
                Delay(Tone(0.3f, S, 300f, 900f, 0.25f, noise: 1f, lowpass: 0.25f, attack: 0.05f, decay: 1.3f), 0.04f),
                Delay(TwGain(Crackle(0.3f, 14), 0.15f), 0.06f)), 0.45f), 0.1f);

            // One lands on a back: a squeal and a chomp.
            Set(Sfx.ImpLatch, Finish(Mix(
                Tone(0.07f, Q, 620f, 980f, 0.14f, lowpass: 0.35f, attack: 0.004f, decay: 1.6f),
                Delay(Tone(0.05f, S, 900f, 300f, 0.4f, noise: 1f, lowpass: 0.35f, attack: 0.001f, decay: 2.5f), 0.07f),
                Delay(Tone(0.06f, S, 190f, 110f, 0.45f, lowpass: 0.3f, attack: 0.001f, decay: 2.5f), 0.07f)), 0.32f), 0.05f);

            // The finger snap: a dry click with a little room, and a breath of hellfire after it.
            Set(Sfx.ImpSnap, Finish(Room(Mix(
                Tone(0.018f, S, 2300f, 1500f, 0.7f, noise: 0.7f, lowpass: 0.85f, attack: 0.0005f, decay: 3f),
                Tone(0.05f, T, 1250f, 800f, 0.35f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Delay(Tone(0.22f, S, 300f, 1100f, 0.14f, noise: 1f, lowpass: 0.3f, attack: 0.08f, decay: 1.4f), 0.03f)), 0.18f), 0.5f), 0.1f);

            // Imps go off: a thump, a gout of fire, and the cackle goes up with it.
            var laugh = new float[3][];
            for (int i = 0; i < 3; i++)
                laugh[i] = Delay(Tone(0.055f, Q, 700f + i * 120f, 900f + i * 120f, 0.07f, lowpass: 0.3f, attack: 0.003f, decay: 1.6f), 0.1f + i * 0.07f);
            Set(Sfx.ImpBurst, Takes(3, () => Finish(Room(Mix(
                Tone(0.3f, S, 150f, 42f, 0.75f, lowpass: 0.25f, attack: 0.001f, decay: 2.2f),
                Tone(0.34f, S, 700f, 160f, 0.45f, noise: 1f, lowpass: 0.22f, attack: 0.003f, decay: 1.8f),
                Delay(TwGain(Crackle(0.35f, 20), 0.2f), 0.05f), Mix(laugh)), 0.12f), 0.55f)), 0.06f);

            // Ring Dance: a giggling jig going up as they join hands, and the fire catching.
            var jig = new float[6][];
            for (int i = 0; i < 6; i++)
                jig[i] = Delay(Tone(0.07f, Q, new[] { 523f, 659f, 784f, 659f, 880f, 1047f }[i], new[] { 540f, 690f, 800f, 640f, 900f, 1150f }[i], 0.13f, lowpass: 0.3f, attack: 0.004f, decay: 1.5f), i * 0.075f);
            Set(Sfx.RingDance, Finish(Mix(Mix(jig),
                Tone(0.6f, S, 220f, 900f, 0.2f, noise: 1f, lowpass: 0.2f, attack: 0.25f, decay: 1.2f),
                Delay(TwGain(Crackle(0.4f, 18), 0.12f), 0.15f)), 0.42f), 0.2f);

            // A shot batted off the ring: a bonk.
            Set(Sfx.RingDanceBat, Finish(Mix(
                Tone(0.07f, T, 480f, 250f, 0.5f, noise: 0.15f, lowpass: 0.4f, attack: 0.001f, decay: 2.5f),
                Delay(Tone(0.05f, Q, 900f, 1250f, 0.08f, lowpass: 0.35f, attack: 0.003f, decay: 1.6f), 0.03f)), 0.32f), 0.05f);

            // Honeybee Staff: a bee hatched at your cursor: a little pop and a buzz taking off.
            Set(Sfx.BeeHatch, Finish(Mix(
                Tone(0.03f, S, 900f, 400f, 0.3f, lowpass: 0.5f, decay: 2.5f),
                Delay(TwBuzz(0.28f, 230f, 260f, 0.25f, 38f), 0.01f)), 0.32f), 0.06f);

            // Harvest: a burst enemy lets out a swarm: buzzes at three pitches and a wet honey pop.
            Set(Sfx.BeeHarvest, Finish(Room(Mix(
                Tone(0.1f, S, 300f, 120f, 0.35f, noise: 0.4f, lowpass: 0.25f, decay: 2f),
                Delay(TwBuzz(0.45f, 210f, 250f, 0.2f, 34f), 0.02f),
                Delay(TwBuzz(0.4f, 270f, 310f, 0.18f, 41f), 0.06f),
                Delay(TwBuzz(0.38f, 330f, 360f, 0.15f, 47f), 0.1f)), 0.12f), 0.5f), 0.15f);

            // Honey spray: a sticky squirt and a glug.
            Set(Sfx.HoneySpray, Finish(Mix(
                Tone(0.22f, S, 200f, 520f, 0.3f, noise: 0.5f, lowpass: 0.15f, attack: 0.01f, decay: 1.4f),
                Delay(Tremolo(Tone(0.14f, S, 180f, 120f, 0.25f, lowpass: 0.3f, decay: 2f), 22f, 0.7f), 0.05f)), 0.4f), 0.1f);

            // Hive Censer: pouring starts: two clinks of the censer's chain and a swarm rising out of the smoke.
            Set(Sfx.HiveCenserPour, Finish(Room(Mix(
                Bell(0.2f, 2600f, 0.06f),
                Delay(Bell(0.2f, 3150f, 0.05f), 0.06f),
                Delay(TwBuzz(0.5f, 160f, 200f, 0.22f, 28f, attack: 0.15f, decay: 1f), 0.03f),
                Tone(0.4f, S, 500f, 250f, 0.08f, noise: 1f, lowpass: 0.15f, attack: 0.08f, decay: 1.3f)), 0.15f), 0.45f), 0.15f);

            // Hive Call: every swarm surging off to the spot: the buzz rising in pitch, a censer bell.
            Set(Sfx.HiveCenserCall, Finish(Room(Mix(
                TwBuzz(0.65f, 150f, 330f, 0.25f, 30f, attack: 0.25f, decay: 0.8f),
                TwBuzz(0.6f, 200f, 420f, 0.15f, 37f, attack: 0.25f, decay: 0.8f),
                Delay(Bell(0.7f, 1560f, 0.08f), 0.02f)), 0.2f), 0.55f), 0.2f);

            Jitter(0.12f, Sfx.ShurikenThrow, Sfx.ShurikenSkip, Sfx.ShurikenCatch, Sfx.ShurikenGrind, Sfx.NeedleFlick, Sfx.DartThrow, Sfx.BoneClubSwing, Sfx.BoneClubHit, Sfx.SkeletonSlash, Sfx.WolfWhistleShot, Sfx.BeeHatch, Sfx.ChalkScratch, Sfx.WolfBark);
        }
    }
}
