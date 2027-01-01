namespace Arena
{
    /// The Bo Staff's sounds: hollow wood. River is light and wet: quick whups, knocks at either end, water going round. Mountain is the same
    /// wood with all its weight behind it: low air, deep knocks, the floor. Each step is one sound sent at the press (Core/BoStaff.cs) and
    /// built from BoMotion's own timings, so every whup lands as the staff does:
    ///   BoTap, BoReap, BoMill, BoPool        River's steps (the Whirlpool: the turns overhead drawing in, then the last one round).
    ///   BoRam, BoSweep, BoFalls, BoPillar    Mountain's steps (the Heaven Pillar: it hums as it grows, then it falls).
    ///   BoKick, BoGate                       the stance changes' own moves.
    ///   BoHit                                the staff striking an enemy.
    ///   BoToRiver, BoToMountain              a switch with no move: the hands sliding on the wood, and its end set down.
    /// The steps and the switch use the Weapons volume; BoHit the Effects volume.
    public partial class SoundBank
    {
        /// The staff's whup: short air with the hollow of the wood in it.
        float[] BoWhup(float dur, float lo, float hi, float vol) =>
            Mix(MwWhoosh(dur, lo, hi, vol, 0.45f, attack: dur * 0.35f, decay: 1.7f), Tone(dur * 0.9f, Osc.Triangle, lo * 0.55f, lo * 0.42f, vol * 0.3f, lowpass: 0.35f, attack: dur * 0.3f, decay: 2f));

        /// Its end on something hard: a deep knock, with the wood ringing after.
        float[] BoKnock(float f, float vol) =>
            Mix(MwWood(f, vol), Tone(0.16f, Osc.Triangle, f * 0.5f, f * 0.46f, vol * 0.5f, lowpass: 0.35f, attack: 0.001f, decay: 3.4f));

        /// Water going round.
        float[] BoWater(float dur, float vol, float beat) =>
            Tremolo(Tone(dur, Osc.Sine, 700f, 1100f, vol, noise: 0.95f, lowpass: 0.3f, attack: dur * 0.25f, decay: 1.1f), beat, 0.6f);

        void BuildBoStaff()
        {
            var rv = BoMotion.River;
            var mt = BoMotion.Mountain;
            {
                BoMotion.Hit a = rv[0].Hits[0], b = rv[0].Hits[1];
                Set(Sfx.BoTap, Finish(Mix(Delay(BoWhup(0.14f, 460f, 950f, 0.28f), When(a.T0 - 0.05f)), Delay(BoKnock(760f, 0.14f), a.T1 - 0.02f),
                    Delay(BoWhup(0.14f, 520f, 1080f, 0.3f), When(b.T0 - 0.05f)), Delay(BoKnock(900f, 0.15f), b.T1 - 0.02f)), 0.42f), 0.03f);
            }
            {
                var a = rv[1].Hits[0];  // the low staff brushing round the floor
                Set(Sfx.BoReap, Finish(Mix(NodFoot(0.16f), Delay(BoWhup(a.T1 - a.T0 + 0.14f, 300f, 820f, 0.3f), When(a.T0 - 0.07f)),
                    Delay(Tone(a.T1 - a.T0 + 0.1f, Osc.Sine, 2200f, 3200f, 0.12f, noise: 0.9f, lowpass: 0.6f, attack: 0.05f, decay: 1.4f), a.T0)), 0.45f), 0.03f);
            }
            {
                var w = rv[2].Bats;  // four turns, and water off it
                var all = Mix(Tremolo(MwWhoosh(w[1] - w[0], 380f, 620f, 0.26f, 0.42f, attack: 0.1f, decay: 1.1f), 14f, 0.75f), BoWater(w[1] - w[0] + 0.1f, 0.18f, 7f));
                foreach (var h in rv[2].Hits)
                    all = Mix(all, Delay(MwWood(820f, 0.07f), h.T0 - w[0]));
                Set(Sfx.BoMill, Finish(Delay(all, w[0]), 0.44f), 0.04f);
            }
            {
                float[] pull = rv[3].Pull;
                var a = rv[3].Hits[0];
                float turns = pull[1] - 0.08f;
                Set(Sfx.BoPool, Finish(Room(Mix(Delay(Tremolo(MwWhoosh(turns, 260f, 780f, 0.26f, 0.4f, attack: turns * 0.7f, decay: 1f), 9f, 0.7f), 0.08f), Delay(BoWater(turns + 0.1f, 0.2f, 5f), 0.1f),
                    Delay(BoWhup(a.T1 - a.T0 + 0.2f, 240f, 900f, 0.42f), When(a.T0 - 0.09f)), Delay(MwThump(0.3f, 130f, 48f, 0.4f), a.T0 + 0.05f),
                    Delay(Tone(0.5f, Osc.Sine, 1400f, 420f, 0.22f, noise: 0.95f, lowpass: 0.35f, attack: 0.02f, decay: 1.6f), a.T0 + 0.06f)), 0.25f), 0.56f), 0.03f);
            }
            {
                var a = mt[0].Hits[0];
                Set(Sfx.BoRam, Finish(Mix(Delay(MwWhoosh(0.12f, 320f, 1100f, 0.3f, 0.45f, attack: 0.05f, decay: 2f), When(a.T0 - 0.08f)), Delay(NodFoot(0.2f), When(a.T0 - 0.02f)),
                    Delay(Mix(BoKnock(300f, 0.34f), MwThump(0.2f, 150f, 55f, 0.45f)), a.T0)), 0.54f), 0.03f);
            }
            {
                var a = mt[1].Hits[0];
                Set(Sfx.BoSweep, Finish(Room(Mix(Delay(BoWhup(a.T1 - a.T0 + 0.2f, 190f, 640f, 0.42f), When(a.T0 - 0.09f)),
                    Delay(Tone(a.T1 - a.T0 + 0.14f, Osc.Sine, 90f, 66f, 0.28f, lowpass: 0.25f, attack: 0.1f, decay: 1.5f), When(a.T0 - 0.05f)), Delay(NodFoot(0.18f), a.T1)), 0.15f), 0.52f), 0.03f);
            }
            {
                float a = mt[2].Hits[0].T0, b = mt[2].Hits[1].T0;
                Set(Sfx.BoFalls, Finish(Room(Mix(Delay(MwWhoosh(0.14f, 300f, 900f, 0.26f, 0.4f, attack: 0.06f, decay: 2f), When(a - 0.1f)),
                    Delay(Mix(BoKnock(250f, 0.3f), MwThump(0.24f, 130f, 48f, 0.45f)), a), Delay(BoWhup(0.3f, 220f, 760f, 0.32f), When(b - 0.24f)),
                    Delay(Mix(BoKnock(205f, 0.36f), MwThump(0.4f, 110f, 36f, 0.65f), Crackle(0.2f, 9)), b)), 0.25f), 0.64f), 0.03f);
            }
            {
                float a = mt[3].Hits[0].T0;
                Set(Sfx.BoPillar, Finish(Room(Mix(Delay(BoKnock(260f, 0.24f), 0.16f), Delay(Tone(0.5f, Osc.Triangle, 82f, 196f, 0.2f, lowpass: 0.3f, attack: 0.25f, decay: 1f), 0.18f),
                    Delay(Tone(0.5f, Osc.Sine, 392f, 784f, 0.08f, lowpass: 0.6f, attack: 0.3f, decay: 1f), 0.18f), Delay(MwWhoosh(0.24f, 160f, 620f, 0.34f, 0.35f, attack: 0.16f, decay: 1.5f), When(a - 0.18f)),
                    Delay(NodBoom(0.85f), a), Delay(Crackle(0.5f, 20), a + 0.05f)), 0.35f), 0.8f), 0.03f);
            }
            {
                var s = BoMotion.Change[1];
                var a = s.Hits[0];
                Set(Sfx.BoKick, Finish(Mix(Delay(BoKnock(240f, 0.28f), 0.10f), Delay(Tremolo(BoWhup(a.T1 - a.T0, 260f, 820f, 0.38f), 5f, 0.35f), a.T0),
                    Delay(Tone(0.3f, Osc.Saw, 120f, 190f, 0.06f, noise: 0.3f, lowpass: 0.2f, attack: 0.1f, decay: 1.4f), a.T0 + 0.08f), Delay(NodFoot(0.24f), a.T1 + 0.05f)), 0.52f), 0.03f);
            }
            {
                var s = BoMotion.Change[0];
                float a = s.Plow[0], b = s.Plow[1];
                Set(Sfx.BoGate, Finish(Room(Mix(Delay(NodFoot(0.2f), When(a - 0.06f)), Delay(Mix(BoKnock(330f, 0.26f), MwThump(0.2f, 150f, 60f, 0.4f)), s.Hits[0].T0),
                    Delay(Tone(b - a + 0.34f, Osc.Sine, 420f, 1000f, 0.34f, noise: 0.95f, lowpass: 0.28f, attack: 0.12f, decay: 1.3f), a), Delay(MwThump(0.22f, 130f, 50f, 0.34f), s.Hits[1].T0)), 0.2f), 0.56f), 0.03f);
            }
            Set(Sfx.BoHit, Takes(2, () => Finish(Mix(BoKnock(520f, 0.3f), MwThump(0.12f, 180f, 80f, 0.35f), Tone(0.03f, Osc.Sine, 2400f, 1200f, 0.16f, noise: 0.9f, lowpass: 0.5f, attack: 0.001f, decay: 3f)), 0.44f)), 0.04f);
            Set(Sfx.BoToRiver, Finish(Mix(Tone(0.14f, Osc.Sine, 900f, 1700f, 0.16f, noise: 0.9f, lowpass: 0.4f, attack: 0.03f, decay: 1.6f), Delay(MwWood(820f, 0.16f), 0.13f), Delay(MwWood(980f, 0.1f), 0.19f)), 0.38f), 0.03f);
            Set(Sfx.BoToMountain, Finish(Mix(Tone(0.16f, Osc.Sine, 1300f, 600f, 0.16f, noise: 0.9f, lowpass: 0.35f, attack: 0.03f, decay: 1.6f), Delay(BoKnock(260f, 0.26f), 0.16f)), 0.42f), 0.03f);
            Jitter(0.05f, Sfx.BoTap, Sfx.BoReap, Sfx.BoMill, Sfx.BoPool, Sfx.BoRam, Sfx.BoSweep, Sfx.BoFalls, Sfx.BoPillar, Sfx.BoKick, Sfx.BoGate, Sfx.BoHit, Sfx.BoToRiver, Sfx.BoToMountain);
        }
    }
}
