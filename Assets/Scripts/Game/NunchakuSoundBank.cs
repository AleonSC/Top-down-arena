using UnityEngine;

namespace Arena
{
    /// The Nunchaku's sounds: airy whooshes with a low hum under them, an electric crack where a stick snaps, a boom under the slams.
    /// Raised in Core/Nunchaku.cs and Knight.cs:
    ///   NunSnap, NunCoil, NunDrum, NunClap     the Storm's steps, sent at the press and timed so their cracks land with the hits.
    ///   NunSaw, NunGate, NunCross, NunLink     the Windmill's.
    ///   NunRotor, NunFall                      the stance change's moves.
    ///   NunHit                                 a stick landing on an enemy (once per swing that hits something).
    ///   NunGuard                               the wheels spinning up: into the Windmill without the Rotor.
    ///   NunSwat, NunVolley                     a wheel batting a shot back; all of them thrown out again.
    /// The steps and the wheels use the Weapons volume; NunHit, NunSwat and NunVolley the Effects volume.
    public partial class SoundBank
    {
        float[] NunWhoosh(float dur, float f0, float f1, float vol, float lp = 0.5f, float att = 0.03f) =>
            Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.85f, lowpass: lp, attack: att, decay: 1.6f);

        /// A hard knock: the stick's wood on a body or a shot.
        float[] NunTok(float f, float vol, float dur = 0.045f) =>
            Mix(Tone(dur, Osc.Triangle, f, f * 0.8f, vol, noise: 0.15f, lowpass: 0.6f, attack: 0.0008f, decay: 4f),
                Tone(0.012f, Osc.Sine, 4000f, 2500f, vol * 0.5f, noise: 1f, lowpass: 0.9f, attack: 0.0005f, decay: 3f));

        float[] NunCrack(float vol) =>
            Mix(Tone(0.02f, Osc.Sine, 5000f, 1800f, vol, noise: 1f, lowpass: 0.95f, attack: 0.0004f, decay: 3f),
                Tone(0.05f, Osc.Square, 1400f, 700f, vol * 0.35f, noise: 0.4f, lowpass: 0.7f, attack: 0.0004f, decay: 4f));

