using System;

namespace Arena
{
    /// The Elementalist's ability and ultimate sounds (Docs/AbilitySounds.md): abilities that used only shared cues, borrowed
    /// another weapon's or ability's, or had none. All on the Effects volume. `Tools/SoundCheck/render.sh <name>` renders them.
    ///   Aeroaegis*       Cast: a funnel howling down, thunder where it lands, stones torn up; Whirl: its roar while it stands; Turn: a shot whipped back; Lift: drawn up, the stones falling
    ///   BlizzardCast     Blizzard: an icy howl gusting, a cold whistle and ice glitter in the wind
    ///   FlameWallCast    Flame Wall: the floor ripping open under the hand, a deep "whoomp" as the curtain is heaved up, and its roar settling
    ///   FlameWallFlare   a shot burnt up in it: a short hiss and flare
    ///   FlameWallScorch  an enemy coming through it: a burst of fire and a sizzle
    ///   IceArmorOn       Ice Armor: a breath of cold drawn in, ice creaking up, a crack and a glassy burst as it breaks out 0.34 s later
    ///   IceArmorStrike   icicles shot into whoever struck you: a snap, a quick rush, shards
    ///   IceArmorBurst    its end: a sharp ice crack, a cold blast sweeping out, shards tinkling, a low thump
    ///   HealRainCast     Healing Rain: a soft hiss of rain, drops patting, a gentle rising arpeggio
    ///   LumenWardCast    Lumen Ward: a radiant open fifth swelling in, a bright shimmer on top
    ///   MeteorGrow       Meteor called: a rumble that climbs for the 1.5 s it grows, stones ticking up to it
    ///   MeteorFull       Meteor full grown: a flare and a bell under it
    ///   MeteorDrop       Meteor let go of: a short falling roar (it lands 0.3 s later)
    ///   MeteorFall       the Colossus's Meteor Call: a burning roar screaming down over the warning
    ///   MeteorImpact     Meteor landing: a huge boom, rock debris raining, a fiery tail
    ///   TsunamiCast      Tsunami: a deep surge of water rising and breaking, foam and spray
    ///   TsunamiReturn    the mastered wave rolling back: a falling backwash, drops
    ///   FlashFireCast    Flash Fire: a breath of air drawn in (the 0.5 s kindle), then a roaring fireball whoosh and crackling
    ///   GlacialTombCast  Glacial Tomb: the world freezing: a deep boom, a giant crack, ice groaning, a cascade of shards, a cold chord
    ///   RodCast          Lightning Rod: static charging up with a rising buzz, then a roll of thunder
    ///   RodStrike        a bolt from the sky: a sharp crack, a snap and rolling thunder
    ///   RodSpark         its arcs: a short buzzing jump
    ///   RodAbsorb        a hit grounded into the rod: a low muffled thunk and a fizz
    ///   BoltCharge       Living Bolt's channel: a rising electric whine and crackle
    ///   BoltDash         a dash: a fast zip with a buzz
    ///   BoltDischarge    the end: a crack and an electric burst falling away
    ///   BubbleCast       Static Bubble: a bubble blooping up with a fizz of static
    ///   BubbleFeed       a shot eaten: a short rising gulp-zap
    ///   BubbleBurst      the full burst: a big pop and a thunderclap, fizzing after
    ///   BubbleFizzle     the smaller pop: a pop and a fizzle running down
    ///   WebCast          Conduit Web: a net of crackles spreading out over a rising hum, filament pings
    ///   WebPulse         each pulse through the web: a low buzzing throb
    ///   SanctumCast      Sanctum: a choir-like major chord swelling into a dome, a deep bell under it
    ///   SanctumChime     each healing pulse: a soft chime
    ///   SanctumFinale    the last, bigger pulse: a bell chord ringing out
    ///   EyeCast          Eye of Calm: a storm spinning up with thunder, a calm bell in its eye
    ///   EyeHum           the storm wall (every 1.1 s): wind gusting round with rain
    ///   EyeRelease       the final gust: a rush out and a bright bell
    ///   VortexCast       Vortex: air sucked in to the wind-up, a low rise
    ///   VortexHum        the swirl (every 1.1 s): a deep rotating roar
    ///   VortexRelease    the fling: a boom, a whoosh flung out, a flutter
    ///   ColossusRise     Stone Colossus rising: a boom, the ground grinding up, rocks falling off it
    ///   ColossusStomp    a stomp: a heavy thud and a little rubble
    ///   ColossusSlam     the slam: a massive crack-boom and rubble
    ///   ColossusCrumble  the end: a rockfall rumbling down
    ///   GustGateCast     Gust Gate: a ring of wind turning, a rising two-note whistle
    ///   GustGateBoost    a player boosted through its edge: a quick rising whoosh and a blip
    ///   GlovesGather     Rock Gloves gathering: stones grinding in, a low rise, lava hissing
    ///   GlovesJab        a jab landing: a short stone knock (three takes)
    ///   GlovesHaymaker   the Haymaker: a whoosh, a heavy crack-boom and rubble
    ///   GlovesCrumble    the gloves crumbling: a lighter rockfall and a hiss
    public partial class SoundBank
    {
        /// Electricity: a buzzing saw with noise in it, fluttering fast.
        float[] ElBuzz(float dur, float f0, float f1, float vol, float attack = 0.003f, float decay = 2f) =>
            Tremolo(Tone(dur, Osc.Saw, f0, f1, vol, noise: 0.35f, lowpass: 0.35f, attack: attack, decay: decay), 47f, 0.5f);

