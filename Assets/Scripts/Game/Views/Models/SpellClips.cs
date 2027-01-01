using System.Collections.Generic;

namespace Arena
{
    /// The Elementalist's casting moves as poses in time (SpellMoves.cs plays them; the audit they come from: Docs/SpellMoves3D.md). A line a move,
    /// in the Katana's channels (KtNames, KatanaMoves.cs), some of them read another way:
    ///   h l   the hands: x ahead, y to its right, z up        b   the way a rod points: round, up (left out: up as the hand goes up)
    ///   B     how the right palm and the left are turned: 0 up, 1 pushing along the arm, 2 down, 3 to each other, -1 a fist
    ///   g     the head tipped up                              e E how much its element shines in the right hand and the left
    ///   n w s c u, y p r, R L   the body, as they are there: chest forward, turned right, leaning right, hips down, off the floor; all of it; the feet
    /// and for a move whose two sides match: H both hands (y the right one's), F both palms, Q both lights.
    public partial class ArenaApp
    {
        enum CmEl : byte { Fire, Water, Ice, Wind, Stone, Spark, Light }

        sealed class CmSpell
        {
            public readonly CmEl El;
            readonly string line;
            KtClip clip, other;
            public CmSpell(CmEl el, string s) { El = el; line = s; }
            public KtClip Clip => clip ?? (clip = new KtClip(CmBoth(line)));
            /// The same with its left and its right swapped.
            public KtClip Other => other ?? (other = CmMirror(Clip));
        }

        // --- The abilities ------------------------------------------------------------------------------------------------------

