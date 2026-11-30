namespace Arena
{
    /// The companions' arrival sounds (Docs/WeaponSounds.md): one per kind, played by the host as a weapon's companion
    /// (re)appears (Minions.cs CompanionRise). Glyphs (the Glyph Stylus's GlyphScribe covers them) and wolves (WolfPack.cs's
    /// WolfBark) have none here.
    ///   GolemRise     stone grinding up out of the floor, a deep settle.
    ///   GuardRise     the Bone Guard's skeleton: bones clattering together, a dry knock.
    ///   BearRise      a low growl and a heavy paw thump.
    ///   WyvernRise    leathery wing flaps and a short throaty chirr.
    ///   SpriteRise    a rising fairy glissando and a sparkle.
    ///   TreantRise    creaking wood and rustling leaves.
    ///   WispRise      a breathy hollow swell.
    ///   ImpRise       a puff of brimstone and a nasty little giggle (quiet: imps come back every second).
    ///   ShardRise     a glassy ping and a spin-up whirr (Orbit Shards).
    ///   BladeRise     a steel shing, singing (Dancing Blades).
    ///   NimbusRise    a soft rumble of a cloud gathering.
    ///   BumbleRise    a servo whirr and a buzzing wing spin-up (the Bumble Bot).
    ///   LightOrbRise  a warm two-note chime (Radiant Orb's light orbs).
    public partial class SoundBank
    {
        void BuildCompanions()
        {
            const Osc S = Osc.Sine, Sq = Osc.Square, Tri = Osc.Triangle, Saw = Osc.Saw;
            Set(Sfx.GolemRise, Finish(Room(Mix(
                Tremolo(Tone(0.55f, S, 70f, 110f, 0.7f, noise: 0.6f, lowpass: 0.07f, attack: 0.08f, decay: 1.4f), 22f, 0.4f),
                Tone(0.35f, S, 500f, 250f, 0.2f, noise: 1f, lowpass: 0.12f, attack: 0.05f, decay: 2f),
                Delay(Tone(0.3f, S, 90f, 40f, 0.8f, noise: 0.3f, lowpass: 0.1f, attack: 0.002f, decay: 3f), 0.5f)), 0.2f), 0.55f), 0.3f);
            var clacks = new float[7][];
            for (int k = 0; k < 6; k++)
                clacks[k] = Delay(Tone(0.04f, Tri, 900f + 260f * (k % 3), 600f, 0.4f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 4f), 0.035f * k + 0.01f * (k % 2));
            clacks[6] = Delay(Tone(0.12f, S, 260f, 140f, 0.6f, noise: 0.4f, lowpass: 0.3f, attack: 0.001f, decay: 3f), 0.25f);
            Set(Sfx.GuardRise, Finish(Room(Mix(clacks), 0.12f), 0.42f), 0.2f);
            Set(Sfx.BearRise, Finish(Mix(
                Tremolo(Tone(0.6f, Saw, 95f, 70f, 0.5f, noise: 0.4f, lowpass: 0.06f, attack: 0.1f, decay: 1.5f), 28f, 0.5f),
                Delay(Tone(0.18f, S, 80f, 45f, 0.8f, noise: 0.3f, lowpass: 0.12f, attack: 0.002f, decay: 3f), 0.45f)), 0.55f), 0.3f);
            Set(Sfx.WyvernRise, Finish(Mix(
                Tone(0.14f, S, 300f, 120f, 0.5f, noise: 1f, lowpass: 0.15f, attack: 0.03f, decay: 2f),
                Delay(Tone(0.14f, S, 280f, 110f, 0.5f, noise: 1f, lowpass: 0.15f, attack: 0.03f, decay: 2f), 0.2f),
                Delay(Tremolo(Tone(0.3f, Saw, 180f, 260f, 0.35f, noise: 0.2f, lowpass: 0.2f, attack: 0.02f, decay: 1.8f), 35f, 0.6f), 0.38f)), 0.5f), 0.3f);
            Set(Sfx.SpriteRise, Finish(Mix(
                Notes(new[] { 1319f, 1568f, 1976f, 2637f }, 0.06f, Tri, 0.3f, 0.8f),
                Delay(Plips(0.4f, 6, 0.08f, 2500f, 4000f), 0.15f)), 0.35f), 0.2f);
            Set(Sfx.TreantRise, Finish(Mix(
                Tremolo(Tone(0.6f, Saw, 120f, 160f, 0.35f, lowpass: 0.08f, attack: 0.1f, decay: 1.5f), 9f, 0.7f),
                Delay(Tone(0.45f, S, 3000f, 1800f, 0.4f, noise: 1f, lowpass: 0.35f, attack: 0.08f, decay: 1.6f), 0.15f)), 0.45f), 0.3f);
            Set(Sfx.WispRise, Finish(Mix(
                Tone(0.6f, S, 280f, 420f, 0.4f, noise: 0.6f, lowpass: 0.12f, attack: 0.25f, decay: 1.3f),
                Tone(0.6f, S, 560f, 840f, 0.12f, attack: 0.3f, decay: 1.3f)), 0.32f), 0.2f);
            Set(Sfx.ImpRise, Takes(3, () => Finish(Mix(
                Tone(0.16f, S, 500f, 120f, 0.6f, noise: 1f, lowpass: 0.2f, attack: 0.003f, decay: 2.5f),
                Delay(Tremolo(Tone(0.22f, Sq, 620f * (0.95f + 0.1f * (float)rng.NextDouble()), 880f, 0.25f, lowpass: 0.35f, attack: 0.01f, decay: 1.6f), 14f, 0.8f), 0.08f)), 0.25f)), 0.15f);
            Set(Sfx.ShardRise, Finish(Mix(
                Bell(0.3f, 2093f, 0.3f),
                Tone(0.35f, Tri, 300f, 1400f, 0.15f, noise: 0.2f, lowpass: 0.5f, attack: 0.05f, decay: 1.5f)), 0.32f), 0.12f);
            Set(Sfx.BladeRise, Finish(Mix(
                Tone(0.25f, S, 6000f, 3000f, 0.35f, noise: 1f, lowpass: 0.7f, attack: 0.02f, decay: 2f),
                Delay(Bell(0.4f, 1760f, 0.25f), 0.06f)), 0.32f), 0.12f);
            Set(Sfx.NimbusRise, Finish(Mix(
                Tone(0.7f, S, 60f, 80f, 0.6f, noise: 0.7f, lowpass: 0.05f, attack: 0.25f, decay: 1.2f),
                Delay(Crackle(0.3f, 3), 0.3f)), 0.4f), 0.3f);
            Set(Sfx.BumbleRise, Finish(Mix(
                Tone(0.3f, Sq, 200f, 600f, 0.2f, lowpass: 0.3f, attack: 0.02f, decay: 1.5f),
                Delay(Tremolo(Tone(0.35f, Saw, 220f, 240f, 0.3f, lowpass: 0.4f, attack: 0.05f, decay: 1.4f), 60f, 0.6f), 0.15f)), 0.35f), 0.2f);
            Set(Sfx.LightOrbRise, Finish(Mix(
                Bell(0.5f, 1047f, 0.3f),
                Delay(Bell(0.5f, 1568f, 0.25f), 0.09f)), 0.3f), 0.12f);
            Jitter(0.06f, Sfx.GolemRise, Sfx.GuardRise, Sfx.BearRise, Sfx.WyvernRise, Sfx.SpriteRise, Sfx.TreantRise, Sfx.WispRise,
                Sfx.ImpRise, Sfx.ShardRise, Sfx.BladeRise, Sfx.NimbusRise, Sfx.BumbleRise, Sfx.LightOrbRise);
        }
    }
}