        /// Thunder or a deep roar: dark noise rolling.
        float[] ElRumble(float dur, float vol, float attack, float decay, float roll = 7f) =>
            Tremolo(Tone(dur, Osc.Sine, 1f, 1f, vol, noise: 1f, lowpass: 0.025f, attack: attack, decay: decay), roll, 0.45f);

        /// Rocks: `count` low knocks scattered over `dur`, fading as they go.
        float[] ElRocks(float dur, int count, float vol, float lo = 90f, float hi = 320f)
        {
            var layers = new float[count][];
            for (int k = 0; k < count; k++)
            {
                float at = dur * k / count + (float)rng.NextDouble() * dur / count;
                float f = lo + (float)rng.NextDouble() * (hi - lo);
                layers[k] = Delay(Tone(0.05f + 0.04f * (float)rng.NextDouble(), Osc.Sine, f, f * 0.6f, vol * (1f - 0.6f * k / count) * (0.6f + 0.4f * (float)rng.NextDouble()),
                    noise: 0.55f, lowpass: 0.3f, attack: 0.001f, decay: 3f), at);
            }
            return Mix(layers);
        }

        /// A sharp crack: a very short burst of bright noise.
        float[] ElCrack(float vol, float dur = 0.06f) => Tone(dur, Osc.Sine, 1f, 1f, vol, noise: 1f, attack: 0.0005f, decay: 6f);

