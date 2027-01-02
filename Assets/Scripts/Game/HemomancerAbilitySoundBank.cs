using System;

namespace Arena
{
    /// The Hemomancer's ability and ultimate sounds (Docs/AbilitySounds.md): abilities that used only shared cues, borrowed
    /// another weapon's or ability's, or had none. All on the Effects volume. Blood magic throughout: wet gushes and slurps,
    /// heartbeats (a lub-dub of two low thumps), bubbling and boiling, clots and crystals cracking, veins creaking taut.
    ///   Abilities: ArterialSpray*, BloodDebt*, BloodFreezeWave, BloodGift*, BloodShell*, BloodTotem*, BloodWall*, ClotCrystals*,
    ///   Exsanguinate*, Martyr*, VeinRush*, ThornBloom*.
    ///   Ultimates: Bloodbath*, BloodBoil*, BloodGarden*, BloodGolem*, BloodRavager*, BloodRitual*, CrimsonHarvest*, Heartbeat*,
    ///   HeartOfTheSwarm*, SacrificialRitual*, SanguineRain*, VeinTithe*.
    /// Held cues (a gush, a gurgle, a simmer, a throb) are spaced by the host (HeldCue) and by their Set gap.
    public partial class SoundBank
    {
        /// The data times k (a layer's level).
        static float[] HmScale(float[] data, float k)
        {
            for (int i = 0; i < data.Length; i++)
                data[i] *= k;
            return data;
        }

        /// n layers, the i-th `over` x i / n seconds in (with a little scatter).
        float[] HmStagger(int n, float over, Func<int, float[]> make)
        {
            var layers = new float[n][];
            for (int i = 0; i < n; i++)
                layers[i] = Delay(make(i), over * i / n + (float)rng.NextDouble() * over / n * 0.4f);
            return Mix(layers);
        }

        /// Liquid moving: low-passed noise sliding f0 to f1, wobbling at `pulse` Hz (an artery's pump at ~7).
        float[] HmGush(float dur, float f0, float f1, float vol, float pulse = 7f, float lp = 0.25f, float att = 0.02f) =>
            Tremolo(Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.75f, lowpass: lp, attack: att, decay: 1.2f), pulse, 0.55f);