        static readonly Dictionary<AbilityId, CmSpell> CmCasts = new Dictionary<AbilityId, CmSpell>
        {
            // a spin on the spot, both arms winding the wind up from the hips to the sky
            [AbilityId.Aeroaegis] = new CmSpell(CmEl.Wind, "h 0 10 10 18,.1 16 4 15,.28 10 22 32,.46 4 18 52,.72 4 18 52|l 0 10 -10 18,.1 -4 -20 18,.28 -2 -24 32,.46 4 -19 48,.72 6 -19 44|F 0 3,.3 1,.5 0"
                + "|y 0 0,.09 -24,.5 360|c 0 3,.1 7,.5 -1,.72 1|n 0 8,.1 16,.5 -8|g .1 -6,.46 18,.72 14|u .16 0,.36 4,.56 0|Q 0 .2,.08 1,.55 1,.78 0"),
            // up on its toes, then both palms down on the floor
            [AbilityId.FrostNova] = new CmSpell(CmEl.Ice, "H 0 10 14 38,.04 8 15 50,.11 20 10 6,.45 20 10 6|F 0 0,.05 1,.11 2|c 0 0,.04 -1.5,.11 9.5,.45 8.5|n 0 -2,.04 -12,.11 40,.45 34|g .04 14,.13 -8"
                + "|R .05 5 7,.11 9 9|L .05 -4 -6,.11 -8 -8|Q 0 .3,.035 1,.36 1,.58 0"),
            // the wall drawn along the floor with the left hand, then pulled up out of it
            [AbilityId.FlameWall] = new CmSpell(CmEl.Fire, "l 0 14 -18 18,.07 8 -25 15,.24 23 0 18,.4 13 0 47,.62 12 -2 47|h 0 8 14 22,.07 12 12 24,.24 -6 22 21,.62 0 20 24|B 0 0 2,.1 0 2,.26 0 1,.38 0 0"
                + "|w 0 -20,.07 -40,.24 26,.4 14,.62 8|n 0 8,.24 24,.42 -6|c 0 3,.2 8,.42 0|g .24 -6,.42 14|s .07 -5,.24 6,.42 0|R .1 -6 8|L .1 9 -7|E 0 .3,.05 1,.46 1,.7 0"),
            // scooped up off the floor and poured out to both sides
            [AbilityId.Flood] = new CmSpell(CmEl.Water, "H 0 12 6 22,.05 15 5 9,.1 17 8 24,.2 9 29 19,.55 6 30 20|F 0 0,.09 0,.18 2|c 0 2,.05 10,.1 4,.23 7,.55 4|n 0 10,.05 34,.1 10,.23 16,.55 6|g .05 -10,.12 6"
                + "|R .05 6 8|L .05 -6 -8|Q 0 .4,.03 1,.33 1,.6 0"),
            // an offering lifted to the sky, the palms turned over to let it rain
            [AbilityId.HealingRain] = new CmSpell(CmEl.Light, "H 0 13 7 24,.12 13 6 20,.34 9 17 50,.5 8 21 52,.66 11 21 46,.84 10 20 49|F 0 0,.42 0,.56 2|c 0 3,.12 6,.36 -1.5,.84 0|n 0 6,.12 16,.36 -9"
                + "|g .12 -10,.36 24,.84 18|R .12 5 6|L .12 -4 -6|Q 0 .4,.12 1,.72 1,.94 0"),
            // a ring drawn in the air with the left hand and pushed away
            [AbilityId.GustGate] = new CmSpell(CmEl.Wind, "l 0 18 -14 30,.06 19 -8 43,.13 20 4 36,.2 20 2 22,.26 20 -14 20,.32 12 -17 30,.4 26 -5 31,.64 25 -5 31|h 0 8 16 24,.3 -2 20 24,.64 0 20 24|B 0 0 1"
                + "|w 0 -4,.13 12,.24 6,.32 -20,.4 20,.64 16|n 0 6,.32 0,.4 18,.64 14|c 0 1,.32 4,.4 5|s .06 -4,.2 5,.32 0|L .3 2 -6,.4 11 -6|R .3 -4 7,.4 -8 7|E 0 .4,.04 1,.5 1,.7 0"),
            // the left palm set against the shots, the light held high behind it
            [AbilityId.LumenWard] = new CmSpell(CmEl.Light, "l 0 12 -8 26,.05 9 -5 24,.12 25 -4 32,.6 25 -4 32|h 0 10 12 28,.05 4 15 34,.14 -2 17 50,.6 0 17 51|b 0 -8 50,.14 -4 78|B 0 3 3,.07 0 1"
                + "|w 0 -4,.05 -14,.12 24,.6 20|n .05 0,.12 14|c .05 5,.12 5|L .05 2 -6,.12 10 -6|R .05 -4 7,.12 -9 7|g .12 4|Q .01 .2,.09 1,.56 1,.78 0"),
            // turned right round, the water led round it from hand to hand
            [AbilityId.WaterWard] = new CmSpell(CmEl.Water, "h 0 14 4 24,.12 4 25 24,.26 -8 22 30,.4 10 20 34,.62 16 8 27|l 0 -6 -18 24,.12 12 -14 20,.26 20 4 24,.4 4 -22 30,.62 16 -8 26|y 0 0,.08 -16,.46 360"
                + "|c 0 3,.24 7,.62 2|n 0 8,.24 14,.62 6|s .12 6,.3 -6,.46 0|F 0 2,.36 1,.56 0|Q 0 .4,.05 1,.52 1,.74 0"),
            // both arms up under the weight of it, sinking and shaking for as long as it's held (its feet still walk); let go: CmMove.MeteorDrop
            [AbilityId.Meteor] = new CmSpell(CmEl.Fire, "H 0 9 12 32,.16 5 16 52,.6 4 18 56,1 5 17 53,1.4 4 19 56,1.7 2 20 58,2.2 3 19 55,2.7 2 20 58,3.2 3 19 55,4.2 2 20 57|F 0 0|n 0 6,.16 -12,1 -8,1.7 -16|c 0 3,.16 0,.6 3,1.2 6,1.6 7"
                + "|g .16 26,1.7 34|s .5 -2,.8 2,1.1 -3,1.4 3,1.7 -3,2 3,2.3 -3,2.6 3,2.9 -3,3.2 3,3.5 -3,3.8 3,4.2 0|Q 0 .4,.2 1"),
            // stirred round overhead, twice, then sent out over them
            [AbilityId.Blizzard] = new CmSpell(CmEl.Ice, "h 0 12 12 36,.08 15 17 50,.16 8 23 50,.24 1 18 52,.32 8 14 54,.4 15 17 50,.48 8 23 50,.56 5 15 52,.68 24 6 31,.9 23 7 30|l 0 10 -12 24,.1 18 -12 26,.56 14 -14 32,.68 24 -6 31,.9 23 -7 30"
                + "|b 0 -8 60,.1 -8 80,.56 -8 80,.68 -4 6|B 0 0 1,.5 0 1,.66 1 1|w 0 -6,.16 12,.32 -10,.48 12,.68 0|s .08 5,.24 -5,.4 5,.56 -3,.7 0|g .1 14,.5 14,.68 0|n .1 -6,.5 -8,.68 18|c 0 2,.1 0,.5 0,.68 5"
                + "|L .5 3 -6,.68 9 -6|R .5 -3 7,.68 -8 7|Q 0 .3,.1 1,.72 1,.96 0"),
            // heaved up from behind and shouldered over them
            [AbilityId.Tsunami] = new CmSpell(CmEl.Water, "H 0 4 15 18,.12 -8 19 14,.22 -9 19 14,.33 12 17 12,.44 24 8 34,.52 25 7 38,.84 24 8 33|F 0 0,.3 0,.42 1|c 0 4,.12 9,.24 10,.46 0,.84 3|n 0 14,.12 36,.26 38,.46 6,.84 10"
                + "|g .12 -14,.46 8|R .2 -6 7,.42 -9 8|L .2 3 -7,.42 12 -7|u .34 0,.42 2.5,.5 0|Q 0 .3,.08 1,.6 1,.88 0"),
            // swept up from both sides into a wall, both palms against it
            [AbilityId.GaleWall] = new CmSpell(CmEl.Wind, "H 0 4 20 20,.08 0 25 20,.17 14 20 26,.25 23 6 35,.74 22 7 34|F 0 3,.14 3,.23 1|n 0 8,.08 0,.25 20,.74 15|c 0 3,.08 5,.25 8,.74 6|g .08 -6,.25 4"
                + "|R .08 -4 7,.25 -10 8|L .08 3 -6,.25 10 -7|Q 0 .3,.07 1,.6 1,.82 0"),
            // drawn in tight on itself, then thrown open: every shot in the air gone
            [AbilityId.GlacialTomb] = new CmSpell(CmEl.Ice, "h 0 12 2 30,.07 9 -6 31,.13 9 -6 31,.22 2 35 40,.72 2 35 38|l 0 12 -2 28,.07 10 6 27,.13 10 6 27,.22 2 -35 40,.72 2 -35 38|F 0 3,.13 3,.21 1"
                + "|c 0 3,.08 9,.14 9,.23 -1.5,.72 0|n 0 10,.08 34,.14 34,.23 -18,.72 -11|g .08 -18,.23 22,.72 15|u .15 0,.27 7,.5 6,.74 0|Q 0 .3,.08 1,.61 1,.9 0"),
            // one arm to the clouds, and the bolt down it
            [AbilityId.LightningRod] = new CmSpell(CmEl.Spark, "h 0 14 10 26,.05 9 12 18,.13 3 15 57,.78 3 15 57|b 0 -8 40,.05 -8 20,.13 -8 84|l 0 8 -12 24,.05 15 -4 20,.13 -5 -25 15,.78 -5 -25 16|B 0 3 3,.11 0 2"
                + "|c 0 3,.05 8,.13 -1.5,.78 0|n .05 22,.13 -12,.78 -9|w .05 -18,.13 8|g .05 -10,.15 30,.78 25|s .05 0,.13 -7|R .05 0 6,.13 -6 8|L .05 0 -6,.13 6 -8|e 0 .3,.08 1,.8 1,1 0|E 0 .6,.22 .2,.8 0"),
            // hands sunk in the floor and hauled up with all of its weight (it takes 1 s to rise)
            [AbilityId.StoneColossus] = new CmSpell(CmEl.Stone, "H 0 14 8 14,.15 18 8 4,.3 18 9 5,.75 13 14 26,.98 8 19 46,1.2 6 21 48|F 0 2,.18 2,.32 0|c 0 4,.15 11.5,.3 11.5,.75 6,1 -1.5|n 0 14,.15 44,.3 42,.75 16,1 -12"
                + "|g .15 -12,.8 4,1 20|R .1 5 9|L .1 -5 -9|Q 0 .2,.13 1,1.02 1,1.25 0"),
            // wound round between the hands for 0.4 s, then let go
            [AbilityId.Vortex] = new CmSpell(CmEl.Wind, "h 0 16 8 26,.07 18 0 35,.14 16 -7 26,.21 14 2 18,.28 16 8 27,.35 9 8 29,.44 26 4 29,.78 25 5 29|l 0 16 -8 26,.07 14 0 18,.14 16 7 26,.21 18 -2 35,.28 16 -8 27,.35 9 -8 29,.44 26 -4 29,.78 25 -5 29"
                + "|b 0 -8 40,.35 -8 60,.44 -6 4|F 0 3,.34 3,.43 1|w 0 0,.09 -16,.18 16,.28 -10,.44 0|n 0 10,.35 0,.44 24,.78 18|c 0 3,.35 7,.44 6|L .33 2 -6,.44 11 -6|R .33 -5 7,.44 -9 7|Q 0 .5,.05 1,.62 1,.86 0"),
            // down over folded hands, then up and open
            [AbilityId.Sanctum] = new CmSpell(CmEl.Light, "H 0 13 4 24,.14 17 2 24,.3 17 2 25,.42 15 13 42,.54 9 21 49,.96 9 22 47|b 0 -8 60,.3 -8 78,.54 -8 74|F 0 3,.32 3,.48 0|c 0 4,.16 9,.3 9,.52 -1|n .16 18,.3 18,.52 -10"
                + "|g .16 -20,.3 -20,.52 22,.96 16|u .4 0,.56 3,.8 2.5,1 0|Q .02 .3,.2 .7,.44 1,.92 1,1.16 0"),
            // a globe drawn round itself, from its knees to over its head
            [AbilityId.StaticBubble] = new CmSpell(CmEl.Spark, "H 0 14 4 18,.07 15 3 13,.18 8 31 27,.28 4 16 54,.56 4 17 55|b 0 -8 30,.07 -8 0,.28 -8 82|F 0 3,.13 1,.28 0|c 0 4,.07 9,.18 4,.28 -1.5|n .07 28,.28 -8|g .07 -8,.28 20|Q 0 .5,.05 1,.48 1,.76 0"),
            // twice round with the arms out for 0.8 s, and still, one hand over the other
            [AbilityId.EyeOfCalm] = new CmSpell(CmEl.Wind, "h 0 12 5 22,.12 11 4 23,.25 2 33 30,.7 2 34 32,.92 11 1 33,1.25 11 1 33|l 0 12 -5 22,.12 11 -4 23,.25 2 -33 30,.7 2 -34 32,.92 11 -1 21,1.25 11 -1 21|B 0 3 3,.2 2 2,.72 2 2,.9 2 0"
                + "|y 0 0,.12 -34,.8 720|u .15 0,.36 6,.68 6,.9 0|c .12 8,.3 0,.92 3|n .12 16,.3 0,.92 4|g .92 -6|Q 0 .3,.15 1,.86 1,1.2 0"),
            // the threads pinched together and snapped out taut
            [AbilityId.ConduitWeb] = new CmSpell(CmEl.Spark, "H 0 14 3 28,.07 18 1 24,.13 18 1 24,.2 11 30 36,.65 10 31 36|b .13 -8 40,.2 30 30|F 0 3,.13 3,.2 1|n .07 16,.13 18,.21 -8|c .07 7,.13 8,.21 1|g .07 -8,.21 10"
                + "|R .13 -2 6,.2 -4 9|L .13 2 -6,.2 4 -9|Q 0 .5,.07 1,.58 1,.84 0"),
            // called up, then raked down out of the clouds, one hand after the other
            [AbilityId.BulletRain] = new CmSpell(CmEl.Water, "h 0 11 13 38,.11 4 16 55,.27 4 16 56,.38 22 9 25,.49 8 16 50,.6 22 6 25,.71 8 16 49,.82 21 9 23,1.05 19 10 24|l 0 9 -12 28,.11 9 -15 36,.27 5 -16 52,.38 6 -16 53,.49 22 -8 25,.6 8 -16 50,.71 22 -6 25,.82 12 -14 38,1.05 19 -10 25"
                + "|F 0 0,.27 0,.37 2|g .11 26,.27 26,.4 4|n .11 -13,.27 -13,.4 18,1 14|c .11 -1.5,.38 5,.49 2,.6 5,.71 2,.82 5|w .27 6,.38 -14,.49 14,.6 -14,.71 14,.82 -8,1.05 0|Q 0 .4,.1 1,.88 1,1.12 0"),
            // held in, shaking, for the 0.5 s of its channel, then burst out of
            [AbilityId.LivingBolt] = new CmSpell(CmEl.Spark, "H 0 14 6 22,.12 17 3 19,.46 17 3 21,.55 0 34 44,.84 0 34 46|b 0 -8 40,.46 -8 70,.55 60 40|F 0 3,.46 3,.53 0|c 0 3,.14 9,.46 10,.56 -2|n .14 28,.46 34,.56 -20,.84 -15"
                + "|g .14 -14,.46 -18,.56 28|u .46 0,.58 9,.84 9|Q 0 .5,.1 1,.84 1,1.05 0"),
            // breathed on in cupped hands for 0.5 s, then thrown open
            [AbilityId.FlashFire] = new CmSpell(CmEl.Fire, "H 0 14 6 20,.14 16 3.5 18,.44 16 3.5 21,.54 5 33 32,.92 6 32 29|b 0 -8 40,.44 -8 60,.54 40 20|F 0 0,.44 0,.53 1|c 0 4,.14 10,.45 10,.56 1,.92 2|n .14 28,.45 30,.56 -13,.92 -5|g .14 -12,.45 -10,.56 14"
                + "|R .44 4 6,.55 5 9|L .44 -4 -6,.55 -5 -9|Q 0 .5,.12 .8,.44 1,.8 1,1.04 0"),
            // both fists into the rock for 0.6 s, out in stone, and knocked together
            [AbilityId.RockGloves] = new CmSpell(CmEl.Stone, "H 0 14 8 14,.16 18 8 4,.36 18 8 5,.5 8 17 36,.6 15 4 28,.68 14 7 28,.76 15 4 28,.98 11 13 29|F 0 -1,1.2 -1|c 0 5,.16 11.5,.36 11.5,.52 0,.62 4,.98 3|n .16 42,.36 40,.52 -10,.62 12,.98 8|g .16 -12,.52 10,.62 0"
                + "|R .16 7 9|L .16 -6 -8|Q 0 .2,.14 1,.86 1,1.1 0"),
        };