        void BuildElementalistAbilities()
        {
            const Osc S = Osc.Sine, Tri = Osc.Triangle;

            // --- Elementalist abilities ---
            Set(Sfx.AeroaegisCast, Finish(Mix(  // (Game/AeroaegisFxLook.cs: the funnel lands 0.08 s in and is open by 0.3)
                Tremolo(Tone(1f, S, 1500f, 420f, 1.3f, noise: 1f, lowpass: 0.1f, attack: 0.03f, decay: 1.4f), 8f, 0.5f),  // the funnel howling down
                Delay(Tone(0.5f, S, 96f, 34f, 0.7f, attack: 0.003f, decay: 2.3f), 0.07f),                     // it lands
                Delay(ElRumble(1f, 1.1f, 0.03f, 1.4f, 9f), 0.07f),                                            // the thunder in it
                Delay(ElRocks(0.55f, 11, 0.3f), 0.1f),                                                        // the floor torn up
                Delay(Tone(0.5f, S, 880f, 1320f, 0.06f, noise: 0.2f, attack: 0.1f, decay: 1.5f), 0.16f)), 0.55f), 0.1f);  // a whistle round its eye
            Set(Sfx.AeroaegisWhirl, Takes(3, () => Finish(Mix(
                Tremolo(Tone(0.75f, S, 520f + (float)rng.NextDouble() * 120f, 620f, 0.9f, noise: 1f, lowpass: 0.07f, attack: 0.22f, decay: 0.8f), 5.5f, 0.45f),
                ElRumble(0.75f, 0.5f, 0.2f, 0.9f, 5.5f)), 0.16f)), 0.3f);
            Set(Sfx.AeroaegisTurn, Takes(3, () => Finish(Mix(
                Rush(0.2f, 700f, 3000f + (float)rng.NextDouble() * 700f, 0.55f, 0.03f),                        // whipped round
                Delay(ElCrack(0.5f, 0.05f), 0.05f),                                                           // the crack of it leaving
                Delay(Tone(0.12f, S, 210f, 90f, 0.3f, attack: 0.002f, decay: 2.5f), 0.05f)), 0.36f)), 0.05f);
            Set(Sfx.AeroaegisLift, Finish(Mix(
                Tremolo(Tone(0.95f, S, 420f, 2300f, 1f, noise: 1f, lowpass: 0.1f, attack: 0.25f, decay: 1.1f), 10f, 0.45f),  // drawn up into the sky
                Tone(0.35f, S, 60f, 130f, 0.3f, attack: 0.05f, decay: 2f),
                Delay(ElRocks(0.5f, 12, 0.45f), 0.38f)), 0.5f), 0.1f);                                         // the slabs coming down
            Set(Sfx.BlizzardCast, Finish(Mix(  // (Core/Blizzard.cs: the gust is BlizzardGust s in, and it blows for 4 s)
                Tone(0.44f, S, 300f, 1500f, 1.1f, noise: 1f, lowpass: 0.1f, attack: 0.38f, decay: 0.3f),       // the breath drawn in
                Delay(Tone(0.5f, S, 120f, 38f, 0.5f, attack: 0.004f, decay: 2.6f), 0.42f),                     // the gust's thump
                Delay(Rush(0.9f, 2600f, 500f, 0.8f, 0.02f), 0.42f),                                           // the wall let go
                Delay(Tremolo(Tone(4.1f, S, 900f, 420f, 2.2f, noise: 1f, lowpass: 0.09f, attack: 0.3f, decay: 0.9f), 1.7f, 0.5f), 0.45f),  // the howl
                Delay(Tremolo(Tone(3.6f, S, 760f, 540f, 0.07f, noise: 0.3f, attack: 0.5f, decay: 1f), 0.9f, 0.7f), 0.6f),  // the whistle in it
                Delay(Glass(3f, 24, 0.06f, 3500f, 8000f), 0.5f)), 0.5f), 0.1f);                               // ice on the wind
            Set(Sfx.FlameWallCast, Finish(Mix(  // (Core/FlameWall.cs: it tears from FlameTear s and comes up at FlameUp)
                Delay(Tone(0.26f, S, 60f, 130f, 0.5f, noise: 0.9f, lowpass: 0.12f, attack: 0.16f, decay: 1.2f), Game.FlameTear - 0.05f),  // the floor ripping
                Delay(ElRocks(0.24f, 9, 0.3f, 140f, 420f), Game.FlameTear), Delay(Crackle(0.26f, 9, 0.2f, 1500f, 4200f), Game.FlameTear),
                Delay(Tone(0.5f, S, 46f, 120f, 0.95f, noise: 0.45f, lowpass: 0.06f, attack: 0.012f, decay: 2.3f), Game.FlameUp - 0.02f),  // whoomp
                Delay(Rush(0.55f, 300f, 2200f, 0.4f, 0.05f), Game.FlameUp - 0.02f),                            // the curtain going up
                Delay(Tremolo(Tone(2.2f, S, 1f, 1f, 0.55f, noise: 1f, lowpass: 0.09f, attack: 0.08f, decay: 1.5f), 15f, 0.35f), Game.FlameUp),  // the roar
                Delay(Crackle(1.9f, 34, 0.15f, 1800f, 5200f), Game.FlameUp + 0.05f)), 0.6f), 0.1f);            // crackling
            Set(Sfx.FlameWallFlare, Takes(3, () => Finish(Mix(
                Rush(0.16f, 900f + (float)rng.NextDouble() * 300f, 3200f, 0.35f, 0.01f),                       // it flares
                Tone(0.12f, S, 190f, 90f, 0.25f, noise: 0.7f, lowpass: 0.2f, attack: 0.002f, decay: 2.5f)), 0.22f)), 0.1f);
            Set(Sfx.FlameWallScorch, Takes(3, () => Finish(Mix(
                Tone(0.22f, S, 80f + (float)rng.NextDouble() * 20f, 48f, 0.6f, noise: 0.6f, lowpass: 0.1f, attack: 0.004f, decay: 2.4f),  // caught
                Rush(0.32f, 700f, 2600f, 0.4f, 0.02f), Delay(Crackle(0.3f, 10, 0.2f, 2200f, 6000f), 0.05f)), 0.45f)), 0.1f);              // the sizzle
            Set(Sfx.IceArmorOn, Finish(Room(Mix(
                Tone(0.34f, S, 500f, 1900f, 0.5f, noise: 1f, lowpass: 0.12f, attack: 0.28f, decay: 0.3f),      // the breath drawn in
                Crackle(0.34f, 12, 0.14f, 1500f, 4200f),                                                       // ice creaking up
                Delay(ElCrack(0.8f, 0.05f), ArenaApp.IaBreak),                                                          // out of you
                Delay(Tone(0.35f, S, 150f, 55f, 0.5f, attack: 0.002f, decay: 2.5f), ArenaApp.IaBreak),
                Delay(Glass(0.5f, 14, 0.12f), ArenaApp.IaBreak + 0.03f),
                Delay(Chime(0.6f, 1480f, 0.07f), ArenaApp.IaBreak + 0.02f)), 0.2f), 0.55f), 0.1f);
            Set(Sfx.IceArmorStrike, Finish(Mix(
                ElCrack(0.6f, 0.03f),                                                                          // they snap off
                Delay(Rush(0.16f, 1400f, 4200f, 0.35f, 0.01f), 0.01f),                                         // and go
                Delay(Glass(0.35f, 9, 0.12f, 2600f, 6500f), 0.06f),                                            // into it
                Tone(0.16f, S, 190f, 80f, 0.35f, attack: 0.002f, decay: 2.5f)), 0.5f), 0.08f);
            Set(Sfx.IceArmorBurst, Finish(Room(Mix(
                ElCrack(0.9f, 0.05f),                                                                          // the crack
                Tone(0.45f, S, 130f, 45f, 0.6f, attack: 0.002f, decay: 2.5f),                                  // thump
                Delay(Rush(0.6f, 3200f, 600f, 0.4f, 0.01f), 0.02f),                                            // the blast out
                Delay(Glass(0.8f, 18, 0.13f), 0.05f),                                                          // shards
                Delay(Chime(0.7f, 1975.5f, 0.08f), 0.04f)), 0.2f), 0.6f), 0.1f);
            Set(Sfx.HealRainCast, Finish(Mix(
                Tone(1.3f, S, 1f, 1f, 0.12f, noise: 1f, lowpass: 0.35f, attack: 0.2f, decay: 1.5f),            // the rain's hiss
                Plips(1.2f, 18, 0.12f, 900f, 1700f),                                                           // drops
                Delay(Chime(0.8f, 523.3f, 0.16f), 0.05f), Delay(Chime(0.8f, 659.3f, 0.14f), 0.18f),            // a gentle arpeggio
                Delay(Chime(0.8f, 784f, 0.13f), 0.31f), Delay(Chime(0.9f, 1046.5f, 0.12f), 0.44f)), 0.45f), 0.15f);
            var lumenSwell = Mix(
                Tone(1.1f, S, 440f, 440f, 0.16f, attack: 0.35f, decay: 1.4f),
                Tone(1.1f, S, 659.3f, 659.3f, 0.12f, attack: 0.4f, decay: 1.4f),
                Tone(1.1f, Tri, 880f, 880f, 0.07f, lowpass: 0.4f, attack: 0.45f, decay: 1.4f));
            Set(Sfx.LumenWardCast, Finish(Mix(
                Tremolo(lumenSwell, 5f, 0.15f),                                                                 // the fifth opening
                Delay(Tremolo(Tone(0.8f, S, 2637f, 2637f, 0.05f, attack: 0.3f, decay: 1.5f), 11f, 0.7f), 0.2f), // shimmer
                Reverse(Chime(0.45f, 1760f, 0.1f))), 0.45f), 0.1f);                                            // light swelling in
            Set(Sfx.MeteorFall, Finish(Mix(
                Tone(0.9f, S, 1900f, 260f, 0.25f, noise: 0.3f, attack: 0.8f, decay: 0.15f),                    // the scream down
                Tone(0.9f, S, 1f, 1f, 0.5f, noise: 1f, lowpass: 0.12f, attack: 0.85f, decay: 0.1f),            // the burning roar
                Tremolo(Tone(0.9f, S, 90f, 60f, 0.25f, noise: 0.6f, lowpass: 0.04f, attack: 0.85f, decay: 0.1f), 13f, 0.4f)), 0.5f));
            Set(Sfx.MeteorGrow, Finish(Mix(
                Tremolo(Tone(1.7f, S, 38f, 74f, 0.7f, attack: 0.75f, decay: 0.5f), 9f, 0.35f),                 // its weight, climbing
                Tone(1.7f, S, 1f, 1f, 0.45f, noise: 1f, lowpass: 0.09f, attack: 0.8f, decay: 0.4f),            // the fire on it
                Delay(ElRocks(1.4f, 16, 0.16f), 0.15f)), 0.4f), 0.05f);                                        // loose stone going up
            Set(Sfx.MeteorFull, Finish(Mix(
                Rush(0.3f, 500f, 2400f, 0.3f, 0.06f),                                                          // the flare
                Tone(0.7f, S, 110f, 104f, 0.6f, attack: 0.004f, decay: 2f),                                    // a low bell
                Delay(Chime(0.6f, 659.3f, 0.12f), 0.02f)), 0.42f), 0.03f);
            Set(Sfx.MeteorDrop, Finish(Mix(
                Tone(0.4f, S, 1300f, 240f, 0.2f, noise: 0.3f, attack: 0.6f, decay: 0.3f),                      // the scream down
                Tone(0.4f, S, 1f, 1f, 0.6f, noise: 1f, lowpass: 0.14f, attack: 0.7f, decay: 0.25f)), 0.5f), 0.08f);  // the roar
            Set(Sfx.MeteorImpact, Finish(Room(Mix(
                ElCrack(0.8f, 0.08f),
                Tone(1.1f, S, 75f, 26f, 1f, attack: 0.002f, decay: 1.6f),                                      // the boom
                Tone(0.6f, S, 1f, 1f, 0.7f, noise: 1f, lowpass: 0.14f, attack: 0.002f, decay: 2.5f),          // the blast
                Delay(ElRocks(1.1f, 22, 0.4f), 0.08f),                                                         // debris raining
                Delay(Tremolo(Tone(1.3f, S, 1f, 1f, 0.2f, noise: 1f, lowpass: 0.08f, attack: 0.1f, decay: 1.6f), 15f, 0.35f), 0.15f)), 0.3f), 0.8f), 0.1f);
            Set(Sfx.TsunamiCast, Finish(Mix(
                Tremolo(Tone(1.7f, S, 1f, 1f, 0.7f, noise: 1f, lowpass: 0.035f, attack: 0.5f, decay: 1.2f), 2.5f, 0.35f),  // the surge
                Tone(1.5f, S, 50f, 85f, 0.4f, attack: 0.4f, decay: 1.5f),                                     // its weight
                Delay(Rush(1.1f, 900f, 2600f, 0.3f, 0.15f), 0.4f),                                             // the crest breaking
                Delay(Plips(1.0f, 14, 0.12f, 600f, 1400f), 0.6f)), 0.6f), 0.1f);                              // spray
            Set(Sfx.TsunamiReturn, Finish(Mix(
                Tone(1.3f, S, 1f, 1f, 0.5f, noise: 1f, lowpass: 0.06f, attack: 0.15f, decay: 1.4f),           // the backwash
                Rush(1.1f, 1500f, 350f, 0.3f, 0.1f),
                Delay(Plips(0.9f, 10, 0.1f, 500f, 1100f), 0.2f)), 0.42f), 0.1f);
            Set(Sfx.FlashFireCast, Finish(Room(Mix(
                Reverse(Rush(0.5f, 2200f, 500f, 0.35f, 0.01f)),                                                // the breath drawn in
                Delay(Tone(0.7f, S, 95f, 35f, 0.8f, attack: 0.004f, decay: 2f), 0.5f),                         // the whoomp
                Delay(Tone(1f, S, 1f, 1f, 0.65f, noise: 1f, lowpass: 0.2f, attack: 0.005f, decay: 1.5f), 0.5f), // the fireball
                Delay(Tremolo(Tone(0.9f, S, 1f, 1f, 0.3f, noise: 1f, lowpass: 0.08f, attack: 0.05f, decay: 1.2f), 19f, 0.4f), 0.6f),
                Delay(Crackle(0.8f, 18, 0.15f, 1800f, 5000f), 0.6f)), 0.2f), 0.75f), 0.1f);

            // --- Elementalist ultimates ---
            const float E = 329.6f, B = 493.9f, Gs = 415.3f;
            Set(Sfx.GlacialTombCast, Finish(Room(Mix(
                ElCrack(1f, 0.09f),
                Tone(1.4f, S, 70f, 24f, 1f, attack: 0.003f, decay: 1.5f),                                      // the boom
                Delay(Tone(1.4f, Osc.Saw, 62f, 48f, 0.25f, lowpass: 0.03f, attack: 0.2f, decay: 1.4f), 0.15f),  // ice groaning
                Delay(Crackle(1.2f, 30, 0.2f, 600f, 3200f), 0.05f),                                            // freezing over
                Delay(Glass(1.9f, 42, 0.13f), 0.25f),                                                          // the shard cascade
                Delay(Tone(2.2f, S, E * 2f, E * 2f, 0.07f, attack: 0.5f, decay: 1.5f), 0.3f),                  // a cold chord
                Delay(Tone(2.2f, S, Gs * 2f, Gs * 2f, 0.05f, attack: 0.55f, decay: 1.5f), 0.3f),
                Delay(Tone(2.2f, S, B * 2f, B * 2f, 0.06f, attack: 0.6f, decay: 1.5f), 0.3f)), 0.35f), 0.85f), 0.15f);
            Set(Sfx.RodCast, Finish(Mix(
                ElBuzz(0.7f, 70f, 260f, 0.35f, attack: 0.4f, decay: 0.6f),                                     // charging
                Crackle(0.7f, 24, 0.18f, 1500f, 6000f),
                Delay(ElCrack(0.4f), 0.68f),
                Delay(ElRumble(1.1f, 2.2f, 0.05f, 1.3f, 5f), 0.7f)), 0.6f), 0.15f);                            // thunder rolling
            Set(Sfx.RodStrike, Finish(Mix(
                ElCrack(0.5f, 0.05f),
                Tone(0.12f, S, 3200f, 180f, 0.35f, noise: 0.3f, attack: 0.001f, decay: 2f),                    // the snap
                Delay(ElRumble(0.8f, 2.6f, 0.02f, 1.6f, 9f), 0.02f)), 0.65f), 0.06f);                          // thunder
            Set(Sfx.RodSpark, Finish(Mix(
                ElBuzz(0.2f, 240f, 160f, 0.5f, decay: 2.5f),
                ElCrack(0.3f, 0.02f)), 0.35f), 0.05f);
            Set(Sfx.RodAbsorb, Finish(Mix(
                Tone(0.16f, S, 200f, 70f, 0.6f, attack: 0.002f, decay: 2.5f),                                  // the thunk
                Delay(Tone(0.12f, S, 1f, 1f, 0.2f, noise: 1f, lowpass: 0.5f, attack: 0.002f, decay: 3f), 0.02f)), 0.3f), 0.12f);
            Set(Sfx.BoltCharge, Finish(Mix(
                ElBuzz(0.55f, 180f, 1300f, 0.35f, attack: 0.3f, decay: 0.4f),                                  // the whine
                Tone(0.55f, S, 600f, 2600f, 0.12f, attack: 0.3f, decay: 0.5f),
                Crackle(0.5f, 16, 0.14f, 2500f, 7000f)), 0.45f), 0.1f);
            Set(Sfx.BoltDash, Finish(Mix(
                Tone(0.22f, S, 2800f, 350f, 0.35f, noise: 0.35f, attack: 0.002f, decay: 2f),                   // the zip
                ElBuzz(0.25f, 330f, 200f, 0.3f, decay: 2.5f),
                ElCrack(0.35f, 0.02f)), 0.34f), 0.05f);  // (seven a second with Fire held)
            Set(Sfx.BoltDischarge, Finish(Room(Mix(
                ElCrack(0.9f, 0.05f),
                ElBuzz(0.7f, 420f, 60f, 0.5f, decay: 2f),                                                      // the burst falling away
                Tone(0.5f, S, 110f, 40f, 0.6f, attack: 0.002f, decay: 2.2f),
                Delay(Crackle(0.6f, 14, 0.15f, 2000f, 6000f), 0.05f)), 0.2f), 0.6f), 0.1f);
            Set(Sfx.BubbleCast, Finish(Mix(
                Tremolo(Tone(0.45f, S, 180f, 620f, 0.45f, attack: 0.02f, decay: 1.5f), 14f, 0.25f),           // the bloop
                Delay(Tone(0.3f, S, 400f, 1100f, 0.18f, attack: 0.01f, decay: 2f), 0.12f),
                Delay(ElBuzz(0.5f, 140f, 140f, 0.12f, attack: 0.1f, decay: 1.5f), 0.15f),                      // static settling
                Delay(Crackle(0.5f, 12, 0.1f, 3000f, 7000f), 0.2f)), 0.45f), 0.1f);
            Set(Sfx.BubbleFeed, Finish(Mix(
                Tone(0.1f, S, 520f, 1250f, 0.5f, attack: 0.002f, decay: 2f),                                   // gulp
                ElCrack(0.15f, 0.02f)), 0.25f), 0.15f);
            Set(Sfx.BubbleBurst, Finish(Room(Mix(
                Tone(0.18f, S, 1100f, 90f, 0.7f, attack: 0.001f, decay: 2f),                                   // the pop
                ElCrack(0.9f, 0.06f),
                Delay(ElRumble(0.9f, 2.2f, 0.01f, 1.6f, 11f), 0.03f),                                          // thunderclap
                Delay(ElBuzz(0.6f, 300f, 90f, 0.3f, decay: 2f), 0.05f),
                Delay(Crackle(0.8f, 22, 0.15f, 2500f, 7000f), 0.1f)), 0.25f), 0.75f), 0.1f);                   // fizzing
            Set(Sfx.BubbleFizzle, Finish(Mix(
                Tone(0.12f, S, 900f, 200f, 0.6f, attack: 0.001f, decay: 2f),                                   // pop
                Delay(ElBuzz(0.4f, 200f, 70f, 0.25f, decay: 2f), 0.05f),
                Delay(Crackle(0.35f, 8, 0.1f, 2500f, 5000f), 0.05f)), 0.4f), 0.1f);
            Set(Sfx.WebCast, Finish(Mix(
                ElBuzz(0.9f, 95f, 150f, 0.25f, attack: 0.2f, decay: 1.2f),                                     // the rising hum
                Crackle(0.8f, 34, 0.18f, 1800f, 6500f),                                                        // the net spreading
                Delay(Chime(0.4f, 2349f, 0.06f), 0.15f), Delay(Chime(0.4f, 2794f, 0.05f), 0.3f),               // filament pings
                Delay(Chime(0.4f, 3136f, 0.05f), 0.45f)), 0.5f), 0.1f);
            Set(Sfx.WebPulse, Finish(Mix(
                Tremolo(Tone(0.32f, Osc.Square, 110f, 104f, 0.3f, lowpass: 0.12f, attack: 0.02f, decay: 2.2f), 28f, 0.6f),  // the throb
                ElCrack(0.12f, 0.015f)), 0.22f), 0.2f);
            const float D4 = 293.7f, A4 = 440f, D5 = 587.3f, Fs5 = 740f;
            var choir = Mix(
                Tone(1.6f, Tri, D4, D4, 0.12f, lowpass: 0.25f, attack: 0.4f, decay: 1.3f),
                Tone(1.6f, Tri, A4, A4, 0.1f, lowpass: 0.25f, attack: 0.45f, decay: 1.3f),
                Tone(1.6f, Tri, D5, D5, 0.08f, lowpass: 0.25f, attack: 0.5f, decay: 1.3f),
                Tone(1.6f, Tri, Fs5, Fs5, 0.07f, lowpass: 0.25f, attack: 0.55f, decay: 1.3f));
            Set(Sfx.SanctumCast, Finish(Room(Mix(
                Tremolo(choir, 5.5f, 0.12f),                                                                    // the chord
                Bell(1.6f, 146.8f, 0.25f),                                                                      // the deep bell
                Delay(Tremolo(Tone(1.1f, S, 2349f, 2349f, 0.03f, attack: 0.4f, decay: 1.5f), 9f, 0.6f), 0.3f)), 0.3f), 0.5f), 0.15f);
            Set(Sfx.SanctumChime, Finish(Mix(
                Chime(0.8f, 1174.7f, 0.3f),
                Tone(0.6f, S, D4, D4, 0.08f, attack: 0.05f, decay: 2f)), 0.25f), 0.3f);
            Set(Sfx.SanctumFinale, Finish(Room(Mix(
                Chime(1.4f, 587.3f, 0.25f), Delay(Chime(1.3f, 740f, 0.2f), 0.04f), Delay(Chime(1.3f, 880f, 0.2f), 0.08f),
                Delay(Chime(1.2f, 1174.7f, 0.15f), 0.12f),
                Bell(1.4f, 146.8f, 0.2f)), 0.3f), 0.45f), 0.3f);
            Set(Sfx.EyeCast, Finish(Mix(
                Tremolo(Rush(1.1f, 300f, 1400f, 0.55f, 0.4f), 4.5f, 0.5f),                                     // the storm spinning up
                ElRumble(1.2f, 0.5f, 0.3f, 1.2f, 4f),                                                          // thunder
                Delay(Bell(0.9f, 784f, 0.12f), 0.75f)), 0.5f), 0.15f);                                         // the calm eye
            Set(Sfx.EyeHum, Finish(Mix(
                Tremolo(Tone(1.1f, S, 1f, 1f, 0.5f, noise: 1f, lowpass: 0.06f, attack: 0.25f, decay: 0.8f), 1.8f, 0.5f),  // wind round the wall
                Tone(1.1f, S, 1f, 1f, 0.1f, noise: 1f, lowpass: 0.5f, attack: 0.25f, decay: 0.8f),           // rain hiss
                Plips(1f, 8, 0.07f, 1100f, 2000f)), 0.24f), 0.5f);
            Set(Sfx.EyeRelease, Finish(Room(Mix(
                Rush(0.9f, 2200f, 400f, 0.5f, 0.01f),                                                          // the gust out
                Tone(0.4f, S, 90f, 40f, 0.4f, attack: 0.004f, decay: 2f),
                Delay(Bell(1f, 1046.5f, 0.12f), 0.05f)), 0.2f), 0.55f), 0.1f);
            Set(Sfx.VortexCast, Finish(Mix(
                Reverse(Rush(0.45f, 2600f, 400f, 0.5f, 0.01f)),                                                // sucked in
                Tone(0.45f, S, 40f, 95f, 0.4f, attack: 0.3f, decay: 0.3f)), 0.5f), 0.1f);
            Set(Sfx.VortexHum, Finish(Mix(
                Tremolo(Tone(1.1f, S, 1f, 1f, 0.7f, noise: 1f, lowpass: 0.03f, attack: 0.25f, decay: 0.8f), 3f, 0.6f),  // the roar going round
                Tone(1.1f, Osc.Saw, 55f, 55f, 0.12f, lowpass: 0.03f, attack: 0.25f, decay: 0.8f)), 0.3f), 0.5f);
            Set(Sfx.VortexRelease, Finish(Room(Mix(
                Tone(0.7f, S, 85f, 30f, 0.8f, attack: 0.003f, decay: 1.8f),                                    // the boom
                Rush(1f, 600f, 2400f, 0.5f, 0.02f),                                                            // flung out
                Delay(Tremolo(Rush(0.8f, 2400f, 500f, 0.25f, 0.02f), 13f, 0.7f), 0.15f)), 0.2f), 0.7f), 0.1f); // flutter
            Set(Sfx.ColossusRise, Finish(Room(Mix(
                Tone(0.9f, S, 60f, 24f, 0.9f, attack: 0.003f, decay: 1.6f),                                    // the boom
                Tremolo(Tone(1.4f, S, 1f, 1f, 0.6f, noise: 1f, lowpass: 0.03f, attack: 0.15f, decay: 1.2f), 9f, 0.55f),  // grinding up
                Tone(1.3f, Osc.Saw, 42f, 34f, 0.15f, lowpass: 0.02f, attack: 0.1f, decay: 1.3f),
                Delay(ElRocks(1.2f, 20, 0.5f), 0.2f)), 0.3f), 0.85f), 0.1f);                                   // rocks falling off
            Set(Sfx.ColossusStomp, Finish(Mix(
                Tone(0.45f, S, 80f, 30f, 1f, attack: 0.003f, decay: 2.2f),                                     // the thud
                Tone(0.12f, S, 1f, 1f, 0.3f, noise: 1f, lowpass: 0.1f, attack: 0.002f, decay: 3f),
                Delay(ElRocks(0.35f, 5, 0.35f), 0.03f)), 0.6f), 0.1f);
            Set(Sfx.ColossusSlam, Finish(Room(Mix(
                ElCrack(0.8f, 0.07f),
                Tone(0.9f, S, 65f, 22f, 1f, attack: 0.002f, decay: 1.6f),                                      // the boom
                Tone(0.5f, S, 1f, 1f, 0.6f, noise: 1f, lowpass: 0.1f, attack: 0.002f, decay: 2.5f),
                Delay(ElRocks(0.8f, 16, 0.5f), 0.05f)), 0.3f), 0.8f), 0.1f);
            Set(Sfx.ColossusCrumble, Finish(Room(Mix(
                ElRumble(1.7f, 0.6f, 0.05f, 1.4f, 6f),                                                         // rumbling down
                ElRocks(1.6f, 34, 0.55f, 70f, 260f),                                                           // the rockfall
                Tone(0.6f, S, 70f, 30f, 0.5f, attack: 0.003f, decay: 2f)), 0.25f), 0.7f), 0.1f);
            Set(Sfx.GustGateCast, Finish(Mix(
                Tremolo(Rush(0.7f, 600f, 1400f, 0.5f, 0.08f), 9f, 0.5f),                                       // the ring turning
                Delay(Tone(0.25f, S, 784f, 784f, 0.08f, noise: 0.15f, attack: 0.03f, decay: 1.8f), 0.1f),      // two-note whistle
                Delay(Tone(0.35f, S, 1174.7f, 1174.7f, 0.08f, noise: 0.15f, attack: 0.03f, decay: 1.8f), 0.28f)), 0.45f), 0.1f);
            Set(Sfx.GustGateBoost, Finish(Mix(
                Rush(0.3f, 500f, 2600f, 0.5f, 0.03f),                                                          // whoosh
                Delay(Tone(0.12f, S, 1568f, 2093f, 0.1f, attack: 0.005f, decay: 2f), 0.08f)), 0.4f), 0.06f);   // blip
            Set(Sfx.GlovesGather, Finish(Mix(
                Reverse(ElRocks(0.6f, 14, 0.45f, 120f, 380f)),                                                  // stones grinding in
                Tone(0.65f, S, 45f, 110f, 0.5f, attack: 0.4f, decay: 0.5f),                                    // the low rise
                Tone(0.6f, S, 1f, 1f, 0.12f, noise: 1f, lowpass: 0.6f, attack: 0.3f, decay: 1f)), 0.6f), 0.1f); // lava hiss
            Set(Sfx.GlovesJab, Takes(3, () => Finish(Mix(
                Tone(0.1f, S, 170f + 30f * (float)rng.NextDouble(), 70f, 0.8f, attack: 0.002f, decay: 2.5f),  // the knock
                Tone(0.04f, S, 1f, 1f, 0.35f, noise: 1f, lowpass: 0.35f, attack: 0.001f, decay: 3f)), 0.4f)), 0.04f);
            Set(Sfx.GlovesHaymaker, Finish(Room(Mix(
                Rush(0.14f, 700f, 2000f, 0.35f, 0.04f),                                                        // the swing
                Delay(ElCrack(0.8f, 0.06f), 0.1f),
                Delay(Tone(0.7f, S, 90f, 28f, 1f, attack: 0.002f, decay: 2f), 0.1f),                          // the crack-boom
                Delay(ElRocks(0.6f, 12, 0.45f), 0.14f)), 0.2f), 0.75f), 0.1f);
            Set(Sfx.GlovesCrumble, Finish(Mix(
                ElRocks(1.1f, 22, 0.5f, 100f, 360f),                                                            // the fists falling apart
                Tone(1f, S, 1f, 1f, 0.12f, noise: 1f, lowpass: 0.6f, attack: 0.05f, decay: 1.6f),             // hissing out
                Tone(0.4f, S, 75f, 35f, 0.4f, attack: 0.003f, decay: 2f)), 0.55f), 0.1f);

            Jitter(0.06f, Sfx.AeroaegisCast, Sfx.AeroaegisLift, Sfx.BlizzardCast, Sfx.FlameWallCast, Sfx.IceArmorOn, Sfx.IceArmorStrike, Sfx.IceArmorBurst, Sfx.MeteorImpact, Sfx.TsunamiCast,
                Sfx.FlashFireCast, Sfx.RodCast, Sfx.BoltCharge, Sfx.BoltDischarge, Sfx.BubbleCast, Sfx.BubbleBurst, Sfx.WebCast,
                Sfx.EyeRelease, Sfx.VortexCast, Sfx.VortexRelease, Sfx.ColossusRise, Sfx.ColossusSlam, Sfx.GlovesGather, Sfx.GlovesHaymaker);
            Jitter(0.03f, Sfx.HealRainCast, Sfx.LumenWardCast, Sfx.GlacialTombCast, Sfx.SanctumCast, Sfx.SanctumChime, Sfx.SanctumFinale,
                Sfx.GustGateCast, Sfx.EyeCast);  // (tuned ones barely wander)
            Jitter(0.16f, Sfx.AeroaegisTurn, Sfx.AeroaegisWhirl, Sfx.RodStrike, Sfx.RodSpark, Sfx.RodAbsorb, Sfx.BoltDash, Sfx.BubbleFeed, Sfx.WebPulse, Sfx.ColossusStomp,
                Sfx.GlovesJab, Sfx.GustGateBoost);
        }
    }
}
