using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Ninja's own body in the 3D view (Docs/NinjaMoves3D.md): how each role stands, runs and dodges, what its whole body does with each weapon
    /// (the Katana has KatanaMoves.cs, its casts NinjaKatana.cs) and the hand signs of its abilities. Drawing only, everyone's Ninja on every screen: what starts a move is what each
    /// screen sees anyway (a shot leaving the hand, a combo's effect, an ability's name). In KatanaMoves.cs's language (KtNames), with these channels its own way:
    ///   g  a hand sign: 1 two fingers up on the left hand, 2 both hands together
    ///   B  what a swung weapon's flat swing is tipped by: nose down, right side down (degrees);  E  and lifted
    ///   e  the weapon put away on the back (both hands free)
    /// What the model's own hands hold (stars, needles, charms, ...) goes with the right hand (h, b); a swung weapon keeps its look's hands.
    public partial class ArenaApp
    {
        /// A pose, or a move: read once.
        sealed class NjMove
        {
            readonly string s;
            readonly float from, to;
            KtClip c;
            NjMove(string s, float from = 0f, float to = 0f) { this.s = s; this.from = from; this.to = to; }
            public static implicit operator NjMove(string s) => new NjMove(s);
            /// What goes on in `s` from one time to another.
            public static NjMove Part(string s, float from, float to) => new NjMove(s, from, to);
            public KtClip Clip => c ?? (c = to > 0f ? new KtClip(s).Part(from, to) : new KtClip(s));
        }

        sealed class NjBody
        {
            public readonly KtBody K = new KtBody();
            public WeaponId Weapon;
            public readonly float[] Rest = new float[KtN], Was = new float[KtN];
            public KtClip Clip;
            public int Kind, Shots;           // Kind: 0 none, 1 a weapon's move, 2 a cast, 3 a Dodge
            public float At = -9f, Set = -9f, Into = 0.035f, Wound, Legs, Clock = -99f, Run, HandL, HandR;
            public V2 Mv;
            // what this screen last saw it do
            public Effect Step, Cast;         // its combo's newest step, its newest ability
            public object Press;              // the Bo Staff's newest (BoPress)
            public float Threw = -9f, Took = -9f, Gap;  // its newest throw, the one its body last made, the time between two
            public float Orbit = -1f;         // the Fuma Shuriken's last lash
            public float Turned;              // the Kusarigama's KsBody.Yaw in Now, or how far the Bo Staff's has it off its aim
            public AbilityId Keeps; public float Keep, Swept = -9f; public int Presses;  // (NinjaUltimates.cs)
            public KtBody On; public float Swing;  // the Katana's pose its cast is laid on, and how far a swing has that back (NinjaKatana.cs)
            // its Alt (NinjaAlts.cs): on, the move it's in is one; the Paper Serpent held and the last Torii Gate; the kunai's mark, and where it was itself
            public bool AltOn, Alt, Charm;
            public bool Pair, Rode; public float Draws, Rides, Cups;  // the Shuriken's (StarMoves.cs): its newest throw was two stars; on the Great Star a frame ago; how far into drawing a route, riding it, waiting for its stars
            public int Gate;
            public float AltKeep, MarkAt = -9f;
            public Effect AltFx; public V2 Mark, MarkBy;
        }
        readonly Dictionary<int, NjBody> njBodies = new Dictionary<int, NjBody>();

        bool NjHas(Player p) => In3D && fxOn && HeroBlender && p != null && p.Weapon != null && p.Kit == Kit.Ninja && p.Weapon.Id != WeaponId.Katana && !p.Downed;
        bool NjOn(Player p) => NjHas(p) && WpReady;
        NjBody NjOf(Player p) => njBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) && b.Weapon == p.Weapon.Id && b.Clock == KtClock ? b : NjTick(p);

        /// `p`'s with the weapon in hand (each menu preview's figure has its own: pwSalt).
        NjBody NjBodyFor(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!njBodies.TryGetValue(key, out var b) || b.Weapon != p.Weapon.Id)
                njBodies[key] = b = new NjBody { Weapon = p.Weapon.Id };
            return b;
        }

        /// Its weapon is swung by its own look (the arms with it, or in the model's hands: the Twin Tessen).
        bool NjSwung(Player p) => p.Weapon.Id == WeaponId.TwinTessen || LookDrawsArms(p);

        // --- Standing, running and dodging, by role -------------------------------------------------------------------------------

        static readonly NjMove[] NjStand =
        {
            // Tank: the iron gate, side on in a long low bow
            "h 0 -8 19 33|b 0 150 40|l 0 20 -4 26|c 0 7|n 0 12|w 0 44|s 0 -4|R 0 -14 8|L 0 12 -6|B 0 0 0|E 0 0",
            // Healer: the crane, on one leg with its wings out
            "h 0 13 15 33|b 0 -10 20|l 0 -2 -25 33|u 0 .6|c 0 -1.5|n 0 3|w 0 14|s 0 3|R 0 0 1.5 0|L 0 5 -4 10.5|B 0 0 0|E 0 0",
            // DPS: three points down, the blade cocked behind
            "h 0 -11 15 27|b 0 160 25|l 0 15 -9 6|c 0 8|n 0 44|w 0 24|s 0 -6|R 0 -11 8|L 0 9 -8|B 0 0 0|E 0 0",
        };

        static readonly NjMove[] NjRun =
        {
            // the low stalk, arms wide
            "h 0 2 22 17|b 0 80 -10|l 0 2 -22 17|c 0 6.5|n 0 34|w 0 0|s 0 0|B 0 0 12|E 0 -2",
            // the light step, wings back
            "h 0 -9 21 31|b 0 150 20|l 0 -9 -21 31|c 0 -1|n 0 20|w 0 0|B 0 0 0|E 0 0",
            // the shinobi run, both arms streaming behind
            "h 0 -17 9 25|b 0 175 12|l 0 -17 -9 25|c 0 3.5|n 0 48|w 0 0|B 0 0 0|E 0 0",
        };

        /// The body in a Dodge (the whole figure's turn: NjDodgeLean).
        static readonly NjMove[] NjDodge =
        {
            // the knee slide, a palm on the floor
            "h 0 -10 16 28,.05 -13 18 30,.24 -13 18 30,.36 -8 19 33|b 0 150 20,.24 150 20,.36 150 40|l 0 6 -14 20,.05 4 -20 7,.24 4 -20 7,.36 20 -4 26|g 0 0|c 0 7,.05 10.5,.24 10.5,.36 7|n 0 10,.05 14,.24 14,.36 12|w 0 0,.05 -24,.24 -24,.36 44|u 0 0"
                + "|R 0 2 14,.05 13 8 0,.24 13 8 0,.36 -14 8|L 0 2 -14,.05 -9 -7 -.5,.24 -9 -7 -.5,.36 12 -6|B 0 0 0,.05 -6 14,.24 -6 14,.36 0 0|E 0 0,.05 -4,.24 -4,.36 0",
            // the crane's leap, split and turning
            "h 0 2 16 40,.06 3 21 44,.24 3 21 44,.36 13 15 33|b 0 60 40|l 0 2 -16 40,.06 -3 -23 40,.24 -3 -23 40,.36 -5 -24 40|g 0 0|c 0 -2|n 0 0,.08 10,.24 6|w 0 0|u 0 0"
                + "|R 0 0 2,.07 15 1.5 11,.22 15 1.5 11,.36 0 1.5 0|L 0 0 -3,.07 -14 -2 11,.22 -14 -2 11,.36 5 -4 10.5|B 0 0 0|E 0 0,.08 8,.24 8,.36 0",
            // the swallow, corkscrewing along flat
            "h 0 6 4 30,.05 7 -5 27,.22 7 -5 27,.34 -11 15 27|b 0 60 40|l 0 6 -4 30,.05 9 5 24,.22 9 5 24,.34 15 -9 6|g 0 0|c 0 -1,.24 -1,.34 8|n 0 6,.22 0,.34 40|w 0 0|u 0 0"
                + "|R 0 0 2,.05 -2 2 -1,.2 -2 2 -1,.34 -11 8 0|L 0 0 -2,.05 -5 -2 2,.2 -5 -2 2,.34 9 -8 0|B 0 0 0|E 0 0",
        };

        /// DodgeLean for a Ninja: the figure turned for its role's own Dodge.
        bool NjDodgeLean(Player p, float k, V2 way)
        {
            if (!NjHas(p))
                return false;
            float on = DodgeIn(k), ease = 1f - (1f - k) * (1f - k), hop = Mathf.Sin(MathX.Pi * Mathf.Min(1f, k * 1.1f)), u = p.Def.BodyR / 18f * MsHeroU, mid = 21f * u;
            float to = MathX.WrapPi(way.Angle - p.Aim), quick = 1f - Mathf.Pow(1f - k, 3f), home = Mathf.Clamp01((k - 0.6f) / 0.4f);
            home = home * home * (3f - 2f * home);
            float face = to * Mathf.Clamp01(quick * 2.2f) * (1f - home);  // (it faces where it goes, and back to the aim)
            switch ((int)p.Role)
            {
                case 0: LeanAbout(way, -0.42f * on, face, 1f, 1f, 6f * u, 6f * u); break;
                case 1: LeanAbout(way, 0.16f * on, face + MathX.Tau * ease, 1f, 1f, mid, mid + 22f * u * hop); break;
                default: LeanAbout(way, 1.42f * on, face + 2f * MathX.Tau * ease, 1f, 1f, 22f * u, Mathf.Lerp(22f * u, 27f * u, on)); break;
            }
            return true;
        }

        // --- The weapons ----------------------------------------------------------------------------------------------------------

        /// Each weapon's moves, in the order they come (a combo's by its step).
        static readonly Dictionary<WeaponId, NjMove[]> NjFire = new Dictionary<WeaponId, NjMove[]>
        {
            [WeaponId.Shuriken] = new NjMove[]
            {
                // over the top, off the back foot
                "h 0 -8 13 38,.03 -10 12 41,.075 16 2 44,.11 26 -4 28,.16 19 -15 19,.24 14 -12 20|b 0 150 40,.075 10 40,.11 -10 -10,.16 -60 -30|l 0 18 -8 30,.05 14 -12 28,.12 -10 -14 22,.24 -8 -13 24"
                    + "|c 0 3,.05 2,.11 8,.24 7|n 0 0,.04 -8,.11 42,.24 34|w 0 34,.04 42,.11 -40,.24 -30|s .04 -8,.11 6,.24 0|R 0 -11 7,.05 -10 7 2,.11 -13 7 1|L 0 6 -6,.05 10 -6 5,.11 14 -6 0",
                // back across, low from the left hip
                "h 0 0 -16 20,.03 -3 -16 19,.08 22 -4 25,.11 25 10 28,.16 14 24 32,.24 10 23 31|b 0 -120 0,.08 -20 5,.11 30 8,.16 90 20|l 0 6 -14 24,.08 -6 -18 26,.24 -8 -18 27"
                    + "|c 0 7,.05 9,.11 6,.24 5|n 0 34,.05 40,.11 24,.24 20|w 0 -44,.04 -52,.11 34,.24 36|s 0 -6,.11 6|R 0 10 7,.05 12 8 3,.11 15 8 0|L 0 -10 -7,.11 -13 -6 1",
                // round in the air, and out of the turn
                "h 0 8 -10 24,.06 0 -16 23,.11 25 8 28,.17 12 22 30,.32 -6 18 28|b 0 -90 0,.06 -120 0,.11 10 0,.17 80 10|l 0 4 -8 24,.11 -4 -20 32,.32 -8 -18 28|y 0 0,.07 -30,.11 6,.3 360|u .07 0,.12 9,.19 19,.25 16,.31 0"
                    + "|c 0 6,.07 10,.17 0,.31 9,.4 7|n 0 26,.07 30,.17 6,.31 38,.4 34|w 0 -20,.07 -34,.11 20,.32 20|R 0 -6 7,.11 -6 7 1,.19 -2 5 6,.31 -10 9 0|L 0 6 -7,.07 9 -7 2,.19 7 -6 11,.31 10 -8 0",
            },
            [WeaponId.DragonFangKunai] = new NjMove[]
            {
                // underhand, a long lunge under it
                "h 0 -14 14 18,.03 -16 14 17,.08 12 8 14,.11 27 2 25,.16 24 -2 33,.25 16 2 28|b 0 180 -20,.08 20 -30,.11 0 5,.16 -10 40|l 0 14 -8 28,.11 -12 -14 24,.25 -10 -13 24"
                    + "|c 0 5,.05 7,.11 10,.25 8|n 0 30,.05 34,.11 40,.25 32|w 0 40,.04 48,.11 -26,.25 -14|R 0 -10 7,.11 -16 7 .5,.25 -14 7|L 0 6 -6,.05 12 -6 4,.11 18 -6 0,.25 14 -6",
                // from behind the ear, up on the front foot
                "h 0 -4 16 40,.035 -8 15 43,.08 18 4 40,.11 27 -2 27,.16 18 -14 17,.25 10 -12 18|b 0 150 60,.08 10 30,.11 0 -5,.16 -50 -50|l 0 20 -4 34,.11 -8 -16 22,.25 -8 -14 24"
                    + "|u .03 0,.07 4,.11 0|c 0 1,.04 -1,.11 7,.25 7|n 0 -6,.04 -14,.11 46,.25 36|w 0 38,.04 48,.11 -42,.25 -20|R 0 -9 7,.07 -10 7 7,.11 -9 7 9,.17 -4 7 5,.25 -10 7 0|L 0 9 -6,.07 10 -5 1,.11 12 -5 0",
            },
            [WeaponId.FumaShuriken] = new NjMove[]
            {
                // wound right round, and let go like a discus
                "h 0 4 22 24,.12 -14 22 22,.17 -17 20 24,.27 16 20 27,.31 26 6 28,.38 14 -16 34,.6 -4 17 32|b 0 60 0,.15 130 -10,.27 40 0,.31 0 5,.38 -70 20,.6 130 40|l 0 12 -8 28,.12 20 -4 27,.27 -8 -20 26,.38 -14 -16 24,.6 18 -6 26"
                    + "|y 0 0,.12 34,.16 40,.31 -360|u .15 0,.22 6,.31 0|c 0 7,.14 10,.22 3,.31 11,.6 8|n 0 14,.14 20,.31 34,.6 18|w 0 20,.14 46,.31 -34,.6 34|s 0 0,.14 10,.31 -10,.6 0"
                    + "|R 0 -6 13,.14 -10 13,.22 -2 9 5,.31 -14 11 0,.6 -13 9|L 0 6 -13,.14 8 -13 2,.22 4 -9 6,.31 15 -11 0,.6 12 -7",
                // the Orbit stance: the star lashed out across, and back
                "h 0 -6 22 32,.04 -8 22 32,.13 26 8 28,.22 18 -14 27,.4 -4 18 32|b 0 120 20,.13 0 0,.22 -70 -10,.4 140 40|l 0 16 -6 28,.13 -8 -18 25,.4 17 -6 26|c 0 7,.04 6,.13 10.5,.4 7|n 0 8,.04 2,.13 32,.4 13|w 0 44,.04 52,.13 -34,.22 -38,.4 34|s 0 0|R 0 -13 9,.13 -15 9,.4 -14 8|L 0 11 -6 2,.13 15 -7 0,.4 12 -6",
                "h 0 14 -16 26,.04 10 -18 25,.13 24 12 30,.22 8 25 33,.4 -6 19 33|b 0 -110 0,.13 10 5,.22 90 30,.4 150 40|l 0 12 -12 26,.13 -6 -20 28,.4 17 -6 26|c 0 9,.04 10.5,.13 6,.4 7|n 0 26,.04 32,.13 12,.4 12|w 0 -34,.04 -42,.13 40,.22 46,.4 44|s 0 0|R 0 -13 9,.4 -14 8|L 0 13 -7 0,.4 12 -6",
                // and all of them flung round: off the floor in a turn
                "h 0 0 14 26,.08 -4 10 24,.2 0 26 32,.4 0 26 30,.56 -6 19 32|b 0 90 0,.4 90 10,.56 150 40|l 0 10 -8 28,.08 8 4 24,.2 0 -26 32,.4 0 -26 30,.56 18 -6 27|y 0 0,.08 -24,.42 360|u .06 0,.2 7,.32 7,.42 0|c 0 7,.08 11,.2 2,.42 11,.6 7|n 0 14,.08 22,.2 2,.42 22,.6 13"
                    + "|w 0 0,.42 0,.6 40|R 0 -8 12 0,.08 -6 13 0,.2 -3 8 7,.34 -6 12 4,.42 -12 13 0,.6 -13 9|L 0 8 -12 0,.08 8 -12 0,.2 4 -7 8,.34 8 -12 4,.42 13 -13 0,.6 12 -7",
            },
            [WeaponId.AcupunctureNeedles] = PinMoves,  // NeedleMoves.cs
            [WeaponId.SpiritFan] = new NjMove[]  // Updraft (Core/SpiritFan.cs): each goes on from the last one's end
            {
                // the draw: reached out to them, and everything hauled back past the shoulder
                "h 0 13 15 33,.07 24 6 31,.13 28 0 28,.24 6 20 34,.34 -9 22 42,.46 -6 20 30,.56 -3.8 16.1 10|b 0 -10 20,.07 0 10,.13 0 -4,.24 80 20,.34 150 50,.46 150 0,.56 121.5 -44.8|l 0 -2 -25 33,.13 -10 -18 32,.34 20 -6 34,.56 14.1 -13 20.1"
                    + "|y 0 0,.13 -18,.34 42,.56 45.9|u 0 0,.5 0,.56 1.3|c 0 0,.13 4,.34 6,.56 11.5|n 0 4,.13 18,.34 -10,.56 29|w 0 0,.13 -20,.34 36,.56 26.2"
                    + "|R 0 0 1.5 0,.13 -8 6 0,.34 -10 8 0,.56 -7.5 8.7 0|L 0 5 -4 10,.13 12 -6 0,.34 8 -8 0,.56 8.8 -7.9 0.1",
                // the lift: wound low, scooped up off the floor, and a turn on one foot with the fan held high
                "h 0 -6 17.9 15.5,.08 6 14 8,.16 22 6 24,.24 12 3 54,.34 5 5 60,.54 4 6 59,.64 -2 10 52|b 0 144.1 -32.6,.08 60 -50,.16 0 -5,.24 0 60,.34 0 88,.54 0 84,.64 0 96|l 0 16.7 -11.2 20.4,.16 -8 -20 24,.34 -6 -22 30,.64 4 -10 46"
                    + "|y 0 47.9,.16 -24,.38 -360|u 0 0.2,.16 5,.34 3,.58 0,.64 2.5|c 0 11.9,.16 1,.34 -3,.54 -2,.64 9|n 0 28.9,.16 6,.34 -12,.64 10|w 0 31.1,.16 -24,.34 0"
                    + "|R 0 -8.3 9 0,.16 -3 4 0,.34 0 3 0,.64 -4 6 0|L 0 9 -8 0,.16 5 -5 2,.34 4 -4 12,.54 4 -4 12,.64 5 -6 0",
                // the downburst: a leap, over the head, and the open fan flat on the floor
                "h 0 0.7 8.7 54.4,.04 -2 10 52,.16 -7 6 60,.24 10 1 58,.3 27 1 12,.5 26 1 11,.83 15 12 28|b 0 0 89.3,.04 0 96,.16 0 130,.24 0 70,.3 0 -16,.5 0 -16,.83 -5 12|l 0 3.6 -11.8 43.2,.04 4 -10 46,.16 -5 -5 60,.24 10 -3 58,.3 25 -4 13,.5 24 -4 12,.83 -2 -22 30"
                    + "|y 0 0|u 0 0.3,.06 4,.18 30,.24 28,.3 0|c 0 5.2,.04 9,.16 -3,.3 13,.5 12,.83 2|n 0 8.9,.04 10,.16 -18,.3 44,.5 38,.83 6|w 0 0"
                    + "|R 0 -3.2 5.9 0,.04 -4 6 0,.18 -10 6 8,.3 -10 8 0,.5 -10 8 0,.83 0 2 0|L 0 4.5 -5.1 4.2,.04 5 -6 0,.18 6 -7 10,.3 14 -9 0,.5 14 -9 0,.83 6 -4 6",
            },
            [WeaponId.Ofuda] = new NjMove[]
            {
                // the Paper Serpent: drawn back past the ear and poured out of both hands
                "h 0 2 20 34,.12 -8 16 40,.22 26 6 30|b 0 60 40,.22 0 10|l 0 2 -18 30,.12 -10 -14 34,.22 14 -6 27|c 0 3,.12 0,.22 8|n 0 2,.12 -12,.22 20|w 0 10,.12 34,.22 -16|s 0 0|g 0 0|u 0 0|R 0 -4 6 0,.12 -8 8 0,.22 -13 9 0|L 0 8 -6 4,.22 13 -7 0",
            },
            [WeaponId.TwinTessen] = new NjMove[]
            {
                "B 0 -16 -22,.1 14 24,.2 8 16|E 0 -5,.1 3|c 0 4,.1 2|n 0 16,.1 6|w 0 30,.1 -34,.2 -26|s 0 8,.1 -8|u 0 0|R 0 -8 5 0,.1 -10 4 3|L 0 8 -5 0|l 0 0 0 0",
                "B 0 -16 22,.1 14 -24,.2 8 -16|E 0 -5,.1 3|c 0 4,.1 2|n 0 16,.1 6|w 0 -30,.1 34,.2 26|s 0 -8,.1 8|u 0 0|R 0 8 5 0|L 0 -8 -5 0,.1 -10 -4 3",
                "B 0 -20 0,.12 16 0,.24 12 0|E 0 4,.12 -3|c 0 0,.06 -2,.12 7,.24 6|n 0 -10,.06 -16,.12 34,.24 26|w 0 0|u .02 0,.07 7,.12 0|R 0 -4 4 4,.12 -11 6 0|L 0 6 -4 9,.12 13 -5 0",
                "B 0 0 10,.18 0 -10,.36 0 0|E 0 0,.1 6,.3 0|c 0 2,.05 6,.14 -2,.36 3|n 0 6|w 0 0|r 0 0,.18 -10,.36 0|u .04 0,.16 14,.24 13,.36 0|R 0 0 2 0,.12 -3 3 6,.24 3 2 8,.36 0 3 0|L 0 5 -4 8,.12 9 -7 13,.24 -9 -7 13,.36 -5 -4 0",
                "B 0 12 0,.12 -16 0,.3 -12 0|E 0 -4,.12 6|c 0 7,.12 -2,.3 -1|n 0 34,.12 -16,.3 -10|w 0 0|u .06 0,.14 6,.24 0|R 0 -4 4 0|L 0 6 -4 0,.12 8 -3 12,.3 7 -3 11,.42 3 -4 9",
            },
            [WeaponId.Kusarigama] = KsMoves,  // KusariMoves.cs
            [WeaponId.BoStaff] = System.Array.ConvertAll(BoPoses.Moves, m => (NjMove)m.Body),  // by slot (BoStaffPose.cs)
            [WeaponId.Nodachi] = new NjMove[]  // Arashi's four and Surge, Mamori's four and Ebb (NodachiMotion.cs)
            {
                // Hikizuri: bent over the point as it drags, then up off both feet with it
                "B 0 0 18,.16 4 26,.24 4 30,.33 -12 34,.42 -22 30,.56 -16 14,.76 0 0|E 0 -3,.16 -7,.24 -6,.33 0,.42 7,.76 0|c 0 8,.16 12.5,.24 11,.36 3,.5 4,.76 7|n 0 20,.16 34,.24 26,.38 -4,.76 13|w 0 36,.16 54,.28 10,.4 -46,.5 -44,.76 30|s 0 6,.16 12,.4 -12,.76 0|u .26 0,.36 5,.44 0"
                    + "|R 0 -12 12 0,.2 -12 12 0,.3 2 12 6,.38 15 11 0,.52 15 11 0,.64 0 11 4,.76 -13 9|L 0 9 -12,.3 4 -12 0,.52 4 -12 0,.76 12 -7",
                // Kesagiri: from over the left shoulder, a long step under it
                "B 0 -14 30,.14 -26 44,.22 -20 46,.34 14 40,.46 16 30,.74 0 0|E 0 8,.14 14,.22 12,.34 -5,.46 -6,.74 0|c 0 4,.14 0,.34 12,.5 11,.74 7|n 0 0,.14 -18,.34 40,.5 32,.74 13|w 0 -34,.14 -50,.22 -30,.34 42,.5 44,.74 36|u .1 0,.2 6,.3 0"
                    + "|R 0 14 11,.16 10 11 0,.34 -14 13 0,.74 -13 9|L 0 2 -12,.14 2 -11 7,.22 10 -11 8,.3 19 -12 0,.5 19 -12 0,.74 12 -7",
                // Tatsumaki: the whole body thrown round the blade, twice
                "y .12 0,.2 -30,.46 -380,.74 -720|B 0 6 8,.2 0 16,.46 0 -14,.74 0 16,.98 0 0|E 0 -3,.2 -4,.46 5,.74 -2,.98 0|c 0 10,.14 12,.26 5,.46 1,.62 6,.76 11,.98 7|n 0 22,.2 20,.5 6,.76 22,.98 13|w 0 40,.14 48,.22 10,.74 -10,.98 30|s .14 0,.24 -14,.66 -14,.8 0|u .2 0,.34 9,.44 11,.58 7,.72 0"
                    + "|R 0 -12 12,.2 -6 13 0,.34 -3 11 9,.6 -3 11 7,.74 -12 13 0,.98 -13 9|L 0 9 -12,.24 4 -12 0,.36 3 -7 3,.6 3 -7 2,.72 12 -12 0,.98 12 -7",
                // Kabuto-wari: up off the floor, it goes back over the head; all of it down the middle
                "B 0 0 0,.18 -50 10,.34 -138 0,.5 -158 0,.56 -70 0,.6 11 0,.92 12 0,1.3 0 0|E 0 0,.18 4,.34 12,.5 15,.6 -4,.92 -5,1.3 0|c 0 9,.16 13,.28 0,.5 -3,.6 14,.9 12.5,1.3 7|n 0 20,.16 30,.34 -22,.5 -34,.6 58,.9 50,1.3 13|w 0 30,.34 0,.9 0,1.3 38|s 0 0|u .18 0,.34 26,.44 30,.52 24,.6 0"
                    + "|R 0 -10 12,.18 -10 12 0,.34 -14 9 8,.5 -15 9 12,.6 -15 13 0,.92 -15 13 0,1.3 -13 9|L 0 10 -12,.18 9 -12 0,.34 6 -8 14,.5 8 -8 14,.6 17 -13 0,.92 17 -13 0,1.3 12 -7",
                // Surge: through them low, and up across on the far side
                "B 0 0 14,.09 2 20,.18 2 26,.34 -16 28,.48 -12 12,.72 0 0|E 0 0,.09 -5,.18 -4,.34 7,.72 0|c 0 8,.08 12,.2 9,.34 5,.5 7,.72 7|n 0 18,.08 42,.2 38,.34 4,.72 13|w 0 40,.1 56,.34 -46,.48 -40,.72 36|u .05 0,.12 5,.22 0"
                    + "|R 0 -14 10,.1 -18 9 4,.22 14 11 0,.46 15 11 0,.72 -13 9|L 0 12 -8,.1 16 -9 3,.24 -12 -11 0,.46 -12 -11 0,.72 12 -7",
                // Kasumi-zuki
                "B 0 -4 0,.08 -6 0,.2 4 0|E 0 0|c 0 5,.08 4,.18 11,.38 7|n 0 0,.08 -8,.18 34,.38 13|w 0 26,.08 34,.18 -30,.38 32|R 0 -10 11,.18 -17 9,.38 -14 9|L 0 8 -10,.1 12 -9 4,.18 18 -8 0,.38 12 -7",
                // Suriage: a short turn of the wrists
                "B 0 0 -6,.09 4 -14,.13 2 -16,.27 -16 -22,.36 -14 -12,.54 0 0|E 0 6,.09 3,.27 9,.36 10,.54 8|c 0 7,.09 11,.25 4,.34 5,.54 7|n 0 4,.09 16,.25 -4,.54 6|w 0 10,.09 -42,.27 42,.36 38,.54 38"
                    + "|R 0 -13 9,.54 -14 8|L 0 11 -7,.1 12 -8 3,.2 17 -9 0,.38 17 -9 0,.54 13 -6",
                // Tsuka-ate
                "B 0 -4 0,.08 -6 0,.2 4 0|E 0 0|c 0 5,.08 4,.18 11,.38 7|n 0 0,.08 -8,.18 34,.38 13|w 0 26,.08 34,.18 -30,.38 32|R 0 -10 11,.18 -17 9,.38 -14 9|L 0 8 -10,.1 12 -9 4,.18 18 -8 0,.38 12 -7",
                // Issen: drawn back to the hip and held; one cut, too quick to see
                "B 0 0 0,.16 6 -6,.42 8 -6,.49 -2 6,.78 -4 6,1.14 0 0|E 0 6,.16 -3,.42 -5,.49 1,.78 2,1.14 8|c 0 7,.16 11,.42 13,.49 11.5,.78 11,1.14 8|n 0 6,.16 22,.42 30,.49 36,.78 30,1.14 6|w 0 30,.16 56,.42 62,.49 -44,.78 -42,1.14 40|s 0 0"
                    + "|R 0 -13 9,.16 -13 10 0,.42 -14 11 0,.49 18 11 0,.8 18 11 0,.96 2 10 4,1.14 -15 7|L 0 11 -7,.42 11 -9 0,.49 -12 -10 0,.8 -12 -10 0,1.0 4 -8 3,1.14 14 -5",
                // Ebb: off the floor and back, down behind the point
                "B 0 0 10,.06 0 16,.22 -6 -12,.42 -4 0,.62 0 0|E 0 0,.06 2,.22 6,.42 9,.62 8|c 0 6,.05 9,.12 1,.26 12,.36 11,.62 8|n 0 10,.06 20,.16 -10,.28 20,.62 6|w 0 40,.06 46,.22 -40,.34 10,.62 40|u .03 0,.13 12,.24 0"
                    + "|R 0 -12 10 0,.12 -8 10 8,.24 -20 11 0,.62 -15 7|L 0 9 -10 0,.14 12 -8 8,.26 16 -9 0,.62 14 -5",
            },
            [WeaponId.Nunchaku] = new NjMove[]  // the Storm's four and Hammerfall, the Windmill's four and Rotor (NunchakuMotion.cs)
            {
                // Double Snap: each cocked by the ear and cracked straight out on its chain
                "c 0 5,.05 3,.14 9,.21 7,.29 10,.54 8|n 0 20,.06 4,.14 36,.21 26,.29 40,.54 40|w 0 24,.06 42,.14 -34,.2 -40,.29 34,.54 24|R 0 -10 8,.14 -15 8,.3 -15 8,.54 -11 8"
                    + "|L 0 8 -7,.05 11 -7 5,.13 17 -7 0,.36 17 -7 0,.54 9 -8",
                // Coil: both wrapped round its own body, and the whole of it unwound
                "y .1 0,.15 30,.5 -360|c 0 6,.13 12,.28 1,.5 10,.7 8|n 0 24,.13 34,.28 4,.5 20,.7 44|w 0 0,.15 -30,.24 10,.5 24|s 0 0|u .14 0,.28 9,.42 0"
                    + "|R 0 -10 8 0,.15 -9 10 0,.28 -4 8 6,.46 -13 10 0,.7 -11 8 0|L 0 8 -8 0,.15 7 -10 0,.28 3 -8 7,.46 12 -10 0,.7 9 -8 0",
                // Drumroll: overhand, right and left, six beats down, walking over them
                "c 0 6,.09 2,.19 11,.24 5,.29 11,.34 5,.39 11,.44 5,.49 11,.54 5,.59 11,.64 5,.7 13,.92 8"
                    + "|n 0 20,.09 4,.19 36,.24 26,.29 38,.34 26,.39 38,.44 26,.49 38,.54 26,.59 38,.64 24,.7 46,.92 44|w 0 20,.09 30,.19 -24,.29 24,.39 -24,.49 24,.59 -24,.7 26,.92 24"
                    + "|R 0 -10 8 0,.14 -12 8 0,.24 4 8 6,.3 12 8 0,.44 -4 8 0,.54 4 8 6,.6 12 8 0,.92 -11 8 0"
                    + "|L 0 8 -8 0,.14 13 -8 0,.3 -6 -8 0,.38 4 -8 6,.45 13 -8 0,.6 -4 -8 0,.66 6 -8 6,.72 15 -8 0,.92 9 -8 0",
                // Thunderclap: arms thrown wide, off the floor, and both brought together
                "c 0 6,.12 13,.25 -2,.4 13,.66 12,1.04 8|n 0 24,.12 30,.26 -22,.4 44,.66 38,1.04 44|w 0 24,.14 0,.7 0,1.04 24|u .13 0,.26 15,.34 11,.4 0"
                    + "|R 0 -10 8 0,.13 -11 9 0,.27 -12 8 10,.4 -14 11 0,.7 -14 11 0,1.04 -11 8 0|L 0 8 -8 0,.13 8 -9 0,.27 -2 -8 13,.4 14 -11 0,.7 14 -11 0,1.04 9 -8 0",
                // Hammerfall: straight up off the wheels, and both brought down out of it
                "u .14 0,.3 44,.42 48,.48 34,.54 0|c 0 7,.13 15,.28 -4,.44 0,.54 16,.8 14,1.06 8|n 0 14,.13 36,.3 -14,.44 -36,.54 56,.8 48,1.06 44|w 0 0,.8 0,1.06 24|s 0 0"
                    + "|R 0 -9 8 0,.13 -10 9 0,.3 -12 7 10,.44 -14 8 16,.54 -14 11 0,.82 -14 11 0,1.06 -11 8 0"
                    + "|L 0 9 -7 0,.13 10 -9 0,.3 0 -7 18,.44 -4 -8 20,.54 13 -11 0,.82 13 -11 0,1.06 9 -8 0",
                // Buzzsaw: the right wheel stood up and leaned into them; the left keeps the guard
                "u 0 0|c 0 6,.09 5,.19 12,.42 12,.62 6|n 0 14,.09 2,.19 36,.42 38,.62 14|w 0 10,.09 40,.19 -36,.42 -40,.62 10|s 0 0|R 0 -9 8 0,.19 -17 8 0,.44 -17 8 0,.62 -9 8 0"
                    + "|L 0 9 -7 0,.1 12 -7 6,.18 18 -7 0,.44 18 -7 0,.62 9 -7 0",
                // Gate: the wheels run into each other, and burst apart
                "u 0 0,.14 4,.24 0|c 0 7,.13 11,.25 6,.42 7,.64 7|n 0 14,.13 32,.25 -4,.42 2,.64 14|w 0 0|s 0 0|R 0 -9 8 0,.13 -8 7 0,.25 -13 13 0,.44 -13 13 0,.64 -9 8 0"
                    + "|L 0 9 -7 0,.13 10 -6 4,.25 13 -12 0,.44 13 -12 0,.64 9 -7 0",
                // Crosswind: arms out, the wheels laid flat, and twice round
                "y .1 0,.18 -20,.8 -720|u 0 0,.2 3,.7 3,.8 0|c 0 7,.14 12,.4 4,.66 4,.8 11,1 7|n 0 14,.14 22,.4 4,.66 4,.8 20,1 14|w 0 0|s 0 0,.3 -8,.66 -8,.8 0"
                    + "|R 0 -9 8 0,.16 -9 12 0,.3 -3 8 5,.64 -3 8 5,.8 -11 11 0,1 -9 8 0|L 0 9 -7 0,.16 10 -12 0,.3 3 -8 3,.64 3 -8 3,.8 12 -11 0,1 9 -7 0",
                // Long Link: hooked end to end, once round overhead, and the whole length brought down
                "u 0 0,.44 0,.52 11,.59 0|c 0 7,.16 10,.34 5,.5 -2,.6 15,.94 14,1.24 7|n 0 14,.16 2,.36 -8,.5 -26,.6 50,.94 46,1.24 14|w 0 0,.16 -24,.34 24,.5 0|s 0 0,.18 -6,.34 6,.5 0"
                    + "|R 0 -9 8 0,.16 -10 10 0,.44 -10 10 0,.6 -16 9 0,.96 -16 9 0,1.24 -9 8 0|L 0 9 -7 0,.16 10 -9 0,.42 10 -9 0,.52 8 -7 11,.6 17 -8 0,.96 17 -8 0,1.24 9 -7 0",
                // Rotor: both overhead like a helicopter's blades, up, over them and down
                "u .12 0,.3 44,.46 52,.6 40,.74 0|c 0 8,.12 15,.26 -3,.6 -2,.74 15,1.04 7|n 0 30,.12 20,.3 4,.6 10,.74 32,1.04 14|w 0 20,.14 0,1.04 0|s 0 0,.3 -6,.46 6,.6 0"
                    + "|R 0 -10 8 0,.12 -9 9 0,.3 -6 6 12,.58 -2 7 8,.74 -11 12 0,1.04 -9 8 0|L 0 8 -8 0,.12 9 -9 0,.3 3 -6 18,.58 8 -7 10,.74 11 -12 0,1.04 9 -7 0",
            },
        };

        const float NjSnap = 0.045f;  // s from the press to the hand's full stretch

        /// When what's thrown leaves the hand, in its move (s); 0: nothing is. The game throws as you press: the wind-up plays while the last throw's wait runs out.
        static float NjLeaves(Player p, int move)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.Shuriken: case WeaponId.DragonFangKunai: return 0.11f;
                case WeaponId.FumaShuriken: return move == 0 ? 0.31f : 0f;
                default: return 0f;
            }
        }

        // --- The abilities: hand signs, throws and stamps ----------------------------------------------------------------------------

        static readonly Dictionary<AbilityId, NjMove> NjCasts = new Dictionary<AbilityId, NjMove>
        {
            // DPS
            [AbilityId.ShadowStep] = "l 0 12 0 33,.05 12 1 36,.2 12 1 36|g 0 1|c 0 6,.1 9|n 0 20|w 0 40|h 0 -10 9 20|b 0 170 0",  // (gone at once)
            [AbilityId.Vanish] = "l 0 10 -4 26,.05 12 1 36,.42 12 1 36,.55 14 -6 20|g 0 1,.45 1,.5 0|h 0 -8 14 20,.08 -4 22 14,.5 -4 22 14|b 0 170 -30|c 0 4,.06 9.5,.42 9.5,.55 8|n 0 20,.06 34,.42 34|w 0 10,.06 40,.42 40,.55 24|y 0 0|R 0 -9 7,.06 -9 9 0,.42 -9 9|L 0 8 -7,.06 9 -7 0,.42 9 -7",
            [AbilityId.BladeFan] = "h 0 6 -10 28,.07 4 -12 30,.13 2 26 33,.38 0 26 31,.5 -8 16 27|b 0 -100 0,.13 90 0|l 0 6 10 26,.07 4 12 24,.13 2 -26 33,.38 0 -26 31,.5 12 -10 12|y 0 0,.05 20,.24 -700,.28 -720|u .03 0,.12 14,.18 13,.27 0"
                + "|c 0 7,.05 10,.12 -1,.27 9,.42 9|n 0 26,.12 0,.27 26,.42 34|w 0 0|R 0 -4 5 0,.12 -3 3 5,.27 -7 10 0,.42 -9 9 0|L 0 4 -5 0,.12 5 -4 11,.27 8 -10 0,.42 9 -8 0",
            [AbilityId.SenbonSeekers] = "e 0 0,.03 1,.4 1,.5 0|h 0 10 3 30,.05 11 1.5 33,.17 11 1.5 33,.23 -8 23 40,.42 -8 23 38,.52 -8 14 26|b 0 90 70|l 0 10 -3 30,.05 11 -1.5 33,.17 11 -1.5 33,.23 -8 -23 40,.42 -8 -23 38,.52 14 -9 8|g 0 2,.17 2,.2 0"
                + "|c 0 4,.05 6,.17 7,.23 3,.42 5,.52 8|n 0 14,.17 20,.23 -14,.42 -6,.52 40|w 0 0|R 0 -7 6,.23 -6 8|L 0 6 -6,.23 6 -8",
            [AbilityId.DeathLotus] = "e 0 0,.03 1,.55 1,.65 0|h 0 10 3 30,.05 11 1.5 34,.09 11 3 30,.13 11 1.5 35,.17 11 3 30,.21 11 1.5 35,.34 11 1.5 35,.42 0 25 36,.6 0 25 34|b 0 90 80|l 0 10 -3 30,.05 11 -1.5 34,.09 11 -3 32,.13 11 -1.5 35,.17 11 -3 32,.21 11 -1.5 35,.34 11 -1.5 35,.42 0 -25 36,.6 0 -25 34|g 0 2,.34 2,.4 0"
                + "|u .3 0,.42 16,.55 16,.72 0|c 0 7,.3 10,.42 -2,.6 -1,.74 9|n 0 20,.34 26,.42 -12,.6 -6,.74 36|w 0 0|y .34 0,.6 -360|R 0 -6 7 0,.42 -3 4 5,.72 -10 8 0|L 0 6 -7 0,.42 5 -4 11,.72 9 -8 0",
            // Tank
            [AbilityId.ShadowClone] = "e 0 0,.04 1,.4 1,.5 0|h 0 12 4 28,.05 13 2 33,.3 13 2 33,.36 24 12 29,.46 22 13 28,.6 -4 18 32|b 0 90 80|l 0 12 -4 28,.05 13 -1 33,.3 13 -1 33,.36 24 -12 29,.46 22 -13 28,.6 18 -6 27|g 0 2,.3 2,.33 0|c 0 7,.05 9,.3 10,.36 9,.6 7|n 0 10,.3 10,.36 30,.5 22,.6 13|w 0 0,.46 0,.6 40|R 0 -8 12 3,.08 1 17 0,.46 1 17,.6 -13 9|L 0 8 -10 3,.08 1 -17 0,.46 1 -17,.6 12 -7",
            [AbilityId.SmokeBomb] = "h 0 6 16 40,.05 2 16 53,.1 15 13 20,.13 17 12 9,.3 15 13 12,.48 -4 18 31|b 0 60 60,.13 0 -60|e 0 .0,.03 1,.34 1,.45 0|l 0 12 -10 30,.1 8 -20 34,.13 12 -3 37,.34 12 -3 37,.48 18 -6 27|g 0 0,.1 0,.13 1,.34 1,.4 0"
                + "|c 0 4,.05 0,.13 11,.32 11,.5 7|n 0 0,.05 -14,.13 46,.32 40,.5 13|w 0 10,.05 26,.13 -20,.32 -16,.5 38|R 0 -8 11,.13 -10 12,.32 -10 12,.5 -13 9|L 0 8 -12,.05 8 -12 6,.13 13 -12 0,.32 13 -12,.5 12 -7",
            [AbilityId.CeremonialArmor] = "e 0 0,.04 1,.52 1,.62 0|h 0 6 19 22,.1 8 13 20,.3 6 13 20,.38 4 20 47,.52 4 20 47,.66 -4 18 34|b 0 60 -30|l 0 6 -19 22,.1 8 -13 20,.3 6 -13 20,.38 4 -20 47,.52 4 -20 47,.66 18 -6 28|c 0 7,.1 10.5,.3 10.5,.38 2,.52 3,.66 7|n 0 14,.1 44,.3 44,.38 -12,.52 -8,.66 13|w 0 0,.52 0,.66 40|R 0 -4 12 3,.1 11 9 0,.3 11 9,.38 2 13,.52 2 13,.66 -13 9|L 0 4 -10 3,.1 -10 -8 0,.3 -10 -8 0,.38 2 -13,.52 2 -13,.66 12 -7",
            [AbilityId.BambooGrove] = "e 0 0,.03 1,.5 1,.62 0|h 0 11 3 32,.06 12 1.5 38,.1 6 9 50,.17 15 8 9,.46 15 8 9,.64 -4 18 31|b 0 60 -30|l 0 11 -3 32,.06 12 -1.5 38,.1 6 -9 50,.17 15 -8 9,.46 15 -8 9,.64 18 -6 27|g 0 2,.07 2,.09 0|u .06 0,.12 9,.17 0"
                + "|c 0 7,.06 9,.12 -1,.17 12.5,.46 12.5,.64 7|n 0 14,.12 -16,.17 60,.46 58,.64 13|w 0 0,.46 0,.64 40|R 0 2 14.5 0,.12 -2 10 9,.17 -4 15 0,.46 -4 15,.64 -13 9|L 0 2 -14.5 0,.12 2 -10 9,.17 -4 -15 0,.46 -4 -15,.64 12 -7",
            [AbilityId.ThousandClones] = "e 0 0,.04 1,.7 1,.8 0|h 0 12 4 28,.05 12 2 34,.1 13 4 28,.15 12 2 34,.2 13 4 28,.25 12 2 35,.7 12 2 35,.85 -4 18 32|b 0 90 80|l 0 12 -4 28,.05 12 -1 34,.1 13 -4 30,.15 12 -1 34,.2 13 -4 30,.25 12 -1 35,.7 12 -1 35,.85 18 -6 27|g 0 2,.7 2,.74 0"
                + "|c 0 7,.25 5,.3 11,.7 11,.85 7|n 0 10,.25 0,.3 20,.7 16,.85 13|w 0 0,.7 0,.85 40|R 0 -6 13 3,.08 2 14.5 0,.25 2 15 8,.3 1 18 0,.7 1 18,.85 -13 9|L 0 6 -11 3,.08 2 -14.5 0,.3 1 -16,.7 1 -16,.85 12 -7",
            // Healer
            [AbilityId.HealingDash] = "h 0 12 14 30,.06 -6 23 34,.4 -9 21 31|b 0 60 20|l 0 12 -4 30,.06 -6 -23 34,.4 -9 -21 31|y 0 0,.04 0,.26 -360|u .02 0,.12 11,.26 1|c 0 4,.12 -2,.3 0|n 0 20,.12 4,.3 18|w 0 0|R 0 0 2 0,.12 0 1.5 1,.3 0 1.5 0|L 0 4 -4 8,.12 -9 -4 14,.3 -8 -4 8",
            [AbilityId.Substitution] = "e 0 0,.03 1|h 0 11 3 32,.05 11 1.5 34,.3 11 1.5 34|b 0 90 80|l 0 11 -3 32,.05 11 -1.5 34,.3 11 -1.5 34|g 0 2,.3 2,.36 0|y 0 0,.3 -360|u 0 0,.12 9,.3 .6|c 0 1|n 0 8|w 0 0|R 0 1 1.5 0|L 0 2 -3 7",
            [AbilityId.SpiritWard] = "e 0 0,.03 1,.42 1,.52 0|h 0 10 2 38,.06 10 2 40,.14 26 5 28,.4 25 6 28,.54 13 15 33|b 0 90 40|l 0 10 -2 38,.06 10 -2 40,.14 26 -5 28,.4 25 -6 28,.54 -5 -24 40|g 0 2,.06 2,.09 0|c 0 0,.14 7,.4 6,.54 -1|n 0 -8,.06 -12,.14 32,.4 26,.54 3|w 0 0"
                + "|R 0 0 2 0,.06 -4 3 0,.14 -13 6 0,.4 -12 6 0,.54 0 1.5 0|L 0 4 -4 8,.06 7 -4 12,.14 13 -6 0,.4 12 -6 0,.54 5 -4 10.5",
            [AbilityId.ChakraReserves] = "e 0 0,.03 1,.6 1,.7 0|h 0 11 3 28,.06 11 1.2 29,.44 11 1.2 30,.52 0 22 42,.64 2 21 40|b 0 90 80|l 0 11 -3 28,.06 11 -1.2 29,.44 11 -1.2 30,.52 0 -22 42,.64 2 -21 40|g 0 2,.44 2,.48 0|u 0 .6,.14 9,.44 11,.56 12,.72 .6|c 0 0|n 0 10,.06 16,.44 14,.52 -12,.7 3|w 0 0"
                + "|R 0 0 1.5 0,.14 6 4 7,.5 6 4 7,.72 0 1.5 0|L 0 5 -4 10,.14 5 -4 7,.5 5 -4 7,.72 5 -4 10.5",
            [AbilityId.BlossomStorm] = "e 0 0,.03 1,.8 1,.9 0|h 0 11 3 30,.05 11 1.5 33,.2 11 1.5 33,.3 0 25 38,.75 0 25 38,.9 13 15 33|b 0 90 60|l 0 11 -3 30,.05 11 -1.5 33,.2 11 -1.5 33,.3 0 -25 38,.75 0 -25 38,.9 -5 -24 40|g 0 2,.2 2,.24 0|y .18 0,.8 720|u 0 .6,.18 0,.35 15,.65 15,.85 .6|c 0 0,.18 6,.35 -2|n 0 6,.18 16,.35 -8,.85 3|w 0 0"
                + "|R 0 0 1.5 0,.35 0 1.5 -1,.85 0 1.5 0|L 0 5 -4 10,.35 -8 -4 12,.65 -8 -4 12,.85 5 -4 10.5",
        };

        // --- What it does now, as this screen sees it -------------------------------------------------------------------------------

        static bool NjThrows(WeaponId w, byte shot)
        {
            switch (w)
            {
                case WeaponId.Shuriken: return Game.IsSkipStar(shot);  // (the Great Star: StarMoves.cs)
                case WeaponId.DragonFangKunai: return shot == Defs.DragonFang;
                case WeaponId.FumaShuriken: return shot == Defs.FumaStar;
                default: return false;
            }
        }

        /// SeeShot and OnKunaiThrow, a shot's first frame on this screen: one that has just left a Ninja's hand is a throw, which its body then makes.
        void NjThrew(Bullet s)
        {
            if (s.Owner <= 0 || !game.Players.TryGetValue(s.Owner, out var p) || !NjHas(p) || !NjThrows(p.Weapon.Id, s.Kind))
                return;
            float age = Mathf.Max(0f, s.Life0 - s.Life), now = KtClock;
            V2 from = s.Pos - s.Vel * age - p.Pos;
            if (age > 0.25f || from.LengthSq > 110f * 110f || s.Kind != Defs.FumaStar && s.Vel.Dot(from) < 0f)
                return;  // (an old one, or not from its hand: a star called back)
            var b = NjBodyFor(p);
            float gap = now - b.Threw;
            if (gap >= 0f && gap < 0.05f)
                return;  // (the same volley)
            if (gap < 0f || gap > 2.2f * p.Weapon.FireInterval)
                b.Gap = 0f;
            else
                b.Gap = b.Gap > 0f && Mathf.Abs(gap - b.Gap) < 0.35f * b.Gap ? (gap + b.Gap) * 0.5f : gap;
            b.Threw = now;
            b.Pair = s.Kind == Defs.SkipStarTwin;
        }

        /// Which of its throws one leaving the hand at `when` is.
        int NjThrow(Player p, NjBody b, float when)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.FumaShuriken: return 0;
                case WeaponId.Shuriken: return b.Shots % 3;  // (the third: two at once)
                default: return b.Shots % NjFire[p.Weapon.Id].Length;
            }
        }

        /// Its weapon has just done something: which of its moves that is, and how long ago it began. False: nothing new.
        bool NjBegan(Player p, NjBody b, float now, out int move, out float age)
        {
            move = 0; age = 0f;
            Effect fx = null;
            int step = 0;
            switch (p.Weapon.Id)
            {
                case WeaponId.Kusarigama: return KsBegan(p, out move, out age);  // (KusariMoves.cs)
                case WeaponId.AcupunctureNeedles:
                    fx = CmFx(FxKind.PinSwing, p, 0);
                    if (fx == null || fx == b.Step || fx.T > 0.25f)
                        return false;
                    b.Step = fx;
                    move = (int)fx.Pos2.Y;
                    if (move >= Game.PinBroken)
                    {
                        NjDrop(b, now);  // (for a parry)
                        return false;
                    }
                    age = Mathf.Max(0f, PinMeets[move] - fx.Radius + fx.T);  // (begun so far in that the hand lets go when the host's does)
                    return true;
                case WeaponId.Ofuda:  // (the Paper Serpent sent out)
                    bool sent = b.Charm;
                    b.Charm = !p.Parrying && (p.Serpent.Charms > 0 || game.HoldingFire(p));
                    return b.Charm && !sent;
                case WeaponId.BoStaff:  // (BoStaffLook.cs)
                {
                    var press = BoSeen(p).Now;
                    if (press == b.Press)
                        return false;
                    b.Press = press; move = press.Slot; age = now - press.At;
                    return age < press.M.Dur;
                }
                case WeaponId.TwinTessen: fx = TtStepFx(p.Id); step = fx == null ? 0 : Mathf.RoundToInt(fx.Radius) % 10 - 1; break;
                case WeaponId.Nunchaku: fx = NunFxOf(p.Id); step = fx == null ? 0 : Mathf.RoundToInt(fx.Radius) % 100; step = step >= 8 ? step - 3 : step; break;
                case WeaponId.SpiritFan:
                    fx = SfStepFx(p.Id); step = fx == null ? 0 : Mathf.RoundToInt(fx.Radius) % 10;  // (FanMoves.cs)
                    if (fx != null && fx != b.Step && step == Game.FanBroken)  // (parried: out of it)
                    {
                        NjFrom(b);
                        b.Step = fx; b.Kind = 0; b.Set = now; b.Into = 0.12f;
                        return false;
                    }
                    break;
                case WeaponId.Nodachi: fx = NodFxOf(p.Id); step = fx == null ? 0 : Mathf.RoundToInt(fx.Radius) % 100; step = step >= 8 ? step - 3 : step; break;
                case WeaponId.FumaShuriken:
                    if (p.FumaStance == 1)
                    {
                        if (p.FumaMove == 0 || p.FumaMoveAt == b.Orbit)
                            return false;
                        b.Orbit = p.FumaMoveAt; move = Mathf.Min((int)p.FumaMove, 3);
                        return true;
                    }
                    break;
            }
            if (fx != null)
            {
                if (fx == b.Step || fx.T > 0.25f)
                    return false;
                b.Step = fx;
                move = Mathf.Clamp(step, 0, NjFire[p.Weapon.Id].Length - 1); age = fx.T;
                return true;
            }
            if (b.Threw <= b.Took)
                return false;
            if (b.Threw - b.Took > 1.2f)
                b.Shots = 0;  // (rested: from its first throw again)
            if (p.Weapon.Id == WeaponId.Shuriken && b.Pair != (b.Shots % 3 == 2))
                b.Shots = b.Pair ? 2 : 0;  // (the leap is for the two)
            move = NjThrow(p, b, b.Threw);
            age = now - b.Threw + NjLeaves(p, move) - NjSnap;
            b.Took = b.Threw; b.Shots++;
            return true;
        }

        /// What it's in is broken off: back to its stance.
        static void NjDrop(NjBody b, float now)
        {
            if (b.Kind != 1)
                return;
            b.Kind = 0; b.Set = now; b.Into = 0.18f;
            System.Array.Copy(b.K.Now, b.K.From, KtN);
            foreach (int k in KtRound)
                b.K.From[k] -= 360f * Mathf.Round(b.K.From[k] / 360f);
        }

        /// The newest ability `p` used, by the callout over it (X of its Pos2: who, Y: the AbilityId); null: none lately.
        Effect CalloutOf(Player p)
        {
            Effect cast = null;
            foreach (var fx in FxOf(FxKind.Callout))
                if (fx.Kind == FxKind.Callout && (int)fx.Pos2.X == p.Id && (cast == null || fx.T < cast.T))
                    cast = fx;
            return cast;
        }

        /// Its newest ability just called out; null: none.
        KtClip NjCast(Player p, NjBody b, out float age)
        {
            var cast = CalloutOf(p);
            age = cast == null ? 0f : cast.T;
            if (cast == null || cast == b.Cast || cast.T > 0.15f)
                return null;
            b.Cast = cast; b.Presses = 0;
            var id = (AbilityId)(int)cast.Pos2.Y;
            return NjCasts.TryGetValue(id, out var move) ? move.Clip : NjUlts.TryGetValue(id, out move) ? move.Clip : null;  // (NinjaUltimates.cs)
        }

        // --- Its pose now ----------------------------------------------------------------------------------------------------------

        static readonly NjMove[] BoGuards = { BoPoses.Guard(0), BoPoses.Guard(1) };

        /// How it stands with what it holds: its role's way, or the weapon's own.
        KtClip NjRest(Player p) =>
            (p.Weapon.Id == WeaponId.Kusarigama ? KsStance : p.Weapon.Id == WeaponId.BoStaff ? BoGuards[p.BoStance & 1] : NjStand[Mathf.Min((int)p.Role, 2)]).Clip;

        NjBody NjTick(Player p)
        {
            var b = NjBodyFor(p);
            float now = KtClock, dt = now - b.Clock;
            int role = Mathf.Min((int)p.Role, 2);
            bool swung = NjSwung(p), fresh = dt > 0.2f || dt < 0f;
            if (dt < 0f)
                b.Threw = b.Took = b.MarkAt = now - 9f;  // (the clock began again)
            if (fresh)
            {
                b.Kind = 0; b.Wound = 0f; b.At = b.Set = now - 9f;
            }
            b.Clock = now;

            // standing, or running
            var w = WalkOf(p);
            float amt = 0f;
            if (w != null)
            {
                amt = Mathf.Clamp01(w.Pace * HeroUnit(p) / FeelWalkRef);
                V2 d = V2.FromAngle(w.Heading - p.Aim);
                b.Mv = fresh ? d : b.Mv + (d - b.Mv) * Mathf.Clamp01(dt * 14f);
            }
            if (p.StarRiding)
                amt = b.Run = 0f;  // (it stands on its star: StarMoves.cs)
            b.Run += (amt - b.Run) * (fresh ? 1f : 1f - Mathf.Exp(-dt * 14f));
            bool kusari = p.Weapon.Id == WeaponId.Kusarigama;
            KtClip S = NjRest(p), R = NjRun[role].Clip;
            var v = b.Rest;
            float ahead = Mathf.Clamp(b.Mv.X, -1f, 1f), breath = Mathf.Sin(now * 2.4f), arms = Mathf.Clamp01(0.35f + ahead * 0.8f);
            for (int k = 0; k < KtN; k++)
            {
                v[k] = S.At(k, 0f, 0f);
                float to = R.At(k, 0f, 0f), by = b.Run;
                if (k < KtYaw)
                    by *= arms;  // (its arms stream behind it only while it runs where it looks)
                v[k] += (to - v[k]) * by;
            }
            v[KtLean] = Mathf.Lerp(v[KtLean], R.At(KtLean, 0f, 0f) * ahead, b.Run);
            v[KtSide] = Mathf.Lerp(v[KtSide], 18f * b.Mv.Y, b.Run);
            v[KtCrouch] += 0.5f * breath * (1f - b.Run); v[KtHand + 2] += 0.6f * breath; v[KtLeft + 2] += 0.6f * breath;
            float air = 0f, rise = w == null ? 0f : b.Run * w.Rise;
            if (role == 1)  // the crane: one leg up while it stands, bounding as it runs
            {
                air = 1f - b.Run;
                v[KtUp] += 7f * rise;
                v[KtLeft + 2] += 1.5f * Mathf.Sin(now * 1.7f) * (1f - b.Run); v[KtSide] += 2f * Mathf.Sin(now * 1.3f) * (1f - b.Run);
            }
            else if (role == 0)
                v[KtUp] += 2.5f * rise;
            float keep = NjKeep(p, b, now, fresh ? 1f : dt, v);  // (an ultimate it is in: NinjaUltimates.cs)
            float alt = NjAltKeep(p, b, now, fresh ? 1f : dt, v);  // (its Alt: NinjaAlts.cs)

            // something begins? (nothing for a lone figure in a menu)
            int kind = 0;
            KtClip clip = null;
            float at = now;
            if (!PwLone && game != null)
            {
                if (DodgeK(p, out float dk, out _))
                {
                    if (b.Kind != 3 || now - b.At > DodgeMove + 0.02f)
                    {
                        kind = 3; clip = NjDodge[role].Clip; at = now - dk * DodgeMove;
                    }
                }
                else if ((clip = NjCast(p, b, out float called)) != null)
                {
                    kind = 2; at = now - called;
                }
                else if ((clip = NjPressed(p, b, out called)) != null)
                {
                    kind = 2; at = now - called;
                }
                bool busy = kind != 0 || b.Kind == 2 && now - b.At < b.Clip.End || b.Kind == 3 && now - b.At < DodgeMove;
                var other = NjAltBegan(p, b, now, fresh, out float since);
                if (other != null && !busy)
                {
                    kind = 1; clip = other; at = now - since; b.Alt = true;
                }
                if (NjFire.TryGetValue(p.Weapon.Id, out var moves) && NjBegan(p, b, now, out int i, out float age) && !busy && kind == 0)
                {
                    kind = 1; clip = moves[i].Clip; at = now - age; b.Alt = false;
                }
            }
            var n = b.K.Now;
            n[KtYaw] -= b.Turned; b.Turned = 0f;
            System.Array.Copy(n, b.Was, KtN);
            if (kind != 0)
            {
                NjFrom(b);
                b.Into = kind == 3 ? 0.05f : kind == 1 && p.Weapon.Id == WeaponId.BoStaff ? BoSeen(p).Into : 0.035f;
                b.Kind = kind; b.Clip = clip; b.At = at; b.Set = now - Mathf.Min(dt, 0.017f);
            }

            if (kusari)
                KsKeep(p, b, now);

            // the pose
            float act = 1f - NjActed(b, now, v, n), wound = NjWind(p, b, now, n);
            if (wound <= 0f && b.Wound > 0f && kind == 0)  // (wound up, and nothing thrown: down again)
            {
                NjFrom(b);
                b.Set = now - Mathf.Min(dt, 0.017f); b.Into = 0.24f;
            }
            b.Wound = wound;
            NjInto(b, now, n);
            bool feet = b.Kind != 0 && b.Clip.T[KtFootR] != null;
            act = Mathf.Max(act, wound);
            float legs = feet ? act * (b.Kind == 3 ? 1f : 1f - 0.92f * b.Run) : 0f;
            legs = Mathf.Max(legs, Mathf.Max(air, Mathf.Max(keep, alt) * (1f - 0.92f * b.Run)));
            b.Legs = legs = fresh ? legs : b.Legs + (legs - b.Legs) * (1f - Mathf.Exp(-dt * 45f));
            b.HandL = !swung ? 1f : Mathf.Max(keep, b.Kind == 2 && b.Clip.T[KtLeft] != null ? act : 0f);  // (in a Dodge both hands stay on what it swings)
            b.HandR = !swung ? 1f : Mathf.Clamp01(n[KtCut]);
            b.K.Legs = 0.45f; b.K.Stepped = legs > 0.01f; b.K.At = now - 0.45f - 0.12f * (1f - legs);
            b.K.Clock = now;
            if (kusari)  // (both hands are its own, and it faces the way the piece was aimed: KusariMoves.cs)
            {
                b.HandL = b.HandR = 1f;
                b.Turned = b.Kind == 1 ? KsNow(p).Yaw : 0f;
                n[KtYaw] += b.Turned;
            }
            else if (p.Weapon.Id == WeaponId.BoStaff && !PwLone)  // (the way it was pressed, till it has struck: BoStaffLook.cs)
            {
                b.Turned = MathX.WrapPi(BoFacing(p) - p.Aim) * Mathf.Rad2Deg;
                n[KtYaw] += b.Turned;
            }
            return b;
        }

        /// `n`: its rest `v` with its move over it. How far it's back at rest (1: it's in no move).
        static float NjActed(NjBody b, float now, float[] v, float[] n)
        {
            float t = now - b.At, back = b.Kind == 0 ? 1f : KtSoft((t - b.Clip.End) / (b.Kind == 1 ? 0.22f : 0.26f));
            for (int k = 0; k < KtN; k++)
            {
                float rest = v[k];
                n[k] = rest;
                if (back >= 1f)
                    continue;
                float to = b.Clip.T[k] == null ? (k == KtCut || k == KtGrip ? 0f : rest) : b.Clip.At(k, t, rest);
                if (k == KtYaw || k == KtPitch || k == KtRoll)
                    rest += 360f * Mathf.Round((to - rest) / 360f);
                n[k] = to + (rest - to) * back;
            }
            return back;
        }

        /// ... eased into, from what it was in as that began.
        static void NjInto(NjBody b, float now, float[] n)
        {
            float into = KtSoft((now - b.Set) / b.Into);
            if (into < 1f)
                for (int k = 0; k < KtN; k++)
                    n[k] = b.K.From[k] + (n[k] - b.K.From[k]) * into;
        }

        /// What it was in a frame ago is what it goes on from.
        static void NjFrom(NjBody b)
        {
            System.Array.Copy(b.Was, b.K.From, KtN);
            foreach (int k in KtRound)
                b.K.From[k] -= 360f * Mathf.Round(b.K.From[k] / 360f);
        }

        /// The next throw's wind-up, over the end of the last one, while it holds Fire; how far into it.
        float NjWind(Player p, NjBody b, float now, float[] n)
        {
            if (b.Kind != 1 || PwLone || Game.InGreatStar(p) || b.Took < 0f || !game.HoldingFire(p) || NjLeaves(p, 0) <= 0f || p.FumaStance == 1)
                return 0f;
            float due = b.Took + (b.Gap > 0f ? b.Gap : p.Weapon.FireInterval / Mathf.Max(0.2f, p.Stats.FireRateMult));  // (when it leaves, going by the last ones)
            int i = NjThrow(p, b, due);
            float lead = NjLeaves(p, i) - NjSnap, t = lead - (due - now);
            if (t <= 0f || now > due + 0.15f)
                return 0f;
            var c = NjFire[p.Weapon.Id][i].Clip;
            float on = KtSoft(t / Mathf.Min(0.08f, lead));
            t = Mathf.Min(t, lead);
            for (int k = 0; k < KtN; k++)
                if (c.T[k] != null)
                {
                    float to = c.At(k, t, n[k]);
                    if (k == KtYaw || k == KtPitch || k == KtRoll)
                        to += 360f * Mathf.Round((n[k] - to) / 360f);
                    n[k] += (to - n[k]) * on;
                }
            return on;
        }

        // --- The hands and what they hold --------------------------------------------------------------------------------------------

        Vector3 njGripR, njGripL;  // where its look has its hands (PvFigureArms), before the pose takes them

        /// PvFigureArms: the model's own hands, in the pose.
        void NjHands(Player p)
        {
            njGripR = figR; njGripL = figL;
            if (!NjOn(p))
                return;
            var b = NjOf(p);
            var v = b.K.Now;
            if (p.Weapon.Id == WeaponId.BoStaff)  // (BoStaffLook.cs)
            {
                var s = BoNow(p);
                figR = BoHand(s, false); figL = BoHand(s, true);
                heroRodR = Vector3.Lerp(s.X, NjUp, b.HandR).normalized; heroRodL = Vector3.Lerp(s.X, NjUp, b.HandL).normalized;
            }
            else if (NjSwung(p))
            {
                Vector3 way = Vector3.right;
                NjTip(v, ref figR, ref way);
                heroRodR = way;
                way = Vector3.right;
                NjTip(v, ref figL, ref way);
                heroRodL = way;
            }
            else
            {
                heroRodR = KtWay(v[KtBlade], v[KtBlade + 1]);
                if (p.Weapon.Id == WeaponId.AcupunctureNeedles)
                    heroRodL = KtWay(-v[KtBlade], v[KtBlade + 1]);  // (needles in both)
            }
            figR = Vector3.Lerp(figR, KtV(v, KtHand), b.HandR);
            figL = Vector3.Lerp(figL, KtV(v, KtLeft), b.HandL);
            if (v[KtGrip] > 0.5f)
            {
                heroRodL = NjUp;
                if (v[KtGrip] > 1.5f)
                    heroRodR = NjUp;
            }
        }
        static readonly Vector3 NjUp = new Vector3(0.12f, 0f, 1f).normalized;

        /// A swung weapon's flat swing, tipped with the move (what is far out on a chain hardly rises or sinks with it).
        static void NjTip(float[] v, ref Vector3 at, ref Vector3 x)
        {
            var c = new Vector3(2f, 0f, 24.5f);
            float near = Mathf.Min(1f, 45f / Mathf.Max(1f, (at - c).magnitude)), a = v[TmBlade] * Mathf.Deg2Rad * near, r = v[TmBlade + 1] * Mathf.Deg2Rad * near;
            at = NjTurn(at - c, a, r) + c + new Vector3(0f, 0f, v[TmCut] - 0.75f * v[KtCrouch]);
            x = NjTurn(x, a, r);
        }

        static Vector3 NjTurn(Vector3 d, float a, float r)
        {
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            d = new Vector3(d.x, d.y * c + d.z * s, d.z * c - d.y * s);
            c = Mathf.Cos(a); s = Mathf.Sin(a);
            return new Vector3(d.x * c + d.z * s, d.y, d.z * c - d.x * s);
        }

        /// WpFlush: a part or a hand of its weapon (in the figure's frame), carried to where the pose has it. False: it isn't seen now.
        bool NjPlace(Player p, WpItem w, ref Vector3 at, ref Vector3 x)
        {
            if (p.Weapon.Id == WeaponId.Kusarigama)
                return true;  // (placed already: KusariMoves.cs)
            int arm = w.Arm;
            string part = w.G == null ? "" : w.G.Name;
            var b = NjOf(p);
            var v = b.K.Now;
            float away = Mathf.Clamp01(v[KtCut]);
            if (!NjSwung(p))
            {
                if (away > 0.5f && part != "Fuma" && part != "GreatStar")
                    return false;  // (a star, a needle, a charm: up the sleeve while both hands make a sign)
                bool left = w.Mirror;  // (what its left hand holds)
                Vector3 X = KtWay(left ? -v[KtBlade] : v[KtBlade], v[KtBlade + 1]), Y = Vector3.Cross(Vector3.forward, X).normalized, Z = Vector3.Cross(X, Y), d = at - (left ? njGripL : njGripR), o = KtV(v, left ? KtLeft : KtHand);
                Vector3 to = o + X * d.x + Y * d.y + Z * d.z, way = X * x.x + Y * x.y + Z * x.z;
                at = Vector3.Lerp(to, NjBack + new Vector3(-1f, 0.4f * d.y, 0.4f * d.x), away);
                x = away > 0.5f ? new Vector3(0.2f, x.y, x.x).normalized : way;
                return true;
            }
            if (away > 0.5f && (p.Weapon.Id == WeaponId.TwinTessen || arm == 0 && p.Weapon.Id == WeaponId.Nunchaku || part == "ChainLink"))
                return false;  // (fans up the sleeves, nunchaku in the belt)
            if (p.Weapon.Id == WeaponId.BoStaff)
            {
                var s = BoNow(p);
                at = arm != 0 ? BoHand(s, arm < 0) : s.P + s.X * s.Off;
                x = s.X;
                njHold = s.P;
            }
            else
                NjTip(v, ref at, ref x);
            if (b.Alt && b.Kind == 1)
                at.x = Mathf.Min(at.x, NjAltOf(p).Reach);  // (no further than its arms)
            if (arm > 0 && b.HandR > 0f)
            {
                at = Vector3.Lerp(at, KtV(v, KtHand), b.HandR);
                x = Vector3.Lerp(x, NjUp, b.HandR).normalized;
            }
            else if (arm < 0 && b.HandL > 0f)
            {
                at = Vector3.Lerp(at, KtV(v, KtLeft), b.HandL);
                x = Vector3.Lerp(x, NjUp, b.HandL).normalized;
            }
            else if (arm == 0 && away > 0f)
            {
                Vector3 X = new Vector3(-0.12f, 0.62f, 0.78f).normalized, Y = Vector3.Cross(Vector3.forward, X).normalized, Z = Vector3.Cross(X, Y), d = at - njHold;
                at = Vector3.Lerp(at, NjBack + X * d.x + Y * d.y + Z * d.z, away);
                x = Vector3.Lerp(x, X * x.x + Y * x.y + Z * x.z, away).normalized;
            }
            return true;
        }
        static readonly Vector3 NjBack = new Vector3(-9f, 1f, 24f);
        Vector3 njHold;  // what a swung weapon turns about on its way to the back: the middle of its two hands (WpFlush)

        /// WpFlush, before its parts: finds njHold.
        void NjHold()
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (var w in wpItems)
            {
                if (w.Arm == 0)
                    continue;
                var at = V3(w.At.x * mDir.X + w.At.y * mDir.Y, w.At.x * mSide.X + w.At.y * mSide.Y, w.At.z) / mU + V3(0f, 0f, MsHeldZ);
                sum += at;
                n++;
            }
            njHold = n == 0 ? V3(12f, 0f, MsHeldZ) : sum / n;
        }

        /// WalkStance: where its feet stand.
        void NjFeet(Player p, WalkMotion w)
        {
            var c = NjRest(p);
            w.Stand[1] = new V2(c.At(KtFootR, 0f, 0f), c.At(KtFootR + 1, 0f, 0f)); w.Stand[0] = new V2(c.At(KtFootL, 0f, 0f), c.At(KtFootL + 1, 0f, 0f));
        }

        /// BmHero, after its arms: the two fingers of a hand sign.
        void NjFingers(Player p, Vector3 rh, Vector3 lh)
        {
            var b = NjCaster(p);
            if (b == null || b.Swing > 0.5f)
                return;
            float sign = b.K.Now[KtGrip];
            if (sign < 0.5f)
                return;
            Rgba skin = NjSkin;
            for (int s = -1; s <= (sign > 1.5f ? 1 : -1); s += 2)
            {
                Vector3 h = s < 0 ? lh : rh;
                for (int f = 0; f < 2; f++)
                    MsLimb(h + V3(0.6f + 1.1f * f - 0.5f, 0f, 1.2f), h + V3(1.2f + 1.1f * f - 0.5f, 0f, 6.8f), 0.95f, 0.7f, skin, 6);
            }
        }
        static readonly Rgba NjSkin = new Rgba(0.93f, 0.74f, 0.58f);
    }
}
