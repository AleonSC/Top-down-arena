namespace Arena
{
    /// The Embolus Spears' sounds (Core/EmbolusSpears.cs), all sent. EmbolusThrow: a Crosscast spear out. EmbolusRecall: torn back out of the floor, and caught. EmbolusSky: both
    /// hurled up. EmbolusRain: all of it coming down, each spear when it does (EmbolusMotion.RainAt). EmbolusBurst: and going off. EmbolusWheel: both swung round on their cords, the
    /// whole Pinwheel. EmbolusPierce: one going through somebody. EmbolusFuse, EmbolusHurl, EmbolusBlast: the Great one made, thrown, going off.
    /// All on the Weapons volume (the Categories() table in SoundBank.cs). WetSlap is SanguineSoundBank.cs's, WetTear and BoneKnock GoreSoundBank.cs's.
    public partial class SoundBank
    {
        void BuildEmbolus()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // A spear leaves: a heavy whoosh, a low push, a wet lick off the hand, and the floor it's in a moment later.
            Set(Sfx.EmbolusThrow, Takes(2, () => Finish(Mix(
                Tone(0.24f, S, SwRand(440f, 500f), 150f, 0.34f, noise: 1f, lowpass: 0.22f, attack: 0.02f, decay: 1.7f),
                Tone(0.1f, S, 124f, 60f, 0.4f, lowpass: 0.25f, decay: 2.5f),
                Delay(Mix(BoneKnock(0.7f), SwGain(WetSlap(0.6f), 0.8f)), EmbolusMotion.CrossFly)), 0.5f)), 0.07f);
            // Torn back: the floor lets go, a slurp swells in, and two wet catches.
            float home = EmbolusMotion.CrossHome[0] - EmbolusMotion.CrossPull;
            Set(Sfx.EmbolusRecall, Finish(Mix(
                SwGain(WetTear(0.12f), 0.9f), Reverse(Tone(home, S, 680f, 150f, 0.3f, noise: 0.7f, lowpass: 0.25f, decay: 1.5f)),
                Delay(WetSlap(0.5f), home), Delay(SwGain(WetSlap(0.5f), 0.8f), home + 0.03f)), 0.48f), 0.08f);
            // Both up: two whooshes climbing away.
            Set(Sfx.EmbolusSky, Finish(Mix(
                Tone(0.4f, S, 190f, 760f, 0.32f, noise: 1f, lowpass: 0.3f, attack: 0.02f, decay: 1.5f),
                Delay(Tone(0.4f, S, 210f, 840f, 0.26f, noise: 1f, lowpass: 0.3f, attack: 0.02f, decay: 1.5f), 0.03f),
                Tone(0.16f, S, 132f, 52f, 0.5f, noise: 0.3f, lowpass: 0.24f, decay: 2.2f), WetSlap(0.5f)), 0.5f), 0.06f);
            // The rain: a hiss down, and each of them into the floor.
            var rain = new System.Collections.Generic.List<float[]> { Hiss(0.5f, 2800f, 900f, 0.14f, 0.05f, 1.2f) };
            for (int i = 0; i < Game.EsRainSpears; i++)
            {
                float at = EmbolusMotion.RainAt(i, Game.EsRainSpears) - EmbolusMotion.RainLand;
                rain.Add(Delay(SwGain(Mix(BoneKnock(0.6f + 0.35f * ((i * 5) % 7) / 6f), SwGain(WetSlap(0.5f), 0.7f)), i % 3 == 0 ? 0.9f : 0.6f), at));
                if (i % 3 == 0)
                    rain.Add(Delay(Tone(0.16f, S, 130f, 46f, 0.34f, noise: 0.3f, lowpass: 0.24f, attack: 0.002f, decay: 2.2f), at));
            }
            Set(Sfx.EmbolusRain, Finish(Room(Mix(rain.ToArray()), 0.1f), 0.58f), 0.05f);
            // ... and all of it off at once: a wet blast, glassy splinters, blood coming back down.
            Set(Sfx.EmbolusBurst, Finish(Room(Mix(
                Tone(0.4f, S, 118f, 34f, 0.62f, noise: 0.35f, lowpass: 0.22f, attack: 0.001f, decay: 1.9f), WetSlap(1f), Hiss(0.5f, 320f, 2800f, 0.36f, 0.003f, 1.7f),
                Delay(BoneKnock(1.5f), 0.01f), Delay(BoneKnock(1.9f), 0.035f), Delay(BoneKnock(1.7f), 0.06f), Delay(Plips(0.6f, 14, 0.07f, 260f, 820f), 0.16f)), 0.16f), 0.66f), 0.05f);
            // The wheel: a whirl, a beat each time one comes round, and both caught.
            float round = EmbolusMotion.WheelCatch - EmbolusMotion.WheelLeave;
            Set(Sfx.EmbolusWheel, Finish(Mix(
                Tremolo(Tone(round, S, 240f, 380f, 0.34f, noise: 1f, lowpass: 0.24f, attack: 0.16f, decay: 0.7f), 6f, 0.75f),
                Tremolo(Tone(round, T, 92f, 130f, 0.2f, noise: 0.4f, lowpass: 0.2f, attack: 0.1f, decay: 0.8f), 6f, 0.6f),
                Delay(WetSlap(0.5f), round), Delay(SwGain(WetSlap(0.5f), 0.8f), round + 0.03f)), 0.46f), 0.05f);
            // Through somebody: a short, sharp, wet stab.
            Set(Sfx.EmbolusPierce, Takes(3, () => Finish(Mix(
                Tone(0.04f, S, SwRand(1300f, 1700f), 380f, 0.3f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f), WetSlap(0.6f),
                Tone(0.12f, S, 150f, 58f, 0.4f, noise: 0.3f, lowpass: 0.25f, attack: 0.001f, decay: 2.4f)), 0.44f)), 0.08f);
            // The Great one made: the two slap together, blood drawn in gulping and climbing, a heart going under it.
            float made = EmbolusMotion.GreatMade, go = EmbolusMotion.GreatHurl;
            Set(Sfx.EmbolusFuse, Finish(Mix(
                Delay(WetSlap(0.8f), made), Delay(BoneKnock(0.5f), made),
                Delay(Tremolo(Tone(go - made, S, 84f, 210f, 0.42f, noise: 0.35f, lowpass: 0.18f, attack: 0.3f, decay: 0.7f), 15f, 0.7f), made),
                Delay(Hiss(go - made, 300f, 2300f, 0.16f, (go - made) * 0.8f, 0.9f), made),
                Delay(Tone(0.12f, S, 96f, 52f, 0.5f, attack: 0.003f, decay: 2.6f), 0.56f), Delay(Tone(0.12f, S, 104f, 54f, 0.6f, attack: 0.003f, decay: 2.6f), 0.74f)), 0.5f), 0.04f);
            // Hurled: a great whoosh, and its point in them, grinding on.
            float hit = EmbolusMotion.GreatHit - go;
            Set(Sfx.EmbolusHurl, Finish(Room(Mix(
                Tone(0.34f, S, 380f, 96f, 0.5f, noise: 1f, lowpass: 0.24f, attack: 0.01f, decay: 1.5f), Delay(WetSlap(1f), hit),
                Delay(Tone(0.3f, S, 126f, 38f, 0.6f, noise: 0.3f, lowpass: 0.22f, attack: 0.001f, decay: 2f), hit), Delay(SwGain(WetTear(0.2f), 0.8f), hit + 0.02f)), 0.1f), 0.62f), 0.05f);
            // It goes off: the deepest of them, the floor giving, spikes cracking up through it, blood raining back.
            Set(Sfx.EmbolusBlast, Finish(Room(Mix(
                Tone(0.55f, S, 104f, 27f, 0.74f, noise: 0.32f, lowpass: 0.2f, attack: 0.001f, decay: 1.8f), Tone(0.06f, S, 560f, 130f, 0.34f, noise: 1f, lowpass: 0.55f, attack: 0.001f, decay: 2.8f),
                WetSlap(1f), Hiss(0.65f, 260f, 2700f, 0.42f, 0.003f, 1.7f), Delay(BoneKnock(0.62f), 0.02f), Delay(BoneKnock(0.8f), 0.045f), Delay(BoneKnock(0.7f), 0.07f), Delay(BoneKnock(0.95f), 0.1f),
                Delay(Plips(0.8f, 18, 0.07f, 240f, 800f), 0.22f)), 0.2f), 0.76f), 0.04f);
        }
    }
}
