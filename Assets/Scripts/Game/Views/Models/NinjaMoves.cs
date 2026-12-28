using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Ninja's own body in the 3D view (Docs/NinjaMoves3D.md): how each role stands, runs and dodges, what its whole body does with each weapon
    /// (the Katana has KatanaMoves.cs) and the hand signs of its abilities. MOCKUP: off in the game (NjLook) until the owner has picked; Tools/Preview/ninja.sh shows it.
    /// Drawing only, in KatanaMoves.cs's language (KtNames), with these channels its own way:
    ///   g  a hand sign: 1 two fingers up on the left hand, 2 both hands together
    ///   B  what a swung weapon's flat swing is tipped by: nose down, right side down (degrees);  E  and lifted
    ///   e  the weapon put away on the back (both hands free)
    /// What the model's own hands hold (stars, needles, charms, ...) goes with the right hand (h, b); a swung weapon keeps its look's hands.
    public partial class ArenaApp
    {
        internal static string NjLook;  // null: as it was; "A" or "B": which stand, run and dodge

        sealed class NjBody
        {
            public readonly KtBody K = new KtBody();
            public readonly float[] Rest = new float[KtN], Was = new float[KtN];
            public KtClip Clip;
            public int Kind, Shots, LastCode;           // Kind: 0 none, 1 a weapon's move, 2 a cast, 3 a Dodge
            public float At = -9f, Set = -9f, Into = 0.035f, Wound, Legs, Cd, Clock = -99f, CastAt = -9f, Run, HandL, HandR, Bo;
            public V2 Mv;
        }
        readonly Dictionary<int, NjBody> njBodies = new Dictionary<int, NjBody>();
        static readonly Dictionary<string, KtClip> njClips = new Dictionary<string, KtClip>();
        static KtClip NjClip(string s) { if (!njClips.TryGetValue(s, out var c)) njClips[s] = c = new KtClip(s); return c; }

        bool NjHas(Player p) => NjLook != null && In3D && fxOn && p != null && p.Weapon != null && p.Kit == Kit.Ninja && p.Weapon.Id != WeaponId.Katana && !p.Downed;
        bool NjOn(Player p) => NjHas(p) && WpReady && pwSalt == 0;
        NjBody NjOf(Player p) => njBodies.TryGetValue(p.Id, out var b) ? b : NjTick(p);

        /// Its weapon is swung by its own look (the arms with it, or in the model's hands: the Twin Tessen).
        bool NjSwung(Player p) => p.Weapon.Id == WeaponId.TwinTessen || LookDrawsArms(p);

        // --- Standing and running, by role and look -----------------------------------------------------------------------------

        static readonly string[,] NjStand =
        {
            {   // Tank: the horse stance, sunk between wide feet; the iron gate, side on in a long low bow
                "h 0 10 17 20|b 0 20 10|l 0 14 -13 25|c 0 7.6|n 0 14|w 0 0|R 0 2 14.5|L 0 2 -14.5|B 0 0 0|E 0 0",
                "h 0 -8 19 33|b 0 150 40|l 0 20 -4 26|c 0 7|n 0 12|w 0 44|s 0 -4|R 0 -14 8|L 0 12 -6|B 0 0 0|E 0 0",
            },
            {   // Healer: the crane, on one leg with its wings out; the floating monk, a hand in prayer
                "h 0 13 15 33|b 0 -10 20|l 0 -2 -25 33|u 0 .6|c 0 -1.5|n 0 3|w 0 14|s 0 3|R 0 0 1.5 0|L 0 5 -4 10.5|B 0 0 0|E 0 0",
                "h 0 12 13 22|b 0 0 5|l 0 11.5 -2.5 29|g 0 1|u 0 7.5|c 0 1|n 0 6|w 0 0|R 0 3 3 4|L 0 -4.5 -2.5 1|B 0 0 0|E 0 0",
            },
            {   // DPS: three points down, the blade cocked behind; the hidden blade, side on behind a hand sign
                "h 0 -11 15 27|b 0 160 25|l 0 15 -9 6|c 0 8|n 0 44|w 0 24|s 0 -6|R 0 -11 8|L 0 9 -8|B 0 0 0|E 0 0",
                "h 0 -10 7 19|b 0 170 -10|l 0 13 -1 32|g 0 1|c 0 3|n 0 8|w 0 52|R 0 -7 5|L 0 7 -3|B 0 0 0|E 0 0",
            },
        };
        static readonly bool[,] NjAir = { { false, false }, { true, true }, { false, false } };  // its feet are the pose's own (not on the floor)

        static readonly string[,] NjRun =
        {
            {   // the charging ox, shoulder first; the low stalk, arms wide
                "h 0 -9 18 18|b 0 160 -10|l 0 13 -6 22|c 0 5|n 0 46|w 0 30|s 0 0|B 0 10 0|E 0 -1",
                "h 0 2 22 17|b 0 80 -10|l 0 2 -22 17|c 0 6.5|n 0 34|w 0 0|s 0 0|B 0 0 12|E 0 -2",
            },
            {   // the light step, wings back; the glide, feet trailing
                "h 0 -9 21 31|b 0 150 20|l 0 -9 -21 31|c 0 -1|n 0 20|w 0 0|B 0 0 0|E 0 0",
                "h 0 -9 13 24|b 0 160 0|l 0 13 -3 28|g 0 1|c 0 0|n 0 32|w 0 0|u 0 8|R 0 -9 3 5|L 0 -12 -3 2|B 0 0 0|E 0 0",
            },
            {   // the shinobi run, both arms streaming behind; the blade run, one arm across
                "h 0 -17 9 25|b 0 175 12|l 0 -17 -9 25|c 0 3.5|n 0 48|w 0 0|B 0 0 0|E 0 0",
                "h 0 -16 12 20|b 0 170 -10|l 0 13 5 27|c 0 5|n 0 40|w 0 20|B 0 0 0|E 0 0",
            },
        };

        // --- Dodging (the whole figure's turn: NjDodgeLean) -----------------------------------------------------------------------

        static readonly string[,] NjDodge =
        {
            {   // the knee slide, a palm on the floor; the wheel, over its own hands
                "h 0 -10 16 28,.05 -13 18 30,.24 -13 18 30,.36 0 17 24|b 0 150 20|l 0 6 -14 20,.05 4 -20 7,.24 4 -20 7,.36 12 -12 22|g 0 0|c 0 7,.05 10.5,.24 10.5,.36 7|n 0 10,.05 14,.24 14,.36 12|w 0 0,.05 -24,.24 -24,.36 0|u 0 0"
                    + "|R 0 2 14,.05 13 8 0,.24 13 8 0,.36 2 14|L 0 2 -14,.05 -9 -7 -.5,.24 -9 -7 -.5,.36 2 -14|B 0 0 0,.05 -6 14,.24 -6 14,.36 0 0|E 0 0,.05 -4,.24 -4,.36 0",
                "h 0 0 12 40,.06 0 12 57,.24 0 12 57,.34 8 16 24|b 0 90 30|l 0 0 -12 40,.06 0 -12 57,.24 0 -12 57,.34 12 -13 24|g 0 0|c 0 4,.08 -2,.24 -2,.34 7|n 0 0,.34 10|w 0 0|u 0 0"
                    + "|R 0 0 9,.08 2 16 2,.24 2 16 2,.34 2 14|L 0 0 -9,.08 -2 -16 2,.24 -2 -16 2,.34 2 -14|B 0 0 0|E 0 0,.06 14,.24 14,.34 0",
            },
            {   // the crane's leap, split and turning; the petal flip, laid out flat
                "h 0 2 16 40,.06 3 21 44,.24 3 21 44,.36 13 15 33|b 0 60 40|l 0 2 -16 40,.06 -3 -23 40,.24 -3 -23 40,.36 -5 -24 40|g 0 0|c 0 -2|n 0 0,.08 10,.24 6|w 0 0|u 0 0"
                    + "|R 0 0 2,.07 15 1.5 11,.22 15 1.5 11,.36 0 1.5 0|L 0 0 -3,.07 -14 -2 11,.22 -14 -2 11,.36 5 -4 10.5|B 0 0 0|E 0 0,.08 8,.24 8,.36 0",
                "h 0 0 20 40,.05 -2 25 38,.24 -2 25 38,.34 12 13 22|b 0 90 10|l 0 0 -20 40,.05 -2 -25 38,.24 -2 -25 38,.34 11.5 -2.5 29|g 0 0,.3 0,.34 1|c 0 -3|n 0 0,.06 -14,.24 -10,.34 6|w 0 0|u 0 0"
                    + "|R 0 0 2,.06 -3 1.5 -1,.24 -3 1.5 -1,.34 3 3 4|L 0 0 -2,.06 -3 -1.5 -1,.24 -3 -1.5 -1,.34 -4.5 -2.5 1|B 0 0 0|E 0 0",
            },
            {   // the swallow, corkscrewing along flat; the hidden wheel, no hands
                "h 0 6 4 30,.05 7 -5 27,.22 7 -5 27,.34 -11 15 27|b 0 60 40|l 0 6 -4 30,.05 9 5 24,.22 9 5 24,.34 15 -9 6|g 0 0|c 0 -1,.24 -1,.34 8|n 0 6,.22 0,.34 40|w 0 0|u 0 0"
                    + "|R 0 0 2,.05 -2 2 -1,.2 -2 2 -1,.34 -11 8 0|L 0 0 -2,.05 -5 -2 2,.2 -5 -2 2,.34 9 -8 0|B 0 0 0|E 0 0",
                "h 0 0 18 30,.06 -6 21 26,.22 -6 21 26,.34 -10 7 19|b 0 120 0|l 0 0 -18 30,.06 -6 -21 26,.22 -6 -21 26,.34 13 -1 32|g 0 0,.32 0,.36 1|c 0 0,.34 3|n 0 0,.06 20,.22 20,.34 8|w 0 0|u 0 0"
                    + "|R 0 0 4,.07 9 9 6,.22 9 9 6,.34 -7 5 0|L 0 0 -4,.07 -9 -9 6,.22 -9 -9 6,.34 7 -3 0|B 0 0 0|E 0 0",
            },
        };

        /// DodgeLean for a Ninja: the figure turned for its role's own Dodge.
        bool NjDodgeLean(Player p, float k, V2 way)
        {
            if (!NjHas(p))
                return false;
            float on = DodgeIn(k), ease = 1f - (1f - k) * (1f - k), hop = Mathf.Sin(MathX.Pi * Mathf.Min(1f, k * 1.1f)), u = p.Def.BodyR / 18f * MsHeroU, mid = 21f * u;
            float to = MathX.WrapPi(way.Angle - p.Aim), quick = 1f - Mathf.Pow(1f - k, 3f), home = Mathf.Clamp01((k - 0.6f) / 0.4f);
            home = home * home * (3f - 2f * home);
            bool b = NjLook == "B";
            float face = to * Mathf.Clamp01(quick * 2.2f) * (1f - home);  // (it faces where it goes, and back to the aim)
            switch ((int)p.Role)
            {
                case 0:
                    if (!b)
                        LeanAbout(way, -0.42f * on, face, 1f, 1f, 6f * u, 6f * u);
                    else  // side on, over its hands
                        LeanAbout(way, MathX.Tau * ease, (to - MathX.Pi * 0.5f) * Mathf.Clamp01(quick * 2.2f) * (1f - home), 1f, 1f, 24f * u, 24f * u + 11f * u * hop);
                    break;
                case 1:
                    if (!b)
                        LeanAbout(way, 0.16f * on, to * (1f - home) * Mathf.Clamp01(quick * 2.2f) + MathX.Tau * ease, 1f, 1f, mid, mid + 22f * u * hop);
                    else
                        LeanAbout(way, -MathX.Tau * ease, (to + MathX.Pi) * (1f - home) * Mathf.Clamp01(quick * 2.2f), 1f, 1f, 24f * u, 24f * u + 20f * u * hop);
                    break;
                default:
                    if (!b)
                        LeanAbout(way, 1.42f * on, face + 2f * MathX.Tau * ease, 1f, 1f, 22f * u, Mathf.Lerp(22f * u, 27f * u, on));
                    else
                        LeanAbout(way, MathX.Tau * ease, (to + MathX.Pi * 0.5f) * Mathf.Clamp01(quick * 2.2f) * (1f - home), 1f, 1f, 20f * u, 20f * u + 25f * u * hop);
                    break;
            }
            return true;
        }

        // --- The weapons ----------------------------------------------------------------------------------------------------------

        /// Each weapon's moves, in the order they come (a combo's by its step).
        static readonly Dictionary<WeaponId, string[]> NjFire = new Dictionary<WeaponId, string[]>
        {
            [WeaponId.Shuriken] = new[]
            {
                // over the top, off the back foot
                "h 0 -8 13 38,.03 -10 12 41,.075 16 2 44,.11 26 -4 28,.16 19 -15 19,.24 14 -12 20|b 0 150 40,.075 10 40,.11 -10 -10,.16 -60 -30|l 0 18 -8 30,.05 14 -12 28,.12 -10 -14 22,.24 -8 -13 24"
                    + "|c 0 3,.05 2,.11 8,.24 7|n 0 0,.04 -8,.11 42,.24 34|w 0 34,.04 42,.11 -40,.24 -30|s .04 -8,.11 6,.24 0|R 0 -11 7,.05 -10 7 2,.11 -13 7 1|L 0 6 -6,.05 10 -6 5,.11 14 -6 0",
                // back across, low from the left hip
                "h 0 0 -16 20,.03 -3 -16 19,.08 22 -4 25,.11 25 10 28,.16 14 24 32,.24 10 23 31|b 0 -120 0,.08 -20 5,.11 30 8,.16 90 20|l 0 6 -14 24,.08 -6 -18 26,.24 -8 -18 27"
                    + "|c 0 7,.05 9,.11 6,.24 5|n 0 34,.05 40,.11 24,.24 20|w 0 -44,.04 -52,.11 34,.24 36|s 0 -6,.11 6|R 0 10 7,.05 12 8 3,.11 15 8 0|L 0 -10 -7,.11 -13 -6 1",
                // round in the air, and out of the turn
                "h 0 8 -10 24,.06 0 -16 23,.11 25 8 28,.17 12 22 30,.32 -6 18 28|b 0 -90 0,.06 -120 0,.11 10 0,.17 80 10|l 0 4 -8 24,.11 -4 -20 32,.32 -8 -18 28|y 0 0,.07 -30,.11 6,.3 360|u .07 0,.12 5,.19 11,.25 9,.31 0"
                    + "|c 0 6,.07 10,.17 0,.31 9,.4 7|n 0 26,.07 30,.17 6,.31 38,.4 34|w 0 -20,.07 -34,.11 20,.32 20|R 0 -6 7,.11 -6 7 1,.19 -2 5 6,.31 -10 9 0|L 0 6 -7,.07 9 -7 2,.19 7 -6 11,.31 10 -8 0",
            },
            [WeaponId.DragonFangKunai] = new[]
            {
                // underhand, a long lunge under it
                "h 0 -14 14 18,.03 -16 14 17,.08 12 8 14,.11 27 2 25,.16 24 -2 33,.25 16 2 28|b 0 180 -20,.08 20 -30,.11 0 5,.16 -10 40|l 0 14 -8 28,.11 -12 -14 24,.25 -10 -13 24"
                    + "|c 0 5,.05 7,.11 10,.25 8|n 0 30,.05 34,.11 40,.25 32|w 0 40,.04 48,.11 -26,.25 -14|R 0 -10 7,.11 -16 7 .5,.25 -14 7|L 0 6 -6,.05 12 -6 4,.11 18 -6 0,.25 14 -6",
                // from behind the ear, up on the front foot
                "h 0 -4 16 40,.035 -8 15 43,.08 18 4 40,.11 27 -2 27,.16 18 -14 17,.25 10 -12 18|b 0 150 60,.08 10 30,.11 0 -5,.16 -50 -50|l 0 20 -4 34,.11 -8 -16 22,.25 -8 -14 24"
                    + "|u .03 0,.07 4,.11 0|c 0 1,.04 -1,.11 7,.25 7|n 0 -6,.04 -14,.11 46,.25 36|w 0 38,.04 48,.11 -42,.25 -20|R 0 -9 7,.07 -10 7 7,.11 -9 7 9,.17 -4 7 5,.25 -10 7 0|L 0 9 -6,.07 10 -5 1,.11 12 -5 0",
            },
            [WeaponId.FumaShuriken] = new[]
            {
                // wound right round, and let go like a discus
                "h 0 4 22 24,.12 -14 22 22,.17 -17 20 24,.27 16 20 27,.31 26 6 28,.38 14 -16 34,.6 10 -10 28|b 0 60 0,.15 130 -10,.27 40 0,.31 0 5,.38 -70 20|l 0 12 -8 28,.12 20 -4 27,.27 -8 -20 26,.38 -14 -16 24,.6 4 -16 26"
                    + "|y 0 0,.12 -34,.16 -40,.31 360|u .15 0,.22 6,.31 0|c 0 7,.14 10,.22 3,.31 11,.6 8|n 0 14,.14 20,.31 34,.6 18|w 0 20,.14 46,.31 -34,.6 -10|s 0 0,.14 10,.31 -10,.6 0"
                    + "|R 0 -6 13,.14 -10 13,.22 -2 9 5,.31 -14 11 0,.6 -10 13|L 0 6 -13,.14 8 -13 2,.22 4 -9 6,.31 15 -11 0,.6 10 -13",
            },
            [WeaponId.AcupunctureNeedles] = new[]
            {
                // two fingers of the right hand, then of the left
                "h 0 8 10 38,.035 6 9 41,.07 26 6 33,.12 23 8 31,.2 14 14 32|b 0 60 60,.07 0 -5,.2 -10 10|l 0 -5 -22 38,.07 -10 -21 40|n 0 0,.03 -6,.07 14,.2 6|w 0 20,.03 28,.07 -14,.2 6|s .07 5,.2 2|u 0 .6,.07 2.5,.13 .6",
                "h 0 14 14 32,.07 -4 22 38,.2 6 18 36|b 0 0 10,.07 60 40|l 0 8 -10 38,.035 6 -9 41,.07 26 -6 33,.12 23 -8 31,.2 14 -12 33|n 0 0,.03 -6,.07 14,.2 6|w 0 -20,.03 -28,.07 14,.2 0|s .07 -4,.2 0|u 0 .6,.07 2.5,.13 .6",
            },
            [WeaponId.SpiritFan] = new[]
            {
                // swept up from the low left, on the toes
                "h 0 6 -14 18,.05 4 -16 16,.13 24 4 28,.2 14 22 42,.34 10 20 40|b 0 -110 -20,.05 -120 -30,.13 0 10,.2 70 50,.34 60 50|l 0 -6 -14 22,.13 -12 -20 26,.2 -12 -20 20,.34 -8 -22 30"
                    + "|c 0 5,.05 7,.13 0,.2 -2,.34 -1|u .08 0,.16 4,.26 .6|n 0 20,.05 28,.13 6,.2 -8,.34 0|w 0 -34,.05 -44,.2 36,.34 26|s 0 -8,.2 8,.34 4|R 0 4 4 0,.13 6 3 0,.34 0 1.5 0|L 0 -8 -6 0,.13 -10 -5 5,.2 -13 -4 12,.34 -6 -4 10",
                // twirled round, and drawn back in over the head
                "h 0 10 20 42,.05 8 18 44,.14 24 -2 28,.22 12 -18 20,.34 10 -12 24|b 0 60 60,.05 40 80,.14 0 0,.22 -80 -20,.34 -60 0|l 0 -6 -20 34,.14 -8 -22 40,.34 -6 -22 38"
                    + "|y 0 0,.05 0,.22 -360|c 0 0,.14 -1,.22 4,.34 1|u .04 0,.12 7,.22 .6|n 0 -4,.14 8,.22 20,.34 6|w 0 24,.14 0,.22 -24,.34 -10|R 0 0 1.5 0,.12 0 1.5 0,.34 0 1.5 0|L 0 -4 -4 10,.12 5 -6 12,.22 -7 -6 0,.34 3 -4 8",
            },
            [WeaponId.Ofuda] = new[]
            {
                // the charm to the lips, two fingers on it; then the open palm
                "h 0 10 0 37,.08 9 0 38,.13 27 2 30,.22 26 3 29,.4 13 14 31|b 0 90 70,.08 90 80,.13 0 10,.4 -10 20|l 0 10 -5 34,.08 9 -4 35,.13 -8 -18 24,.22 -9 -18 24,.4 -4 -22 38|g 0 1,.1 1,.13 0"
                    + "|c 0 1,.08 0,.13 6,.22 6,.4 0|n 0 -2,.08 -6,.13 26,.22 22,.4 4|w 0 0,.08 14,.13 -26,.22 -22,.4 10|u .07 0,.1 3,.13 0|R 0 0 3 0,.08 -4 3 0,.13 -12 5 0,.3 -8 4 0,.4 0 1.5 0|L 0 4 -4 9,.08 7 -4 12,.13 13 -5 0,.26 11 -5 0,.4 5 -4 10",
                // both arms wide, and swept together
                "h 0 0 24 38,.07 -4 24 40,.13 24 5 31,.22 23 6 30,.4 13 15 32|b 0 90 30,.13 0 10|l 0 0 -24 38,.07 -4 -24 40,.13 23 -5 31,.22 21 -6 30,.4 -5 -23 38|y .05 0,.13 0|c 0 0,.13 4,.4 0|n 0 -10,.07 -14,.13 24,.22 20,.4 4|w 0 0|u .04 0,.09 6,.14 0"
                    + "|R 0 0 2 0,.09 -5 3 6,.14 11 4 0,.26 9 4 0,.4 0 1.5 0|L 0 0 -2 0,.09 -6 -3 9,.14 -11 -5 0,.26 -8 -5 0,.4 5 -4 10",
            },
            [WeaponId.TwinTessen] = new[]
            {
                "B 0 -16 -22,.1 14 24,.2 8 16|E 0 -5,.1 3|c 0 4,.1 2|n 0 16,.1 6|w 0 30,.1 -34,.2 -26|s 0 8,.1 -8|u 0 0|R 0 -8 5 0,.1 -10 4 3|L 0 8 -5 0|l 0 0 0 0",
                "B 0 -16 22,.1 14 -24,.2 8 -16|E 0 -5,.1 3|c 0 4,.1 2|n 0 16,.1 6|w 0 -30,.1 34,.2 26|s 0 -8,.1 8|u 0 0|R 0 8 5 0|L 0 -8 -5 0,.1 -10 -4 3",
                "B 0 -20 0,.12 16 0,.24 12 0|E 0 4,.12 -3|c 0 0,.06 -2,.12 7,.24 6|n 0 -10,.06 -16,.12 34,.24 26|w 0 0|u .02 0,.07 7,.12 0|R 0 -4 4 4,.12 -11 6 0|L 0 6 -4 9,.12 13 -5 0",
                "B 0 0 10,.18 0 -10,.36 0 0|E 0 0,.1 6,.3 0|c 0 2,.05 6,.14 -2,.36 3|n 0 6|w 0 0|r 0 0,.18 10,.36 0|u .04 0,.16 14,.24 13,.36 0|R 0 0 2 0,.12 -3 3 6,.24 3 2 8,.36 0 3 0|L 0 5 -4 8,.12 9 -7 13,.24 -9 -7 13,.36 -5 -4 0",
                "B 0 12 0,.12 -16 0,.3 -12 0|E 0 -4,.12 6|c 0 7,.12 -2,.3 -1|n 0 34,.12 -16,.3 -10|w 0 0|u .06 0,.14 6,.24 0|R 0 -4 4 0|L 0 6 -4 0,.12 8 -3 12,.3 7 -3 11,.42 3 -4 9",
            },
            [WeaponId.Kusarigama] = new[]
            {
                // the sickle, reaped from low across; then the weight, slung from the hips
                "B 0 10 -26,.06 14 -30,.16 -8 26,.3 -4 14|E 0 -2,.16 5,.3 0|c 0 7,.05 11,.16 5,.3 7|n 0 20,.06 34,.16 8,.3 14|w 0 0,.06 26,.16 -34,.3 -10|s 0 0,.06 10,.16 -10,.3 0|p 0 0|R 0 -4 14 0,.06 -8 14 0,.16 10 13 0,.3 4 14 0|L 0 6 -14 0,.16 -4 -15 0,.3 2 -14.5 0",
                "B 0 0 0,.13 -10 12,.26 14 -8,.55 -14 0,.65 0 0|E 0 0,.13 7,.26 -2,.65 0|c 0 7,.13 4,.26 11,.36 9,.55 12,.65 7.6|n 0 10,.13 -14,.26 40,.36 26,.55 -20,.65 12|w 0 0,.13 40,.26 -36,.36 -20,.55 34,.65 0|R 0 -4 13,.13 -8 13,.26 -15 11,.55 14 12,.65 2 14.5|L 0 6 -13 0,.13 9 -13 6,.26 17 -11 0,.42 16 -11 0,.55 -8 -13 0,.65 2 -14.5",
            },
            [WeaponId.BoStaff] = new[]
            {
                // slash: up from the floor; jab: the long bow; spin: off the ground, a leg flung round
                "B 0 -10 -26,.05 -12 -30,.14 10 26,.3 4 8|E 0 -4,.05 -6,.14 4,.3 0|c 0 9,.05 11,.14 5,.32 7|n 0 24,.05 30,.14 10,.32 14|w 0 26,.05 34,.14 -34,.32 0|s 0 8,.14 -10,.32 0|R 0 -10 12,.14 -12 12|L 0 9 -12,.05 10 -12 3,.14 14 -12 0",
                "B 0 -6 0,.05 -10 0,.11 6 0,.3 2 0|E 0 2,.11 -5,.3 -2|c 0 5,.05 4,.11 12,.2 11,.3 8|n 0 4,.05 -10,.11 38,.2 34,.3 16|w 0 30,.05 44,.11 -38,.2 -34,.3 0|R 0 -10 11,.11 -18 9,.3 -8 13|L 0 8 -10,.06 13 -9 5,.11 19 -8 0,.3 8 -13 0",
                "B 0 0 -10,.12 0 14,.3 0 -14,.45 0 0|E 0 -4,.12 5,.3 5,.45 0|c 0 8,.06 11,.16 0,.28 0,.4 11,.7 7.6|n 0 20,.16 8,.28 14,.4 26,.7 14|w 0 0,.7 0|r 0 0,.16 -14,.28 14,.4 0|u .06 0,.18 17,.26 16,.38 0"
                    + "|R 0 -4 12 0,.12 -2 8 5,.18 4 17 12,.28 -4 17 12,.4 2 15 0|L 0 4 -12 0,.12 2 -7 6,.18 0 -5 10,.28 1 -5 10,.4 2 -15 0",
            },
            [WeaponId.Nodachi] = new[]
            {
                "B 0 6 -14,.2 10 -20,.4 -4 16,.6 0 0|E 0 -4,.2 -5,.4 2,.6 0|c 0 8,.2 12,.32 8,.4 8,.7 7|n 0 26,.2 40,.4 20,.7 14|w 0 30,.2 46,.4 -40,.7 0|R 0 -10 12,.24 -12 12 0,.34 12 12 0,.6 6 13|L 0 8 -12,.34 -10 -12 0,.6 -4 -14",
                "B 0 -14 14,.24 -18 20,.4 14 -20,.6 0 0|E 0 8,.24 11,.4 -4,.6 0|c 0 4,.24 1,.4 11,.7 7|n 0 0,.24 -16,.4 36,.7 14|w 0 -26,.24 -40,.4 36,.7 0|u .2 0,.29 6,.38 0|R 0 10 12,.24 10 12 0,.4 -10 13|L 0 -8 -12,.24 -8 -12 0,.32 4 -11 7,.4 13 -12 0",
                "B 0 0 -8,.4 0 -12,.57 0 14,.74 0 0|E 0 -5,.4 -8,.74 0|c 0 10,.38 12.5,.5 9,.74 11,1 7|n 0 24,.4 34,.74 20,1 14|w 0 30,.4 40,.74 -30,1 0|s .4 8,.57 -8,.74 0|R 0 -8 14,.4 -6 15 0,.57 9 14 0,.74 -4 15|L 0 8 -14,.4 7 -15 0,.57 -8 -14 0,.74 6 -15",
                "B 0 0 0,.34 0 -10,.62 0 10,.74 -30 0,.82 14 0,1.1 6 0|E 0 0,.62 4,.74 16,.82 -6,1.1 -2|c 0 7,.34 9,.62 6,.7 9,.76 -2,.83 13,1.05 12,1.3 7|n 0 14,.62 10,.74 -34,.83 54,1.05 46,1.3 14|w 0 0|u .66 0,.75 20,.79 17,.83 0"
                    + "|p .7 0,.78 -10,.83 0|R 0 -4 13,.68 -4 12 0,.75 -7 8 10,.83 -13 13 0,1.2 -4 14|L 0 4 -13,.68 4 -12 0,.75 2 -8 12,.83 13 -13 0,1.2 4 -14",
                "B 0 4 -14,.24 4 -16,.46 0 14,.54 0 16,.76 0 -14,.95 0 0|E 0 -3|c 0 8,.24 11,.46 7,.54 11,.76 7,1 7|n 0 28,.8 24,1 14|w 0 30,.24 40,.46 -36,.54 -40,.76 34,1 0",
                "B 0 -4 0,.08 -6 0,.2 4 0|E 0 0|c 0 5,.08 4,.18 11,.38 7|n 0 0,.08 -8,.18 34,.38 14|w 0 26,.08 34,.18 -30,.38 0|R 0 -10 11,.18 -17 9,.38 -8 13|L 0 8 -10,.1 12 -9 4,.18 18 -8 0,.38 8 -13",
            },
            [WeaponId.Nunchaku] = new[]
            {
                "B 0 -10 0,.1 14 0,.3 4 0|E 0 8,.05 10,.1 0|c 0 3,.05 1,.1 9,.3 6|n 0 -6,.05 -12,.1 38,.3 28|w 0 34,.05 42,.1 -34,.3 -10|R 0 -9 7,.1 -14 7,.3 -9 7|L 0 7 -6,.05 9 -6 5,.1 15 -6 0,.3 8 -7",
                "B 0 6 24,.05 8 28,.14 -8 -24,.32 0 0|E 0 -3,.14 4,.32 0|c 0 7,.05 9,.14 3,.32 6|n 0 34,.14 4,.32 26|w 0 -36,.05 -44,.14 40,.32 10|r 0 0,.14 10,.32 0|R 0 8 7 0,.08 12 8 10,.14 19 6 20,.2 14 7 12,.3 -8 8 0|L 0 -4 -5 0,.3 6 -7 0",
                "B 0 0 20,.12 0 -20,.25 0 20,.38 0 -20,.5 0 0|E 0 2|c 0 6,.12 4,.25 7,.38 4,.5 7|n 0 26|w 0 30,.12 -30,.25 30,.38 -30,.5 0|s 0 10,.12 -10,.25 10,.38 -10,.5 0|R 0 -6 7,.25 6 8 0,.5 -9 7|L 0 6 -7,.25 -6 -8 0,.5 8 -7",
                "B 0 0 0,.35 -24 0,.44 20 0,.75 4 0|E 0 4,.35 16,.44 -5,.75 0|c 0 8,.12 11,.3 -2,.44 12,.6 10,.75 7|n 0 24,.3 -28,.44 52,.6 40,.75 30|w 0 0|y .12 0,.36 360|u .1 0,.25 20,.36 16,.44 0"
                    + "|R 0 -6 7 0,.12 -6 7 0,.25 -8 4 12,.35 -9 4 13,.44 -12 9 0|L 0 6 -7 0,.12 6 -7 0,.25 -2 -4 13,.35 -6 -4 13,.44 11 -9 0",
            },
        };

        /// When what's thrown leaves the hand, in its moves (s). The game throws as you press: the wind-up plays while the last throw's wait runs out.
        static readonly Dictionary<WeaponId, float> NjLeaves = new Dictionary<WeaponId, float>
        {
            [WeaponId.Shuriken] = 0.11f, [WeaponId.DragonFangKunai] = 0.11f, [WeaponId.FumaShuriken] = 0.31f, [WeaponId.AcupunctureNeedles] = 0.07f, [WeaponId.SpiritFan] = 0.13f, [WeaponId.Ofuda] = 0.13f,
        };
        const float NjSnap = 0.045f;  // s from the press to the hand's full stretch

        // --- The abilities: hand signs, throws and stamps ----------------------------------------------------------------------------

        static readonly Dictionary<AbilityId, string> NjCasts = new Dictionary<AbilityId, string>
        {
            // DPS
            [AbilityId.ShadowStep] = "l 0 12 0 33,.05 12 1 36,.2 12 1 36|g 0 1|c 0 6,.1 9|n 0 20|w 0 40|h 0 -10 9 20|b 0 170 0",  // (gone at once)
            [AbilityId.Vanish] = "l 0 10 -4 26,.05 12 1 36,.42 12 1 36,.55 14 -6 20|g 0 1,.45 1,.5 0|h 0 -8 14 20,.08 -4 22 14,.5 -4 22 14|b 0 170 -30|c 0 4,.06 9.5,.42 9.5,.55 8|n 0 20,.06 34,.42 34|w 0 10,.06 40,.42 40,.55 24|y 0 0|R 0 -9 7,.06 -9 9 0,.42 -9 9|L 0 8 -7,.06 9 -7 0,.42 9 -7",
            [AbilityId.BladeFan] = "h 0 6 -10 28,.07 4 -12 30,.13 2 26 33,.38 0 26 31,.5 -8 16 27|b 0 -100 0,.13 90 0|l 0 6 10 26,.07 4 12 24,.13 2 -26 33,.38 0 -26 31,.5 12 -10 12|y 0 0,.05 -20,.24 700,.28 720|u .03 0,.12 14,.18 13,.27 0"
                + "|c 0 7,.05 10,.12 -1,.27 9,.42 9|n 0 26,.12 0,.27 26,.42 34|w 0 0|R 0 -4 5 0,.12 -3 3 5,.27 -7 10 0,.42 -9 9 0|L 0 4 -5 0,.12 5 -4 11,.27 8 -10 0,.42 9 -8 0",
            [AbilityId.SenbonSeekers] = "e 0 0,.03 1,.4 1,.5 0|h 0 10 3 30,.05 11 1.5 33,.17 11 1.5 33,.23 -8 23 40,.42 -8 23 38,.52 -8 14 26|b 0 90 70|l 0 10 -3 30,.05 11 -1.5 33,.17 11 -1.5 33,.23 -8 -23 40,.42 -8 -23 38,.52 14 -9 8|g 0 2,.17 2,.2 0"
                + "|c 0 4,.05 6,.17 7,.23 3,.42 5,.52 8|n 0 14,.17 20,.23 -14,.42 -6,.52 40|w 0 0|R 0 -7 6,.23 -6 8|L 0 6 -6,.23 6 -8",
            [AbilityId.DeathLotus] = "e 0 0,.03 1,.55 1,.65 0|h 0 10 3 30,.05 11 1.5 34,.09 11 3 30,.13 11 1.5 35,.17 11 3 30,.21 11 1.5 35,.34 11 1.5 35,.42 0 25 36,.6 0 25 34|b 0 90 80|l 0 10 -3 30,.05 11 -1.5 34,.09 11 -3 32,.13 11 -1.5 35,.17 11 -3 32,.21 11 -1.5 35,.34 11 -1.5 35,.42 0 -25 36,.6 0 -25 34|g 0 2,.34 2,.4 0"
                + "|u .3 0,.42 16,.55 16,.72 0|c 0 7,.3 10,.42 -2,.6 -1,.74 9|n 0 20,.34 26,.42 -12,.6 -6,.74 36|w 0 0|y .34 0,.6 360|R 0 -6 7 0,.42 -3 4 5,.72 -10 8 0|L 0 6 -7 0,.42 5 -4 11,.72 9 -8 0",
            // Tank
            [AbilityId.ShadowClone] = "e 0 0,.04 1,.4 1,.5 0|h 0 12 4 28,.05 13 2 33,.3 13 2 33,.36 24 12 29,.46 22 13 28|b 0 90 80|l 0 12 -4 28,.05 13 -1 33,.3 13 -1 33,.36 24 -12 29,.46 22 -13 28|g 0 2,.3 2,.33 0|c 0 7,.05 9,.3 10,.36 9,.6 7.6|n 0 10,.3 10,.36 30,.5 22,.6 14|w 0 0|R 0 2 14.5,.05 1 17|L 0 2 -14.5,.05 1 -17",
            [AbilityId.SmokeBomb] = "h 0 6 16 40,.05 2 16 53,.1 15 13 20,.13 17 12 9,.3 15 13 12,.45 10 17 20|b 0 60 60,.13 0 -60|e 0 .0,.03 1,.34 1,.45 0|l 0 12 -10 30,.1 8 -20 34,.13 12 -3 37,.34 12 -3 37,.45 14 -13 25|g 0 0,.1 0,.13 1,.34 1,.4 0"
                + "|c 0 4,.05 0,.13 11,.32 11,.5 7.6|n 0 0,.05 -14,.13 46,.32 40,.5 14|w 0 10,.05 26,.13 -20,.32 -16,.5 0|R 0 -6 12,.13 -10 12|L 0 8 -12,.05 8 -12 6,.13 13 -12 0",
            [AbilityId.CeremonialArmor] = "e 0 0,.04 1,.52 1,.62 0|h 0 6 19 22,.1 8 13 20,.3 6 13 20,.38 4 20 47,.52 4 20 47|b 0 60 -30|l 0 6 -19 22,.1 8 -13 20,.3 6 -13 20,.38 4 -20 47,.52 4 -20 47|c 0 7,.1 10.5,.3 10.5,.38 2,.52 3,.62 7.6|n 0 14,.1 44,.3 44,.38 -12,.52 -8,.62 14|w 0 0|R 0 2 14.5,.1 11 9,.3 11 9,.38 2 13|L 0 2 -14.5,.1 -10 -8 0,.3 -10 -8 0,.38 2 -13",
            [AbilityId.BambooGrove] = "e 0 0,.03 1,.5 1,.62 0|h 0 11 3 32,.06 12 1.5 38,.1 6 9 50,.17 15 8 9,.46 15 8 9,.6 10 17 20|b 0 60 -30|l 0 11 -3 32,.06 12 -1.5 38,.1 6 -9 50,.17 15 -8 9,.46 15 -8 9,.6 14 -13 25|g 0 2,.07 2,.09 0|u .06 0,.12 9,.17 0"
                + "|c 0 7,.06 9,.12 -1,.17 12.5,.46 12.5,.64 7.6|n 0 14,.12 -16,.17 60,.46 58,.64 14|w 0 0|R 0 2 14.5 0,.12 -2 10 9,.17 -4 15 0|L 0 2 -14.5 0,.12 2 -10 9,.17 -4 -15 0",
            [AbilityId.ThousandClones] = "e 0 0,.04 1,.7 1,.8 0|h 0 12 4 28,.05 12 2 34,.1 13 4 28,.15 12 2 34,.2 13 4 28,.25 12 2 35,.7 12 2 35|b 0 90 80|l 0 12 -4 28,.05 12 -1 34,.1 13 -4 30,.15 12 -1 34,.2 13 -4 30,.25 12 -1 35,.7 12 -1 35|g 0 2,.7 2,.74 0"
                + "|c 0 7,.25 5,.3 11,.7 11,.85 7.6|n 0 10,.25 0,.3 20,.7 16|w 0 0|R 0 2 14.5 0,.25 2 15 8,.3 1 18 0,.7 1 18|L 0 2 -14.5,.3 1 -16",
            // Healer
            [AbilityId.HealingDash] = "h 0 12 14 30,.06 -6 23 34,.4 -9 21 31|b 0 60 20|l 0 12 -4 30,.06 -6 -23 34,.4 -9 -21 31|y 0 0,.04 0,.26 360|u .02 0,.12 11,.26 1|c 0 4,.12 -2,.3 0|n 0 20,.12 4,.3 18|w 0 0|R 0 0 2 0,.12 0 1.5 1,.3 0 1.5 0|L 0 4 -4 8,.12 -9 -4 14,.3 -8 -4 8",
            [AbilityId.Substitution] = "e 0 0,.03 1|h 0 11 3 32,.05 11 1.5 34,.3 11 1.5 34|b 0 90 80|l 0 11 -3 32,.05 11 -1.5 34,.3 11 -1.5 34|g 0 2,.3 2,.36 0|y 0 0,.3 360|u 0 0,.12 9,.3 .6|c 0 1|n 0 8|w 0 0|R 0 1 1.5 0|L 0 2 -3 7",
            [AbilityId.SpiritWard] = "e 0 0,.03 1,.42 1,.52 0|h 0 10 2 38,.06 10 2 40,.14 26 5 28,.4 25 6 28,.54 13 15 33|b 0 90 40|l 0 10 -2 38,.06 10 -2 40,.14 26 -5 28,.4 25 -6 28,.54 -5 -24 40|g 0 2,.06 2,.09 0|c 0 0,.14 7,.4 6,.54 -1|n 0 -8,.06 -12,.14 32,.4 26,.54 3|w 0 0"
                + "|R 0 0 2 0,.06 -4 3 0,.14 -13 6 0,.4 -12 6 0,.54 0 1.5 0|L 0 4 -4 8,.06 7 -4 12,.14 13 -6 0,.4 12 -6 0,.54 5 -4 10.5",
            [AbilityId.ChakraReserves] = "e 0 0,.03 1,.6 1,.7 0|h 0 11 3 28,.06 11 1.2 29,.44 11 1.2 30,.52 0 22 42,.64 2 21 40|b 0 90 80|l 0 11 -3 28,.06 11 -1.2 29,.44 11 -1.2 30,.52 0 -22 42,.64 2 -21 40|g 0 2,.44 2,.48 0|u 0 .6,.14 9,.44 11,.56 12,.72 .6|c 0 0|n 0 10,.06 16,.44 14,.52 -12,.7 3|w 0 0"
                + "|R 0 0 1.5 0,.14 6 4 7,.5 6 4 7,.72 0 1.5 0|L 0 5 -4 10,.14 5 -4 7,.5 5 -4 7,.72 5 -4 10.5",
            [AbilityId.BlossomStorm] = "e 0 0,.03 1,.8 1,.9 0|h 0 11 3 30,.05 11 1.5 33,.2 11 1.5 33,.3 0 25 38,.75 0 25 38,.9 13 15 33|b 0 90 60|l 0 11 -3 30,.05 11 -1.5 33,.2 11 -1.5 33,.3 0 -25 38,.75 0 -25 38,.9 -5 -24 40|g 0 2,.2 2,.24 0|y .18 0,.8 720|u 0 .6,.18 0,.35 15,.65 15,.85 .6|c 0 0,.18 6,.35 -2|n 0 6,.18 16,.35 -8,.85 3|w 0 0"
                + "|R 0 0 1.5 0,.35 0 1.5 -1,.85 0 1.5 0|L 0 5 -4 10,.35 -8 -4 12,.65 -8 -4 12,.85 5 -4 10.5",
        };

        // --- Its pose now ----------------------------------------------------------------------------------------------------------

        NjBody NjTick(Player p)
        {
            if (!njBodies.TryGetValue(p.Id, out var b))
                njBodies[p.Id] = b = new NjBody();
            float now = juiceClock, dt = now - b.Clock;
            int role = Mathf.Min((int)p.Role, 2), look = NjLook == "B" ? 1 : 0;
            bool swung = NjSwung(p), fresh = dt > 0.2f || dt < 0f;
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
            b.Run += (amt - b.Run) * (fresh ? 1f : 1f - Mathf.Exp(-dt * 14f));
            KtClip S = NjClip(NjStand[role, look]), R = NjClip(NjRun[role, look]);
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
            float air = NjAir[role, look] ? 1f - b.Run : 0f;
            if (role == 1 && look == 0)
            {
                v[KtUp] += 7f * b.Run * (w == null ? 0f : w.Rise);  // (bounding)
                v[KtLeft + 2] += 1.5f * Mathf.Sin(now * 1.7f) * (1f - b.Run); v[KtSide] += 2f * Mathf.Sin(now * 1.3f) * (1f - b.Run);
            }
            if (role == 1 && look == 1)
            {
                air = 1f;
                v[KtUp] += 1.2f * Mathf.Sin(now * 2.1f);
                v[KtFootL + 2] += Mathf.Sin(now * 2.1f + 1f) * 0.8f;
            }
            if (role == 0 && w != null)
                v[KtUp] += 2.5f * b.Run * w.Rise;

            // something begins?
            int kind = 0;
            KtClip clip = null;
            float at = now;
            if (DodgeK(p, out float dk, out _))
            {
                if (b.Kind != 3 || now - b.At > DodgeMove + 0.02f)
                {
                    kind = 3; clip = NjClip(NjDodge[role, look]); at = now - dk * DodgeMove;
                }
            }
            else if (game != null)
            {
                Effect cast = null;
                foreach (var fx in FxOf(FxKind.Callout))
                    if (fx.Kind == FxKind.Callout && (int)fx.Pos2.X == p.Id && (cast == null || fx.T < cast.T))
                        cast = fx;
                if (cast != null && now - cast.T > b.CastAt + 0.1f && cast.T < 0.12f && NjCasts.TryGetValue((AbilityId)(int)cast.Pos2.Y, out var s))
                {
                    kind = 2; clip = NjClip(s); at = b.CastAt = now - cast.T;
                }
            }
            if (kind == 0 && p.FireCd > b.Cd + 0.04f && !(b.Kind == 2 && now - b.At < b.Clip.End) && !(b.Kind == 3 && now - b.At < DodgeMove) && NjFire.TryGetValue(p.Weapon.Id, out var moves))
            {
                int i = NjStep(p, b, moves.Length);
                if (i >= 0)
                {
                    kind = 1; clip = NjClip(moves[i]); b.Shots++;
                    if (NjLeaves.TryGetValue(p.Weapon.Id, out float leaves))
                        at = now - Mathf.Max(0f, leaves - NjSnap);
                }
            }
            b.Cd = p.FireCd; b.Bo = p.BoStep; b.LastCode = p.KusariStep;
            var n = b.K.Now;
            System.Array.Copy(n, b.Was, KtN);
            if (kind != 0)
            {
                NjFrom(b);
                b.Into = kind == 3 ? 0.05f : 0.035f;
                b.Kind = kind; b.Clip = clip; b.At = at; b.Set = now - Mathf.Min(dt, 0.017f);
            }

            // the pose
            float t = now - b.At, back = b.Kind == 0 ? 1f : KtSoft((t - b.Clip.End) / (b.Kind == 1 ? 0.22f : 0.26f)), into;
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
            float act = 1f - back, wound = NjWind(p, b, n);
            if (wound <= 0f && b.Wound > 0f && kind == 0)  // (wound up, and nothing thrown: down again)
            {
                NjFrom(b);
                b.Set = now - Mathf.Min(dt, 0.017f); b.Into = 0.24f;
            }
            b.Wound = wound;
            into = KtSoft((now - b.Set) / b.Into);
            if (into < 1f)
                for (int k = 0; k < KtN; k++)
                    n[k] = b.K.From[k] + (n[k] - b.K.From[k]) * into;
            bool feet = b.Kind != 0 && b.Clip.T[KtFootR] != null;
            act = Mathf.Max(act, wound);
            float legs = feet ? act * (b.Kind == 3 ? 1f : 1f - 0.92f * b.Run) : 0f;
            legs = Mathf.Max(legs, air);
            b.Legs = legs = fresh ? legs : b.Legs + (legs - b.Legs) * (1f - Mathf.Exp(-dt * 45f));
            b.HandL = !swung ? 1f : b.Kind >= 2 && b.Clip.T[KtLeft] != null ? act : 0f;
            b.HandR = !swung ? 1f : Mathf.Clamp01(n[KtCut]);
            if (swung && b.Kind == 3)
                b.HandL = 0f;  // (both hands stay on what it swings)
            b.K.Legs = 0.45f; b.K.Stepped = legs > 0.01f; b.K.At = now - 0.45f - 0.12f * (1f - legs);
            b.K.Clock = now;
            return b;
        }

        /// What it was in a frame ago is what it goes on from.
        static void NjFrom(NjBody b)
        {
            System.Array.Copy(b.Was, b.K.From, KtN);
            foreach (int k in KtRound)
                b.K.From[k] -= 360f * Mathf.Round(b.K.From[k] / 360f);
        }

        /// The next throw's wind-up, over the end of the last one; how far into it.
        float NjWind(Player p, NjBody b, float[] n)
        {
            if (b.Kind != 1 || p.FireCd <= 0f || !NjLeaves.TryGetValue(p.Weapon.Id, out float leaves))
                return 0f;
            float lead = leaves - NjSnap, t = lead - p.FireCd;
            if (t <= 0f)
                return 0f;
            var moves = NjFire[p.Weapon.Id];
            var c = NjClip(moves[b.Shots % moves.Length]);
            float on = KtSoft(t / Mathf.Min(0.08f, lead));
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

        /// Which of its weapon's moves a press just now is (-1: none of these).
        int NjStep(Player p, NjBody b, int n)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.BoStaff: return Mathf.Clamp((int)b.Bo, 0, 2);
                case WeaponId.Kusarigama: return p.KusariWhirl ? -1 : p.HookT > 0f ? 1 : 0;
                case WeaponId.TwinTessen: { var fx = TtStepFx(p.Id); return fx == null ? -1 : Mathf.Clamp(Mathf.RoundToInt(fx.Radius) % 10 - 1, 0, n - 1); }
                case WeaponId.Nunchaku: { var fx = NunFxOf(p.Id); return fx == null ? -1 : Mathf.Clamp(Mathf.RoundToInt(fx.Radius) % 10 - 1, 0, n - 1); }
                case WeaponId.Nodachi: { var fx = NodFxOf(p.Id); int c = fx == null ? 0 : Mathf.RoundToInt(fx.Radius) % 100; return c >= 8 ? n - 1 : Mathf.Clamp(c, 0, n - 2); }
                default: return b.Shots % n;
            }
        }

        // --- The hands and what they hold --------------------------------------------------------------------------------------------

        Vector3 njGripR;  // where its look has its right hand (PvFigureArms), before the pose takes it

        /// PvFigureArms: the model's own hands, in the pose.
        void NjHands(Player p)
        {
            njGripR = figR;
            if (!NjOn(p))
                return;
            var b = NjOf(p);
            var v = b.K.Now;
            if (NjSwung(p))
            {
                Vector3 way = Vector3.right;
                NjTip(v, ref figR, ref way);
                heroRodR = way;
                way = Vector3.right;
                NjTip(v, ref figL, ref way);
                heroRodL = way;
            }
            else
                heroRodR = KtWay(v[KtBlade], v[KtBlade + 1]);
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

        /// A swung weapon's flat swing, tipped with the move.
        static void NjTip(float[] v, ref Vector3 at, ref Vector3 x)
        {
            float a = v[TmBlade] * Mathf.Deg2Rad, r = v[TmBlade + 1] * Mathf.Deg2Rad;
            var c = new Vector3(2f, 0f, 24.5f);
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
        bool NjPlace(Player p, int arm, bool light, ref Vector3 at, ref Vector3 x)
        {
            var b = NjOf(p);
            var v = b.K.Now;
            float away = Mathf.Clamp01(v[KtCut]);
            if (!NjSwung(p))
            {
                if (away > 0.5f && light)
                    return false;  // (a star, a needle, a charm: up the sleeve while both hands make a sign)
                Vector3 X = KtWay(v[KtBlade], v[KtBlade + 1]), Y = Vector3.Cross(Vector3.forward, X).normalized, Z = Vector3.Cross(X, Y), d = at - njGripR, o = KtV(v, KtHand);
                Vector3 to = o + X * d.x + Y * d.y + Z * d.z, way = X * x.x + Y * x.y + Z * x.z;
                at = Vector3.Lerp(to, NjBack + new Vector3(-1f, 0.4f * d.y, 0.4f * d.x), away);
                x = away > 0.5f ? new Vector3(0.2f, x.y, x.x).normalized : way;
                return true;
            }
            if (away > 0.5f && p.Weapon.Id == WeaponId.TwinTessen)
                return false;
            NjTip(v, ref at, ref x);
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
        Vector3 njHold;  // the middle of a swung weapon's two hands (WpFlush)

        /// WpFlush, before its parts: the middle of the hands on it.
        void NjHold()
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (var w in wpItems)
                if (w.Arm != 0)
                {
                    sum += V3(w.At.x * mDir.X + w.At.y * mDir.Y, w.At.x * mSide.X + w.At.y * mSide.Y, w.At.z) / mU + V3(0f, 0f, MsHeldZ);
                    n++;
                }
            njHold = n == 0 ? V3(12f, 0f, MsHeldZ) : sum / n;
        }

        /// WalkStance: where its feet stand.
        void NjFeet(Player p, WalkMotion w)
        {
            var c = NjClip(NjStand[Mathf.Min((int)p.Role, 2), NjLook == "B" ? 1 : 0]);
            w.Stand[1] = new V2(c.At(KtFootR, 0f, 0f), c.At(KtFootR + 1, 0f, 0f)); w.Stand[0] = new V2(c.At(KtFootL, 0f, 0f), c.At(KtFootL + 1, 0f, 0f));
        }

        /// BmHero, after its arms: the two fingers of a hand sign.
        void NjFingers(Player p, Vector3 rh, Vector3 lh)
        {
            if (!NjOn(p))
                return;
            var v = NjOf(p).K.Now;
            float sign = v[KtGrip];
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