        // --- The weapons --------------------------------------------------------------------------------------------------------

        enum CmMove : byte
        {
            None, Throw, BigThrow, LobThrow, ForkThrust, ForkVolley, LiveCast, LiveLash, ChainWheel, Strike, Storm, CannonOut, ShardFlick, StoneSlam, StoneThrow, OrbServe, OrbBackhand, OrbSpike, OrbNova,
            WindSwipe, WindLance, WindRing, GaleBlast, GunKick, HammerThrow, HammerSlam, LanceSweep, LanceStab, LanceQuake, MeteorDrop,
        }

        static readonly Dictionary<CmMove, string> CmMoves = new Dictionary<CmMove, string>
        {
            // the Meteor held overhead (CmCasts), the whole of it dragged down
            [CmMove.MeteorDrop] = "H 0 2 20 58,.05 2 20 60,.2 23 9 26,.28 20 9 9,.75 18 10 11,1.15 13 9 26|F 0 0,.05 0,.18 2,.75 2,1.15 0|n 0 -18,.05 -22,.24 42,.75 34,1.15 3|c 0 7,.05 -1,.28 12,.75 10,1.15 2|g 0 34,.24 -8,1.15 0"
                + "|R .05 -4 9,.28 9 9,.75 9 9|L .05 5 -8,.28 -9 -8,.75 -9 -8|u .04 0,.12 6,.26 0|Q 0 1,.28 1,.75 .2",
            // a ball, sidearm, the hips through it; the next with the other hand (Other)
            [CmMove.Throw] = "h 0 6 19 36,.03 16 13 36,.07 26 3 31,.14 22 -4 25,.26 17 1 23|l 0 13 -12 27,.07 -3 -18 22,.26 2 -15 21|b 0 40 50,.07 -6 10,.26 -20 -6|B 0 0 3,.05 1 2,.18 2 3|w 0 26,.07 -30,.14 -34,.26 -18"
                + "|n 0 0,.07 20,.26 11|c 0 1,.08 5,.26 3|s 0 5,.08 -5,.26 0|R 0 -2 7,.07 10 6,.26 10 6|L 0 4 -6,.07 -7 -7,.26 -7 -7|e 0 1,.1 1,.3 0|E 0 0",
            // the wound up one, shoved off with both palms
            [CmMove.BigThrow] = "H 0 12 12 27,.04 9 13 27,.1 27 6 30,.3 25 8 29|F 0 1|n 0 -4,.1 32,.3 22|c 0 5,.1 9,.3 7|g .1 4|R .04 -4 7,.1 -8 8|L .04 6 -6,.1 11 -7|Q 0 1,.2 1,.44 0",
            // overhand, off the back foot
            [CmMove.LobThrow] = "h 0 0 17 52,.05 12 15 52,.11 24 7 38,.19 22 0 24,.42 18 -2 22|l 0 24 -6 34,.12 0 -19 22,.42 4 -15 22|b 0 0 70,.11 0 10|B 0 0 1,.08 1 1,.16 2 3|w 0 26,.12 -30,.42 -18|n 0 -14,.12 28,.42 16|c 0 1,.12 5|u 0 0,.07 3,.15 0"
                + "|R 0 -7 7,.12 10 6|L 0 7 -6,.12 -6 -7|e 0 1,.14 1,.4 0",
            // the fork thrust out as its bolts leave
            [CmMove.ForkThrust] = "h 0 9 12 36,.05 26 4 31,.11 23 5 31,.17 25 4 30,.34 21 7 28|b 0 -8 50,.05 -4 0,.34 -6 8|l 0 12 -13 30,.06 -6 -21 24,.34 0 -17 22|B 0 0 1,.1 0 2|w 0 6,.05 -34,.34 -20|n 0 -4,.06 24,.34 12|c 0 2,.06 7,.34 4"
                + "|R 0 -4 7,.06 10 6|L 0 4 -6,.06 -7 -7|e 0 1,.2 1,.42 0|E 0 1,.1 0",
            // three jabs, 0.07 s apart
            [CmMove.ForkVolley] = "h 0 24 7 31,.035 17 9 33,.07 26 1 30,.105 18 8 32,.14 25 11 32,.38 20 9 28|b 0 -2 4,.035 0 24,.07 -20 2,.105 -8 24,.14 12 4,.38 -6 16|l 0 10 -14 30,.1 -4 -20 25,.38 2 -16 22|B 0 0 1"
                + "|w 0 -18,.035 -4,.07 -36,.105 -10,.14 -14,.38 -10|n 0 16,.035 8,.07 20,.14 22,.38 8|c 0 5,.14 6,.38 3|R 0 9 6|L 0 -6 -7|e 0 1,.2 1,.42 0",
            // the rod raised and its chain flung out ahead
            [CmMove.LiveCast] = "h 0 14 11 23,.1 4 15 40,.2 26 3 29,.34 21 4 27|b 0 -8 38,.1 10 92,.2 0 2,.34 0 5|l 0 6 -13 21,.1 12 -10 30,.2 14 -4 24,.34 13 1 23|w 0 -7,.1 22,.2 -18,.34 -8|n 0 3,.1 -8,.2 24,.34 15|c 0 1.5,.2 7|R 0 0 6,.2 -10 8|L 0 4 -6,.2 9 -7"
                + "|B 0 0 3,.2 0 -1|e 0 .2,.1 1|g .34 -4",
            // off the floor with the rod overhead, and the light whipped down the chain (out of CmHold.Chain)
            [CmMove.LiveLash] = "h 0 20 4 26,.15 3 9 52,.25 25 3 24,.65 23 4 22,1.05 14 11 23|b 0 0 6,.15 10 108,.25 0 -12,.65 0 -14,1.05 -8 38|l 0 12 1 22,.15 2 1 47,.25 15 0 24,.65 13 1 21,1.05 6 -13 21|w 0 -6,.15 16,.25 -20,.65 -16,1.05 -7|n 0 24,.15 -20,.25 34,.65 28,1.05 3"
                + "|c 0 10,.15 -1,.25 11,.65 9,1.05 1.5|u .01 0,.15 5,.24 0|R .15 -8 8,.25 9 9,.75 9 9,1.05 0 6|L .15 8 -7,.25 -10 -8,.75 -10 -8,1.05 4 -6|B 0 0 -1,.75 0 -1,1 0 3|e 0 1,.55 1,.95 .2|g 0 -4,.15 20,.25 -6,1.05 0",
            // three turns with the chain out, and it's cracked down (Core/ChainWheel.cs)
            [CmMove.ChainWheel] = "h 0 14 11 23,.14 4 20 26,.24 16 20 30,1.1 16 20 31,1.22 4 6 56,1.34 24 3 20,1.7 22 4 19,2.15 14 11 23|b 0 -8 38,.14 70 10,.24 40 4,1.1 40 6,1.22 0 112,1.34 0 -18,1.7 0 -18,2.15 -8 38|l 0 6 -13 21,.14 16 -6 24,.24 -4 -22 31,1.1 -4 -22 31,1.22 6 -4 52"
                + ",1.34 15 -2 20,1.7 13 -2 19,2.15 6 -13 21|y 0 0,.14 30,.24 -40,1.1 -1060,1.2 -1080|w 0 -7,.14 30,.24 -20,1.1 -20,1.22 0,2.15 -7|n 0 3,.14 8,.24 10,1.1 8,1.22 -18,1.34 36,1.7 30,2.15 3|c 0 1.5,.14 9,.24 5,1.1 4,1.22 -1,1.34 11,1.7 9,2.15 1.5|u .2 0,.3 3,1.1 4,1.22 10,1.34 0"
                + "|R .14 -6 9,.3 -4 9 3,1.1 -4 9 3,1.34 9 9 0,1.7 9 9,2.15 0 6|L .14 8 -8,.3 6 -6 0,1.1 6 -6 0,1.34 -9 -8 0,1.7 -9 -8,2.15 4 -6|B 0 0 3,1.15 0 -1,1.8 0 -1,2.1 0 3|e 0 .2,.14 1,1.5 1,2 .2",
            // the wand's downbeat, a bolt on it
            [CmMove.Strike] = "h 0 13 14 45,.06 24 8 25,.13 22 9 25,.34 17 11 33|b 0 -8 84,.06 -4 -12,.13 -4 -8,.34 -8 44|l 0 12 -15 38,.06 14 -16 20,.34 12 -14 27|B 0 0 0,.06 0 2|n 0 -4,.07 16,.34 5|c 0 -.5,.07 5,.34 2|g 0 10,.07 0|w 0 6,.07 -16,.34 -8|e 0 1,.16 1,.36 0",
            // the storm gathered in from both sides and let break
            [CmMove.Storm] = "h 0 6 26 34,.16 4 17 54,.32 4 16 56,.44 22 12 24,.8 19 14 26|l 0 6 -26 34,.16 4 -17 53,.32 4 -16 54,.44 21 -13 22,.8 18 -15 24|b 0 -8 60,.16 -8 86,.32 -8 86,.44 -4 -14,.8 -6 10|B 0 0 0,.32 0 0,.42 0 2"
                + "|g .16 26,.32 28,.46 0|n .16 -13,.32 -15,.46 24,.8 14|c .16 -1.5,.32 -1,.46 7,.8 5|R .3 -3 7,.44 8 8|L .3 3 -6,.44 -7 -7|Q 0 .6,.12 1,.58 1,.86 0",
            // the ball of lightning heaved out, and thrown back by it
            [CmMove.CannonOut] = "H 0 9 9 27,.05 6 10 27,.12 27 5 30,.2 21 9 35,.46 21 8 30|F 0 1|n 0 0,.05 -6,.12 28,.2 -4,.46 10|c 0 6,.05 7,.12 8,.2 3,.46 5|p .12 0,.19 -7,.4 0|g .2 10,.46 0|R 0 -6 7,.12 -8 8|L 0 6 -6,.12 9 -7|Q 0 1,.4 1,.6 0",
            // a shard flicked onto the ring round it
            [CmMove.ShardFlick] = "h 0 9 14 34,.05 21 10 36,.1 18 16 32,.24 13 9 27|B 0 0 3,.04 1 3,.16 0 3|w 0 -12,.06 6,.24 -6|n 0 6,.06 2,.24 5|s .06 4,.24 0|g .06 4,.24 0|e 0 1,.12 1,.26 0|E 0 0",
            // the spears stamped up out of the floor: 0.3 s of wind-up, then the slam
            [CmMove.StoneSlam] = "H 0 15 9 14,.05 14 9 12,.18 9 15 48,.25 7 15 51,.3 20 9 6,.36 20 9 5,.62 19 9 6|F 0 0,.12 -1,.28 -1,.32 2|c 0 7,.05 9,.18 -1,.25 -2,.3 10.5,.62 9|n 0 24,.05 28,.18 -12,.25 -16,.3 42,.62 36|u .1 0,.22 6,.26 5.5,.3 0|g .18 14,.3 -10"
                + "|R .05 4 8,.3 9 9|L .05 -4 -7,.3 -8 -8|Q 0 .4,.12 1,.42 1,.68 0",
            // a spear called off its shoulder and sent (Other: off the left)
            [CmMove.StoneThrow] = "h 0 -2 20 42,.03 8 17 42,.08 26 5 33,.15 23 -2 27,.32 16 6 23|l 0 16 -10 30,.08 -3 -19 22,.32 3 -14 20|B 0 0 3,.05 1 3,.2 2 3|w 0 30,.08 -30,.15 -34,.32 -14|n 0 -4,.08 24,.32 9|c 0 2,.08 7,.32 3|s 0 5,.08 -5,.32 0"
                + "|R 0 -4 8,.08 11 7|L 0 5 -7,.08 -7 -7|e 0 1,.12 1,.34 0|E 0 0",
            // Keep It Up (OrbMoves.cs): the ball tossed up and served over its head: the hand meets it at .24
            [CmMove.OrbServe] = "h 0 14 7 28,.1 6 16 32,.17 -7 19 42,.24 24 4 46,.32 24 -8 28,.48 10 12 26,.6 10 16 26|l 0 12 -10 24,.14 17 -10 42,.24 2 -20 24,.48 6 -14 26,.6 0 8 28|w 0 0,.16 34,.25 -30,.45 -10,.6 -42|n 0 4,.16 -9,.25 20,.5 4,.6 9"
                + "|c 0 2,.16 4,.25 5,.6 6|F 0 0,.16 0,.24 1,.6 .6|g 0 10,.16 10,.3 0,.6 3|R 0 0 6,.1 0 6,.16 -7 8,.25 7 7,.6 -3 7|L 0 5 -6,.1 5 -6,.16 8 -6,.25 -6 -7,.6 2 -7|Q 0 .3,.22 1,.6 1",
            // wound up across itself and met with the back of the left, as it comes home: at .23
            [CmMove.OrbBackhand] = "h 0 10 12 26,.12 10 16 26,.22 2 22 24,.47 8 16 26,.64 4 15 24|l 0 6 -14 26,.12 0 8 28,.17 4 3 30,.23 25 -12 34,.32 12 -28 38,.52 8 -16 28,.64 4 -16 24|w 0 -16,.12 -42,.23 32,.4 20,.64 0|n 0 5,.23 15,.52 2,.64 14"
                + "|c 0 6,.23 3,.47 3,.64 9|F 0 .8,.64 .1|g 0 2,.64 8|R 0 0 7,.12 -3 7,.23 -8 8,.64 -4 7|L 0 -1 -7,.12 2 -7,.23 10 -6,.64 4 -6|Q 0 1",
            // sunk, up off the floor with it, and smashed down in both hands: at .43, the feet down at .48
            [CmMove.OrbSpike] = "h 0 7 16 25,.12 4 15 24,.28 -5 10 57,.36 -6 9 57,.43 23 5 46,.5 21 7 13,.95 19 8 14|l 0 8 -16 28,.12 4 -16 24,.28 -5 -8 57,.36 -6 -7 57,.43 23 -4 46,.5 21 -6 13,.95 19 -7 14|w 0 10,.12 0|n 0 2,.12 14,.3 -22,.36 -22,.48 42,.95 34"
                + "|c 0 5,.12 9,.24 0,.48 11,.95 9|u 0 0,.12 0,.3 25,.38 25,.48 0|p .14 0,.46 14,.95 0|F 0 .2,.2 0,.36 1,.5 2|g 0 7,.15 8,.32 16,.48 -8|R 0 -5 7,.1 -4 7,.3 -8 6,.5 8 9|L 0 6 -6,.1 5 -6,.3 -3 -6,.5 -8 -8|Q 0 1,.6 1,.95 .3",
            // Supernova: shoved out with both palms, then dragged shut in the fists, and thrown open as it goes off at .94
            [CmMove.OrbNova] = "h 0 22 6 32,.12 27 10 34,.24 14 14 32,.5 10 6 26,.86 9 4 24,.93 4 36 42,1.4 4 34 40|l 0 22 -6 32,.12 27 -10 34,.24 14 -14 32,.5 10 -6 26,.86 9 -4 24,.93 4 -36 42,1.4 4 -34 40|F 0 1,.12 1,.22 -1,.86 -1,.93 1,1.4 .5"
                + "|n 0 10,.12 14,.24 4,.5 28,.86 36,.94 -20,1.4 -12|c 0 3,.24 5,.86 11,.94 -2,1.4 0|g 0 -12,.86 -14,.94 22,1.4 14|u .88 0,.97 8,1.12 0|w 0 0,.24 0,.5 -10,.86 -16,.94 0|p .92 0,1.1 -9,1.4 0|R 0 6 7,.1 6 7,.25 -9 8|L 0 -6 -7,.1 -6 -7,.25 8 -7|Q 0 1,1.3 1,1.4 .8",
            // Wind Clash: a crescent off the right hand, across its front (Other: back again off the left)
            [CmMove.WindSwipe] = "h 0 2 27 26,.04 14 23 25,.1 26 0 28,.16 15 -16 31,.32 11 -11 28|l 0 14 -8 24,.1 -8 -20 22,.32 -4 -18 23|B 0 2 2|w 0 38,.1 -32,.17 -46,.32 -32|y 0 12,.12 -24,.32 -10|n 0 2,.1 16,.32 8|c 0 3,.1 8,.32 5|s 0 6,.12 -7,.32 0"
                + "|R 0 -4 7,.1 9 6|L 0 6 -6,.1 -6 -7|e 0 1,.18 1,.34 0|E 0 .2,.1 0",
            // its lance: both palms, one behind the other, all of its length in it
            [CmMove.WindLance] = "h 0 3 10 27,.05 0 11 26,.11 29 1 32,.26 27 2 31|l 0 5 -10 26,.05 2 -11 25,.11 27 -1 28,.26 25 -2 27|F 0 3,.06 1|n 0 0,.05 -6,.11 32,.26 24|c 0 5,.05 7,.11 8,.26 7|g .11 6|R .04 -5 7,.11 -8 8|L .04 6 -6,.11 11 -6|Q 0 1,.22 1,.42 0",
            // its ring: right round, the arms flung out of the turn
            [CmMove.WindRing] = "H 0 13 5 26,.05 10 4 25,.15 3 34 30,.36 3 34 31|F 0 3,.12 1|y 0 0,.05 -28,.28 360|c 0 5,.05 9,.18 1,.36 2|n .05 18,.18 -4|u .05 0,.15 6,.3 0|g .05 -8,.18 8|Q 0 1,.3 1,.48 0",
            // Gale Wall let go: all it caught, shoved back at them
            [CmMove.GaleBlast] = "H 0 16 9 31,.06 8 10 30,.13 27 6 32,.36 26 6 31|F 0 1|n 0 6,.06 -4,.13 30,.36 22|c 0 5,.13 9,.36 7|R .06 -5 7,.13 -8 8|L .06 6 -6,.13 11 -7|Q 0 1,.3 1,.54 0",
            // the stream's ball coming off its end
            [CmMove.GunKick] = "p 0 0,.04 -8,.1 -5,.3 0|n 0 16,.05 -4,.3 10|c 0 4,.06 6,.3 4|g .05 8,.3 0|e 0 1,.1 .5,.3 0",
            // the Storm Hammer (its hands: StormHammerLook.cs, these ones once it has left them): hauled back, whipped over
            [CmMove.HammerThrow] = "h 0 13 3 38,.27 21 8 24,.36 17 13 18,.6 13 12 22|l 0 19 2 40,.27 24 -1 22,.36 20 -7 17,.6 18 -4 23|n 0 6,.08 -8,.16 -18,.22 18,.32 8,.6 6|w 0 0,.15 34,.22 -26,.4 -14,.62 0|c 0 3,.14 6,.18 4,.23 6,.6 3|s 0 0,.15 7,.22 -7,.5 0|g .15 12,.23 0|u .13 0,.19 3.5,.24 0|R 0 -2 7,.14 -9 8,.22 10 7,.6 8 7|L 0 3 -6,.14 8 -7,.22 -8 -7,.6 -6 -7|Q 0 .4,.15 1,.3 .6,.5 0",
            [CmMove.HammerSlam] = "n 0 6,.2 -4,.44 -20,.5 -22,.58 44,.8 38,1.35 34|c 0 4,.14 7,.44 -1.5,.5 -2,.58 11,.8 10,1.35 9|w 0 0,.3 12,.5 6,.58 0|g .3 10,.5 18,.6 -10|u .34 0,.46 6,.52 7,.58 0|R 0 -2 7,.4 -5 8,.58 9 9,1.35 9 9|L 0 3 -6,.4 5 -7,.58 -9 -8,1.35 -9 -8|Q 0 .3,.4 1,.7 1,1 0",
            // the Frost Lance (its hands: FrostLanceLook.cs): across (Other: the backhand), the stab, the butt stamped down
            [CmMove.LanceSweep] = "w 0 -34,.04 -40,.13 34,.24 42,.5 14|n 0 6,.12 20,.5 8|c 0 3,.12 8,.5 4|s 0 -6,.13 7,.5 0|y 0 -10,.14 18,.5 0|R 0 -6 7,.12 -8 8|L 0 6 -6,.12 11 -7",
            [CmMove.LanceStab] = "w 0 24,.05 34,.11 -14,.5 -4|n 0 -4,.05 -10,.11 38,.3 34,.5 14|c 0 3,.05 4,.11 10,.3 9,.5 4|g .11 -8|R .04 -6 7,.11 -8 8|L .04 5 -6,.11 11 -6",
            [CmMove.LanceQuake] = "n 0 6,.18 -16,.25 24,.5 18,.8 8|c 0 5,.18 -2,.25 10,.5 9,.8 4|u .06 0,.17 6,.25 0|g .18 14,.26 -8|R 0 -4 7,.25 6 10|L 0 4 -6,.25 -5 -10|w .18 10,.25 0",
        };
        static readonly Dictionary<CmMove, CmSpell> cmSpells = new Dictionary<CmMove, CmSpell>();