        float[] NunThump(float vol, float f0 = 120f, float f1 = 50f, float dur = 0.16f) =>
            Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.25f, lowpass: 0.25f, attack: 0.001f, decay: 2.5f);

        /// Spinning sticks: a whoosh beating `hz` times a second.
        float[] NunRotor(float dur, float hz, float f0, float f1, float vol) =>
            Tremolo(Tone(dur, Osc.Sine, f0, f1, vol, noise: 0.85f, lowpass: 0.45f, attack: dur * 0.5f, decay: 0.7f), hz, 0.75f);

        /// The crimson hum under a swing.
        float[] NunHum(float dur, float f, float vol) => Tremolo(Tone(dur, Osc.Saw, f, f, vol, lowpass: 0.15f, attack: 0.02f, decay: 1.2f), 30f, 0.4f);

        /// An electric crack: the stick snapping out.
        float[] NunZap(float vol) => Mix(NunCrack(vol), Tone(0.08f, Osc.Saw, 2400f, 600f, vol * 0.35f, noise: 0.3f, lowpass: 0.5f, attack: 0.0005f, decay: 3f));

        void BuildNunchaku()
        {
            // the Storm: each crack where NunchakuMotion.cs has its hit
            Set(Sfx.NunSnap, Finish(Mix(NunWhoosh(0.16f, 500f, 1600f, 0.2f, 0.55f, 0.02f), Delay(NunWhoosh(0.16f, 600f, 1900f, 0.18f, 0.55f, 0.02f), 0.15f), NunHum(0.3f, 220f, 0.05f),
                Delay(NunZap(0.33f), 0.15f), Delay(NunZap(0.38f), 0.29f)), 0.5f), 0.03f);
            Set(Sfx.NunCoil, Finish(Mix(NunWhoosh(0.16f, 300f, 700f, 0.12f), Delay(NunWhoosh(0.3f, 500f, 1700f, 0.28f, 0.55f, 0.06f), 0.16f), NunHum(0.45f, 196f, 0.06f), Delay(NunZap(0.24f), 0.3f),
                Delay(NunThump(0.3f, 130f, 55f, 0.18f), 0.3f)), 0.5f), 0.03f);
            var beats = new float[6][];
            for (int i = 0; i < 6; i++)
                beats[i] = Delay(Mix(NunTok(520f + 60f * (i % 2), 0.2f, 0.05f), NunThump(i == 5 ? 0.6f : 0.32f, i == 5 ? 110f : 150f, i == 5 ? 38f : 60f, i == 5 ? 0.3f : 0.1f), NunZap(i == 5 ? 0.3f : 0.1f)), 0.195f + 0.1f * i);
            Set(Sfx.NunDrum, Finish(Mix(NunRotor(0.7f, 10f, 350f, 900f, 0.14f), Mix(beats)), 0.55f), 0.03f);
            Set(Sfx.NunClap, Finish(Room(Mix(NunWhoosh(0.24f, 300f, 800f, 0.12f), Delay(NunWhoosh(0.16f, 700f, 2200f, 0.24f, 0.6f, 0.02f), 0.26f), Reverse(NunHum(0.4f, 110f, 0.08f)),
                Delay(Mix(NunZap(0.5f), Delay(NunZap(0.3f), 0.015f), NunThump(0.9f, 100f, 30f, 0.5f), Tone(0.5f, Osc.Sine, 3200f, 200f, 0.26f, noise: 1f, lowpass: 0.5f, attack: 0.001f, decay: 1.8f)), 0.405f)), 0.3f), 0.75f), 0.03f);
            // the Windmill
            Set(Sfx.NunSaw, Finish(Mix(NunRotor(0.5f, 26f, 500f, 1400f, 0.18f), Delay(Tremolo(Tone(0.28f, Osc.Saw, 900f, 1300f, 0.14f, noise: 0.6f, lowpass: 0.6f, attack: 0.02f, decay: 0.8f), 34f, 0.8f), 0.18f),
                Delay(NunZap(0.14f), 0.2f), Delay(NunZap(0.14f), 0.27f), Delay(NunZap(0.14f), 0.34f), Delay(NunZap(0.28f), 0.42f)), 0.5f), 0.03f);
            Set(Sfx.NunGate, Finish(Mix(NunRotor(0.2f, 24f, 400f, 1000f, 0.16f), Delay(NunTok(900f, 0.2f), 0.13f), Delay(Mix(NunWhoosh(0.3f, 1700f, 300f, 0.34f, 0.6f, 0.005f), NunThump(0.45f, 140f, 45f, 0.25f), NunZap(0.2f)), 0.23f)), 0.5f), 0.03f);
            Set(Sfx.NunCross, Finish(Mix(NunRotor(0.9f, 7f, 300f, 900f, 0.26f), Tone(0.9f, Osc.Sine, 400f, 700f, 0.12f, noise: 0.95f, lowpass: 0.35f, attack: 0.3f, decay: 0.8f),
                Delay(NunZap(0.12f), 0.28f), Delay(NunZap(0.12f), 0.5f), Delay(NunZap(0.16f), 0.72f)), 0.5f), 0.03f);
            Set(Sfx.NunLink, Finish(Room(Mix(Delay(NunTok(1500f, 0.14f), 0.1f), Delay(NunRotor(0.48f, 5f, 300f, 1200f, 0.26f), 0.12f), Reverse(NunHum(0.6f, 98f, 0.08f)),
                Delay(Mix(NunZap(0.45f), NunThump(0.95f, 85f, 28f, 0.6f), Tone(0.55f, Osc.Sine, 2300f, 130f, 0.26f, noise: 1f, lowpass: 0.45f, attack: 0.002f, decay: 1.7f), NunHum(0.5f, 73f, 0.1f)), 0.625f)), 0.3f), 0.75f), 0.03f);
            // the change of stance
            Set(Sfx.NunRotor, Finish(Mix(Delay(NunRotor(0.62f, 15f, 350f, 1100f, 0.26f), 0.08f), Delay(Mix(NunThump(0.6f, 110f, 38f, 0.3f), NunWhoosh(0.3f, 1500f, 300f, 0.22f, 0.5f, 0.005f), NunZap(0.16f)), 0.74f)), 0.55f), 0.03f);
            Set(Sfx.NunFall, Finish(Room(Mix(NunWhoosh(0.28f, 300f, 1100f, 0.16f), Delay(NunWhoosh(0.16f, 1800f, 500f, 0.24f, 0.6f, 0.02f), 0.4f), Reverse(NunHum(0.5f, 110f, 0.08f)),
                Delay(Mix(NunZap(0.42f), NunThump(0.95f, 95f, 30f, 0.55f), Tone(0.45f, Osc.Sine, 2500f, 150f, 0.24f, noise: 1f, lowpass: 0.45f, attack: 0.002f, decay: 1.8f)), 0.555f)), 0.3f), 0.75f), 0.03f);
            Set(Sfx.NunHit, Finish(Mix(NunTok(650f, 0.25f, 0.06f), NunThump(0.25f, 170f, 70f, 0.1f),
                Delay(Tone(0.12f, Osc.Sine, 3000f, 5000f, 0.04f, noise: 0.9f, lowpass: 0.8f, decay: 2f), 0.01f)), 0.45f), 0.03f);
            Set(Sfx.NunGuard, Finish(Mix(NunRotor(0.5f, 20f, 350f, 1000f, 0.2f), Reverse(NunHum(0.45f, 165f, 0.07f))), 0.45f), 0.03f);
            Set(Sfx.NunSwat, Finish(Mix(NunTok(1200f, 0.2f, 0.035f), NunZap(0.15f),
                Delay(Tone(0.16f, Osc.Sine, 1500f, 3500f, 0.08f, noise: 0.5f, lowpass: 0.7f, decay: 2f), 0.01f)), 0.4f), 0.03f);
            var bolts = new float[5][];
            for (int i = 0; i < 5; i++)
                bolts[i] = Delay(Mix(NunZap(0.16f), Tone(0.16f, Osc.Sine, 1700f + 180f * i, 3600f, 0.07f, noise: 0.5f, lowpass: 0.7f, decay: 2f)), 0.03f * i);
            Set(Sfx.NunVolley, Finish(Mix(NunWhoosh(0.24f, 700f, 2400f, 0.24f, 0.6f, 0.01f), Mix(bolts)), 0.5f), 0.03f);
            Jitter(0.05f, Sfx.NunSnap, Sfx.NunCoil, Sfx.NunDrum, Sfx.NunClap, Sfx.NunSaw, Sfx.NunGate, Sfx.NunCross, Sfx.NunLink, Sfx.NunRotor, Sfx.NunFall, Sfx.NunHit, Sfx.NunGuard, Sfx.NunSwat, Sfx.NunVolley);
        }
    }
}
