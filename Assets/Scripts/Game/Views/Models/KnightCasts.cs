using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What a Knight's body does as it casts, whatever it holds (Docs/KnightMoves3D.md): the 24 abilities and ultimates, each a clip laid over the pose its weapon's
    /// moves gave it (KtOf). A cast is known by its Callout, on every screen; Last Stand and Excalibur go on for as long as they last.
    /// The letters (KatanaMoves.cs, KtNames), all to its right and up:
    ///   - y p r u c n w s R L: the body, as in the weapons' clips.
    ///   - l: the left hand in the body's own frame, g: how far it is off the weapon to do that (its shield goes with it).
    ///   - h and b: the weapon moved and turned from where it was, so they fit a hammer and a rapier both.
    /// A swing under way keeps the weapon, the feet and half of the body.
    public partial class ArenaApp
    {
        const float KcInto = 0.06f, KcBack = 0.2f;  // s: into a cast's pose, and out of it

        sealed class KcBody
        {
            public Effect Cast, Charge;                 // the last callout and Gauntlet charge seen
            public AbilityId Id;
            public KtClip Clip;
            public float At = -9f, Swing, SwingAt = -9f;
            public readonly float[] Pose = new float[KtN], From = new float[KtN], Add = new float[KtN];
            public KtBody On;                           // whose pose it is laid on now; null: none
            public float Clock = -99f;                  // (when it was laid)
            public float On0, How;                      // how much of it shows: as this one began, and now
            public float Left; public Vector3 Hand;     // the left hand, off the weapon
        }
        readonly Dictionary<int, KcBody> kcBodies = new Dictionary<int, KcBody>();

        static readonly KtClip KcRest = new KtClip("l 0 8 -13 22|c 0 3|n 0 12|R 0 -8 8|L 0 8 -7");

        const string KcThrow =  // a standard, overarm like a javelin
            "l 0 8 -14 24,.09 -14 -20 40,.13 -14 -20 42,.21 22 -9 44,.36 24 -4 26,.55 8 -13 22|g 0 0,.05 1,.4 1,.55 0|h 0 0,.1 4 0 3,.21 -3 0 -2,.36 -2 0 -2,.55 0|b 0 0,.1 0 8,.21 0 -6,.36 0 -4,.55 0"
            + "|c 0 3,.1 7,.21 5,.36 8,.6 3|n 0 12,.1 -12,.21 28,.36 34,.6 12|w 0 0,.1 -44,.21 34,.36 40,.6 0|s 0 0,.1 8,.21 -8,.6 0|u .11 0,.17 4,.23 0"
            + "|R 0 -8 8,.1 -10 9,.36 -13 9,.6 -8 8|L 0 8 -7,.1 4 -8 5,.21 16 -8 0,.36 16 -8,.6 8 -7";

        static readonly Dictionary<AbilityId, KtClip> KcCasts = new Dictionary<AbilityId, KtClip>
        {
            // --- Tank ---
            // heaved up out of the floor with the forearm
            [AbilityId.ShieldWall] = new KtClip("l 0 8 -14 20,.09 2 -12 12,.18 20 -5 40,.44 20 -5 37,.62 8 -13 22|g 0 0,.05 1,.46 1,.62 0|h 0 0,.09 0 0 -3,.18 -2 0 3,.44 -2 0 2,.62 0|b 0 0,.09 0 -10,.18 0 12,.44 0 9,.62 0"
                + "|c 0 3,.09 12,.18 4,.24 7,.44 7,.62 3|n 0 12,.09 34,.18 0,.24 10,.44 10,.62 12|w 0 0,.09 -22,.18 26,.44 22,.62 0|u .1 0,.15 5,.2 0|R 0 -8 8,.18 -12 9,.44 -12 9,.62 -8 8|L 0 8 -7,.09 5 -7 5,.18 15 -8 0,.44 15 -8,.62 8 -7"),
            // sunk, up with the weapon over its head, and down on it as it lands (LeapTime)
            [AbilityId.LeapSlam] = new KtClip("h 0 0 0 -3,.07 0 0 -4,.2 -3 0 9,.36 -5 0 13,.45 4 0 -5,.64 3 0 -5,.9 0|b 0 0 -8,.07 0 -10,.2 0 38,.36 0 62,.45 0 -22,.64 0 -20,.9 0"
                + "|c 0 8,.06 9,.16 -1,.36 0,.45 13,.64 12,.9 3|n 0 26,.07 28,.2 -8,.36 -18,.45 46,.64 42,.9 12|R 0 -8 8,.07 -10 8 0,.2 -13 7 5,.36 -4 9 10,.45 -14 10 0,.64 -14 10,.9 -8 8|L 0 8 -7,.07 9 -7 8,.2 10 -7 11,.36 11 -7 9,.45 15 -8 0,.64 15 -8,.9 8 -7"),
            // the weapon to the sky, then: charge
            [AbilityId.CavalryCall] = new KtClip("h 0 0,.1 -2 0 12,.3 -2 0 14,.4 6 0 4,.66 6 0 3,.86 0|b 0 0,.1 0 52,.3 0 58,.4 0 -4,.66 0 -3,.86 0|l 0 8 -14 22,.1 -8 -20 24,.3 -9 -20 24,.4 -14 -18 28,.66 -13 -18 26,.86 8 -13 22|g 0 0,.07 1,.68 1,.84 0"
                + "|c 0 3,.1 0,.3 -1,.4 9,.66 8,.86 3|n 0 12,.1 -10,.3 -14,.4 32,.66 28,.86 12|w 0 0,.1 22,.3 26,.4 -34,.66 -30,.86 0|u .3 0,.35 4,.4 0|R 0 -8 8,.1 -7 8,.3 -7 8,.36 4 8 5,.4 14 8 0,.66 14 8,.86 -8 8|L 0 8 -7,.3 8 -7,.4 -10 -9 0,.66 -10 -9,.86 8 -7"),
            // three tolls, each struck (BellTolls), the last with everything
            [AbilityId.SiegeBell] = new KtClip("h 0 0,.2 -2 0 8,.3 3 0 -3,.44 2 0 -2,.7 -2 0 9,.8 3 0 -3,.94 2 0 -2,1.18 -4 0 14,1.3 4 0 -5,1.5 3 0 -5,1.75 0|b 0 0,.2 0 34,.3 0 -14,.44 0 -8,.7 0 36,.8 0 -14,.94 0 -8,1.18 0 60,1.3 0 -22,1.5 0 -20,1.75 0"
                + "|c 0 3,.2 1,.3 9,.44 8,.7 1,.8 9,.94 8,1.18 -1,1.3 13,1.5 12,1.75 3|n 0 12,.2 -6,.3 30,.44 24,.7 -6,.8 30,.94 24,1.18 -16,1.3 44,1.5 40,1.75 12|w 0 0,.2 14,.3 -8,.7 14,.8 -8,1.18 18,1.3 -10,1.75 0|u 1.18 0,1.24 5,1.3 0"
                + "|R 0 -8 8,.15 -12 10,1.5 -13 10,1.75 -8 8|L 0 8 -7,.15 13 -9,1.5 14 -9,1.75 8 -7"),
            // plants itself, the weapon driven down, a palm against the plates; stays so (StandPlant)
            [AbilityId.LastStand] = new KtClip("h 0 0,.14 -3 0 11,.28 2 0 -4,.5 1 0 -2|b 0 0,.14 0 48,.28 0 -18,.5 0 -6|l 0 8 -14 22,.14 8 -16 28,.34 23 -9 34,.5 22 -9 33|g 0 0,.2 0,.34 1"
                + "|c 0 3,.14 -1,.28 13,.5 9|n 0 12,.14 -12,.28 38,.5 22|w 0 0,.14 -14,.28 10,.5 20|u .08 0,.18 9,.27 0|R 0 -8 8,.18 -8 8 9,.28 -15 10 0|L 0 8 -7,.18 8 -7 10,.28 14 -9 0"),
            // the bridge hauled down by its chains
            [AbilityId.Drawbridge] = new KtClip("h 0 0,.13 -2 0 13,.22 -3 0 14,.34 4 0 -5,.58 3 0 -5,.84 0|b 0 0,.13 0 56,.22 0 62,.34 0 -20,.58 0 -18,.84 0|l 0 8 -14 22,.13 10 -14 54,.22 8 -14 55,.34 14 -12 12,.58 14 -12 12,.84 8 -13 22|g 0 0,.08 1,.6 1,.8 0"
                + "|c 0 3,.13 -1,.22 -1,.34 13,.58 12,.84 3|n 0 12,.13 -12,.22 -16,.34 44,.58 40,.84 12|u .2 0,.27 8,.34 0|R 0 -8 8,.27 -8 8 7,.34 -12 10 0,.58 -12 10,.84 -8 8|L 0 8 -7,.27 9 -7 8,.34 14 -9 0,.58 14 -9,.84 8 -7"),
            // waves it on from behind
            [AbilityId.TrojanHorse] = new KtClip("l 0 8 -14 22,.1 -16 -18 30,.2 -8 -17 50,.32 18 -11 48,.42 25 -7 32,.62 24 -8 30,.8 8 -13 22|g 0 0,.07 1,.62 1,.78 0|h 0 0,.42 -3 0 1,.62 -3 0 1,.8 0"
                + "|c 0 3,.1 6,.24 2,.42 8,.62 7,.8 3|n 0 12,.1 6,.24 -4,.42 30,.62 26,.8 12|w 0 0,.1 -44,.42 32,.62 28,.8 0|R 0 -8 8,.42 -13 9,.62 -13 9,.8 -8 8|L 0 8 -7,.2 8 -7 4,.4 16 -8 0,.62 16 -8,.8 8 -7"),
            [AbilityId.AegisStandard] = new KtClip(KcThrow),

            // --- Healer ---
            // the cross flung flat from across the chest
            [AbilityId.Consecrate] = new KtClip("l 0 10 -10 26,.08 6 4 34,.18 22 -12 34,.3 16 -20 34,.42 14 -18 30,.6 8 -13 22|g 0 0,.05 1,.44 1,.6 0|h 0 0,.18 -3 0 0,.42 -2 0 0,.6 0"
                + "|c 0 3,.08 6,.18 5,.42 5,.6 3|n 0 12,.08 18,.18 20,.42 14,.6 12|w 0 0,.08 38,.18 -12,.3 -32,.42 -26,.6 0|R 0 -8 8,.6 -8 8|L 0 8 -7,.08 8 -7 4,.18 15 -9 0,.42 15 -9,.6 8 -7"),
            // hauls them home by the arm, and plants the ward
            [AbilityId.GuardiansOath] = new KtClip("l 0 25 -8 28,.05 25 -8 28,.24 -4 -20 28,.4 -8 -19 30,.52 12 -12 14,.72 12 -12 14,.9 8 -13 22|g 0 1,.74 1,.9 0|h 0 0,.42 -1 0 6,.52 2 0 -3,.72 2 0 -3,.9 0|b 0 0,.42 0 16,.52 0 -12,.72 0 -10,.9 0"
                + "|c 0 8,.24 9,.4 6,.52 12,.72 11,.9 3|n 0 34,.05 34,.24 -10,.4 -14,.52 34,.72 30,.9 12|w 0 30,.24 -40,.4 -44,.52 8,.72 6,.9 0|R 0 -10 9,.24 -15 9,.44 -14 9,.52 -10 9,.9 -8 8|L 0 14 -8,.4 12 -8,.52 13 -9,.9 8 -7"),
            // down on a knee, the open hand out and lifted
            [AbilityId.LayOnHands] = new KtClip("l 0 10 -12 22,.1 14 -8 16,.26 23 -7 32,.6 22 -8 42,.7 22 -8 41,.9 8 -13 22|g 0 0,.06 1,.72 1,.88 0|h 0 0,.2 -2 0 -3,.66 -2 0 -3,.9 0"
                + "|c 0 3,.16 11,.4 10,.6 8,.7 8,.9 3|n 0 12,.16 32,.4 22,.6 8,.7 8,.9 12|w 0 0,.2 20,.6 22,.9 0|R 0 -8 8,.16 -15 8,.7 -15 8,.9 -8 8|L 0 8 -7,.16 14 -8,.7 14 -8,.9 8 -7"),
            // both the pane's edges drawn up out of the floor, then held off with the palm
            [AbilityId.SanctumGlass] = new KtClip("l 0 10 -13 20,.08 14 -14 10,.24 17 -13 50,.36 25 -7 36,.58 25 -7 35,.78 8 -13 22|g 0 0,.05 1,.6 1,.76 0|h 0 0,.08 0 0 -3,.24 -1 0 9,.36 -3 0 2,.58 -3 0 1,.78 0|b 0 0,.08 0 -8,.24 0 34,.36 0 12,.58 0 10,.78 0"
                + "|c 0 3,.08 11,.24 0,.36 6,.58 6,.78 3|n 0 12,.08 34,.24 -10,.36 18,.58 16,.78 12|w 0 0,.24 0,.36 28,.58 26,.78 0|R 0 -8 8,.36 -12 9,.58 -12 9,.78 -8 8|L 0 8 -7,.24 8 -7,.36 15 -8,.58 15 -8,.78 8 -7"),
            // its own blade to the sky; the great one follows it down (HallowedBladeFall: 0.6 s)
            [AbilityId.HallowedBlade] = new KtClip("h 0 0,.14 -1 0 13,.42 -1 0 15,.58 4 0 -5,.82 3 0 -5,1.05 0|b 0 0,.14 0 58,.42 0 66,.58 0 -22,.82 0 -20,1.05 0|l 0 8 -14 22,.14 2 -20 40,.42 2 -21 42,.58 6 -20 16,.82 6 -20 16,1.05 8 -13 22|g 0 0,.08 1,.84 1,1 0"
                + "|c 0 3,.14 0,.42 -2,.58 14,.82 13,1.05 3|n 0 12,.14 -12,.42 -18,.58 40,.82 36,1.05 12|u .1 0,.3 2,.44 6,.57 0|R 0 -8 8,.14 -6 8,.44 -8 8 4,.58 -15 9 0,.82 -15 9,1.05 -8 8|L 0 8 -7,.14 5 -7,.44 6 -7 5,.58 14 -9 0,.82 14 -9,1.05 8 -7"),
            // asks for them, head back; then sends them ahead, one after the other
            [AbilityId.HolyLanceRain] = new KtClip("l 0 8 -14 22,.14 4 -15 56,.42 4 -15 57,.54 22 -10 40,.62 16 -13 52,.74 24 -8 36,.96 22 -9 32,1.15 8 -13 22|g 0 0,.08 1,.98 1,1.12 0|h 0 0,.2 -2 0 -1,.96 -2 0 -1,1.15 0"
                + "|c 0 3,.14 0,.42 -1,.54 6,.62 3,.74 8,.96 7,1.15 3|n 0 12,.14 -14,.42 -18,.54 18,.62 4,.74 26,.96 22,1.15 12|w 0 0,.14 -12,.42 -14,.54 22,.62 8,.74 30,.96 26,1.15 0|R 0 -8 8,.42 -7 8,.54 -12 9,.96 -12 9,1.15 -8 8|L 0 8 -7,.42 6 -7,.54 14 -8,.96 14 -8,1.15 8 -7"),
            // a toast, and a bow
            [AbilityId.ChaliceOfLife] = new KtClip("l 0 10 -10 22,.1 14 -6 20,.26 14 -11 55,.5 14 -11 56,.68 18 -10 28,.86 18 -10 26,1.06 8 -13 22|g 0 0,.06 1,.88 1,1.02 0|h 0 0,.5 0,.68 -2 0 -2,.86 -2 0 -2,1.06 0"
                + "|c 0 3,.1 7,.26 -1,.5 -1,.68 8,.86 8,1.06 3|n 0 12,.1 20,.26 -10,.5 -12,.68 36,.86 34,1.06 12|w 0 0,.26 14,.5 14,.68 8,1.06 0|R 0 -8 8,.5 -5 8,.68 -12 8,.86 -12 8,1.06 -8 8|L 0 8 -7,.5 5 -7,.68 11 -8,.86 11 -8,1.06 8 -7"),
            [AbilityId.PilgrimsStandard] = new KtClip(KcThrow),

            // --- DPS ---
            // round with the blade all the way there (BladedTime)
            [AbilityId.BladedDive] = new KtClip("y 0 0,.05 130,.16 520,.26 690,.34 720|h 0 0,.06 4 0 0,.28 4 0 0,.5 0|c 0 6,.1 9,.24 9,.34 11,.44 9,.6 3|n 0 26,.1 24,.24 22,.34 34,.44 28,.6 12|w 0 0|u 0 2,.1 5,.24 5,.33 0|l 0 0 -24 30,.28 0 -24 30,.4 -8 -20 24,.56 8 -13 22|g 0 1,.4 1,.56 0"
                + "|R 0 -8 8 4,.14 -10 6 8,.26 -10 7 6,.34 -14 9 0,.44 -14 9,.6 -8 8|L 0 10 -6 4,.14 6 -7 5,.26 10 -7 6,.34 15 -8 0,.44 15 -8,.6 8 -7"),
            // the gauntlet flung down at their feet, and set behind the shoulder (GauntletBrace)
            [AbilityId.Gauntlet] = new KtClip("l 0 4 -20 40,.03 -10 -20 44,.1 24 -10 28,.16 20 -8 18,.24 14 2 30,.34 14 2 30,.5 8 -13 22|g 0 1,.36 1,.5 0|h 0 0,.1 -3 0 0,.24 -5 0 -2,.34 -5 0 -2,.5 0"
                + "|c 0 3,.03 2,.1 7,.24 12,.34 12,.5 3|n 0 0,.03 -8,.1 34,.24 38,.34 38,.5 12|w 0 -20,.03 -38,.1 34,.24 42,.34 42,.5 0|R 0 -9 9,.1 -13 9,.34 -16 9,.5 -8 8|L 0 6 -7 6,.1 15 -8 0,.34 13 -8,.5 8 -7"),
            // a fistful out of the pouch, scattered behind it
            [AbilityId.CaltropRun] = new KtClip("l 0 4 -14 18,.07 2 -13 17,.17 -18 -18 26,.25 -20 -8 22,.34 2 -13 17,.44 -18 -19 27,.52 -20 -9 22,.68 8 -13 22|g 0 0,.05 1,.54 1,.68 0"
                + "|c 0 3,.1 7,.52 7,.7 3|n 0 12,.1 34,.52 32,.7 12|w 0 0,.07 6,.2 -34,.34 4,.47 -34,.7 0|R 0 -8 8,.7 -8 8|L 0 8 -7,.7 8 -7"),
            // lobs the flare, then points at where it lands
            [AbilityId.CannonCall] = new KtClip("l 0 6 -16 18,.07 -8 -18 16,.17 16 -13 52,.24 14 -13 54,.34 26 -8 34,.6 25 -8 32,.78 8 -13 22|g 0 0,.04 1,.62 1,.76 0|h 0 0,.34 -3 0 0,.6 -3 0 0,.78 0"
                + "|c 0 3,.07 9,.17 0,.34 6,.6 6,.78 3|n 0 12,.07 26,.17 -8,.34 18,.6 16,.78 12|w 0 0,.07 -28,.17 14,.34 34,.6 32,.78 0|u .1 0,.16 3,.24 0|R 0 -8 8,.34 -12 9,.6 -12 9,.78 -8 8|L 0 8 -7,.17 9 -7 4,.3 15 -8 0,.6 15 -8,.78 8 -7"),
            // the horn to its lips, blown from the bottom of its lungs (VolBlastT to VolHornT)
            [AbilityId.WarhornVolley] = new KtClip("l 0 2 -16 20,.16 18 -5 46,.9 18 -5 48,1 14 -10 30,1.2 8 -13 22|g 0 0,.06 1,1 1,1.18 0|h 0 0,.2 -2 0 -3,.9 -2 0 -3,1.2 0|b 0 0,.2 0 -14,.9 0 -12,1.2 0"
                + "|c 0 3,.12 6,.2 1,.9 -1,1 5,1.2 3|n 0 12,.12 20,.2 -8,.6 -14,.9 -18,1 20,1.2 12|w 0 0,.2 12,.9 12,1.2 0|R 0 -8 8,.2 -10 9,.9 -10 9,1.2 -8 8|L 0 8 -7,.2 11 -9,.9 11 -9,1.2 8 -7"),
            // an arm up to call it down, and cut as it lands (BaFall)
            [AbilityId.Ballista] = new KtClip("l 0 8 -14 22,.12 2 -15 56,.44 2 -15 57,.6 25 -8 24,.8 24 -8 24,1 8 -13 22|g 0 0,.07 1,.82 1,.98 0|h 0 0,.2 -2 0 0,.8 -2 0 0,1 0"
                + "|c 0 3,.12 0,.44 -1,.6 10,.8 9,1 3|n 0 12,.12 -12,.44 -14,.6 34,.8 30,1 12|w 0 0,.12 -14,.44 -18,.6 32,.8 28,1 0|R 0 -8 8,.44 -8 8,.6 -14 9,.8 -14 9,1 -8 8|L 0 8 -7,.44 6 -7,.52 10 -7 5,.6 16 -8 0,.8 16 -8,1 8 -7"),
            [AbilityId.WarStandard] = new KtClip(KcThrow),
        };

        // the Gauntlet's charge: 0 to .2 all the way there, then into them
        static readonly KtClip KcCharge = new KtClip("l 0 14 2 30,.2 15 2 31,.25 17 1 34,.4 12 -8 26,.55 8 -13 22|g 0 1,.38 1,.54 0|h 0 -5 0 -2,.2 -5 0 -2,.25 -4 0 2,.55 0|c 0 9,.05 7,.2 7,.25 4,.36 9,.6 3|n 0 44,.05 48,.2 48,.25 30,.36 18,.6 12|w 0 44,.2 46,.25 56,.36 30,.6 0|u 0 0,.04 2,.18 2,.24 0"
            + "|R 0 -16 9,.05 12 7 7,.1 13 7 0,.15 -8 7 5,.2 -16 9 0,.36 -14 9,.6 -8 8|L 0 13 -8,.05 -12 -7 0,.1 -8 -7 7,.15 13 -7 5,.2 16 -8 0,.36 14 -8,.6 8 -7");

        /// Its newest cast, when it was called, or the charge that follows a Gauntlet.
        void KcSee(Player p, KcBody b, float now)
        {
            Effect cast = null, charge = null;
            foreach (var fx in FxOf(FxKind.Callout))
                if (fx.Kind == FxKind.Callout && (int)fx.Pos2.X == p.Id && (cast == null || fx.T < cast.T))
                    cast = fx;
            if (cast != null && cast != b.Cast)
            {
                b.Cast = cast;
                var id = (AbilityId)(int)cast.Pos2.Y;
                if (cast.T <= 0.15f && KcCasts.TryGetValue(id, out var clip))
                    KcGo(b, id, clip, now - cast.T);
            }
            foreach (var fx in FxOf(FxKind.GauntletCharge))
                if (fx.Kind == FxKind.GauntletCharge && fx.T < fx.Dur && Mathf.RoundToInt(fx.Radius) == p.Id && (charge == null || fx.T < charge.T))
                    charge = fx;
            if (charge != null && charge != b.Charge)
            {
                b.Charge = charge;
                if (b.Id == AbilityId.Gauntlet && now - b.At < 1f)  // (not the Rapier's Riposte, which goes by the same effect)
                    KcGo(b, b.Id, KcCharge, now - charge.T);
            }
        }

        static void KcGo(KcBody b, AbilityId id, KtClip clip, float at)
        {
            for (int i = 0; i < KtN; i++)  // (out of nothing: it begins where the clip does)
                b.From[i] = b.How > 0.01f && i != KtYaw ? b.Pose[i] : clip.At(i, 0f, KcRest.At(i, 0f, 0f));
            b.On0 = b.How;
            b.Id = id; b.Clip = clip; b.At = at;
        }

        /// KtTickAll, KtOf (`old`: only if it is an earlier moment's): last frame's cast taken off the pose again, before its weapon's moves go on from it.
        void KcOff(Player p, bool old = false)
        {
            if (p == null || p.Kit != Kit.Knight || !kcBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) || b.On == null || old && b.Clock == KtClock)
                return;
            for (int i = 0; i < KtN; i++)
                b.On.Now[i] -= b.Add[i];
            b.On.Stand = 0f;
            b.On = null;
        }

        /// KtOf: what it casts laid over its pose this frame, once. (Nothing for a lone figure in a menu.)
        KtBody KcLay(Player p, KtBody k)
        {
            if (k == null || PwLone || game == null || p.Kit != Kit.Knight)
                return k;
            int key = unchecked(p.Id + pwSalt);
            if (!kcBodies.TryGetValue(key, out var b))
                kcBodies[key] = b = new KcBody();
            if (b.On == k)
                return k;
            float now = KtClock;
            b.Clock = now;
            KcSee(p, b, now);
            bool stands = p.StandOn, sword = Game.ExcOn(p);
            if (stands && b.Id != AbilityId.LastStand)
                KcGo(b, AbilityId.LastStand, KcCasts[AbilityId.LastStand], now - 1f);  // (someone who joined late)
            float t = now - b.At, w = 0f;
            System.Array.Clear(b.Add, 0, KtN);
            b.Left = 0f;
            var v = b.Pose;
            if (sword)
            {
                w = KcSword(p, v);
                b.Id = AbilityId.Excalibur; b.At = now;
            }
            else if (b.Id == AbilityId.Excalibur)
                w = 1f - KtSoft(t / KcBack);
            else if (b.Clip != null && t >= 0f && (stands && b.Id == AbilityId.LastStand || t < b.Clip.End + KcBack))
            {
                var c = b.Clip;
                if (stands && b.Id == AbilityId.LastStand)
                {
                    if (t > c.End)
                        b.At = now - (t = c.End);  // (it stays as long as the plates do)
                }
                else if (c == KcCharge && b.Charge != null)
                {
                    float d = Mathf.Max(0.05f, b.Charge.Dur - 0.8f);  // (its Dur: the way there, and the dust)
                    t = t < d ? 0.2f * t / d : 0.2f + t - d;
                }
                float into = KtSoft((now - b.At) / KcInto);
                for (int i = 0; i < KtN; i++)
                {
                    float rest = KcRest.At(i, 0f, 0f), at = c.At(i, t, rest);
                    v[i] = b.From[i] + (at - b.From[i]) * (i == KtYaw ? 1f : into);
                }
                if (t >= c.End)
                    v[KtYaw] -= 360f * Mathf.Round(v[KtYaw] / 360f);  // (all the way round is where it began)
                w = (b.On0 + (1f - b.On0) * into) * (1f - KtSoft((t - c.End) / KcBack));
            }
            b.How = w;
            if (w <= 0.001f)
            {
                b.Swing = 0f; b.SwingAt = now;
                b.On = k;
                return k;
            }
            w *= 1f - Mathf.Clamp01(DodgeTuck(p) * 4f);

            // a swing under way keeps its weapon
            bool swings = !sword && (k.Stepped && now - k.At < k.Legs || p.Parrying || KnOn(p) && p.KnuckleMove != KnuckleMove.None);
            b.Swing = Mathf.MoveTowards(b.Swing, swings ? 1f : 0f, Mathf.Clamp(now - b.SwingAt, 0f, 0.1f) / 0.08f);
            b.SwingAt = now;
            bool km = KmSetOf(p) != null, wall = km && KmSetOf(p).Plate != null;
            float free = w * (1f - b.Swing), body = w * (1f - 0.5f * b.Swing), legs = k.Stepped ? 1f - Mathf.Clamp01((now - k.At - k.Legs) / 0.12f) : 0f;
            var a = b.Add;
            var n = k.Now;
            float left = -1f;  // (KtBodyLean turns it to its left by these)
            if (KtMirrors(p))
            {
                left = 1f;
                if (sword)  // (only the clips are in the mirror)
                    KcMirror(v);
                else if (b.Id == AbilityId.WarhornVolley)
                    v[KtLeft + 1] *= -1f;  // (the horn isn't either)
            }
            a[KtYaw] = left * v[KtYaw] * w; a[KtRoll] = left * v[KtRoll] * body; a[KtPitch] = v[KtPitch] * body; a[KtUp] = v[KtUp] * body;
            foreach (int i in KcBends)
                a[i] = (v[i] - n[i]) * body;
            for (int i = KtFootR; i < KtFootL + 3; i++)
                a[i] = (v[i] - n[i]) * (1f - b.Swing) * Mathf.Lerp(1f, w, legs);
            k.Stand = free;
            float tip = v[KtBlade + 1] * free * (wall ? 0.3f : 1f);
            if (km)  // (laid over its look, along the weapon)
            {
                for (int i = 0; i < 3; i++)
                    a[KtHand + i] = v[KtHand + i] * free;
                a[KtBlade] = v[KtBlade] * free + v[KtYaw] * w; a[KtBlade + 1] = tip;
                if (KmSetOf(p).OneHand)
                    a[TmBlade] = v[KtYaw] * w;
                b.Left = v[KtGrip] * (KmSetOf(p).OneHand ? w * (1f - 0.4f * b.Swing) : free);
                b.Hand = KtV(v, KtLeft);
            }
            else  // (its hands and blade stand where they are said to)
            {
                a[KtHand + 2] = v[KtHand + 2] * free; a[KtBlade + 1] = tip;
                float off = v[KtGrip] * free;
                for (int i = 0; i < 3; i++)
                    a[KtLeft + i] = (v[KtLeft + i] - n[KtLeft + i]) * off;
                a[KtGrip] = -n[KtGrip] * off;
            }
            for (int i = 0; i < KtN; i++)
                n[i] += a[i];
            b.On = k;
            return k;
        }
        static readonly int[] KcBends = { KtCrouch, KtLean, KtTwist, KtSide };

        static void KcMirror(float[] v)
        {
            v[KtYaw] *= -1f; v[KtTwist] *= -1f; v[KtSide] *= -1f;
            for (int i = 0; i < 3; i++)
            {
                float r = v[KtFootR + i], way = i == 1 ? -1f : 1f;
                v[KtFootR + i] = way * v[KtFootL + i]; v[KtFootL + i] = way * r;
            }
        }

        /// Excalibur: the whole body behind each swing of it, and up under a Judgement. How far it is into it.
        float KcSword(Player p, float[] v)
        {
            int no = Game.ExcSwingNo(p);
            float k = p.ExcSwing - no, side = no % 2 == 1 ? 1f : -1f, draw = Mathf.Clamp01(p.ExcAge / Game.ExcDraw);
            for (int i = 0; i < KtN; i++)
                v[i] = KcRest.At(i, 0f, 0f);
            bool judge = no > 0 && Game.ExcIsJudge(no) && k > 0f;
            float to = no == 0 ? -1f : side;  // which side the sword is on
            if (p.ExcAge < Game.ExcDraw)
            {
                v[KtCrouch] = Mathf.Lerp(9f, 2f, KtSoft(draw)); v[KtLean] = Mathf.Lerp(24f, -8f, KtSoft(draw)); v[KtTwist] = -30f * draw;
            }
            else if (judge)
            {
                float up = KtSoft(Mathf.Clamp01(k / 0.45f)), down = KtSoft(Mathf.Clamp01((k - 0.45f) / 0.22f));
                v[KtCrouch] = Mathf.Lerp(Mathf.Lerp(4f, -2f, up), 13f, down); v[KtLean] = Mathf.Lerp(Mathf.Lerp(12f, -22f, up), 44f, down);
                v[KtUp] = 7f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((k - 0.2f) / 0.4f));
            }
            else
            {
                float at = no > 0 && k > 0f ? -side + 2f * side * (1f - Mathf.Pow(1f - Mathf.Clamp01(k), 3f)) : to * 0.7f, mid = 1f - Mathf.Abs(at);
                v[KtTwist] = 42f * at; v[KtYaw] = 24f * at; v[KtSide] = 9f * at;
                v[KtCrouch] = 5f + 5f * Mathf.Max(0f, mid); v[KtLean] = 14f + 16f * Mathf.Max(0f, mid);
                float step = Mathf.Clamp01(0.5f + 0.5f * at);  // (the foot on the side it comes from steps in)
                v[KtFootR] = Mathf.Lerp(13f, -12f, step); v[KtFootL] = Mathf.Lerp(-12f, 13f, step);
                return KtSoft(p.ExcAge / 0.1f);
            }
            v[KtFootR] = -13f; v[KtFootR + 1] = 9f; v[KtFootL] = 13f; v[KtFootL + 1] = -9f;
            return KtSoft(p.ExcAge / 0.1f);
        }

        /// BmHero: both its hands on Excalibur's grip, which its look places. False: it has none.
        bool KcSwordHands(Player p, ref Vector3 rh, ref Vector3 lh)
        {
            if (!fxOn || p.Kit != Kit.Knight || p.Weapon == null || PwLone || !Game.ExcOn(p))
                return false;
            ExcPose(p, out float ang, out _, out _);
            float u = p.Def.BodyR / 18f * MsHeroU, a = ang - p.Aim, r = (p.Def.BodyR - 4f) / u;
            Vector3 way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), at = way * r + Vector3.forward * MsHeldZ;
            rh = at - way * 1f; lh = at - way * 7f;
            return true;
        }

        /// KmShape: the left hand, and the shield on it, off to its cast.
        void KcHand(Player p, int shield, int l)
        {
            if (l < 0 || !kcBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) || b.On == null || b.Left <= 0f)
                return;
            var w = wpItems[l];
            Vector3 by = (b.Hand - w.At) * b.Left;
            w.At += by;
            w.X = Vector3.Lerp(w.X, Vector3.forward, 0.8f * b.Left).normalized;
            wpItems[l] = w;
            if (shield >= 0)
            {
                w = wpItems[shield];
                w.At += by;
                wpItems[shield] = w;
            }
        }
    }
}