        static CmSpell CmOfMove(CmMove m)
        {
            if (!cmSpells.TryGetValue(m, out var s))
                cmSpells[m] = s = new CmSpell(CmEl.Fire, CmMoves[m]);  // (its element: the weapon's, CmElOf)
            return s;
        }

        // --- What it does for as long as it's held -------------------------------------------------------------------------------

        enum CmHold : byte { None, Charge, LobAim, Fork, Cone, Conduct, Spin, Volley, Tempest, Gather, Chain }

        static readonly Dictionary<CmHold, CmSpell> CmHolds = new Dictionary<CmHold, CmSpell>
        {
            [CmHold.Charge] = new CmSpell(CmEl.Fire, "H 0 19 13 24|F 0 3|n 0 8,.6 -5|c 0 3,.6 8|g .6 3|R 0 -8 8|L 0 9 -7|Q 0 .4,.6 1"),   // (the hands round the ball as it grows: CmLive)
            [CmHold.LobAim] = new CmSpell(CmEl.Fire, "h 0 -1 17 51|l 0 24 -6 34|b 0 0 74|B 0 0 1|w 0 26|n 0 -12|c 0 2.5|g 0 8|s 0 5|R 0 -8 7|L 0 8 -6|e 0 1"),
            [CmHold.Fork] = new CmSpell(CmEl.Spark, "h 0 15 10 39|b 0 -8 40|l 0 17 -10 33|B 0 0 1|w 0 -10|n 0 -2,.8 -6|c 0 4,.8 7|g 0 6|R 0 -6 7|L 0 8 -6|e 0 .4,.6 .7|E 0 .3,.6 .7"),
            [CmHold.Cone] = new CmSpell(CmEl.Spark, "H 0 24 5.5 30|F 0 1|n 0 16|c 0 6.5|g 0 2|R 0 -7 8|L 0 8 -7|Q 0 .55"),
            [CmHold.Conduct] = new CmSpell(CmEl.Spark, "h 0 18 11 36|b 0 -8 48|l 0 14 -15 31|B 0 0 0|n 0 2|c 0 2|g 0 6|w 0 -6|R 0 4 7|L 0 -3 -6|e 0 .5|E 0 .4"),
            [CmHold.Spin] = new CmSpell(CmEl.Ice, "H 0 3 33 33|F 0 2|n 0 -2|c 0 4|g 0 6|R 0 -2 9|L 0 2 -9|Q 0 1"),
            [CmHold.Volley] = new CmSpell(CmEl.Stone, "h 0 0 19 47|l 0 24 -5 33|B 0 0 1|w 0 24|n 0 -6|c 0 4|R 0 -8 8|L 0 9 -6|Q 0 .8"),
            [CmHold.Tempest] = new CmSpell(CmEl.Wind, "H 0 6 24 48|F 0 0|n 0 -9|c 0 2|g 0 16|R 0 -3 9|L 0 3 -9|Q 0 1"),
            [CmHold.Chain] = new CmSpell(CmEl.Light, "h 0 21 4 27,1.5 20 4 26|b 0 0 5|l 0 13 1 23|B 0 0 -1|w 0 -7|n 0 15,.7 19,1.5 24|c 0 7,1.5 10|g 0 -4|R 0 -10 8|L 0 9 -7|e 0 1|E 0 .5"),  // (leant back against the pull of it)
            [CmHold.Gather] = new CmSpell(CmEl.Fire, "n 0 17|c 0 5|w 0 -4|g 0 1|R 0 -7 8|L 0 8 -6"),  // (a gun's stream: braced behind it)
        };