        /// A thick, gurgling slurp: a low wobbling tone with grit.
        float[] HmSlurp(float dur, float f0, float f1, float vol, float wobble = 28f) =>
            Tremolo(Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.25f, lowpass: 0.15f, attack: 0.02f, decay: 1.3f), wobble, 0.65f);

        /// Air torn aside: filtered noise sliding f0 to f1.
        float[] HmAir(float dur, float f0, float f1, float vol, float lp = 0.45f, float att = 0.02f) =>
            Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.9f, lowpass: lp, attack: att, decay: 1.6f);

        /// One heart's thump: a low sine falling away, with a soft knock on top.
        float[] HmThump(float f, float vol, float dur = 0.16f) =>
            Mix(Tone(dur, Osc.Sine, f * 1.5f, f * 0.6f, vol, lowpass: 0.3f, attack: 0.002f, decay: 2.4f),
                Tone(0.03f, Osc.Sine, 400f, 150f, vol * 0.25f, noise: 0.6f, lowpass: 0.3f, attack: 0.001f, decay: 3f));

        /// A heartbeat: lub, then a quieter dub.
        float[] HmLubDub(float vol, float f, float gap = 0.17f) => Mix(HmThump(f, vol, 0.2f), Delay(HmThump(f * 1.12f, vol * 0.7f), gap));

        /// A wet splat: a soft low smack and a slap of noise.
        float[] HmSplat(float vol, float f = 150f) =>
            Mix(Tone(0.13f, Osc.Sine, f, f * 0.45f, vol, noise: 0.35f, lowpass: 0.22f, attack: 0.001f, decay: 2.6f),
                Tone(0.07f, Osc.Sine, 1000f, 300f, vol * 0.55f, noise: 1f, lowpass: 0.35f, attack: 0.0008f, decay: 3f));

        /// Drops landing: tiny ticks spread over `over` s.
        float[] HmDrops(float vol, int n, float over) =>
            HmStagger(n, over, i => Tone(0.022f, Osc.Sine, 2400f - 120f * i, 1500f, vol * (1f - 0.5f * i / n), noise: 1f, lowpass: 0.6f, attack: 0.0005f, decay: 4f));

        /// Bubbles in something thick: low rising blips.
        float[] HmBubbles(float dur, int n, float vol, float lo, float hi)
        {
            var layers = new float[n][];
            for (int k = 0; k < n; k++)
            {
                float at = (float)rng.NextDouble() * dur * 0.9f, f = lo + (float)rng.NextDouble() * (hi - lo);
                layers[k] = Delay(Tone(0.05f, Osc.Sine, f, f * 2.2f, vol * (0.6f + 0.4f * (float)rng.NextDouble()), noise: 0.1f, attack: 0.004f, decay: 2f), at);
            }
            return Mix(layers);
        }

        /// A hard clot or a garnet ringing: glassy, inharmonic partials.
        static float[] HmCrystal(float dur, float f, float vol) =>
            Partials(dur, f, vol, new[] { 1f, 2.32f, 4.25f, 6.63f }, new[] { 1f, 0.55f, 0.3f, 0.15f }, new[] { 1f, 0.55f, 0.3f, 0.18f }, 0.002f);

        /// A whip's crack: a swish rising into a sharp snap.
        float[] HmCrack(float vol) =>
            Mix(HmAir(0.09f, 500f, 2400f, vol * 0.4f, 0.55f, 0.05f), Delay(Tone(0.035f, Osc.Sine, 3000f, 1200f, vol, noise: 1f, lowpass: 0.9f, attack: 0.0004f, decay: 5f), 0.085f));

        /// A low, dark drone that swells (rites and gathering).
        float[] HmDrone(float dur, float f0, float f1, float vol, float wobble = 5f) =>
            Tremolo(Mix(Tone(dur, Osc.Saw, f0, f1, vol, lowpass: 0.06f, attack: dur * 0.4f, decay: 0.6f),
                        Tone(dur, Osc.Saw, f0 * 1.007f, f1 * 1.007f, vol, lowpass: 0.06f, attack: dur * 0.4f, decay: 0.6f)), wobble, 0.35f);

        /// A soft vowel of a choir: detuned triangles on a chord, slow in, slow out.
        float[] HmChoir(float dur, float vol, params float[] chord)
        {
            var layers = new float[chord.Length * 2][];
            for (int i = 0; i < chord.Length; i++)
            {
                layers[2 * i] = Tone(dur, Osc.Triangle, chord[i], chord[i], vol, lowpass: 0.12f, attack: dur * 0.35f, decay: 0.9f);
                layers[2 * i + 1] = Tone(dur, Osc.Triangle, chord[i] * 1.006f, chord[i] * 1.006f, vol * 0.8f, lowpass: 0.12f, attack: dur * 0.4f, decay: 0.9f);
            }
            return Tremolo(Mix(layers), 5.5f, 0.2f);
        }

        void BuildHemomancerAbilities()
        {
            // --- Arterial Spray: the vein opens (a nick, then pressure), a pulsing jet while held, a sputter as it closes.
            Set(Sfx.ArterialSprayOpen, Finish(Mix(Tone(0.03f, Osc.Sine, 3200f, 1800f, 0.4f, noise: 1f, lowpass: 0.8f, attack: 0.0005f, decay: 4f),
                Delay(HmGush(0.4f, 300f, 900f, 0.4f, 9f, 0.3f, 0.01f), 0.02f), Delay(HmDrops(0.06f, 5, 0.2f), 0.15f)), 0.5f), 0.1f);
            Set(Sfx.ArterialSprayGush, Takes(3, () => Finish(Mix(HmGush(0.45f, 500f, 420f, 0.4f, 6.5f, 0.3f, 0.04f),
                HmScale(HmSlurp(0.45f, 110f, 90f, 0.3f, 6.5f), 0.6f)), 0.28f)), 0.25f);
            Set(Sfx.ArterialSprayClose, Finish(Mix(Tremolo(Tone(0.4f, Osc.Sine, 700f, 140f, 0.4f, noise: 0.85f, lowpass: 0.3f, attack: 0.005f, decay: 1.4f), 15f, 0.85f),
                Delay(HmBubbles(0.35f, 3, 0.15f, 280f, 600f), 0.15f)), 0.4f), 0.1f);

            // --- Blood Debt: a dark contract (in-rush, a thump, a low coin), coins of blood paid back, a stamp, a sour forfeit.
            Set(Sfx.BloodDebtBorrow, Finish(Mix(Reverse(HmAir(0.35f, 300f, 1300f, 0.3f, 0.35f)), Delay(HmThump(62f, 0.8f, 0.3f), 0.33f),
                Delay(HmScale(Bell(0.8f, 147f, 0.3f), 0.6f), 0.34f), Delay(HmSlurp(0.5f, 90f, 60f, 0.3f), 0.35f), Delay(HmDrops(0.05f, 6, 0.3f), 0.38f)), 0.62f), 0.1f);
            Set(Sfx.BloodDebtCoin, Takes(3, () => Finish(Mix(Bell(0.2f, 1250f + (float)rng.NextDouble() * 300f, 0.25f), HmScale(HmSplat(0.2f, 260f), 0.6f)), 0.3f)), 0.05f);
            Set(Sfx.BloodDebtPaid, Finish(Mix(HmThump(80f, 0.7f, 0.2f), HmSplat(0.4f, 180f), Delay(Bell(0.7f, 880f, 0.25f), 0.03f), Delay(Bell(0.7f, 1318f, 0.18f), 0.09f),
                Delay(HmStagger(5, 0.25f, i => Bell(0.15f, 1800f + 140f * i, 0.08f)), 0.12f)), 0.55f), 0.1f);
            Set(Sfx.BloodDebtForfeit, Finish(Mix(Tone(0.55f, Osc.Triangle, 310f, 140f, 0.3f, lowpass: 0.2f, attack: 0.005f, decay: 1.5f),
                Tone(0.55f, Osc.Triangle, 330f, 148f, 0.2f, lowpass: 0.2f, attack: 0.005f, decay: 1.5f), HmScale(Crackle(0.3f, 14), 0.25f), HmSplat(0.35f, 110f)), 0.5f), 0.1f);

            // --- Blood Freeze: a 0.55 s charge (blood drawn in, rising), then the wave crystallising outward with a crackle of ice.
            Set(Sfx.BloodFreezeWave, Finish(Mix(Reverse(Tone(0.55f, Osc.Sine, 1600f, 220f, 0.3f, noise: 0.7f, lowpass: 0.3f, attack: 0.01f, decay: 1.6f)),
                Tone(0.55f, Osc.Sine, 70f, 140f, 0.25f, lowpass: 0.2f, attack: 0.4f, decay: 0.2f),
                Delay(Mix(HmSplat(0.5f, 120f), HmScale(Crackle(0.6f, 50), 0.22f), HmStagger(7, 0.45f, i => HmCrystal(0.5f, 1900f + 260f * i, 0.07f)),
                    Tone(0.7f, Osc.Sine, 3200f, 2200f, 0.08f, noise: 1f, lowpass: 0.85f, attack: 0.005f, decay: 1.5f)), 0.55f)), 0.65f), 0.1f);

            // --- Blood Gift: a shield of your blood (a wet membrane, a warm tone); or a transfusion (a stream, a heartbeat).
            Set(Sfx.BloodGiftShield, Finish(Mix(HmSlurp(0.3f, 140f, 300f, 0.3f), Tone(0.45f, Osc.Sine, 262f, 392f, 0.2f, attack: 0.08f, decay: 1.4f),
                Delay(Bell(0.6f, 523f, 0.12f), 0.12f)), 0.45f), 0.1f);
            Set(Sfx.BloodGiftTransfuse, Finish(Mix(Tremolo(Tone(0.5f, Osc.Sine, 400f, 900f, 0.25f, noise: 0.6f, lowpass: 0.25f, attack: 0.05f, decay: 1f), 9f, 0.5f),
                Delay(HmLubDub(0.4f, 82f), 0.3f), Delay(Bell(0.7f, 659f, 0.1f), 0.36f), Delay(Bell(0.7f, 988f, 0.06f), 0.42f)), 0.5f), 0.1f);

            // --- Blood Shell: blood whipped up off the floor into a whirl, its rush while it turns, a shot gulped down, the wave it bursts as, and it draining away.
            Set(Sfx.BloodShellForm, Finish(Mix(HmAir(0.22f, 400f, 1500f, 0.3f, 0.4f, 0.06f), Delay(HmGush(0.55f, 130f, 620f, 0.5f, 11f, 0.28f, 0.12f), 0.05f), Delay(HmSplat(0.4f, 130f), 0.06f),
                Delay(HmSlurp(0.5f, 70f, 170f, 0.35f, 13f), 0.06f), Delay(HmAir(0.4f, 1100f, 420f, 0.22f, 0.35f, 0.12f), 0.24f), Delay(HmDrops(0.06f, 8, 0.35f), 0.2f)), 0.58f), 0.1f);
            Set(Sfx.BloodShellWhirl, Takes(3, () => Finish(Mix(HmGush(0.7f, 260f + (float)rng.NextDouble() * 60f, 300f, 0.3f, 5.5f, 0.2f, 0.2f),
                HmSlurp(0.7f, 74f, 66f, 0.28f, 5.5f), HmAir(0.7f, 620f, 480f, 0.1f, 0.25f, 0.25f)), 0.17f)), 0.3f);
            Set(Sfx.BloodShellHit, Takes(3, () => Finish(Mix(HmSplat(0.35f, 170f + (float)rng.NextDouble() * 40f), Delay(HmSlurp(0.16f, 300f, 120f, 0.4f, 34f), 0.02f),
                Delay(Tone(0.06f, Osc.Sine, 240f, 520f, 0.18f, attack: 0.004f, decay: 2f), 0.09f)), 0.36f)), 0.06f);
            Set(Sfx.BloodShellBurst, Finish(Room(Mix(Tone(0.05f, Osc.Sine, 1200f, 300f, 0.5f, noise: 1f, lowpass: 0.6f, attack: 0.0005f, decay: 3f),
                Tone(0.45f, Osc.Sine, 92f, 34f, 0.75f, lowpass: 0.25f, attack: 0.002f, decay: 2f), HmSplat(0.5f, 120f), Delay(HmGush(0.6f, 900f, 180f, 0.5f, 9f, 0.35f, 0.02f), 0.03f),
                Delay(HmDrops(0.12f, 14, 0.6f), 0.12f)), 0.3f), 0.72f), 0.1f);
            Set(Sfx.BloodShellDrop, Finish(Mix(HmGush(0.45f, 520f, 130f, 0.4f, 12f, 0.25f, 0.01f), Reverse(HmSlurp(0.35f, 90f, 200f, 0.25f, 16f)),
                Delay(HmThump(70f, 0.35f), 0.34f), Delay(HmDrops(0.05f, 5, 0.25f), 0.16f)), 0.4f), 0.1f);

            // --- Blood Totem (Heartgrip): a fist driven into the floor (0.1 s in), the hand breaking out of it (0.22), its fingers wringing the heart (0.56); all of it bursting.
            Set(Sfx.BloodTotemPlant, Finish(Room(Mix(HmAir(0.1f, 500f, 1400f, 0.18f, 0.06f), Delay(Mix(HmThump(62f, 0.8f, 0.24f), HmSplat(0.4f, 130f)), 0.1f), Delay(HmSlurp(0.16f, 70f, 170f, 0.25f), 0.12f),
                Delay(Mix(HmThump(44f, 0.9f, 0.4f), HmSplat(0.7f, 95f), HmScale(Crackle(0.2f, 14), 0.3f), HmDrops(0.1f, 12, 0.45f)), 0.22f),
                Delay(Mix(HmSlurp(0.3f, 190f, 80f, 0.35f), HmLubDub(0.6f, 66f), HmSplat(0.35f, 170f), Delay(HmDrops(0.07f, 7, 0.4f), 0.06f)), 0.54f)), 0.2f), 0.6f), 0.1f);
            Set(Sfx.BloodTotemBurst, Finish(Room(Mix(HmThump(52f, 0.8f, 0.3f), HmSplat(0.8f, 105f), HmScale(Crackle(0.14f, 10), 0.3f), Delay(HmSplat(0.35f, 180f), 0.07f), Delay(HmDrops(0.12f, 18, 0.55f), 0.06f)), 0.25f), 0.6f), 0.1f);

            // --- Blood Wall: claws into the floor and the tear (WallTear), the heave and the surge up (WallUp); shots stopping in it, a hand taking someone
            // and flinging them off, and the whole of it crashing down.
            Set(Sfx.BloodWallRise, Finish(Room(Mix(HmAir(0.2f, 400f, 1400f, 0.18f, 0.4f), Delay(Mix(HmScale(Crackle(0.26f, 26), 0.4f), HmThump(95f, 0.4f), HmSplat(0.3f, 150f)), 0.24f),
                Delay(Reverse(HmSlurp(0.26f, 70f, 150f, 0.3f)), 0.26f),
                Delay(Mix(HmThump(52f, 0.95f), HmSplat(0.55f, 90f), Tremolo(Tone(0.75f, Osc.Sine, 70f, 210f, 0.4f, noise: 0.55f, lowpass: 0.24f, attack: 0.03f, decay: 1.2f), 19f, 0.35f), Delay(HmDrops(0.3f, 14, 0.35f), 0.12f)), Game.WallUp)), 0.25f), 0.7f), 0.1f);
            Set(Sfx.BloodWallGrab, Takes(3, () => Finish(Mix(HmSlurp(0.16f, 130f + (float)rng.NextDouble() * 30f, 220f, 0.3f), Delay(Mix(HmSplat(0.4f, 130f), HmThump(80f, 0.55f)), Game.WallGrab),
                Delay(HmAir(0.22f, 1300f, 350f, 0.25f, 0.5f), Game.WallGrab + 0.05f), Delay(HmDrops(0.08f, 5, 0.2f), Game.WallGrab + 0.06f)), 0.42f)), 0.08f);
            Set(Sfx.BloodWallSplat, Takes(3, () => Finish(Mix(Tone(0.08f, Osc.Sine, 320f, 140f, 0.4f, noise: 0.5f, lowpass: 0.35f, attack: 0.0006f, decay: 2.5f),
                Delay(HmDrops(0.05f, 2, 0.05f), 0.02f)), 0.3f)), 0.07f);
            Set(Sfx.BloodWallCrash, Finish(Room(Mix(Tone(0.3f, Osc.Sine, 190f, 70f, 0.3f, noise: 0.6f, lowpass: 0.2f, attack: 0.1f, decay: 1f), Delay(Mix(HmThump(48f, 0.8f), HmSplat(0.6f, 80f), HmSplat(0.35f, 160f)), 0.24f),
                Delay(HmDrops(0.4f, 20, 0.5f), 0.3f), Delay(HmBubbles(0.5f, 6, 0.12f, 180f, 400f), 0.5f)), 0.3f), 0.6f), 0.1f);

            // --- Clot Crystals: garnets of blood crystallising, a crystal's jerk at a shot, one shattering, melting back in.
            Set(Sfx.ClotCrystalsGrow, Finish(Mix(HmSlurp(0.3f, 90f, 160f, 0.2f), HmScale(Crackle(0.45f, 30), 0.12f),
                HmStagger(3, 0.3f, i => Mix(Reverse(HmCrystal(0.2f, 1400f + 300f * i, 0.08f)), Delay(HmCrystal(0.6f, 1400f + 300f * i, 0.12f), 0.2f)))), 0.5f), 0.1f);
            Set(Sfx.ClotCrystalsSnap, Takes(3, () => Finish(Mix(HmAir(0.08f, 1500f, 3200f, 0.2f, 0.6f, 0.005f),
                Delay(HmCrystal(0.12f, 2300f + (float)rng.NextDouble() * 400f, 0.2f), 0.06f)), 0.3f)), 0.05f);
            Set(Sfx.ClotCrystalsShatter, Finish(Mix(HmScale(Crackle(0.25f, 40), 0.4f), Tone(0.12f, Osc.Sine, 260f, 90f, 0.4f, noise: 0.4f, lowpass: 0.3f, attack: 0.001f, decay: 2.5f),
                HmStagger(6, 0.15f, i => HmCrystal(0.35f, 2100f + 380f * i + (float)rng.NextDouble() * 200f, 0.1f))), 0.5f), 0.08f);
            Set(Sfx.ClotCrystalsMelt, Finish(Mix(Tremolo(Tone(0.5f, Osc.Sine, 1500f, 700f, 0.15f, attack: 0.01f, decay: 1.6f), 11f, 0.6f),
                HmSlurp(0.5f, 160f, 80f, 0.25f), Delay(HmDrops(0.04f, 3, 0.3f), 0.15f)), 0.35f), 0.3f);

            // --- Exsanguinate: limbs of blood bursting out of the back, cracking out and winding tight; everyone wrung out, creaking, running down; the slam.
            Set(Sfx.ExsanguinateLash, Finish(Mix(Reverse(HmGush(0.3f, 200f, 900f, 0.3f, 12f)), Delay(HmThump(70f, 0.45f), 0.29f), Delay(HmSplat(0.5f, 120f), 0.29f),
                Delay(HmCrack(0.45f), 0.31f), Delay(HmCrack(0.38f), 0.36f), Delay(HmCrack(0.33f), 0.41f), Delay(HmSlurp(0.35f, 90f, 210f, 0.35f, 16f), 0.46f),
                Delay(HmAir(0.3f, 400f, 1500f, 0.22f), 0.48f)), 0.6f), 0.1f);
            Set(Sfx.ExsanguinateDrain, Finish(Mix(HmGush(0.42f, 900f, 350f, 0.35f, 14f), HmSlurp(0.35f, 210f, 90f, 0.3f, 20f), Delay(HmDrops(0.06f, 9, 0.35f), 0.05f),
                Tremolo(Tone(0.35f, Osc.Saw, 62f, 84f, 0.18f, lowpass: 0.1f, attack: 0.05f, decay: 1f), 26f, 0.6f)), 0.5f), 0.1f);
            Set(Sfx.ExsanguinateSlam, Finish(Mix(HmThump(48f, 0.75f), Tone(0.1f, Osc.Triangle, 900f, 200f, 0.3f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 2.8f), HmSplat(0.6f, 90f),
                HmGush(0.45f, 1000f, 250f, 0.35f, 11f), Delay(HmThump(62f, 0.35f), 0.07f), Delay(HmDrops(0.05f, 8, 0.45f), 0.15f)), 0.65f), 0.1f);

            // --- Martyr: a heart restarting under a rising choir (revive); a ring of beads and a hum (ward); the ward breaking.
            Set(Sfx.MartyrRevive, Finish(Mix(HmChoir(1.1f, 0.1f, 220f, 277f, 330f), Reverse(HmAir(0.4f, 400f, 1500f, 0.15f, 0.3f)),
                Delay(HmLubDub(0.55f, 70f), 0.38f), Delay(HmLubDub(0.6f, 74f, 0.14f), 0.72f), Delay(Bell(0.8f, 660f, 0.08f), 0.4f)), 0.6f), 0.1f);
            Set(Sfx.MartyrWard, Finish(Mix(HmStagger(5, 0.35f, i => Bell(0.5f, new[] { 392f, 440f, 523f, 587f, 659f }[i], 0.1f)),
                Tremolo(Tone(0.9f, Osc.Sine, 196f, 196f, 0.15f, attack: 0.15f, decay: 1f), 4f, 0.4f), HmThump(70f, 0.3f)), 0.45f), 0.1f);
            Set(Sfx.MartyrWardBreak, Finish(Mix(HmScale(Crackle(0.2f, 24), 0.3f), HmStagger(4, 0.1f, i => HmCrystal(0.4f, 1300f + 250f * i, 0.08f)),
                Delay(HmLubDub(0.7f, 66f), 0.05f), HmChoir(0.8f, 0.08f, 247f, 330f, 392f)), 0.6f), 0.1f);

            // --- Vein Rush: sinking into the pool, the pour along the vein, the cuts on the way, the trail's pools bursting.
            Set(Sfx.VeinRushSink, Finish(Mix(HmSlurp(0.45f, 220f, 70f, 0.4f, 16f), HmSplat(0.3f, 160f), Delay(HmBubbles(0.4f, 5, 0.15f, 200f, 500f), 0.1f)), 0.5f), 0.1f);
            Set(Sfx.VeinRushPour, Finish(Mix(HmGush(0.55f, 250f, 1100f, 0.4f, 11f, 0.35f, 0.01f), HmAir(0.45f, 600f, 1600f, 0.2f), HmSlurp(0.5f, 100f, 140f, 0.2f),
                Delay(HmDrops(0.05f, 6, 0.4f), 0.15f)), 0.55f), 0.1f);
            Set(Sfx.VeinRushCut, Takes(3, () => Finish(Mix(HmAir(0.08f, 1200f, 3000f, 0.3f, 0.6f, 0.005f), Delay(HmSplat(0.3f, 200f), 0.04f)), 0.35f)), 0.05f);
            Set(Sfx.VeinRushBurst, Takes(3, () => Finish(Mix(Tone(0.05f, Osc.Sine, 300f, 900f, 0.4f, attack: 0.002f, decay: 2f), HmSplat(0.3f, 170f)), 0.3f)), 0.06f);
            Jitter(0.12f, Sfx.VeinRushCut, Sfx.VeinRushBurst);

            // --- Thorn Bloom: a volley of needles whizzing out of you, each one puncturing, the tendrils snapping on.
            Set(Sfx.ThornBloomBurst, Finish(Mix(HmSplat(0.4f, 130f), Reverse(HmAir(0.15f, 400f, 1200f, 0.15f, 0.4f)),
                Delay(HmStagger(12, 0.12f, i => Tone(0.09f, Osc.Sine, 3400f - 60f * i, 1700f, 0.08f, noise: 0.35f, lowpass: 0.7f, attack: 0.002f, decay: 2f)), 0.13f)), 0.55f), 0.1f);
            Set(Sfx.ThornBloomPierce, Takes(3, () => Finish(Mix(Tone(0.03f, Osc.Sine, 3000f, 1500f, 0.4f, noise: 1f, lowpass: 0.8f, attack: 0.0004f, decay: 4f),
                Delay(Tone(0.06f, Osc.Sine, 260f, 120f, 0.3f, noise: 0.3f, lowpass: 0.3f, attack: 0.001f, decay: 2.5f), 0.01f)), 0.25f)), 0.04f);
            Set(Sfx.ThornBloomTendril, Takes(3, () => Finish(Mix(HmAir(0.08f, 700f, 2200f, 0.25f, 0.5f, 0.02f), Delay(Tone(0.05f, Osc.Triangle, 900f, 400f, 0.2f, noise: 0.4f, lowpass: 0.5f, attack: 0.001f, decay: 3f), 0.07f)), 0.25f)), 0.05f);

            // --- Bloodbath: the floor flooding, the pool bubbling while it's held, the pool draining when it ends.
            Set(Sfx.BloodbathFlood, Finish(Room(Mix(HmGush(0.9f, 900f, 180f, 0.45f, 5f, 0.3f, 0.01f), Tone(0.5f, Osc.Sine, 70f, 32f, 0.6f, lowpass: 0.2f, attack: 0.003f, decay: 2f),
                HmSplat(0.5f, 100f), HmSlurp(0.8f, 80f, 55f, 0.3f, 9f), Delay(HmDrops(0.1f, 12, 0.6f), 0.05f), Delay(HmBubbles(0.6f, 6, 0.15f, 160f, 400f), 0.3f)), 0.35f), 0.75f), 0.1f);
            Set(Sfx.BloodbathGurgle, Takes(3, () => Finish(Mix(HmBubbles(0.9f, 7, 0.4f, 140f, 420f), HmScale(HmSlurp(0.9f, 70f, 60f, 0.3f, 8f), 0.6f)), 0.24f)), 0.5f);
            Set(Sfx.BloodbathDrain, Finish(Mix(Tremolo(Tone(0.8f, Osc.Sine, 420f, 70f, 0.4f, noise: 0.5f, lowpass: 0.2f, attack: 0.02f, decay: 1.3f), 12f, 0.6f),
                Delay(Tone(0.12f, Osc.Sine, 160f, 320f, 0.3f, attack: 0.005f, decay: 2f), 0.55f), Delay(HmBubbles(0.3f, 3, 0.15f, 200f, 380f), 0.5f)), 0.45f), 0.1f);

            // --- Blood Boil: a hiss and a whump as it catches, bubbling while it boils, a burst of steam at the end.
            Set(Sfx.BloodBoilIgnite, Finish(Mix(Tone(0.25f, Osc.Sine, 110f, 45f, 0.6f, lowpass: 0.25f, attack: 0.002f, decay: 2f),
                Tone(0.7f, Osc.Sine, 4000f, 3000f, 0.18f, noise: 1f, lowpass: 0.9f, attack: 0.02f, decay: 1.5f),
                Tremolo(Tone(0.7f, Osc.Saw, 80f, 170f, 0.2f, lowpass: 0.08f, attack: 0.05f, decay: 1.2f), 14f, 0.5f), Delay(HmBubbles(0.5f, 8, 0.2f, 250f, 700f), 0.1f)), 0.6f), 0.1f);
            Set(Sfx.BloodBoilSimmer, Takes(3, () => Finish(Mix(HmBubbles(0.8f, 12, 0.4f, 260f, 800f),
                Tone(0.8f, Osc.Sine, 3500f, 3000f, 0.06f, noise: 1f, lowpass: 0.9f, attack: 0.1f, decay: 1f)), 0.22f)), 0.5f);
            Set(Sfx.BloodBoilSteam, Finish(Mix(Tone(1.2f, Osc.Sine, 4500f, 2500f, 0.4f, noise: 1f, lowpass: 0.92f, attack: 0.005f, decay: 2f),
                Tremolo(Tone(0.9f, Osc.Sine, 1900f, 1500f, 0.06f, attack: 0.05f, decay: 1.6f), 9f, 0.5f), HmBubbles(0.5f, 6, 0.2f, 300f, 800f)), 0.5f), 0.1f);

            // --- Blood Garden: the seeds flung out, each sapling sprouting (a squelchy creak), a bulb bursting into an orb.
            Set(Sfx.BloodGardenFling, Finish(Mix(HmSplat(0.4f, 140f), HmStagger(6, 0.25f, i => HmAir(0.18f, 600f + 100f * i, 1500f, 0.12f, 0.45f, 0.01f)),
                Delay(HmDrops(0.06f, 6, 0.3f), 0.1f)), 0.5f), 0.1f);
            Set(Sfx.BloodGardenSprout, Takes(3, () => Finish(Mix(Tremolo(Tone(0.25f, Osc.Saw, 90f, 150f + (float)rng.NextDouble() * 30f, 0.35f, lowpass: 0.1f, attack: 0.01f, decay: 1.5f), 35f, 0.5f),
                Delay(Tone(0.05f, Osc.Sine, 400f, 900f, 0.2f, attack: 0.002f, decay: 2f), 0.18f), HmScale(HmSplat(0.2f, 200f), 0.6f)), 0.35f)), 0.1f);
            Set(Sfx.BloodGardenBloom, Finish(Mix(Tone(0.06f, Osc.Sine, 400f, 1100f, 0.4f, attack: 0.002f, decay: 2f), HmSplat(0.45f, 160f),
                Delay(Bell(0.7f, 784f, 0.15f), 0.03f), Delay(Bell(0.7f, 1175f, 0.1f), 0.08f), Delay(HmDrops(0.06f, 5, 0.25f), 0.04f)), 0.5f), 0.1f);

            // --- Blood Ravager: the pool drawn in and the spider heaving up out of it, four of its feet coming down, a leg driven through somebody, it bursting.
            Set(Sfx.BloodRavagerBurst, Finish(Room(Mix(Reverse(HmAir(0.18f, 250f, 1000f, 0.3f, 0.45f)), HmScale(Crackle(0.3f, 26), 0.4f),
                Delay(Tone(0.55f, Osc.Sine, 92f, 32f, 0.8f, lowpass: 0.25f, attack: 0.002f, decay: 1.8f), 0.14f), Delay(HmSplat(0.5f, 120f), 0.15f),
                Delay(Tremolo(Tone(0.45f, Osc.Sine, 620f, 210f, 0.3f, noise: 0.9f, lowpass: 0.4f, attack: 0.01f, decay: 1.5f), 44f, 0.6f), 0.2f),
                HmStagger(8, 0.32f, i => Delay(Tone(0.09f, Osc.Sine, 190f - 8f * i, 70f, 0.3f, noise: 0.5f, lowpass: 0.35f, attack: 0.001f, decay: 2.5f), 0.34f)), Delay(HmDrops(0.08f, 9, 0.5f), 0.3f)), 0.22f), 0.8f), 0.1f);
            Set(Sfx.BloodRavagerStep, Takes(4, () => Finish(Mix(Tone(0.09f, Osc.Sine, 150f + (float)rng.NextDouble() * 30f, 58f, 0.45f, noise: 0.35f, lowpass: 0.3f, attack: 0.001f, decay: 2.6f),
                Tone(0.014f, Osc.Sine, 1900f, 1300f, 0.16f, noise: 1f, lowpass: 0.7f, attack: 0.0003f, decay: 4f), Delay(HmDrops(0.03f, 2, 0.05f), 0.02f)), 0.26f)), 0.07f);
            Set(Sfx.BloodRavagerLash, Takes(3, () => Finish(Mix(HmAir(0.09f, 500f, 2300f, 0.25f, 0.5f, 0.02f),
                Delay(Mix(Tone(0.12f, Osc.Sine, 210f, 62f, 0.5f, noise: 0.4f, lowpass: 0.3f, attack: 0.001f, decay: 2.4f), HmScale(HmSplat(0.22f, 210f), 0.7f), HmDrops(0.05f, 4, 0.14f)), 0.08f)), 0.45f)), 0.04f);
            Set(Sfx.BloodRavagerCollapse, Finish(Mix(HmScale(Crackle(0.28f, 16), 0.35f), HmSlurp(0.3f, 220f, 90f, 0.35f, 18f),
                Delay(Mix(Tone(0.4f, Osc.Sine, 110f, 36f, 0.7f, lowpass: 0.25f, attack: 0.002f, decay: 2f), HmSplat(0.55f, 130f), HmDrops(0.1f, 9, 0.5f)), 0.3f)), 0.6f), 0.1f);

            // --- Blood Ritual: the pentagram bled and scratched in under a drone; the portal flaring open; imps shrieking out;
            //     their claws; one popping.
            Set(Sfx.BloodRitualInscribe, Finish(Mix(Tremolo(Tone(1.2f, Osc.Sine, 2000f, 2600f, 0.12f, noise: 0.85f, lowpass: 0.5f, attack: 0.1f, decay: 0.6f), 6f, 0.7f),
                HmDrone(1.3f, 55f, 66f, 0.3f), Delay(HmBubbles(1f, 6, 0.12f, 200f, 500f), 0.1f), HmSplat(0.3f, 130f)), 0.55f), 0.1f);
            Set(Sfx.BloodRitualPortal, Finish(Room(Mix(Tone(0.6f, Osc.Sine, 70f, 30f, 0.7f, lowpass: 0.2f, attack: 0.003f, decay: 1.8f),
                Reverse(HmAir(0.3f, 300f, 1500f, 0.25f, 0.35f)), HmChoir(1f, 0.12f, 110f, 116.5f, 165f), Delay(HmGush(0.6f, 600f, 150f, 0.3f, 8f), 0.05f)), 0.35f), 0.75f), 0.1f);
            Set(Sfx.BloodRitualImps, Finish(Mix(HmStagger(5, 0.4f, i => Tremolo(Tone(0.14f, Osc.Square, 900f + 120f * i, 1500f + 100f * i, 0.08f, lowpass: 0.3f, attack: 0.005f, decay: 1.5f), 38f, 0.6f)),
                HmSplat(0.4f, 140f), Delay(HmDrops(0.06f, 6, 0.4f), 0.05f)), 0.5f), 0.1f);
            Set(Sfx.BloodRitualClaw, Takes(3, () => Finish(HmStagger(3, 0.06f, i => Tone(0.025f, Osc.Sine, 2600f - 300f * i, 1500f, 0.3f, noise: 1f, lowpass: 0.7f, attack: 0.0005f, decay: 3f)), 0.25f)), 0.08f);
            Set(Sfx.BloodRitualPop, Takes(3, () => Finish(Mix(Tone(0.06f, Osc.Square, 1300f, 600f, 0.12f, lowpass: 0.3f, attack: 0.002f, decay: 2f), HmSplat(0.4f, 170f),
                Delay(HmDrops(0.04f, 3, 0.1f), 0.02f)), 0.35f)), 0.06f);

            // --- Crimson Harvest: blood torn out of every enemy (2.2 s of wet tearing, drawn in under a swelling drone); the
            //     full ball throbbing; the heave; the giant splash over the blast.
            Set(Sfx.CrimsonHarvestRip, Finish(Mix(HmStagger(9, 1.9f, i => Mix(Tremolo(Tone(0.2f, Osc.Sine, 900f, 300f, 0.2f, noise: 0.9f, lowpass: 0.35f, attack: 0.005f, decay: 1.6f), 55f, 0.6f),
                    HmScale(HmSplat(0.2f, 160f), 0.5f))),
                Reverse(HmGush(2.1f, 250f, 1200f, 0.3f, 5f, 0.3f)), HmDrone(2.2f, 50f, 75f, 0.3f, 3f), Delay(HmThump(60f, 0.6f, 0.25f), 2.05f)), 0.7f), 0.1f);
            Set(Sfx.CrimsonHarvestThrob, Takes(2, () => Finish(Mix(HmThump(55f, 0.8f, 0.28f), HmScale(HmSlurp(0.5f, 90f, 70f, 0.3f, 10f), 0.7f)), 0.35f)), 0.5f);
            Set(Sfx.CrimsonHarvestThrow, Finish(Mix(HmAir(0.6f, 300f, 1300f, 0.35f, 0.4f, 0.05f), Tremolo(HmSlurp(0.6f, 110f, 150f, 0.3f), 9f, 0.4f),
                HmThump(70f, 0.4f)), 0.55f), 0.1f);
            Set(Sfx.CrimsonHarvestSplash, Finish(Room(Mix(HmSplat(0.7f, 80f), Tone(0.4f, Osc.Sine, 60f, 28f, 0.5f, lowpass: 0.2f, attack: 0.002f, decay: 2f),
                HmGush(0.7f, 800f, 200f, 0.3f, 6f, 0.3f, 0.005f), Delay(HmDrops(0.12f, 16, 0.7f), 0.05f)), 0.35f), 0.7f), 0.1f);

            // --- Heartbeat: a breath drawn in; each beat a big lub-dub with the wave of blood rolling out; the last one heavier.
            Set(Sfx.HeartbeatWind, Finish(Mix(Reverse(Tone(0.35f, Osc.Sine, 1200f, 300f, 0.3f, noise: 0.7f, lowpass: 0.3f, attack: 0.01f, decay: 1.6f)),
                Tone(0.35f, Osc.Sine, 45f, 80f, 0.3f, lowpass: 0.2f, attack: 0.25f, decay: 0.3f)), 0.45f), 0.1f);
            Set(Sfx.HeartbeatPulse, Finish(Mix(HmLubDub(1f, 58f, 0.18f), Delay(HmGush(0.6f, 700f, 200f, 0.3f, 4f, 0.3f, 0.01f), 0.03f),
                Delay(HmSlurp(0.4f, 90f, 60f, 0.2f, 9f), 0.05f)), 0.75f), 0.1f);
            Set(Sfx.HeartbeatFinal, Finish(Room(Mix(HmLubDub(1f, 52f, 0.2f), Delay(HmThump(48f, 0.7f, 0.35f), 0.45f), Delay(HmGush(0.8f, 800f, 160f, 0.35f, 4f, 0.3f, 0.01f), 0.03f),
                Delay(Bell(1.2f, 110f, 0.12f), 0.05f)), 0.35f), 0.8f), 0.1f);
            Jitter(0.03f, Sfx.HeartbeatPulse, Sfx.HeartbeatFinal);

            // --- Heart of the Swarm: a giant heart swelling into being; each beat a huge, slow lub-dub that sucks the air in;
            //     allies in reach mended (a warm chime).
            Set(Sfx.HeartOfTheSwarmForm, Finish(Mix(Reverse(HmSlurp(0.6f, 60f, 160f, 0.35f, 12f)), HmDrone(0.8f, 45f, 60f, 0.25f, 2f),
                Delay(HmSplat(0.45f, 100f), 0.55f), Delay(HmThump(45f, 0.5f, 0.3f), 0.58f)), 0.65f), 0.1f);
            Set(Sfx.HeartOfTheSwarmBeat, Finish(Room(Mix(Reverse(HmAir(0.35f, 250f, 900f, 0.25f, 0.3f)), Delay(HmLubDub(1f, 42f, 0.24f), 0.3f),
                Delay(HmSlurp(0.5f, 70f, 45f, 0.25f, 7f), 0.32f)), 0.3f), 0.8f), 0.1f);
            Set(Sfx.HeartOfTheSwarmMend, Finish(Mix(Bell(0.5f, 523f, 0.15f), Delay(Bell(0.5f, 784f, 0.1f), 0.05f), HmScale(HmSlurp(0.2f, 150f, 200f, 0.15f), 0.6f)), 0.3f), 0.1f);
            Jitter(0.03f, Sfx.HeartOfTheSwarmBeat);

            // --- Sanguine Rain: blood siphoned up into the orb (1.8 s); the orb bursting and the beads arcing out; the patter
            //     of the rain while it falls; the rings splashing away.
            Set(Sfx.SanguineRainSiphon, Finish(Mix(Reverse(HmGush(1.8f, 200f, 1100f, 0.35f, 6f, 0.3f)), HmChoir(1.8f, 0.07f, 262f, 330f, 392f),
                Tone(1.8f, Osc.Sine, 60f, 110f, 0.2f, lowpass: 0.2f, attack: 1.2f, decay: 0.3f)), 0.55f), 0.1f);
            Set(Sfx.SanguineRainSeed, Finish(Mix(Tone(0.06f, Osc.Sine, 500f, 1300f, 0.4f, attack: 0.002f, decay: 2f), HmSplat(0.45f, 140f),
                HmStagger(4, 0.15f, i => Tone(0.35f, Osc.Sine, 1600f - 100f * i, 600f, 0.08f, attack: 0.02f, decay: 1.4f))), 0.55f), 0.1f);
            Set(Sfx.SanguineRainPatter, Takes(3, () => Finish(Mix(Plips(1f, 14, 0.3f, 700f, 1600f),
                Tone(1f, Osc.Sine, 3000f, 2600f, 0.05f, noise: 1f, lowpass: 0.6f, attack: 0.1f, decay: 1f)), 0.2f)), 0.6f);
            Set(Sfx.SanguineRainEnd, Finish(Mix(HmSplat(0.45f, 150f), Delay(HmDrops(0.08f, 10, 0.5f), 0.03f), Delay(Bell(0.8f, 523f, 0.08f), 0.05f)), 0.45f), 0.1f);

            // --- Vein Tithe (the Open Heart): fingers dug in and straining, his chest giving (0.44 s) and the heart swelling up out of it, the barbed arteries
            //     whipping out and biting in (from 0.72 s); each heartbeat while it holds, wet and hauling; the heart pulled down and wrung between his hands
            //     (0.55 s); it bursts, and then they do, one after another outward; or it only lets go.
            Set(Sfx.VeinTitheSpread, Finish(Room(Mix(Tremolo(Tone(0.45f, Osc.Saw, 55f, 82f, 0.3f, lowpass: 0.08f, attack: 0.2f, decay: 0.6f), 26f, 0.6f), HmScale(Crackle(0.4f, 12), 0.16f),
                Delay(Mix(HmCrack(0.6f), HmSplat(0.6f, 110f), HmAir(0.3f, 1300f, 300f, 0.3f), HmThump(44f, 0.8f, 0.35f)), 0.44f),
                Delay(Reverse(HmSlurp(0.32f, 150f, 60f, 0.4f, 20f)), 0.46f),
                Delay(HmStagger(6, 0.28f, k => Mix(HmAir(0.11f, 500f, 2200f, 0.22f, 0.5f, 0.02f), Delay(Mix(HmCrack(0.22f), HmSplat(0.3f, 190f - 15f * k)), 0.09f))), 0.72f),
                Delay(Tremolo(Tone(0.5f, Osc.Saw, 60f, 48f, 0.18f, lowpass: 0.08f, attack: 0.05f, decay: 1f), 22f, 0.6f), 0.95f)), 0.2f), 0.75f), 0.1f);
            Set(Sfx.VeinTitheThrob, Takes(2, () => Finish(Mix(HmLubDub(0.8f, 48f, 0.15f), HmSlurp(0.26f, 110f, 60f, 0.25f, 18f),
                Delay(HmStagger(3, 0.1f, k => Tone(0.07f, Osc.Triangle, 210f - 25f * k, 120f, 0.1f, noise: 0.3f, lowpass: 0.3f, attack: 0.002f, decay: 2f)), 0.12f)), 0.36f)), 0.3f);
            Set(Sfx.VeinTitheCrush, Finish(Mix(Tremolo(Tone(0.55f, Osc.Saw, 60f, 130f, 0.34f, lowpass: 0.1f, attack: 0.3f, decay: 0.4f), 30f, 0.6f), Reverse(HmGush(0.55f, 1100f, 220f, 0.35f, 9f)),
                Delay(HmSlurp(0.3f, 90f, 190f, 0.35f, 34f), 0.24f), HmScale(HmBubbles(0.5f, 7, 0.14f, 160f, 420f), 0.8f)), 0.55f), 0.1f);
            Set(Sfx.VeinTitheBurst, Finish(Room(Mix(HmThump(40f, 1f, 0.5f), HmSplat(0.8f, 85f), HmGush(0.7f, 1100f, 140f, 0.45f, 5f, 0.35f, 0.004f), HmScale(Crackle(0.25f, 16), 0.3f),
                Delay(HmStagger(7, 0.24f, k => Mix(HmSplat(0.42f, 165f - 10f * k), HmCrack(0.25f), HmThump(62f, 0.35f, 0.14f))), 0.05f), Delay(HmDrops(0.09f, 14, 0.7f), 0.25f)), 0.3f), 0.85f), 0.1f);
            Set(Sfx.VeinTitheSnap, Finish(Mix(HmStagger(5, 0.2f, i => Tone(0.12f, Osc.Triangle, 320f - 25f * i, 110f, 0.2f, noise: 0.35f, lowpass: 0.35f, attack: 0.001f, decay: 2f)),
                Delay(HmDrops(0.07f, 8, 0.35f), 0.05f)), 0.55f), 0.1f);

            // --- Blood Golem: coats torn off and piled on (2 s, a swell of wet accretion); standing up (a huge thick boom);
            //     the fists; the slam; a clot hurled; chunks splatting (clot landing, coats shed); the golem slumping apart.
            Set(Sfx.BloodGolemGather, Finish(Mix(Reverse(HmGush(1.8f, 200f, 900f, 0.3f, 4f, 0.3f)), HmDrone(1.9f, 45f, 70f, 0.25f, 3f),
                HmStagger(8, 1.6f, i => HmScale(HmSlurp(0.18f, 120f + 10f * i, 90f, 0.3f, 30f), 0.6f)), HmBubbles(1.6f, 6, 0.1f, 150f, 400f)), 0.6f), 0.1f);
            Set(Sfx.BloodGolemForm, Finish(Room(Mix(Tone(0.7f, Osc.Sine, 70f, 26f, 0.8f, lowpass: 0.2f, attack: 0.003f, decay: 1.8f), HmSplat(0.6f, 90f),
                HmSlurp(0.7f, 90f, 50f, 0.4f, 10f), HmScale(Crackle(0.35f, 20), 0.25f), Tone(0.6f, Osc.Saw, 70f, 55f, 0.2f, lowpass: 0.06f, attack: 0.02f, decay: 1.5f)), 0.35f), 0.8f), 0.1f);
            Set(Sfx.BloodGolemFist, Takes(3, () => Finish(Mix(HmAir(0.12f, 400f, 1100f, 0.25f, 0.4f, 0.02f),
                Delay(Mix(Tone(0.18f, Osc.Sine, 130f, 50f, 0.6f, lowpass: 0.25f, attack: 0.001f, decay: 2.2f), HmSplat(0.4f, 130f)), 0.015f), Delay(HmDrops(0.05f, 6, 0.25f), 0.06f)), 0.5f)), 0.05f);  // (it is sent as the blow lands)
            Set(Sfx.BloodGolemSlam, Finish(Room(Mix(Tone(0.5f, Osc.Sine, 75f, 30f, 0.8f, lowpass: 0.2f, attack: 0.002f, decay: 2f), HmSplat(0.6f, 100f),
                HmScale(Crackle(0.2f, 14), 0.25f), Delay(HmGush(0.7f, 700f, 180f, 0.3f, 3f, 0.3f), 0.04f), Delay(HmDrops(0.1f, 10, 0.4f), 0.5f)), 0.3f), 0.75f), 0.1f);  // (and the wave running out)
            Set(Sfx.BloodGolemHurl, Finish(Mix(Tone(0.15f, Osc.Sine, 140f, 70f, 0.3f, lowpass: 0.25f, attack: 0.005f, decay: 2f),
                HmAir(0.5f, 300f, 1000f, 0.3f, 0.4f, 0.04f), Tremolo(HmSlurp(0.5f, 120f, 160f, 0.25f), 10f, 0.4f)), 0.5f), 0.1f);
            Set(Sfx.BloodGolemSplat, Takes(3, () => Finish(Mix(HmSplat(0.6f, 110f + (float)rng.NextDouble() * 40f),
                Tone(0.2f, Osc.Sine, 90f, 45f, 0.4f, lowpass: 0.25f, attack: 0.002f, decay: 2f), Delay(HmDrops(0.06f, 5, 0.2f), 0.02f)), 0.45f)), 0.06f);
            Set(Sfx.BloodGolemCollapse, Finish(Room(Mix(HmSlurp(1f, 160f, 45f, 0.5f, 8f), HmStagger(5, 0.7f, i => HmSplat(0.35f, 150f - 15f * i)),
                Tone(0.6f, Osc.Sine, 60f, 28f, 0.5f, lowpass: 0.2f, attack: 0.003f, decay: 1.8f), Delay(HmDrops(0.08f, 10, 0.6f), 0.1f)), 0.3f), 0.7f), 0.1f);

            // --- Sacrificial Ritual: five spikes scraping in under a chant (1 s); the death (impaled, then a ghostly exhale);
            //     the spirit's scythe; gasping back into the body.
            Set(Sfx.SacrificialRitualRite, Finish(Mix(HmDrone(1.1f, 49f, 55f, 0.3f, 4f), HmChoir(1.1f, 0.06f, 98f, 104f, 147f),
                HmStagger(5, 0.8f, i => Tone(0.25f, Osc.Saw, 700f + 90f * i, 1100f + 90f * i, 0.06f, noise: 0.5f, lowpass: 0.3f, attack: 0.08f, decay: 1f))), 0.6f), 0.1f);
            Set(Sfx.SacrificialRitualDeath, Finish(Room(Mix(HmScale(Crackle(0.12f, 18), 0.4f), HmSplat(0.6f, 100f), Tone(0.3f, Osc.Sine, 80f, 35f, 0.6f, lowpass: 0.2f, attack: 0.002f, decay: 2f),
                Delay(Tremolo(Tone(0.9f, Osc.Sine, 440f, 200f, 0.2f, noise: 0.3f, lowpass: 0.2f, attack: 0.1f, decay: 1f), 6f, 0.5f), 0.1f),
                Delay(Tone(0.8f, Osc.Sine, 2000f, 600f, 0.15f, noise: 1f, lowpass: 0.3f, attack: 0.2f, decay: 1.2f), 0.15f)), 0.4f), 0.7f), 0.1f);
            Set(Sfx.SacrificialRitualScythe, Takes(3, () => Finish(Mix(HmAir(0.25f, 500f, 1600f, 0.3f, 0.45f, 0.03f),
                Tremolo(Tone(0.3f, Osc.Sine, 1300f, 600f, 0.12f, attack: 0.02f, decay: 1.4f), 7f, 0.5f), Delay(HmDrops(0.05f, 3, 0.1f), 0.18f)), 0.45f)), 0.04f);
            Set(Sfx.SacrificialRitualReturn, Finish(Mix(Reverse(Tone(0.5f, Osc.Sine, 2000f, 500f, 0.25f, noise: 1f, lowpass: 0.3f, attack: 0.01f, decay: 1.5f)),
                Delay(HmLubDub(0.8f, 64f), 0.48f), Delay(HmChoir(0.8f, 0.08f, 196f, 247f, 294f), 0.4f)), 0.65f), 0.1f);
        }
    }
}
