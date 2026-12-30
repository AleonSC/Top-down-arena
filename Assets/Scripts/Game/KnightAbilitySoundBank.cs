using System;

namespace Arena
{
    /// The Knight's ability and ultimate sounds (Docs/AbilitySounds.md): abilities that used only shared cues, borrowed
    /// another weapon's or ability's, or had none. All on the Effects volume. The Knight's voice: steel, oak, rope and
    /// horn for the Tank and DPS, bells, glass and a soft choir for the Healer. Long cues are one take timed to the
    /// ability's own constants (Game.*), so they land with what's drawn. Render: Tools/SoundCheck/render.sh <id prefix>.
    ///   Tank: ShieldWall*, LeapSlam*, CavalryCharge, LastStand*, Drawbridge*, TrojanHorse*, AegisStandardPlant
    ///   DPS: Gauntlet*, BladedDive*, Caltrop*, CannonCall*, Ballista*, Excalibur*, WarStandardPlant
    ///   Healer: LayOnHands, ConsecrateCross, OathCharge/Grab/Ward, SanctumGlass*, HallowedBlade*, ChaliceOfLifeCast,
    ///   ChaliceSip, HolyLanceRainCall, HolyLanceLand, PilgrimsStandardPlant; every banner: StandardFold
    public partial class SoundBank
    {
        void BuildKnightAbilities()
        {
            const Osc S = Osc.Sine, Q = Osc.Square, W = Osc.Saw, T = Osc.Triangle;
            Func<float, float, float> R = (a, b) => a + (b - a) * (float)rng.NextDouble();

            // --- shared pieces ---
            // Chainmail and loose iron: many tiny bright rings scattered over dur.
            Func<float, int, float, float, float, float[]> Jingle = (dur, count, lo, hi, vol) =>
            {
                var parts = new float[count][];
                for (int k = 0; k < count; k++)
                    parts[k] = Delay(Bell(0.07f, R(lo, hi), vol * R(0.5f, 1f)), R(0f, dur));
                return Mix(parts);
            };
            // A soft choir: detuned saws, heavily low-passed, slow to swell (a sung chord).
            Func<float, float[], float, float, float[]> Choir = (dur, freqs, vol, attack) =>
            {
                var parts = new float[freqs.Length * 2][];
                for (int k = 0; k < freqs.Length; k++)
                {
                    parts[2 * k] = Tone(dur, W, freqs[k] * 0.997f, freqs[k] * 1.002f, vol, lowpass: 0.04f, attack: attack, decay: 1.2f);
                    parts[2 * k + 1] = Tremolo(Tone(dur, S, freqs[k] * 1.004f, freqs[k], vol * 0.8f, attack: attack, decay: 1.2f), 5.5f, 0.25f);
                }
                return Mix(parts);
            };
            // A sunlit chord of struck partials (glass, gold): the notes together, each a little behind the last.
            Func<float, float[], float, float, float[]> Shine = (dur, freqs, vol, step) =>
            {
                var parts = new float[freqs.Length][];
                for (int k = 0; k < freqs.Length; k++)
                    parts[k] = Delay(Partials(dur, freqs[k], vol, new[] { 1f, 2f, 3.01f, 4.2f }, new[] { 1f, 0.4f, 0.2f, 0.1f }, new[] { 1f, 0.6f, 0.4f, 0.25f }, 0.003f), step * k);
                return Mix(parts);
            };
            // Oak: a low creak (a slow saw through a heavy filter, wobbling).
            Func<float, float, float, float, float[]> Creak = (dur, f0, f1, vol) =>
                Tremolo(Tone(dur, W, f0, f1, vol, lowpass: 0.08f, attack: 0.03f, decay: 1.2f), R(14f, 22f), 0.7f);
            // A heavy body landing: a deep thump, a crunch and grit.
            Func<float, float, float, float[]> Thud = (dur, f0, vol) => Mix(
                Tone(dur, S, f0, f0 * 0.4f, vol, noise: 0.15f, lowpass: 0.2f, attack: 0.001f, decay: 2.4f),
                Tone(dur * 0.35f, S, 1000f, 300f, vol * 0.35f, noise: 1f, lowpass: 0.5f, attack: 0.001f, decay: 3f));
            // A short whoosh of air (f0 to f1 through noise).
            Func<float, float, float, float, float, float[]> Whoosh = (dur, f0, f1, vol, attack) =>
                Tone(dur, S, f0, f1, vol, noise: 0.9f, lowpass: 0.45f, attack: attack, decay: 1.6f);
            // The pole of a standard driven into the ground, its cloth snapping out.
            Func<float[]> Plant = () => Mix(
                Thud(0.3f, 110f, 0.5f),
                Delay(Tremolo(Tone(0.35f, S, 600f, 900f, 0.14f, noise: 1f, lowpass: 0.35f, attack: 0.02f, decay: 1.6f), 24f, 0.8f), 0.05f));
            // `n` drops of water falling back, `step` s apart from `at`.
            Func<int, float, float, float, float[]> Drips = (n, at, step, vol) =>
            {
                var parts = new float[n][];
                for (int k = 0; k < n; k++)
                    parts[k] = Delay(Tone(0.07f, S, R(900f, 1500f), 650f, vol * R(0.6f, 1f), attack: 0.002f, decay: 3f), at + step * k);
                return Mix(parts);
            };
            // A whistle falling from the sky over dur (bright to low, louder as it comes).
            Func<float, float, float, float, float[]> Fall = (dur, f0, f1, vol) =>
                Reverse(Tone(dur, S, f1, f0, vol, noise: 0.15f, lowpass: 0.6f, decay: 1.5f));

            // --- Tank ---
            // Shield Wall raised: five plates locking edge to edge, left to right, under a low brace.
            var plates = new float[6][];
            for (int k = 0; k < 5; k++)
                plates[k] = Delay(Mix(Tone(0.03f, Q, 1700f + 120f * k, 1300f, 0.07f, lowpass: 0.45f, decay: 3f), Bell(0.25f, 1150f + 90f * k, 0.05f)), 0.045f * k);
            plates[5] = Tone(0.25f, S, 120f, 60f, 0.3f, lowpass: 0.25f, decay: 2.5f);
            Set(Sfx.ShieldWallRaise, Finish(Room(Mix(plates), 0.15f), 0.55f), 0.1f);
            // A plate of it breaking: a crack of steel and a dull, detuned ring falling off.
            Set(Sfx.ShieldWallBreak, Finish(Mix(
                Tone(0.06f, S, 3000f, 900f, 0.3f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f),
                Bell(0.4f, 760f, 0.12f), Bell(0.35f, 803f, 0.1f),
                Tone(0.15f, S, 200f, 90f, 0.2f, lowpass: 0.3f, decay: 2.5f)), 0.5f), 0.08f);
            // Leap Slam: the push off (armour rattling) and the air rising under you through the leap (LeapTime).
            Set(Sfx.LeapSlamJump, Finish(Mix(
                Tone(0.12f, S, 140f, 70f, 0.3f, noise: 0.3f, lowpass: 0.25f, attack: 0.002f, decay: 2.5f),
                Jingle(0.18f, 8, 2600f, 4200f, 0.05f),
                Whoosh(Game.LeapTime, 250f, 900f, 0.2f, 0.12f)), 0.45f), 0.1f);
            // ...and the landing: a full-armoured drop, the ground cracking, the plates ringing.
            Set(Sfx.LeapSlamLand, Finish(Room(Mix(
                Thud(0.6f, 85f, 1f),
                Crackle(0.25f, 18),
                Delay(Tone(0.5f, S, 400f, 150f, 0.12f, noise: 1f, lowpass: 0.1f, attack: 0.02f, decay: 1.8f), 0.04f),
                Bell(0.5f, 620f, 0.08f)), 0.25f), 0.85f), 0.1f);
            // Cavalry Call: a bugle (G C E G), then hooves coming up the lane from CavGoT and riding off by CavEndT.
            float go = Game.CavGoT, end = Game.CavEndT;
            var bugle = Notes(new[] { 392f, 523f, 659f, 784f }, 0.1f, W, 0.18f, 0.12f);
            var hooves = new System.Collections.Generic.List<float[]> { Finish(Room(bugle, 0.2f), 0.4f) };
            for (float t = go; t < end; t += 0.21f)  // three-beat gallop, two horses
                for (int h = 0; h < 3; h++)
                {
                    float at = t + h * 0.05f + R(0f, 0.008f), near = 1f - Math.Abs((at - go) / (end - go) - 0.35f);
                    hooves.Add(Delay(Mix(
                        Tone(0.06f, S, 160f, 70f, 0.3f * near, noise: 0.3f, lowpass: 0.3f, attack: 0.001f, decay: 3f),
                        Tone(0.02f, S, 1200f, 600f, 0.05f * near, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f)), at));
                }
            Set(Sfx.CavalryCharge, Finish(Mix(hooves.ToArray()), 0.6f), 0.5f);
            // Last Stand planted: three stakes driven in over StandPlant, the crescent's plates sliding and locking at the end.
            var stand = new float[6][];
            for (int k = 0; k < 3; k++)
                stand[k] = Delay(Thud(0.22f, 120f - 15f * k, 0.5f), 0.13f * k);
            stand[3] = Delay(Tone(0.3f, S, 1200f, 2200f, 0.08f, noise: 0.9f, lowpass: 0.4f, attack: 0.05f, decay: 1.2f), 0.15f);
            stand[4] = Delay(Mix(Bell(0.8f, 520f, 0.18f), Bell(0.8f, 780f, 0.12f), Tone(0.3f, S, 90f, 40f, 0.5f, lowpass: 0.2f, decay: 2.2f)), Game.StandPlant);
            stand[5] = Jingle(0.45f, 10, 2400f, 3600f, 0.04f);
            Set(Sfx.LastStandPlant, Finish(Room(Mix(stand), 0.25f), 0.8f), 0.3f);
            // ...and taken down: the plates sliding off and a dull settle.
            Set(Sfx.LastStandEnd, Finish(Mix(
                Tone(0.35f, S, 2000f, 900f, 0.1f, noise: 0.9f, lowpass: 0.4f, attack: 0.01f, decay: 1.6f),
                Bell(0.4f, 520f * 0.75f, 0.12f),
                Delay(Tone(0.2f, S, 110f, 60f, 0.3f, lowpass: 0.25f, decay: 2.5f), 0.12f)), 0.5f), 0.2f);
            // The Drawbridge, from the cast: the winch ratcheting, the chains running out (BridgeFallStart), snapping
            // (BridgeChainsSnap), the bridge's oak groaning as it falls. The slam (BridgeSlam) is its own cue.
            float fall = Game.BridgeFallStart, snap = Game.BridgeChainsSnap, slam = Game.BridgeSlam;
            var winch = new System.Collections.Generic.List<float[]>();
            for (float t = 0f; t < fall; t += 0.055f)
                winch.Add(Delay(Tone(0.02f, Q, 1500f, 1200f, 0.06f, lowpass: 0.4f, decay: 3f), t));
            winch.Add(Delay(Tremolo(Tone(snap - fall + 0.05f, S, 900f, 1400f, 0.1f, noise: 0.8f, lowpass: 0.6f, attack: 0.02f, decay: 0.6f), 38f, 0.8f), fall));
            winch.Add(Delay(Jingle(snap - fall, 14, 1800f, 3200f, 0.05f), fall));
            winch.Add(Delay(Mix(Tone(0.05f, S, 2600f, 800f, 0.25f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f), Bell(0.3f, 980f, 0.1f)), snap));
            winch.Add(Delay(Creak(slam - fall, 70f, 50f, 0.25f), fall));
            Set(Sfx.DrawbridgeChains, Finish(Mix(winch.ToArray()), 0.6f), 0.5f);
            // The bridge slams down: a huge timber crash, splinters and dust.
            Set(Sfx.DrawbridgeSlam, Finish(Room(Mix(
                Thud(0.9f, 70f, 1f),
                Tone(0.15f, S, 500f, 160f, 0.4f, noise: 0.6f, lowpass: 0.3f, attack: 0.001f, decay: 2.5f),
                Crackle(0.35f, 30),
                Delay(Tone(0.9f, S, 300f, 120f, 0.15f, noise: 1f, lowpass: 0.08f, attack: 0.05f, decay: 1.6f), 0.06f)), 0.35f), 0.9f), 0.3f);
            // Trojan Horse rolls out: the great wooden frame creaking forward, axles rumbling.
            Set(Sfx.TrojanHorseRoll, Finish(Mix(
                Thud(0.3f, 100f, 0.4f),
                Creak(1.1f, 60f, 85f, 0.35f),
                Tremolo(Tone(1.2f, S, 55f, 50f, 0.3f, noise: 0.4f, lowpass: 0.1f, attack: 0.15f, decay: 1f), 7f, 0.6f)), 0.6f), 0.5f);
            // Someone climbs in or out: the hatch's creak and a wooden knock.
            Set(Sfx.TrojanHorseBoard, Finish(Mix(
                Creak(0.18f, 110f, 160f, 0.3f),
                Delay(Tone(0.08f, S, 260f, 140f, 0.4f, noise: 0.2f, lowpass: 0.35f, attack: 0.001f, decay: 3f), 0.14f)), 0.45f), 0.1f);
            // It runs into something and parks: a heavy wooden knock and a long settle.
            Set(Sfx.TrojanHorseHalt, Finish(Mix(
                Thud(0.4f, 90f, 0.6f),
                Delay(Creak(0.5f, 75f, 55f, 0.25f), 0.05f)), 0.6f), 0.3f);
            // It breaks: splintering oak, the frame collapsing.
            Set(Sfx.TrojanHorseBreak, Finish(Room(Mix(
                Crackle(0.5f, 40),
                Thud(0.7f, 80f, 0.8f),
                Delay(Thud(0.4f, 110f, 0.4f), 0.18f),
                Delay(Creak(0.45f, 90f, 40f, 0.25f), 0.05f)), 0.3f), 0.8f), 0.3f);
            // Sally Forth: the hatches bang open and a war horn sounds.
            Set(Sfx.TrojanHorseSally, Finish(Room(Mix(
                Thud(0.3f, 120f, 0.5f),
                Delay(Thud(0.3f, 105f, 0.45f), 0.07f),
                Delay(Tone(0.8f, W, 146f, 155f, 0.3f, lowpass: 0.07f, attack: 0.06f, decay: 1f), 0.1f),
                Delay(Tone(0.8f, W, 220f, 233f, 0.18f, lowpass: 0.07f, attack: 0.06f, decay: 1f), 0.12f)), 0.3f), 0.75f), 0.3f);
            // An arrow from the slits: a short wooden twang and a hiss.
            Set(Sfx.TrojanHorseArrow, Takes(3, () => Finish(Mix(
                Tone(0.09f, T, R(300f, 340f), 220f, 0.25f, lowpass: 0.5f, attack: 0.001f, decay: 3f),
                Delay(Tone(0.1f, S, 2000f, 1200f, 0.08f, noise: 1f, lowpass: 0.7f, attack: 0.01f, decay: 2f), 0.01f)), 0.32f)), 0.05f);
            // Aegis Standard: the plant, a low brass chord and steel ringing out.
            Set(Sfx.AegisStandardPlant, Finish(Room(Mix(
                Plant(),
                Delay(Tone(1.1f, W, 98f, 98f, 0.25f, lowpass: 0.06f, attack: 0.08f, decay: 1.2f), 0.1f),
                Delay(Tone(1.1f, W, 147f, 147f, 0.18f, lowpass: 0.06f, attack: 0.08f, decay: 1.2f), 0.1f),
                Delay(Bell(0.9f, 660f, 0.1f), 0.05f)), 0.3f), 0.75f), 0.5f);

            // --- DPS ---
            // The Gauntlet flung: a whoosh with its mail rattling.
            Set(Sfx.GauntletThrow, Finish(Mix(
                Whoosh(0.2f, 400f, 1300f, 0.2f, 0.01f),
                Jingle(0.15f, 6, 2400f, 3800f, 0.05f)), 0.45f), 0.08f);
            // It strikes its mark: a leather-and-steel slap and a short, proud two-note call (the Challenge).
            Set(Sfx.GauntletSlap, Finish(Room(Mix(
                Tone(0.04f, S, 2500f, 800f, 0.35f, noise: 1f, lowpass: 0.85f, attack: 0.001f, decay: 3f),
                Tone(0.1f, S, 220f, 110f, 0.3f, lowpass: 0.3f, decay: 3f),
                Delay(Tone(0.12f, W, 523f, 523f, 0.14f, lowpass: 0.1f, attack: 0.01f, decay: 1f), 0.08f),
                Delay(Tone(0.3f, W, 784f, 784f, 0.14f, lowpass: 0.1f, attack: 0.01f, decay: 1.6f), 0.2f)), 0.2f), 0.6f), 0.1f);
            // The charge to it: running in armour, the air rising.
            Set(Sfx.GauntletCharge, Finish(Mix(
                Whoosh(0.35f, 200f, 800f, 0.22f, 0.08f),
                Tremolo(Tone(0.3f, S, 90f, 140f, 0.2f, noise: 0.3f, lowpass: 0.2f, attack: 0.03f, decay: 1f), 12f, 0.7f),
                Jingle(0.3f, 8, 2400f, 3600f, 0.04f)), 0.5f), 0.1f);
            // The shoulder lands: a deep body blow with a clank of plate.
            Set(Sfx.GauntletImpact, Finish(Mix(
                Thud(0.35f, 110f, 0.8f),
                Bell(0.35f, 700f, 0.12f),
                Tone(0.03f, Q, 1600f, 1200f, 0.1f, lowpass: 0.5f, decay: 3f)), 0.7f), 0.1f);
            // A Challenged enemy dies: the gauntlet flies home, a bright ding (the cooldown back).
            Set(Sfx.GauntletReturn, Finish(Mix(
                Whoosh(0.18f, 1200f, 500f, 0.12f, 0.01f),
                Delay(Shine(0.6f, new[] { 880f, 1320f }, 0.15f, 0.06f), 0.1f)), 0.5f), 0.1f);
            // Bladed Dive: a fast rush, steel scraping out of its sheath.
            Set(Sfx.BladedDiveRush, Finish(Mix(
                Whoosh(0.3f, 300f, 1500f, 0.25f, 0.02f),
                Tone(0.18f, S, 3000f, 5000f, 0.06f, noise: 0.7f, lowpass: 0.9f, attack: 0.01f, decay: 1.5f)), 0.5f), 0.1f);
            // Each of its four cuts: a short, high whip of steel.
            Set(Sfx.BladedDiveCut, Takes(3, () => Finish(Mix(
                Tone(0.08f, S, R(900f, 1100f), 2600f, 0.2f, noise: 0.8f, lowpass: 0.7f, attack: 0.005f, decay: 2.2f),
                Delay(Bell(0.12f, R(2800f, 3200f), 0.04f), 0.03f)), 0.36f)), 0.04f);
            // A kill resets it: a quick rising gold ding.
            Set(Sfx.BladedDiveReset, Finish(Shine(0.5f, new[] { 1046f, 1568f }, 0.2f, 0.05f), 0.45f), 0.15f);
            // Caltrop Run: the pouch torn open and iron spilling, the sprint's breath.
            Set(Sfx.CaltropScatter, Finish(Mix(
                Tone(0.06f, S, 1500f, 600f, 0.2f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Jingle(0.3f, 14, 1800f, 3400f, 0.07f),
                Whoosh(0.3f, 300f, 700f, 0.12f, 0.05f)), 0.5f), 0.1f);
            // Each caltrop hitting the floor: a small iron tink.
            Set(Sfx.CaltropDrop, Takes(4, () => Finish(Mix(
                Bell(0.1f, R(2200f, 3200f), 0.1f),
                Tone(0.015f, S, 2000f, 1000f, 0.08f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 3f)), 0.18f)), 0.08f);
            // Cannon Call: a far gun's dull boom, then the round whistling in until it lands (CcLandT).
            float land = Game.CcLandT, whistleAt = Game.CcFlareT;
            Set(Sfx.CannonCallFire, Finish(Mix(
                Tone(0.6f, S, 70f, 35f, 0.5f, noise: 0.35f, lowpass: 0.06f, attack: 0.004f, decay: 2.2f),
                Delay(Tone(0.4f, S, 200f, 90f, 0.1f, noise: 1f, lowpass: 0.05f, attack: 0.02f, decay: 1.5f), 0.08f),
                Delay(Fall(land - whistleAt, 1500f, 450f, 0.14f), whistleAt)), 0.6f), 0.3f);
            // The iron round slams in: a heavy thump, the ground cracking, dirt falling.
            Set(Sfx.CannonCallLand, Finish(Room(Mix(
                Thud(0.7f, 75f, 1f),
                Crackle(0.3f, 20),
                Tone(0.08f, S, 400f, 150f, 0.4f, noise: 0.5f, lowpass: 0.35f, attack: 0.001f, decay: 2.5f),
                Delay(Tone(0.7f, S, 350f, 150f, 0.14f, noise: 1f, lowpass: 0.08f, attack: 0.04f, decay: 1.6f), 0.05f)), 0.3f), 0.9f), 0.1f);
            // Three kills: the gun reloads (a ratchet) and a gold ding.
            var ratchet = new float[5][];
            for (int k = 0; k < 4; k++)
                ratchet[k] = Delay(Tone(0.025f, Q, 1300f, 1000f, 0.07f, lowpass: 0.4f, decay: 3f), 0.05f * k);
            ratchet[4] = Delay(Shine(0.5f, new[] { 988f, 1480f }, 0.16f, 0.05f), 0.2f);
            Set(Sfx.CannonCallReload, Finish(Mix(ratchet), 0.45f), 0.2f);
            // The Ballista dropped: its frame whistling down (BaFall).
            Set(Sfx.BallistaDrop, Finish(Mix(
                Fall(Game.BaFall, 1200f, 300f, 0.15f),
                Whoosh(Game.BaFall, 150f, 400f, 0.1f, Game.BaFall * 0.8f)), 0.4f), 0.2f);
            // It lands: a timber thump, the frame creaking as it settles.
            Set(Sfx.BallistaLand, Finish(Room(Mix(
                Thud(0.6f, 90f, 1f),
                Crackle(0.15f, 10),
                Delay(Creak(0.4f, 80f, 60f, 0.25f), 0.08f)), 0.25f), 0.85f), 0.2f);
            // A bolt loosed: the great bowstring's low thrum and the bolt tearing off.
            Set(Sfx.BallistaLoose, Finish(Mix(
                Tone(0.35f, T, 110f, 80f, 0.5f, lowpass: 0.4f, attack: 0.001f, decay: 2f),
                Tone(0.05f, S, 300f, 120f, 0.3f, noise: 0.4f, lowpass: 0.3f, attack: 0.001f, decay: 3f),
                Delay(Whoosh(0.3f, 1200f, 400f, 0.2f, 0.005f), 0.01f),
                Delay(Creak(0.25f, 130f, 100f, 0.15f), 0.05f)), 0.75f), 0.15f);
            // Climbing on or off: the seat creaks and the windlass clicks.
            Set(Sfx.BallistaMount, Finish(Mix(
                Creak(0.2f, 120f, 90f, 0.3f),
                Delay(Tone(0.02f, Q, 1500f, 1200f, 0.07f, lowpass: 0.4f, decay: 3f), 0.06f),
                Delay(Tone(0.02f, Q, 1450f, 1150f, 0.07f, lowpass: 0.4f, decay: 3f), 0.11f)), 0.4f), 0.1f);
            // It breaks up: the rope snapping, timbers cracking apart.
            Set(Sfx.BallistaBreak, Finish(Room(Mix(
                Tone(0.08f, T, 600f, 120f, 0.3f, lowpass: 0.6f, attack: 0.001f, decay: 2.5f),
                Delay(Crackle(0.45f, 34), 0.04f),
                Delay(Thud(0.5f, 95f, 0.6f), 0.1f)), 0.3f), 0.75f), 0.3f);
            // Excalibur. The draw: the lake welling up under the arm, then the blade ringing as you take it (ExcGrab).
            float grab = Game.ExcGrab;
            Set(Sfx.ExcaliburDraw, Finish(Room(Mix(
                Tone(grab + 0.3f, S, 1, 1, 0.45f, noise: 1f, lowpass: 0.09f, attack: 0.3f, decay: 1.2f),
                Drips(7, 0.1f, 0.09f, 0.1f),
                Delay(Choir(1.1f, new[] { 262f, 330f, 392f }, 0.07f, 0.2f), 0.2f),
                Delay(Shine(1.3f, new[] { 523f, 659f, 784f, 1046f }, 0.13f, 0.03f), grab)), 0.35f), 0.7f), 0.5f);
            // The lake flung out: a rushing sheet of water.
            Set(Sfx.ExcaliburFlood, Finish(Room(Mix(
                Tone(0.75f, S, 1, 1, 0.9f, noise: 1f, lowpass: 0.22f, attack: 0.03f, decay: 1.8f),
                Tone(0.4f, S, 150f, 60f, 0.5f, attack: 0.006f, decay: 2.2f),
                Drips(6, 0.25f, 0.06f, 0.14f)), 0.2f), 0.75f), 0.3f);
            // The Heave and the Spin: a broad, low sweep of heavy iron and the blade's ring.
            Set(Sfx.ExcaliburSwing, Takes(3, () => Finish(Mix(
                Tone(0.34f, S, R(300f, 360f), 1100f, 0.34f, noise: 0.85f, lowpass: 0.42f, attack: 0.05f, decay: 1.6f),
                Tone(0.3f, S, 110f, 70f, 0.25f, lowpass: 0.25f, attack: 0.04f, decay: 1.8f),
                Delay(Partials(0.5f, R(820f, 880f), 0.06f, new[] { 1f, 2.01f, 3.02f }, new[] { 1f, 0.5f, 0.25f }, new[] { 1f, 0.6f, 0.4f }, 0.004f), 0.08f)), 0.55f)), 0.1f);
            // Hauled up overhead: a strained rise, air drawn in towards the blow (ExcChopAt).
            Set(Sfx.ExcaliburRaise, Finish(Mix(
                Reverse(Tone(Game.ExcChopAt, S, 900f, 200f, 0.22f, noise: 0.9f, lowpass: 0.35f, decay: 1.8f)),
                Tone(0.45f, S, 80f, 130f, 0.2f, lowpass: 0.25f, attack: 0.1f, decay: 1.2f),
                Delay(Partials(0.6f, 640f, 0.05f, new[] { 1f, 2.01f, 3.02f }, new[] { 1f, 0.5f, 0.25f }, new[] { 1f, 0.6f, 0.4f }, 0.02f), 0.1f)), 0.5f), 0.2f);
            // The Chop: the floor split open, stone cracking on ahead, the blade shuddering in it.
            Set(Sfx.ExcaliburChop, Finish(Room(Mix(
                Thud(0.7f, 62f, 1f),
                Tone(0.14f, S, 1, 1, 0.6f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Delay(Crackle(0.55f, 40), 0.04f),
                Tone(0.8f, S, 1, 1, 0.5f, noise: 1f, lowpass: 0.06f, attack: 0.01f, decay: 1.8f),
                Tremolo(Partials(0.8f, 410f, 0.09f, new[] { 1f, 2.76f, 5.4f }, new[] { 1f, 0.5f, 0.25f }, new[] { 1f, 0.6f, 0.4f }, 0.002f), 24f, 0.6f)), 0.3f), 0.9f), 0.2f);
            // The Round Table called down: light swelling and a sung chord.
            Set(Sfx.ExcaliburTable, Finish(Room(Mix(
                Shine(1.6f, new[] { 523f, 784f, 1046f, 1318f, 1568f }, 0.1f, 0.04f),
                Choir(1.9f, new[] { 196f, 262f, 392f, 523f }, 0.11f, 0.2f)), 0.4f), 0.75f), 0.5f);
            // Each of the twelve landing: a short stab of steel into stone.
            Set(Sfx.ExcaliburLand, Takes(3, () => Finish(Mix(
                Thud(0.18f, 130f, 0.5f),
                Tone(0.05f, S, 1, 1, 0.35f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                Partials(0.45f, R(1240f, 1500f), 0.09f, new[] { 1f, 2.01f, 3.02f }, new[] { 1f, 0.5f, 0.25f }, new[] { 1f, 0.6f, 0.4f }, 0.002f)), 0.4f)), 0.03f);
            // Driven in, and the lake come to take it back: the blow, water welling up, the blade's last ring going under, the pool shut.
            Set(Sfx.ExcaliburTake, Finish(Room(Mix(
                Thud(0.55f, 80f, 0.8f),
                Partials(0.9f, 620f, 0.09f, new[] { 1f, 2.01f, 3.02f }, new[] { 1f, 0.5f, 0.25f }, new[] { 1f, 0.6f, 0.4f }, 0.002f),
                Delay(Tone(1.2f, S, 1, 1, 0.42f, noise: 1f, lowpass: 0.1f, attack: 0.2f, decay: 1.2f), 0.12f),
                Delay(Tone(0.7f, S, 784f, 392f, 0.07f, attack: 0.15f, decay: 1.6f), 0.8f),
                Delay(Tone(0.4f, S, 260f, 90f, 0.4f, attack: 0.004f, decay: 2.4f), 1.3f),
                Delay(Drips(5, 0f, 0.09f, 0.14f), 1.35f)), 0.3f), 0.8f), 0.5f);
            // War Standard: the plant, then war drums and a short horn.
            var drums = new float[5][];
            drums[0] = Plant();
            for (int k = 0; k < 3; k++)
                drums[1 + k] = Delay(Tone(0.25f, S, 110f, 55f, k == 2 ? 0.6f : 0.4f, noise: 0.2f, lowpass: 0.25f, attack: 0.002f, decay: 2.5f), 0.15f + 0.14f * k);
            drums[4] = Delay(Mix(Tone(0.6f, W, 196f, 208f, 0.22f, lowpass: 0.08f, attack: 0.05f, decay: 1.2f), Tone(0.6f, W, 294f, 311f, 0.14f, lowpass: 0.08f, attack: 0.05f, decay: 1.2f)), 0.43f);
            Set(Sfx.WarStandardPlant, Finish(Room(Mix(drums), 0.25f), 0.75f), 0.5f);

            // --- Healer ---
            // Lay on Hands: a warm swell, a major chord and a soft breath of light.
            Set(Sfx.LayOnHands, Finish(Room(Mix(
                Choir(0.9f, new[] { 349f, 440f, 523f }, 0.1f, 0.12f),
                Delay(Shine(0.8f, new[] { 1046f, 1318f, 1568f }, 0.07f, 0.04f), 0.08f),
                Reverse(Tone(0.25f, S, 300f, 900f, 0.08f, noise: 1f, lowpass: 0.3f, decay: 1.5f))), 0.3f), 0.55f), 0.15f);
            // Consecrate: the cross flying out (HolyTime), a sung fifth gliding with it.
            float holy = Game.HolyTime;
            Set(Sfx.ConsecrateCross, Finish(Room(Mix(
                Whoosh(holy * 0.7f, 900f, 300f, 0.16f, 0.04f),
                Tone(holy, S, 523f, 494f, 0.1f, attack: 0.03f, decay: 1.4f),
                Tone(holy, S, 784f, 740f, 0.07f, attack: 0.03f, decay: 1.4f),
                Tremolo(Tone(holy * 0.8f, S, 2100f, 1900f, 0.03f, attack: 0.05f, decay: 1.2f), 9f, 0.6f)), 0.3f), 0.55f), 0.2f);
            // Guardian's Oath: the vow (a quick bright chord) and the charge's rush.
            Set(Sfx.OathCharge, Finish(Mix(
                Shine(0.5f, new[] { 659f, 988f }, 0.12f, 0.03f),
                Whoosh(0.3f, 300f, 1100f, 0.22f, 0.03f),
                Jingle(0.2f, 6, 2400f, 3600f, 0.035f)), 0.55f), 0.1f);
            // The grab: a firm gauntleted catch and the haul back.
            Set(Sfx.OathGrab, Finish(Mix(
                Tone(0.08f, S, 180f, 100f, 0.4f, noise: 0.2f, lowpass: 0.3f, attack: 0.001f, decay: 3f),
                Bell(0.25f, 880f, 0.08f),
                Delay(Whoosh(0.3f, 900f, 300f, 0.15f, 0.04f), 0.04f)), 0.5f), 0.1f);
            // The Ward of Light planted: a deep warm chord and a ring of shimmer.
            Set(Sfx.OathWard, Finish(Room(Mix(
                Thud(0.3f, 100f, 0.35f),
                Choir(1.1f, new[] { 196f, 247f, 294f }, 0.1f, 0.05f),
                Tremolo(Shine(1f, new[] { 1175f, 1480f }, 0.06f, 0.05f), 7f, 0.5f)), 0.3f), 0.65f), 0.2f);
            // Sanctum Glass raised: panes of glass chiming up into place.
            Set(Sfx.SanctumGlassRaise, Finish(Room(Mix(
                Shine(0.9f, new[] { 1318f, 1568f, 1760f, 2093f, 2637f }, 0.09f, 0.045f),
                Reverse(Tone(0.3f, S, 2500f, 5000f, 0.05f, noise: 1f, lowpass: 0.6f, decay: 1.5f)),
                Choir(0.8f, new[] { 523f, 659f }, 0.04f, 0.1f)), 0.35f), 0.55f), 0.2f);
            // A shot turned to light in it: one small glass ping, a note of a pentatonic scale.
            var penta = new[] { 1318f, 1480f, 1760f, 1976f, 2217f, 2637f };
            Set(Sfx.SanctumGlassChime, Takes(6, () => Finish(Partials(0.3f, penta[rng.Next(penta.Length)], 0.2f,
                new[] { 1f, 2.76f, 5.4f }, new[] { 1f, 0.3f, 0.1f }, new[] { 1f, 0.5f, 0.3f }, 0.002f), 0.22f)), 0.05f);
            // It shatters (full, or time): stained glass breaking, the last chord falling away.
            var shards = new float[9][];
            for (int k = 0; k < 8; k++)
                shards[k] = Delay(Bell(0.25f, R(2500f, 5500f), 0.06f), R(0f, 0.25f));
            shards[8] = Mix(Crackle(0.35f, 40), Tone(0.15f, S, 5000f, 2000f, 0.2f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3f),
                Delay(Shine(0.8f, new[] { 1568f, 1318f, 1046f }, 0.07f, 0.08f), 0.05f));
            Set(Sfx.SanctumGlassShatter, Finish(Room(Mix(shards), 0.3f), 0.6f), 0.3f);
            // Hallowed Blade called: the sky opening, a swell rising to the sword's landing (0.6 s).
            Set(Sfx.HallowedBladeCall, Finish(Mix(
                Reverse(Tone(0.6f, S, 3000f, 800f, 0.12f, noise: 0.9f, lowpass: 0.5f, decay: 2f)),
                Reverse(Bell(0.6f, 784f, 0.1f)),
                Choir(0.6f, new[] { 392f, 523f, 659f }, 0.07f, 0.4f)), 0.55f), 0.3f);
            // The sword lands: a huge holy impact, the choir ringing on.
            Set(Sfx.HallowedBladeLand, Finish(Room(Mix(
                Thud(0.7f, 80f, 1f),
                Crackle(0.2f, 14),
                Bell(1.4f, 523f, 0.15f),
                Choir(1.6f, new[] { 262f, 330f, 392f, 523f }, 0.09f, 0.03f)), 0.4f), 0.9f), 0.3f);
            // Each pulse from the planted sword: a soft low hum swelling out with a chime.
            Set(Sfx.HallowedBladePulse, Finish(Mix(
                Tone(0.9f, S, 131f, 131f, 0.25f, attack: 0.1f, decay: 1.6f),
                Tone(0.9f, S, 196f, 196f, 0.15f, attack: 0.1f, decay: 1.6f),
                Delay(Shine(0.7f, new[] { 1046f, 1568f }, 0.06f, 0.04f), 0.05f)), 0.4f), 0.4f);
            // Chalice of Life: poured light and the gold cup set down (ChDropT).
            float drop = Game.ChDropT;
            Set(Sfx.ChaliceOfLifeCast, Finish(Room(Mix(
                Reverse(Tone(drop, S, 3000f, 1200f, 0.08f, noise: 0.9f, lowpass: 0.4f, decay: 1.5f)),
                Delay(Mix(Bell(0.9f, 1245f, 0.16f), Bell(0.9f, 1868f, 0.08f), Tone(0.05f, S, 300f, 150f, 0.2f, lowpass: 0.3f, decay: 3f)), drop),
                Delay(Choir(1.2f, new[] { 311f, 392f, 466f }, 0.07f, 0.1f), drop * 0.6f)), 0.3f), 0.6f), 0.3f);
            // A sip: a gulp and a bright rising run of chimes (full health, a shield).
            Set(Sfx.ChaliceSip, Finish(Mix(
                Tone(0.08f, S, 220f, 420f, 0.3f, lowpass: 0.4f, attack: 0.005f, decay: 2f),
                Delay(Tone(0.06f, S, 260f, 480f, 0.22f, lowpass: 0.4f, attack: 0.005f, decay: 2f), 0.09f),
                Delay(Shine(0.6f, new[] { 784f, 988f, 1175f, 1568f }, 0.09f, 0.05f), 0.12f)), 0.55f), 0.1f);
            // Holy Lance Rain called: the heavens open (a choir) and the first spears' whistles high above.
            Set(Sfx.HolyLanceRainCall, Finish(Room(Mix(
                Choir(1.6f, new[] { 294f, 370f, 440f, 587f }, 0.1f, 0.2f),
                Reverse(Tone(0.4f, S, 4000f, 1500f, 0.08f, noise: 1f, lowpass: 0.5f, decay: 1.5f)),
                Delay(Fall(0.35f, 2600f, 1500f, 0.05f), 0.4f),
                Delay(Fall(0.35f, 2400f, 1400f, 0.04f), 0.55f)), 0.4f), 0.65f), 0.5f);
            // Each spear landing: a short whistle in, a spear driving into stone, a small holy chime.
            Set(Sfx.HolyLanceLand, Takes(4, () => Finish(Mix(
                Fall(0.08f, R(2200f, 2600f), 1200f, 0.06f),
                Delay(Tone(0.1f, S, 260f, 110f, 0.35f, noise: 0.3f, lowpass: 0.35f, attack: 0.001f, decay: 3f), 0.07f),
                Delay(Tone(0.03f, S, 2500f, 900f, 0.1f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 3f), 0.07f),
                Delay(Bell(0.3f, R(1500f, 1700f), 0.04f), 0.08f)), 0.42f)), 0.09f);
            // Pilgrim's Standard: the plant and a peal of small bells.
            var peal = new float[5][];
            peal[0] = Plant();
            var bells = new[] { 1046f, 880f, 784f, 659f };
            for (int k = 0; k < 4; k++)
                peal[1 + k] = Delay(Bell(0.8f, bells[k], 0.1f), 0.1f + 0.11f * k);
            Set(Sfx.PilgrimsStandardPlant, Finish(Room(Mix(peal), 0.35f), 0.65f), 0.5f);
            // Any standard lifted: its cloth folding down, the pole pulled.
            Set(Sfx.StandardFold, Finish(Mix(
                Tremolo(Tone(0.4f, S, 800f, 400f, 0.14f, noise: 1f, lowpass: 0.3f, attack: 0.02f, decay: 1.6f), 16f, 0.8f),
                Delay(Tone(0.1f, S, 150f, 90f, 0.2f, lowpass: 0.3f, decay: 3f), 0.2f)), 0.4f), 0.2f);

            Jitter(0.12f, Sfx.BladedDiveCut, Sfx.CaltropDrop, Sfx.HolyLanceLand, Sfx.TrojanHorseArrow, Sfx.ExcaliburSwing, Sfx.ExcaliburLand);
            Jitter(0.03f, Sfx.SanctumGlassChime, Sfx.CavalryCharge, Sfx.DrawbridgeChains, Sfx.CannonCallFire);
        }
    }
}