        // --- How each weapon is carried -------------------------------------------------------------------------------------------

        enum CmGrip : byte { Palm, Rod, Gun, Own }  // what it holds floats over an open palm; a rod in the fist; a gun in both hands; drawn with its own arms

        sealed class CmCarry
        {
            public readonly CmGrip Grip; public readonly CmEl El; public readonly KtClip Rest;
            public CmCarry(CmGrip g, CmEl el, string rest) { Grip = g; El = el; Rest = new KtClip(CmBoth(rest)); }
        }

        static readonly Dictionary<WeaponId, CmCarry> CmCarries = new Dictionary<WeaponId, CmCarry>
        {
            [WeaponId.Fireball] = new CmCarry(CmGrip.Palm, CmEl.Fire, "h 0 13 7 25|l 0 7 -13 20|B 0 0 3|w 0 -8|n 0 4|c 0 1.5"),
            [WeaponId.Waterball] = new CmCarry(CmGrip.Palm, CmEl.Water, "h 0 13 7 25|l 0 11 -7 20|B 0 0 0|w 0 -6|n 0 4|c 0 1.5"),
            [WeaponId.Earthball] = new CmCarry(CmGrip.Palm, CmEl.Stone, "h 0 13 8 22|l 0 9 -12 18|B 0 0 2|w 0 -8|n 0 7|c 0 3"),
            [WeaponId.RadiantOrb] = new CmCarry(CmGrip.Palm, CmEl.Light, "h 0 13 6 26|l 0 10 -10 23|B 0 0 0|w 0 -5|n 0 1|c 0 1"),
            [WeaponId.IceShards] = new CmCarry(CmGrip.Palm, CmEl.Ice, "h 0 13 8 27|l 0 6 -13 21|B 0 0 2|w 0 -8|n 0 3|c 0 1.5"),
            [WeaponId.Stonespear] = new CmCarry(CmGrip.Palm, CmEl.Stone, "h 0 12 10 22|l 0 8 -13 18|B 0 0 -1|w 0 -6|n 0 7|c 0 3"),
            [WeaponId.WindClash] = new CmCarry(CmGrip.Palm, CmEl.Wind, "h 0 16 5 24|l 0 10 -7 21|B 0 3 1|w 0 -14|n 0 6|c 0 3.5"),
            [WeaponId.StaticShock] = new CmCarry(CmGrip.Palm, CmEl.Spark, "h 0 13 8 26|l 0 13 -8 26|B 0 3 3|n 0 4|c 0 2"),
            [WeaponId.ChainLight] = new CmCarry(CmGrip.Rod, CmEl.Light, "h 0 14 11 23|b 0 -8 38|l 0 6 -13 21|B 0 0 3|w 0 -7|n 0 3|c 0 1.5"),
            [WeaponId.ArcLightning] = new CmCarry(CmGrip.Rod, CmEl.Spark, "h 0 14 11 24|b 0 -10 34|l 0 8 -12 22|B 0 0 0|w 0 -8|n 0 4|c 0 2"),
            [WeaponId.Nimbus] = new CmCarry(CmGrip.Rod, CmEl.Spark, "h 0 13 12 24|b 0 -8 46|l 0 7 -13 21|B 0 0 3|w 0 -5|n 0 1|c 0 1"),
            [WeaponId.Flamethrower] = new CmCarry(CmGrip.Gun, CmEl.Fire, "w 0 -4|n 0 5|c 0 2"),
            [WeaponId.WaterGun] = new CmCarry(CmGrip.Gun, CmEl.Water, "w 0 -4|n 0 4|c 0 1.5"),
            [WeaponId.GaleGun] = new CmCarry(CmGrip.Gun, CmEl.Wind, "w 0 -4|n 0 4|c 0 1.5"),
            [WeaponId.FrostLance] = new CmCarry(CmGrip.Own, CmEl.Ice, "l 0 18 -1 25|w 0 6|n 0 5|c 0 2.5"),
            [WeaponId.StormHammer] = new CmCarry(CmGrip.Own, CmEl.Spark, "l 0 17 -4 23|w 0 4|n 0 5|c 0 2.5"),
        };

