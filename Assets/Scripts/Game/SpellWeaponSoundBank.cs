namespace Arena
{
    /// The spell weapons' own sounds (Docs/WeaponSounds.md, steps 4 and 5): weapons that shared SpellArcane, SpellZap, SpellFire or SpellFrost, or borrowed an ability's cue.
    ///   Hemomancer   GoreMortarLob (a wet thoomp and a gloop rising), LeechGrab / LeechDrain (a lash that latches with a suck; a slurping gurgle
    ///                while held), SanguineOrbCast (a lub-dub and a thick swirl), VeinTetherHum / VeinTetherDrain (a taut throbbing drone; wetter
    ///                while it drains), SwarmFly / SwarmCut (a flock taking wing; a quick wet shred), MaidenCage / MaidenShut / MaidenBack (needles gathering to a
    ///                creak; an iron slam and a crunch; the rip back out), MoonHook / MoonsFall /
    ///                DeadWeightRise / DeadWeightSlam (a wet rip set spinning; an in-rush, three thuds and a boom; a hum climbing; the floor giving in twice), BrawlerJab / BrawlerFinisher / BrawlerGrab / BrawlerCrash (meaty slaps on
    ///                a string; a two-fisted smash; strings snapping out and a yank).
    ///   Arcanist     ShardFling (a glassy whirr and ping), GlyphScribe / GlyphBrand (a quick scribble and chime; a sizzling seal),
    ///                RiftOrbLob / RiftOrbCollapse (a hollow warbling whoom; an in-rush to a deep gold thump), GrimoireBolt / GrimoireArc /
    ///                GrimoireNova (a page flick and a bright zip; a crackling glassy arc; a whooshing chord ring).
    ///   Summoner     WispSend (a breathy ghostly whoo), WyvernRoar / WyvernBreath (a growl and a roar of fire; the torrent held).
    ///   Elementalist IceShardsForm /
    ///                IceShardsLaunch (tinkling crystals; an icy zing), HammerHurl / HammerThunder (a spinning buzzing whoosh; a clang and
    ///                a close crack), NimbusBolt (a crack and rolling
    ///                thunder under rain), StaticBuzz / StaticCrackle (a spin-up; a fizz and mains hum), EarthballHurl (a heavy grunt of
    ///                stone), WaterballLob / WaterballBurst (a wobbly bloop; a big splash).
    /// The fast streams (Flamethrower, Water Gun, Gale Gun) are short and quiet with a gap; the held ones (Leech, Vein, Wyvern, Static) are
    /// raised every few ticks by their weapon code.
    public partial class SoundBank
    {
        /// This bank's sounds on the Weapons volume (Categories, SoundBank.cs); everything else here is on Effects.
        static Sfx[] SpellWeaponsVolume() => new Sfx[] {
            Sfx.GoreMortarLob, Sfx.LeechGrab, Sfx.LeechDrain, Sfx.SanguineOrbCast, Sfx.VeinTetherHum, Sfx.VeinTetherDrain, Sfx.SwarmFly, Sfx.SwarmCut,
            Sfx.MaidenCage, Sfx.MaidenShut, Sfx.MaidenBack, Sfx.MoonHook, Sfx.MoonsFall, Sfx.DeadWeightRise, Sfx.DeadWeightSlam, Sfx.BrawlerJab, Sfx.BrawlerFinisher, Sfx.BrawlerGrab, Sfx.BrawlerCrash, Sfx.ShardFling,
            Sfx.GlyphScribe, Sfx.GlyphBrand, Sfx.RiftOrbLob, Sfx.RiftOrbCollapse, Sfx.GrimoireBolt, Sfx.GrimoireArc, Sfx.GrimoireNova, Sfx.WispSend, Sfx.WyvernRoar, Sfx.WyvernBreath,
            Sfx.IceShardsForm, Sfx.IceShardsLaunch, Sfx.HammerHurl, Sfx.HammerThunder, Sfx.NimbusBolt,
            Sfx.StaticBuzz, Sfx.StaticCrackle, Sfx.EarthballHurl, Sfx.WaterballLob, Sfx.WaterballBurst };

        /// A random number between a and b (the recipes' own variety from take to take).
        float SwRand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        /// The layer at k times its loudness.
        static float[] SwGain(float[] a, float k)
        {
            for (int i = 0; i < a.Length; i++)
                a[i] *= k;
            return a;
        }

        void BuildSpellWeapons()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle, Q = Osc.Square, W = Osc.Saw;

            // --- Hemomancer: wet and visceral ---------------------------------------------------------------

            // Gore Mortar: a heavy wet thoomp as the clot leaves, a gloop wobbling up as it flies, spatter and drips.
            Set(Sfx.GoreMortarLob, Takes(3, () => Finish(Mix(
                Tone(0.22f, S, SwRand(110f, 130f), 52f, 0.9f, lowpass: 0.3f, attack: 0.002f, decay: 2.5f),
                Tremolo(Tone(0.38f, S, 170f, SwRand(380f, 460f), 0.45f, noise: 0.3f, lowpass: 0.1f, attack: 0.01f, decay: 1.8f), SwRand(26f, 34f), 0.7f),
                Tone(0.15f, S, 900f, 300f, 0.25f, noise: 1f, lowpass: 0.25f, attack: 0.001f, decay: 3f),
                Delay(Plips(0.3f, 4, 0.12f, 240f, 480f), 0.06f)), 0.5f)), 0.1f);

            // Leech Tendrils: a lash that latches on with an upward suck; while held, a slow slurping gurgle.
            Set(Sfx.LeechGrab, Takes(3, () => Finish(Mix(
                Tone(0.08f, S, 2200f, 600f, 0.35f, noise: 1f, lowpass: 0.4f, attack: 0.001f, decay: 3f),
                Delay(Tone(0.2f, S, SwRand(130f, 150f), 330f, 0.6f, noise: 0.25f, lowpass: 0.15f, attack: 0.003f, decay: 2.2f), 0.04f),
                Delay(Tremolo(Tone(0.22f, S, 300f, 190f, 0.25f, noise: 0.6f, lowpass: 0.08f, decay: 2f), 40f, 0.6f), 0.05f)), 0.42f)), 0.12f);
            Set(Sfx.LeechDrain, Takes(3, () => Finish(Mix(
                Tremolo(Tone(0.5f, S, 95f, 70f, 0.5f, noise: 0.4f, lowpass: 0.07f, attack: 0.08f, decay: 1.2f), SwRand(8f, 11f), 0.8f),
                Plips(0.45f, 5, 0.08f, 180f, 380f),
                Reverse(Tone(0.3f, S, 400f, 150f, 0.2f, noise: 1f, lowpass: 0.1f, decay: 2f))), 0.3f)), 0.4f);

            // Sanguine Orb: a heart's lub-dub under a thick, bubbling swirl.
            Set(Sfx.SanguineOrbCast, Takes(3, () => Finish(Mix(
                Tone(0.1f, S, 95f, 60f, 0.8f, attack: 0.003f, decay: 3f),
                Delay(Tone(0.1f, S, 112f, 70f, 0.6f, attack: 0.003f, decay: 3f), 0.12f),
                Tremolo(Tone(0.42f, T, SwRand(310f, 350f), 520f, 0.18f, noise: 0.2f, lowpass: 0.2f, attack: 0.03f, decay: 1.6f), 14f, 0.6f),
                Plips(0.3f, 3, 0.08f, 300f, 600f)), 0.42f)), 0.1f);

            // Vein Tether: a taut low drone with a slow throb; latched onto an enemy it turns wet, a pulsing suck.
            System.Func<float[]> VeinDrone = () => Tremolo(Mix(
                Tone(0.45f, W, 82f, 80f, 0.3f, lowpass: 0.05f, attack: 0.05f, decay: 0.8f),
                Tone(0.45f, S, 164f, 166f, 0.2f, attack: 0.05f, decay: 0.8f)), 6f, 0.5f);
            Set(Sfx.VeinTetherHum, Finish(VeinDrone(), 0.22f), 0.35f);
            Set(Sfx.VeinTetherDrain, Takes(3, () => Finish(Mix(
                VeinDrone(),
                Tremolo(Tone(0.45f, S, 200f, 120f, 0.3f, noise: 0.5f, lowpass: 0.08f, attack: 0.04f, decay: 1f), 12f, 0.7f),
                Plips(0.4f, 3, 0.06f, 200f, 420f)), 0.3f)), 0.35f);

            // Needle Swarm: a hundred and twenty needles taking wing, a flutter rising; each pass a hiss of points and a wet shred.
            Set(Sfx.SwarmFly, Takes(3, () => Finish(Mix(
                Tremolo(Hiss(0.42f, 900f, SwRand(4200f, 5200f), 0.34f, 0.05f, 1.5f), SwRand(34f, 42f), 0.75f),
                Tremolo(Tone(0.34f, T, SwRand(300f, 340f), 900f, 0.14f, attack: 0.04f, decay: 1.4f), 38f, 0.7f),
                SwGain(Crackle(0.3f, 18), 0.18f)), 0.34f)), 0.12f);
            Set(Sfx.SwarmCut, Takes(4, () => Finish(Mix(
                Hiss(0.14f, SwRand(5200f, 6200f), 2200f, 0.34f, 0.012f, 2.2f),
                SwGain(Crackle(0.1f, 12), 0.3f),
                Delay(Tone(0.09f, S, SwRand(420f, 500f), 160f, 0.4f, noise: 0.6f, lowpass: 0.25f, attack: 0.001f, decay: 3f), 0.015f)), 0.34f)), 0.08f);
            // The Iron Maiden: the needles pour out and gather, a taut creak climbing as the cage is forced shut...
            Set(Sfx.MaidenCage, Finish(Room(Mix(
                Tremolo(Hiss(0.5f, 800f, 4600f, 0.3f, 0.06f, 1.4f), 40f, 0.7f),
                Delay(Tremolo(Tone(0.6f, W, 110f, 236f, 0.26f, noise: 0.15f, lowpass: 0.12f, attack: 0.12f, decay: 0.5f), 23f, 0.6f), 0.36f),
                Delay(Mix(Bell(0.35f, 2640f, 0.03f), Delay(Bell(0.3f, 3120f, 0.03f), 0.09f), Delay(Bell(0.3f, 3700f, 0.03f), 0.17f)), 0.5f)), 0.14f), 0.42f), 0.2f);
            // ... the slam: iron, a deep thud, and a crunch right through...
            Set(Sfx.MaidenShut, Finish(Room(Mix(
                Tone(0.05f, S, 3400f, 800f, 0.4f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3f),
                Tone(0.5f, S, 104f, 32f, 0.75f, noise: 0.2f, lowpass: 0.24f, attack: 0.001f, decay: 1.9f),
                Bell(0.6f, 690f, 0.1f), Bell(0.5f, 1034f, 0.07f),
                Delay(SwGain(Crackle(0.16f, 16), 0.4f), 0.02f),
                Delay(Plips(0.3f, 5, 0.09f, 180f, 420f), 0.08f)), 0.2f), 0.68f), 0.1f);
            // ... and torn back out: a snatched breath of steel, a wet rip, drops falling.
            Set(Sfx.MaidenBack, Finish(Room(Mix(
                Hiss(0.3f, 2000f, 7200f, 0.36f, 0.008f, 2f),
                Tone(0.2f, S, 300f, 90f, 0.6f, noise: 0.7f, lowpass: 0.3f, attack: 0.001f, decay: 2.4f),
                SwGain(Crackle(0.2f, 20), 0.36f),
                Delay(Plips(0.5f, 9, 0.09f, 240f, 620f), 0.1f)), 0.16f), 0.56f), 0.1f);

            // Implosion: a moon torn out wet and set spinning; the three of them rushing in, thudding home one after the other (Game.BloodMoonLands) and going off
            // (ImplodeFall); Dead Weight: a low hum climbing as everything goes up, cut off; then the whole of it on the floor, and the floor again.
            Set(Sfx.MoonHook, Takes(3, () => Finish(Mix(
                Reverse(Tone(0.1f, S, 520f, 220f, 0.35f, noise: 0.6f, lowpass: 0.2f, decay: 2f)),
                Delay(Tone(0.16f, S, SwRand(250f, 300f), 90f, 0.75f, noise: 0.4f, lowpass: 0.22f, attack: 0.001f, decay: 2.6f), 0.12f),
                Delay(SwGain(Crackle(0.1f, 6), 0.3f), 0.13f),
                Delay(Tone(0.26f, S, 340f, 620f, 0.14f, noise: 0.8f, lowpass: 0.3f, attack: 0.05f, decay: 1.6f), 0.17f)), 0.45f)), 0.1f);
            Set(Sfx.MoonsFall, Finish(Room(Mix(
                Reverse(Tone(0.34f, S, 900f, 150f, 0.4f, noise: 0.9f, lowpass: 0.15f, decay: 2.5f)),
                Delay(Tone(0.12f, S, 190f, 70f, 0.6f, noise: 0.3f, lowpass: 0.25f, attack: 0.001f, decay: 2.6f), 0.34f),
                Delay(Tone(0.12f, S, 170f, 62f, 0.65f, noise: 0.3f, lowpass: 0.25f, attack: 0.001f, decay: 2.6f), 0.395f),
                Delay(Tone(0.5f, S, 72f, 28f, 1f, lowpass: 0.3f, attack: 0.002f, decay: 2.2f), 0.46f),
                Delay(Tone(0.28f, S, 700f, 180f, 0.4f, noise: 1f, lowpass: 0.24f, attack: 0.001f, decay: 2.4f), 0.46f),
                Delay(Plips(0.45f, 8, 0.1f, 200f, 480f), 0.5f)), 0.22f), 0.62f), 0.2f);
            Set(Sfx.DeadWeightRise, Finish(Room(Mix(
                Tone(0.16f, S, 120f, 60f, 0.5f, noise: 0.4f, lowpass: 0.2f, attack: 0.002f, decay: 2.4f),
                Delay(Reverse(Tone(0.85f, S, 150f, 46f, 0.5f, lowpass: 0.3f, decay: 1.2f)), 0.16f),
                Delay(Reverse(Tone(0.8f, S, 900f, 240f, 0.16f, noise: 0.9f, lowpass: 0.25f, decay: 1.6f)), 0.2f),
                Delay(SwGain(Crackle(0.7f, 16), 0.2f), 0.2f)), 0.2f), 0.5f), 0.2f);
            Set(Sfx.DeadWeightSlam, Finish(Room(Mix(
                Tone(0.6f, S, 64f, 24f, 1f, lowpass: 0.3f, attack: 0.001f, decay: 2f),
                Tone(0.3f, S, 600f, 120f, 0.5f, noise: 1f, lowpass: 0.25f, attack: 0.001f, decay: 2.2f),
                SwGain(Crackle(0.35f, 20), 0.45f),
                Delay(Tone(0.4f, S, 52f, 26f, 0.7f, noise: 0.2f, lowpass: 0.25f, attack: 0.002f, decay: 2.2f), 0.22f),
                Delay(Plips(0.5f, 9, 0.1f, 180f, 420f), 0.1f)), 0.25f), 0.68f), 0.2f);

            // Blood Brawler: meaty slaps with the puppet string's twang; the last move a two-fisted smash; the grab strings snapping out and a yank; the Puppet Flail's slam a body through the floor.
            Set(Sfx.BrawlerJab, Takes(4, () => Finish(Mix(
                Tone(0.09f, S, SwRand(140f, 180f), 70f, 0.9f, noise: 0.3f, lowpass: 0.25f, attack: 0.001f, decay: 3f),
                Tone(0.05f, S, 2500f, 900f, 0.25f, noise: 1f, lowpass: 0.5f, attack: 0.001f, decay: 3f),
                Tone(0.15f, T, SwRand(200f, 240f), 200f, 0.08f, attack: 0.002f, decay: 2f)), 0.4f)), 0.06f);
            Set(Sfx.BrawlerFinisher, Finish(Room(Mix(
                Reverse(Tone(0.12f, S, 600f, 200f, 0.25f, noise: 1f, lowpass: 0.2f, decay: 2f)),
                Delay(Tone(0.3f, S, 110f, 40f, 1f, noise: 0.25f, lowpass: 0.2f, attack: 0.001f, decay: 2.4f), 0.12f),
                Delay(Tone(0.15f, S, 1800f, 400f, 0.35f, noise: 1f, lowpass: 0.35f, attack: 0.001f, decay: 3f), 0.12f),
                Delay(Plips(0.35f, 6, 0.12f, 220f, 520f), 0.15f)), 0.2f), 0.6f), 0.15f);
            Set(Sfx.BrawlerGrab, Finish(Mix(
                Tremolo(Tone(0.25f, T, 300f, 900f, 0.2f, attack: 0.005f, decay: 1.5f), 45f, 0.5f),
                Delay(Tone(0.2f, S, 140f, 260f, 0.6f, noise: 0.3f, lowpass: 0.15f, attack: 0.003f, decay: 2.2f), 0.12f),
                Delay(Tone(0.08f, S, 160f, 70f, 0.7f, lowpass: 0.3f, attack: 0.001f, decay: 3f), 0.25f)), 0.5f), 0.2f);
            Set(Sfx.BrawlerCrash, Finish(Room(Mix(
                Tone(0.55f, S, 95f, 30f, 1f, noise: 0.2f, lowpass: 0.18f, attack: 0.001f, decay: 2.2f),
                Tone(0.12f, S, 1500f, 300f, 0.5f, noise: 1f, lowpass: 0.35f, attack: 0.001f, decay: 3f),
                Delay(Tone(0.4f, S, 260f, 90f, 0.3f, noise: 1f, lowpass: 0.12f, attack: 0.004f, decay: 1.8f), 0.05f),
                Delay(Plips(0.4f, 9, 0.12f, 180f, 460f), 0.1f)), 0.25f), 0.75f), 0.2f);

            // --- Arcanist -----------------------------------------------------------------------------------

            // Orbit Shards: a glassy crystal struck as it leaves, a spinning whirr and a rush of air.
            Set(Sfx.ShardFling, Takes(3, () => Finish(Mix(
                Bell(0.35f, SwRand(1700f, 1950f), 0.25f),
                Tone(0.2f, S, 3000f, 1200f, 0.2f, noise: 1f, lowpass: 0.5f, attack: 0.01f, decay: 2f),
                Tremolo(Tone(0.25f, T, 900f, 1400f, 0.12f, attack: 0.01f, decay: 1.5f), 35f, 0.7f)), 0.35f)), 0.08f);

            // Glyph Stylus: a quick scratchy scribble and two soft notes; a Harm glyph sticking sears and seals with a low resonance.
            Set(Sfx.GlyphScribe, Takes(3, () => Finish(Mix(
                Tremolo(Tone(0.14f, S, 3500f, 2500f, 0.25f, noise: 1f, lowpass: 0.55f, attack: 0.005f, decay: 1f), SwRand(20f, 32f), 0.85f),
                Delay(Notes(new[] { 880f, 1320f }, 0.04f, T, 0.08f, 0.5f), 0.08f)), 0.3f)), 0.08f);
            Set(Sfx.GlyphBrand, Finish(Mix(
                Tone(0.3f, S, 5000f, 2000f, 0.2f, noise: 1f, lowpass: 0.6f, attack: 0.002f, decay: 2f),
                Tone(0.25f, S, 330f, 320f, 0.25f, attack: 0.003f, decay: 2.5f),
                Tone(0.2f, S, 495f, 490f, 0.12f, attack: 0.003f, decay: 2.5f)), 0.35f), 0.08f);

            // Rift Orb: a hollow warbling whoom as it's lobbed; its collapse rushes in and lands as a deep thump under a gold chime.
            Set(Sfx.RiftOrbLob, Takes(3, () => Finish(Mix(
                Tremolo(Tone(0.3f, S, SwRand(170f, 200f), 120f, 0.35f, attack: 0.01f, decay: 1.8f), SwRand(11f, 15f), 0.6f),
                Tone(0.25f, S, 2400f, 900f, 0.12f, noise: 1f, lowpass: 0.25f, attack: 0.02f, decay: 2f)), 0.35f)), 0.08f);
            Set(Sfx.RiftOrbCollapse, Finish(Mix(
                Tone(0.22f, S, 300f, 1400f, 0.18f, noise: 1f, lowpass: 0.3f, attack: 0.15f, decay: 0.5f),
                Delay(Tone(0.45f, S, 110f, 42f, 0.7f, attack: 0.002f, decay: 2.6f), 0.18f),
                Delay(Bell(0.5f, 660f, 0.22f), 0.2f),
                Delay(Bell(0.5f, 990f, 0.12f), 0.22f)), 0.6f), 0.1f);

            // Grimoire: a page flick and a bright zip for the Bolt; a crackling glassy arc for the Chain; a whooshing chord for the Nova.
            Set(Sfx.GrimoireBolt, Takes(3, () => Finish(Mix(
                Tone(0.05f, S, 4200f, 3000f, 0.18f, noise: 1f, lowpass: 0.7f, attack: 0.002f, decay: 2f),
                Delay(Tone(0.14f, T, SwRand(1300f, 1500f), 600f, 0.22f, attack: 0.004f, decay: 2f), 0.03f)), 0.25f)), 0.07f);
            Set(Sfx.GrimoireArc, Takes(3, () => Finish(Mix(
                Tremolo(Tone(0.22f, S, 5000f, 2600f, 0.22f, noise: 1f, lowpass: 0.6f, attack: 0.003f, decay: 2f), SwRand(45f, 60f), 0.9f),
                Bell(0.3f, SwRand(1700f, 1900f), 0.16f)), 0.35f)), 0.08f);
            Set(Sfx.GrimoireNova, Finish(Mix(
                Tone(0.4f, S, 600f, 2600f, 0.25f, noise: 1f, lowpass: 0.25f, attack: 0.03f, decay: 1.6f),
                Notes(new[] { 523f, 659f, 784f }, 0.07f, T, 0.3f, 0.4f),
                Tone(0.3f, S, 160f, 90f, 0.35f, attack: 0.003f, decay: 2.4f)), 0.45f), 0.08f);

            // --- Summoner -----------------------------------------------------------------------------------

            // Wisp Lantern: a breathy ghostly whoo with a glimmer over it.
            Set(Sfx.WispSend, Takes(3, () => Finish(Mix(
                Tone(0.3f, S, SwRand(480f, 560f), 780f, 0.25f, noise: 0.5f, lowpass: 0.08f, attack: 0.05f, decay: 1.6f),
                Tremolo(Tone(0.3f, S, 1250f, 1600f, 0.1f, attack: 0.03f, decay: 1.8f), 9f, 0.6f)), 0.3f)), 0.08f);

            // Wyvern Staff: the breath starts with a growl and a roar of fire; while held, the torrent's crackling rush.
            Set(Sfx.WyvernRoar, Finish(Mix(
                Tremolo(Tone(0.6f, W, 95f, 70f, 0.4f, noise: 0.4f, lowpass: 0.06f, attack: 0.05f, decay: 1.4f), 22f, 0.55f),
                Tone(0.7f, S, 400f, 250f, 0.5f, noise: 1f, lowpass: 0.12f, attack: 0.08f, decay: 1.6f),
                SwGain(Crackle(0.6f, 18), 0.18f)), 0.55f), 0.3f);
            Set(Sfx.WyvernBreath, Takes(3, () => Finish(Mix(
                Tone(0.55f, S, 300f, 260f, 0.4f, noise: 1f, lowpass: 0.1f, attack: 0.08f, decay: 0.8f),
                SwGain(Crackle(0.5f, 12), 0.15f),
                Tone(0.55f, S, 70f, 65f, 0.2f, attack: 0.08f, decay: 0.8f)), 0.3f)), 0.4f);

            // --- Elementalist -------------------------------------------------------------------------------

            // Ice Shards: crystals tinkling into orbit; each launch an icy zing.
            Set(Sfx.IceShardsForm, Takes(3, () => Finish(Mix(
                Bell(0.25f, 2637f * SwRand(0.97f, 1.03f), 0.2f),
                Delay(Bell(0.25f, 3136f, 0.16f), 0.04f),
                Delay(Bell(0.25f, 3951f, 0.12f), 0.08f),
                Reverse(Tone(0.2f, S, 6000f, 3000f, 0.1f, noise: 1f, lowpass: 0.6f, decay: 2f))), 0.3f)), 0.1f);
            Set(Sfx.IceShardsLaunch, Takes(3, () => Finish(Mix(
                Tone(0.14f, T, SwRand(2400f, 2800f), 1400f, 0.2f, attack: 0.002f, decay: 2.5f),
                Tone(0.12f, S, 7000f, 4000f, 0.15f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 2.5f),
                Bell(0.15f, 2200f, 0.1f)), 0.28f)), 0.08f);

            // Storm Hammer: the throw a spinning whoomp-whoomp with an electric buzz; the smash a metal clang and a close crack of thunder.
            Set(Sfx.HammerHurl, Takes(3, () => Finish(Mix(
                Tremolo(Tone(0.35f, S, 500f, 200f, 0.5f, noise: 1f, lowpass: 0.18f, attack: 0.03f, decay: 1.6f), SwRand(12f, 16f), 0.6f),
                Tremolo(Tone(0.3f, W, 180f, 120f, 0.2f, noise: 0.2f, lowpass: 0.3f, attack: 0.005f, decay: 2f), 60f, 0.5f),
                SwGain(Crackle(0.3f, 10), 0.2f)), 0.5f)), 0.12f);
            Set(Sfx.HammerThunder, Takes(3, () => Finish(Mix(
                Tone(0.04f, S, 4000f, 1500f, 0.6f, noise: 1f, lowpass: 0.9f, attack: 0.0005f, decay: 3f),
                Bell(0.4f, SwRand(170f, 190f), 0.3f),
                SwGain(Crackle(0.25f, 30), 0.4f),
                Delay(Room(Tone(0.6f, S, 120f, 50f, 0.6f, noise: 0.7f, lowpass: 0.05f, attack: 0.01f, decay: 2f), 0.3f), 0.03f)), 0.6f)), 0.1f);

            // Nimbus: lightning from the cloud, a crack and thunder rolling away under a hiss of rain.
            Set(Sfx.NimbusBolt, Takes(3, () => Finish(Mix(
                Tone(0.06f, S, 3000f, 800f, 0.6f, noise: 1f, lowpass: 0.8f, attack: 0.0008f, decay: 3f),
                SwGain(Crackle(0.15f, 20), 0.4f),
                Delay(Tremolo(Tone(1.1f, S, 90f, 40f, 0.6f, noise: 0.8f, lowpass: 0.04f, attack: 0.06f, decay: 1.4f), SwRand(6f, 8f), 0.5f), 0.05f),
                Delay(Tone(0.8f, S, 5000f, 4000f, 0.08f, noise: 1f, lowpass: 0.5f, attack: 0.15f, decay: 1.5f), 0.1f)), 0.55f)), 0.1f);

            // Static Shock: an electric spin-up when the cone comes on; while it holds enemies, a fizz of static over a mains hum.
            Set(Sfx.StaticBuzz, Finish(Mix(
                Tone(0.25f, W, 120f, 480f, 0.25f, lowpass: 0.4f, attack: 0.01f, decay: 1.2f),
                SwGain(Crackle(0.25f, 16), 0.3f)), 0.35f), 0.15f);
            Set(Sfx.StaticCrackle, Takes(3, () => Finish(Mix(
                SwGain(Crackle(0.35f, 40), 0.5f),
                Tremolo(Tone(0.35f, Q, 60f, 60f, 0.12f, lowpass: 0.15f, attack: 0.02f, decay: 0.8f), 120f, 0.5f)), 0.22f)), 0.3f);

            // Earthball: a heavy grunt of stone leaving the hand, gravel and a dull whoosh.
            Set(Sfx.EarthballHurl, Takes(3, () => Finish(Mix(
                Tone(0.12f, S, SwRand(130f, 150f), 70f, 0.9f, noise: 0.3f, lowpass: 0.2f, attack: 0.002f, decay: 2.6f),
                StoneRubble(0.2f),
                Tone(0.25f, S, 500f, 200f, 0.3f, noise: 1f, lowpass: 0.15f, attack: 0.03f, decay: 2f)), 0.5f)), 0.06f);

            // Waterball: a wobbly bloop and slosh; its splash a whump, a sheet of spray and drops falling back.
            Set(Sfx.WaterballLob, Takes(3, () => Finish(Mix(
                Tone(0.14f, S, SwRand(180f, 220f), 700f, 0.6f, attack: 0.002f, decay: 2.5f),
                Tremolo(Tone(0.3f, S, 500f, 350f, 0.2f, noise: 0.6f, lowpass: 0.12f, attack: 0.02f, decay: 1.8f), 16f, 0.6f),
                Plips(0.2f, 3, 0.08f, 700f, 1400f)), 0.45f)), 0.06f);
            Set(Sfx.WaterballBurst, Finish(Mix(
                Tone(0.3f, S, 90f, 45f, 0.7f, attack: 0.002f, decay: 2.6f),
                Tone(0.5f, S, 3000f, 800f, 0.45f, noise: 1f, lowpass: 0.35f, attack: 0.002f, decay: 2.4f),
                Delay(Plips(0.6f, 10, 0.1f, 600f, 1800f), 0.08f)), 0.6f), 0.1f);

            Jitter(0.06f, Sfx.GoreMortarLob, Sfx.LeechGrab, Sfx.SanguineOrbCast, Sfx.SwarmFly, Sfx.SwarmCut, Sfx.MoonHook, Sfx.BrawlerJab,
                Sfx.ShardFling, Sfx.GlyphScribe, Sfx.RiftOrbLob, Sfx.GrimoireBolt, Sfx.GrimoireArc, Sfx.WispSend, Sfx.IceShardsLaunch, Sfx.HammerHurl,
                Sfx.EarthballHurl, Sfx.WaterballLob);
            Jitter(0.03f, Sfx.VeinTetherHum, Sfx.VeinTetherDrain, Sfx.LeechDrain, Sfx.WyvernBreath, Sfx.StaticCrackle);  // (held: kept steady)
        }
    }
}