        /// A line's H, F and Q written out for each side.
        static string CmBoth(string s)
        {
            var parts = s.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                string q = parts[i].Trim();
                if (q.Length == 0 || "HFQ".IndexOf(q[0]) < 0)
                    continue;
                var keys = q.Substring(1).Split(',');
                string a = "", b = "";
                foreach (var key in keys)
                {
                    var n = key.Trim().Split(' ');
                    string on = a.Length == 0 ? " " : ",";
                    if (q[0] == 'H')
                    {
                        a += on + key.Trim(); b += on + n[0] + " " + n[1] + " " + (n[2][0] == '-' ? n[2].Substring(1) : "-" + n[2]) + " " + n[3];
                    }
                    else
                    {
                        a += on + key.Trim() + (q[0] == 'F' ? " " + n[1] : ""); b += on + key.Trim();
                    }
                }
                parts[i] = q[0] == 'H' ? "h" + a + "|l" + b : q[0] == 'F' ? "B" + a : "e" + a + "|E" + b;
            }
            return string.Join("|", parts);
        }

        /// A clip with its left and its right swapped.
        static KtClip CmMirror(KtClip c)
        {
            var m = new KtClip("") { End = c.End };
            for (int k = 0; k < KtN; k++)
            {
                int to = k >= KtHand && k < KtHand + 3 ? k + KtLeft : k >= KtLeft && k < KtLeft + 3 ? k - KtLeft : k >= KtFootR && k < KtFootR + 3 ? k + 3 : k >= KtFootL && k < KtFootL + 3 ? k - 3 :
                    k == CmPalm ? CmPalm + 1 : k == CmPalm + 1 ? CmPalm : k == KtCut ? TmCut : k == TmCut ? KtCut : k;
                bool flip = k == KtHand + 1 || k == KtLeft + 1 || k == KtFootR + 1 || k == KtFootL + 1 || k == KtYaw || k == KtRoll || k == KtTwist || k == KtSide || k == KtBlade;
                if (c.T[k] == null)
                    continue;
                m.T[to] = c.T[k];
                m.V[to] = flip ? c.V[k].ConvertAll(v => -v) : c.V[k];
            }
            return m;
        }
    }
}
