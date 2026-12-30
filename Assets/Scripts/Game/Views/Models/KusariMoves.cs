using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Kusarigama in the 3D view (Docs/KusarigamaRework.md): the figure, the sickle, the weight, the chain between them, the ink they leave and the blows, all from
    /// the one state (Player.KusariMove, KusariT, KusariAim; Core/Kusarigama.cs has the rules and the times).
    ///   - KsMoves are the bodies of its six pieces in KatanaMoves.cs's pose language, played by NinjaMoves.cs (NjFire) and held to the state's own clock (KsBegan, KsKeep).
    ///   - What's off its hands (KsSickleAt, KsWeightAt) flies in px from the player, along the way the piece was aimed.
    ///   - The ink is worked out anew each frame from the last KsLife s of what this screen saw (KsBody.Was), so it's smooth however fast the blade goes.
    public partial class ArenaApp
    {
        static readonly NjMove[] KsMoves =
        {
            // Cut: reaped from low on its right, a long step in
            "h 0 -2 21 36,.07 -9 21 33,.12 20 14 23,.2 10 -20 26,.28 6 -21 28,.62 -2 21 36|b 0 70 48,.07 130 14,.12 45 0,.2 -70 0,.28 -100 12,.62 70 48|l 0 17 -9 28,.07 21 -4 28,.15 -8 -17 26,.28 -7 -20 27,.62 17 -9 28"
                + "|c 0 7,.07 9,.15 11,.28 8,.62 7|n 0 12,.07 18,.15 32,.28 20,.62 12|w 0 40,.07 58,.15 -36,.28 -46,.62 40|s 0 5.3,.07 10,.15 -10,.28 -8.6,.62 -4|u 0 0,.28 0,.62 0"
                + "|R 0 -14 9 0,.03 -14 9 0,.09 0 11 5,.14 14 10 0,.28 14 10 0,.62 -14 9 0|L 0 13 -7 0,.06 13 -7 0,.14 -13 -9 0,.28 -13 -9 0,.62 13 -7 0",
            // Backhand: back across, the other foot in front
            "h 0 4 -21 27.5,.02 2 -21 27,.08 23 -8 25,.12 21 14 34,.2 3 24 44,.62 -2 21 36|b 0 -106 9,.02 -112 6,.08 -10 0,.12 60 18,.2 115 40,.62 70 48|l 0 -2.8 -19.4 27.2,.08 14 -17 28,.16 0 -20 25,.62 17 -9 28"
                + "|c 0 8.7,.04 10,.12 4,.2 4.6,.62 7|n 0 22,.04 26,.12 8,.2 -1.1,.62 12|w 0 -48.4,.03 -52,.12 40,.2 52.6,.62 40|s 0 -8.3,.03 -8,.12 10,.2 -0.3,.62 -4|u 0 0,.2 0,.62 0"
                + "|R 0 14 10 0,.11 -10 10 0,.2 -12.1 10 0,.62 -14 9 0|L 0 -13 -9 0,.02 -13 -9 0,.06 0 -10 5,.11 15 -8 0,.2 13.4 -7.5 2.6,.62 13 -7 0",
            // Out: hurled off a lunge, the off hand paying the chain out; it comes back into the hand
            "h 0 -6 17.6 44.4,.03 6 14 48,.07 25 4 32,.2 26 3 30,.35 22 6 31,.7 -2 21 36|b 0 105 45,.06 0 0,.24 0 0,.7 70 48|l 0 15.3 -8.4 30.4,.07 -8 -17 25,.24 8.1 -10.7 26.8,.7 17 -9 28"
                + "|c 0 6.3,.07 11,.24 9.2,.7 7|n 0 1.8,.07 36,.24 27.1,.7 12|w 0 39.3,.07 -40,.24 -36.4,.7 40|s 0 -4.4,.07 8,.24 6.7,.7 -4|u 0 0,.24 0,.7 0"
                + "|R 0 -14 10 0,.07 -17 9 0,.24 -14.3 9.9 0,.7 -14 9 0|L 0 12 -7 5,.07 21 -7 0,.24 19.2 -7.9 0,.7 13 -7 0",
            // Slam: up on its toes with the weight behind it, and all of it down
            "h 0 26 3 29,.18 -8 7 54,.26 -2 5 57,.35 22 4 22,.42 21 4 15,.56 0.9 12.8 40.4,1 -2 21 36|b 0 0 0,.18 170 40,.28 170 60,.36 150 10,.56 68.2 82.7,1 70 48|l 0 10 -10 27,.18 -8 -3 56,.26 0 -3 58,.35 25 -2 24,.42 24 -2 15,.56 -8 -17 24,1 17 -9 28"
                + "|c 0 9,.08 12,.21 -1,.28 -1,.36 14,.56 13,1 7|n 0 26,.08 14,.2 -24,.26 -22,.36 54,.56 -14,1 12|w 0 -36,.08 30,.2 -6,.36 0,.56 -24,1 40|s 0 6.6,.56 2.3,1 -4|u 0 0,.12 0,.23 14,.29 13,.36 0,.56 0,1 0"
                + "|R 0 -14 10 0,.12 -8 12 0,.23 -6 9 11,.36 -15 11 0,.56 -17 10 0,1 -14 9 0|L 0 19 -8 0,.12 8 -12 0,.23 4 -8 12,.36 16 -11 0,.56 13 -9 0,1 13 -7 0",
            // Chop: off the floor, the sickle overhead, down on a knee
            "h 0 0.9 12.8 40.4,.02 -2 14 44,.12 -4 8 55,.17 0 7 56,.23 25 2 15,.28 24 2 13,.54 23 2 14,.83 -2 21 36|b 0 68.2 82.7,.02 60 90,.12 0 128,.17 0 138,.23 0 -22,.28 0 -32,.54 0 -30,.83 70 48|l 0 -8 -17 24,.12 6 -14 30,.23 12 -13 19,.54 12 -14 20,.83 17 -9 28"
                + "|c 0 13,.13 1,.23 13.5,.54 13,.83 7|n 0 -14,.13 -18,.23 48,.54 42,.83 12|w 0 -24,.13 6,.23 0,.54 0,.83 40|s 0 2.3,.83 -4|u 0 0,.04 0,.13 9,.19 8,.23 0,.83 0"
                + "|R 0 -17 10 0,.05 -14 10 0,.14 -6 9 9,.23 -14 10 0,.54 -14 10 0,.83 -14 9 0|L 0 13 -9 0,.05 12 -9 0,.14 8 -8 11,.23 18 -8 0,.54 18 -8 0,.83 13 -7 0",
            // Dragnet: both arms flung wide, then the chain hauled in, sat right back
            "h 0 -2 21 36,.12 12 -12 30,.16 10 -13 31,.22 18 22 34,.34 20 21 34,.44 25 6 34,.51 27 5 32,.64 -12 15 25,.74 -13 15 23,1.08 -11 15 24,1.43 -2 21 36|b 0 -25 34,.12 -120 20,.22 60 0,.51 0 0,.64 60 20,1.08 90 40,1.43 70 48|l 0 17 -9 28,.12 12 12 26,.16 10 13 26,.22 18 -22 34,.34 20 -21 34,.44 25 -6 34,.51 27 -5 32,.64 -12 -15 25,.74 -13 -15 23,1.08 -11 -15 24,1.43 17 -9 28"
                + "|c 0 10,.12 13,.22 4,.38 6,.51 8,.66 14.5,1.08 14,1.43 7|n 0 23,.12 34,.22 -6,.38 10,.51 30,.64 -26,.74 -22,1.08 -10,1.43 12|w 0 20,.12 0,1.13 0,1.43 40|s 0 -2,.12 0,1.13 0,1.43 -4|u 0 0,.15 0,.23 7,.32 0,1.43 0"
                + "|R 0 -11 10 0,.12 -8 11 0,.23 -8 12 5,.33 -4 14 0,.51 -4 14 0,.66 -10 14 0,1.08 -10 14 0,1.43 -14 9 0|L 0 10.5 -9 0,.12 8 -11 0,.23 8 -12 5,.33 14 -12 0,.51 14 -12 0,.66 18 -12 0,1.08 18 -12 0,1.43 13 -7 0",
        };
        /// Side on and low, the sickle cocked by the ear, the off hand out in front with the weight swinging from it.
        static readonly NjMove KsStance = "h 0 -2 21 36|b 0 70 48|l 0 17 -9 28|c 0 7|n 0 12|w 0 40|s 0 -4|u 0 0|R 0 -14 9 0|L 0 13 -7 0|B 0 0 0|E 0 0";

        const float KsSickle = 1.45f, KsWeight = 1.3f;  // how much bigger than their models they're held
        const float KsLife = 0.17f;                     // how long a stroke lasts
        static readonly Rgba KsDeep = new Rgba(0.3f, 0.24f, 0.62f), KsHot = new Rgba(0.93f, 0.91f, 1f);

        /// One frame of a player's: what was playing, how far in, where it stood.
        struct KsWas { public float Clock, T; public byte Move; public V2 Pos; }

        sealed class KsBody
        {
            public byte Move;
            public float T, Clock = -99f, Aim, Yaw;  // Yaw: the turn (deg) that has it face the way the piece was aimed
            public bool Began;                       // a piece began this frame
            public V2 Landed;                        // where the Slam's weight lies
            public readonly List<KsWas> Was = new List<KsWas>();
        }
        readonly Dictionary<int, KsBody> ksBodies = new Dictionary<int, KsBody>();

        struct KsBlow { public V2 At; public float R, Clock; public int Seed; }
        readonly List<KsBlow> ksBlows = new List<KsBlow>();  // the floors struck lately

        readonly float[] ksV = new float[KtN];
        readonly List<Vector3> ksLine = new List<Vector3>();
        readonly List<KtPath> ksPath = new List<KtPath>();
        readonly List<KnTrail> ksTail = new List<KnTrail>();

        static float KsS(float t, float a, float b) => KtSoft((t - a) / (b - a));
        static float KsL(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static bool KsIn(float t, float a, float b) => t >= a && t < b;
        static Vector3 KsBez(Vector3 a, Vector3 c, Vector3 b, float u) => a * ((1f - u) * (1f - u)) + c * (2f * u * (1f - u)) + b * (u * u);

        /// The 3D figure holds it (else MeleeLooks.cs and KusarigamaLook.cs draw it flat).
        bool KsOn(Player p) => p != null && p.Weapon != null && p.Weapon.Id == WeaponId.Kusarigama && NjOn(p);

        // --- The clock ---------------------------------------------------------------------------------------------------------------

        /// `p`'s, brought up to this frame. Its clock runs on by itself between the snapshots, at the piece's own speed.
        KsBody KsNow(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!ksBodies.TryGetValue(key, out var k))
                ksBodies[key] = k = new KsBody();
            float now = KtClock, dt = now - k.Clock;
            if (dt == 0f)
                return k;
            bool fresh = dt < 0f || dt > 0.2f;
            k.Clock = now;
            if (fresh)
                k.Was.Clear();
            byte move = PwLone || game == null ? (byte)0 : p.KusariMove;
            float before = k.T;
            k.Began = move != 0 && !fresh && (move != k.Move || p.KusariT < k.T - 0.15f);
            if (move == 0 || move != k.Move || k.Began || fresh)
            {
                k.T = p.KusariT;
                before = 0f;
            }
            else
            {
                float on = k.T + dt * p.KusariRate, off = p.KusariT - on;  // (behind or ahead of the host: eased into)
                k.T = Mathf.Max(k.T, Mathf.Abs(off) > 0.12f ? p.KusariT : on + off * Mathf.Min(1f, dt * 8f));
            }
            k.Move = move;
            if (move != 0)
            {
                var d = Game.KusariPieces[move];
                k.Aim = p.KusariAim;
                k.Yaw = -MathX.WrapPi(p.KusariAim - p.Aim) * Mathf.Rad2Deg * (1f - KsS(k.T, d.Hold, d.End));
                V2 dir = V2.FromAngle(p.KusariAim);
                float at = move == Game.KusariDragnet ? Game.KusariHaulTo : d.Strike;
                if (before < at && k.T >= at && k.T < at + 0.2f)
                {
                    if (p == game.Me && (move == Game.KusariSlam || move == Game.KusariChop || move == Game.KusariDragnet))
                        KsFloor(move);  // ClipFeel.cs
                    if (move == Game.KusariSlam)
                    {
                        k.Landed = p.Disp + dir * p.KusariFar;
                        KsStruck(k.Landed, game.KusariCrater(p));
                    }
                    else if (move == Game.KusariChop)
                        KsStruck(p.Disp + dir * Game.KusariChopAhead, Game.KusariChopRadius);
                    else if (move == Game.KusariDragnet)
                        KsStruck(p.Disp + dir * 70f, 74f);
                }
            }
            else
                k.Yaw = 0f;
            k.Was.Add(new KsWas { Clock = now, T = k.T, Move = move, Pos = p.Disp });
            while (k.Was.Count > 2 && k.Was[1].Clock < now - KsLife - 0.05f)
                k.Was.RemoveAt(0);
            return k;
        }

        void KsStruck(V2 at, float r)
        {
            ksBlows.Add(new KsBlow { At = at, R = r, Clock = KtClock, Seed = (int)(at.X * 7f + at.Y * 13f) });
        }

        /// NjBegan: a piece has just begun, `age` s ago.
        bool KsBegan(Player p, out int move, out float age)
        {
            var k = KsNow(p);
            move = Mathf.Max(0, k.Move - 1);
            age = k.T;
            return k.Began;
        }

        /// NjTick, before its pose: the body keeps to the piece's clock; taken back (a parry), it goes to its stance.
        void KsKeep(Player p, NjBody b, float now)
        {
            if (b.Kind != 1)
                return;
            var k = KsNow(p);
            if (k.Move != 0)
                b.At = now - k.T;
            else if (now - b.At < b.Clip.End - 0.1f)
            {
                NjFrom(b);
                b.Kind = 0; b.Set = now - 0.017f; b.Into = 0.12f;
            }
        }

        // --- Where both ends are: px from the player, x along the piece's aim, y to its right, z up ------------------------------------------

        static Vector3 KsV(float x, float y, float z) => new Vector3(x, y, z);

        /// An end of the Dragnet: `s` 1 the sickle, -1 the weight.
        static Vector3 KsNetEnd(float t, float s, float far)
        {
            float fly = KnUp(KsL(t, Game.KusariNetOut, 0.35f)), a = s * Mathf.Lerp(64f, 38f, fly) * Mathf.Deg2Rad, r = 24f + (far - 14f) * fly;
            var at = KsV(r * Mathf.Cos(a), r * Mathf.Sin(a), 26f + 16f * Mathf.Sin(MathX.Pi * KsL(t, Game.KusariNetOut, 0.35f)) - 8f * KsL(t, 0.35f, 0.48f));
            return Vector3.Lerp(at, KsV(74f, s * 46f, 16f), KsS(t, Game.KusariHaulAt, Game.KusariHaulTo));
        }

        /// The sickle, off its hand (`hand`: where that is); false: it's held.
        bool KsSickleAt(Player p, byte move, float t, Vector3 hand, out Vector3 at)
        {
            at = hand;
            if (move == Game.KusariOut)
            {
                float from = Game.KusariPieces[move].Strike;
                if (!KsIn(t, from, Game.KusariOutHome))
                    return false;
                float back = KsL(t, Game.KusariOutTurn, Game.KusariOutHome);
                at = KsV(26f + (game.KusariLine(p) - 16f) * Game.KusariFar(t), 4f - 16f * Mathf.Sin(MathX.Pi * KsL(t, from, Game.KusariOutAt)) + 12f * Mathf.Sin(MathX.Pi * back), 28f);
                at = Vector3.Lerp(at, hand, Mathf.Max(1f - KsS(t, from, from + 0.03f), back * back * back));
                return true;
            }
            if (move != Game.KusariDragnet || !KsIn(t, Game.KusariNetOut, 1.03f))
                return false;
            at = Vector3.Lerp(hand, Vector3.Lerp(KsNetEnd(t, 1f, game.KusariNetFar(p)), hand, KsS(t, 0.83f, 1.03f)), KsS(t, Game.KusariNetOut, Game.KusariNetOut + 0.03f));
            return true;
        }

        static float KsSpin(byte move, float t) => move == Game.KusariOut ? 34f * (t - Game.KusariPieces[move].Strike) : 30f * (t - Game.KusariNetOut);

        /// The weight (`hang`: where it swings under the hand; `lies`: where the Slam left it); false: it hangs.
        bool KsWeightAt(Player p, byte move, float t, Vector3 hang, Vector3 lies, out Vector3 at)
        {
            at = hang;
            if (move == Game.KusariSlam)
            {
                float land = Game.KusariPieces[move].Strike;
                if (t >= 0.65f)
                    return false;
                Vector3 top = KsV(-46f, 0f, 128f);
                at = t < 0.21f ? Vector3.Lerp(hang, KsBez(KsV(14f, -12f, 14f), KsV(-90f, -30f, 40f), top, KsS(t, 0f, 0.23f)), KsS(t, 0f, 0.06f))
                    : t < land ? KsBez(top, KsV(0.6f * p.KusariFar, 0f, 190f), KsV(p.KusariFar, 0f, 7f), Mathf.Pow(KsL(t, 0.19f, land), 2f) * 0.6f + 0.4f * KsL(t, 0.21f, land))
                    : Vector3.Lerp(lies, hang, KsS(t, 0.49f, 0.65f));
                return true;
            }
            if (move != Game.KusariDragnet || !KsIn(t, Game.KusariNetOut, 1.03f))
                return false;
            at = Vector3.Lerp(hang, Vector3.Lerp(KsNetEnd(t, -1f, game.KusariNetFar(p)), hang, KsS(t, 0.83f, 1.03f)), KsS(t, Game.KusariNetOut, Game.KusariNetOut + 0.03f));
            return true;
        }

        /// How much of a stroke each end leaves.
        static bool KsLit(byte move, float t)
        {
            switch (move)
            {
                case Game.KusariCut: return KsIn(t, 0.085f, 0.19f);
                case Game.KusariBackhand: return KsIn(t, 0.035f, 0.16f);
                case Game.KusariOut: return KsIn(t, 0.05f, Game.KusariOutHome);
                case Game.KusariChop: return KsIn(t, 0.175f, 0.25f);
                case Game.KusariDragnet: return KsIn(t, Game.KusariNetOut, 0.54f);
                default: return false;
            }
        }
        static bool KsWeightLit(byte move, float t) => move == Game.KusariSlam ? KsIn(t, 0.14f, Game.KusariPieces[Game.KusariSlam].Strike) : move == Game.KusariDragnet && KsIn(t, Game.KusariNetOut, 0.54f);

        /// The body in a piece, by itself (no running, no blending).
        static void KsPose(byte move, float t, float[] v)
        {
            KtClip s = KsStance.Clip, c = move == 0 ? null : KsMoves[move - 1].Clip;
            for (int k = 0; k < KtN; k++)
            {
                float rest = s.At(k, 0f, 0f);
                v[k] = c == null ? rest : c.At(k, t, rest);
            }
        }

        // --- Drawn -------------------------------------------------------------------------------------------------------------------

        // the floor's px (from the player's place, z up) and the figure's own frame
        static Vector3 KsFig(float[] v, Vector3 px, float u)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
        }
        static Vector3 KsOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }
        static Vector3 KsYawed(Vector3 d, float deg)
        {
            float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad);
            return new Vector3(d.x * c - d.y * s, d.x * s + d.y * c, d.z);
        }
        Vector3 ksShR = new Vector3(0f, 11f, 31f), ksShL = new Vector3(0f, -11f, 31f);  // its shoulders
        Vector3 KsHand(float[] v, int k)
        {
            Vector3 sh = k == KtHand ? ksShR : ksShL;
            return sh + Vector3.ClampMagnitude(KtV(v, k) - sh, 27f);
        }

        static Vector3 KsHang(Vector3 hand, float clock) => hand + new Vector3(3f * Mathf.Sin(clock * 3.1f), 2f * Mathf.Sin(clock * 2.3f), -17f);

        /// The weight at `t` of its piece, in the figure's frame `v`.
        Vector3 KsWeightFig(Player p, KsBody k, float t, float[] v, float u, out bool loose)
        {
            KsPose(k.Move, t, ksV);
            Vector3 hang = KsHang(KsOut(ksV, KsHand(ksV, KtLeft), u), k.Clock), lies = Vector3.zero;
            if (k.Move == Game.KusariSlam)
            {
                KtAxes(k.Aim, out V2 dir, out V2 side);
                V2 d = k.Landed - p.Disp;
                lies = KsV(d.Dot(dir), d.Dot(side), 7f);
            }
            loose = KsWeightAt(p, k.Move, t, hang, lies, out Vector3 at);
            return KsFig(v, KsYawed(at, k.Yaw), u);
        }

        /// The whole of it, in its hands and out of them.
        void KsDraw(Player p)
        {
            if (!WpPose(p.Disp, 1f, "KusariSickle", p))
                return;
            var k = KsNow(p);
            float u = p.Def.BodyR / 18f * MsHeroU;
            var body = NjOf(p);
            var v = body.K.Now;
            if (wpBodies.TryGetValue(p.Id, out var figure) && figure.R.sqrMagnitude > 1f)
            {
                ksShR = figure.R; ksShL = figure.L;
            }
            KtAxes(p.Aim, out V2 dir, out V2 side);
            Vector3 hr = KsHand(v, KtHand), hl = KsHand(v, KtLeft), way = KtWay(v[KtBlade], v[KtBlade + 1]);
            if (v[KtCut] > 0.5f)  // (its hands make a sign: the sickle's on its back, the chain wound up)
            {
                KsPart("KusariSickle", NjBack, new Vector3(-0.12f, 0.62f, 0.78f).normalized, 0f, KsSickle, u, dir, side);
                KtArm(1, hr, NjUp, u, dir, side);
                KtArm(-1, hl, NjUp, u, dir, side);
                WpDone();
                WpFlush();
                return;
            }
            bool playing = k.Move != 0 && body.Kind == 1;  // (a Dodge or an ability can have the body meanwhile)
            Vector3 butt;
            wpHot = KsLit(k.Move, k.T) ? KusariLilac.Mix(Rgba.White, 0.5f).WithAlpha(1f) : default(Rgba);
            bool thrown = KsSickleAt(p, k.Move, k.T, KsYawed(KsOut(v, hr + way * 8f, u), -k.Yaw), out Vector3 spot);
            if (!thrown)
            {
                // the edge the way it cuts; at rest, hooked forward
                Vector3 edge = new Vector3(0.9f, -0.3f, 0.1f);
                if (playing)
                {
                    KsPose(k.Move, k.T, ksV);
                    Vector3 here = KsOut(ksV, KtV(ksV, KtHand) + KtWay(ksV[KtBlade], ksV[KtBlade + 1]) * 30f, 1f);
                    KsPose(k.Move, k.T - 0.012f, ksV);
                    Vector3 cut = KtUnturn(v, KsYawed(here - KsOut(ksV, KtV(ksV, KtHand) + KtWay(ksV[KtBlade], ksV[KtBlade + 1]) * 30f, 1f), k.Yaw));
                    edge = Vector3.Lerp(edge, cut.normalized, Mathf.Clamp01(cut.magnitude / 4f));
                }
                KsPart("KusariSickle", hr + way * (8f * KsSickle), way, KsRoll(way, edge), KsSickle, u, dir, side);
                butt = hr - way * (9f * KsSickle);
            }
            else
            {
                float a = KsSpin(k.Move, k.T);
                Vector3 fx = KtUnturn(v, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f)), fy = KtUnturn(v, new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f)), at = KsFig(v, KsYawed(spot, k.Yaw), u);
                KsPart("KusariSickle", at, fx, KsRoll(fx, fy), KsSickle * 1.1f, u, dir, side);
                butt = at - fx * (17f * KsSickle);
            }
            wpHot = default(Rgba);
            KtArm(1, hr, way, u, dir, side);
            Vector3 w = KsWeightFig(p, k, k.T, v, u, out bool loose);
            if (!loose)
                w = KsFig(v, KsHang(KsOut(v, hl, u), k.Clock), u);
            Vector3 pull = (w - hl).normalized;
            KtArm(-1, hl, loose ? pull : NjUp, u, dir, side);
            // the chain: the sickle's end, the off hand, the weight
            if (!thrown)
            {
                KsSagged(butt, hl, 9f);
                KsLinks(u, dir, side);
            }
            else
            {
                KsSagged(hr, butt, 0f); KsLinks(u, dir, side);
                if (k.Move == Game.KusariDragnet && k.T < 0.98f)
                    KsNet(v, k, butt, w, u, game.KusariNetFar(p));
                else
                    KsSagged(hr, hl, 7f);
                KsLinks(u, dir, side);
            }
            float ring = 9.5f * KsWeight;
            if (loose && k.Move == Game.KusariSlam)  // (what is further from the hand lags behind the weight's way)
            {
                ksLine.Clear();
                const int n = 14;
                float len = (w - hl).magnitude;
                for (int i = 0; i <= n; i++)
                {
                    float f = (float)i / n * Mathf.Max(0.05f, 1f - ring / Mathf.Max(ring, len));
                    ksLine.Add(hl + (KsWeightFig(p, k, Mathf.Max(0f, k.T - 0.12f * f * (1f - f)), v, u, out _) - hl) * f);
                }
            }
            else
                KsSagged(hl, w - pull * ring, loose ? 0f : 0.5f);
            KsLinks(u, dir, side);
            wpHot = KusariLilac.WithAlpha(KsWeightLit(k.Move, k.T) || k.Move == Game.KusariOut ? 1f : 0.3f);  // (after Out, it's next)
            KsPart("KusariWeight", w, -(ksLine.Count > 1 ? (w - ksLine[ksLine.Count - 2]).normalized : pull), k.Clock * 9f * (loose ? 1f : 0f), KsWeight, u, dir, side);
            wpHot = default(Rgba);
            WpDone();
            WpFlush();
        }

        /// The Dragnet's chain between both ends: it swings out past whoever is there, then comes in behind them.
        void KsNet(float[] v, KsBody k, Vector3 a, Vector3 b, float u, float far)
        {
            float t = k.T, over = KsS(t, 0.26f, 0.46f), wide = Mathf.Clamp01((a - b).magnitude / 60f);
            Vector3 bight = Vector3.Lerp(KsV(60f, 0f, 40f), KsV(far + 90f, 0f, 30f + 70f * Mathf.Sin(MathX.Pi * KsL(t, 0.26f, 0.46f))), over);
            bight = Vector3.Lerp(bight, KsV(176f, 0f, 24f), KsS(t, Game.KusariHaulAt, Game.KusariHaulTo));
            Vector3 back = Vector3.Lerp((a + b) * 0.5f, KsFig(v, KsYawed(bight, k.Yaw), u), wide);
            ksLine.Clear();
            for (int i = 0; i <= 24; i++)
                ksLine.Add(KsBez(a, back, b, i / 24f));
        }

        static float KsRoll(Vector3 x, Vector3 edge)
        {
            Vector3 y = Vector3.Cross(Vector3.forward, x);
            y = y.sqrMagnitude < 1e-4f ? Vector3.up : y.normalized;
            Vector3 z = Vector3.Cross(x, y);
            return Mathf.Atan2(Vector3.Dot(edge, z), Vector3.Dot(edge, y));
        }

        void KsPart(string part, Vector3 at, Vector3 x, float roll, float size, float u, V2 dir, V2 side)
        {
            var hot = wpHot;
            KtPart(part, at, x, roll, 1f, u, dir, side, size);
            wpHot = hot;
        }

        void KsSagged(Vector3 a, Vector3 b, float sag)
        {
            ksLine.Clear();
            for (int i = 0; i <= 8; i++)
            {
                float f = i / 8f;
                ksLine.Add(a + (b - a) * f - new Vector3(0f, 0f, sag * 4f * f * (1f - f)));
            }
        }

        /// The links along ksLine, every other one on its side.
        void KsLinks(float u, V2 dir, V2 side)
        {
            const float link = 7.4f;
            float whole = 0f;
            for (int i = 1; i < ksLine.Count; i++)
                whole += (ksLine[i] - ksLine[i - 1]).magnitude;
            int n = Mathf.Clamp(Mathf.RoundToInt(whole / link), 1, 170), at = 1;
            float step = whole / n, gone = 0f;
            for (int i = 0; i < n; i++)
            {
                float want = (i + 0.5f) * step;
                while (at < ksLine.Count - 1 && gone + (ksLine[at] - ksLine[at - 1]).magnitude < want)
                {
                    gone += (ksLine[at] - ksLine[at - 1]).magnitude;
                    at++;
                }
                Vector3 a = ksLine[at - 1], d = ksLine[at] - a;
                float len = Mathf.Max(0.01f, d.magnitude);
                KtPart("ChainLink", a + d * ((want - gone) / len), d / len, i % 2 * 1.57f, step / 6.4f / 1.15f, u, dir, side, 1.15f);
            }
        }

        // --- The ink and the blows -------------------------------------------------------------------------------------------------------

        /// KtTrails: every Kusarigama's strokes, and what they struck. `glow`: the additive pass.
        void KsFx(bool glow)
        {
            foreach (var p in game.Players.Values)
                if (KsOn(p))
                    KsStrokes(p, KsNow(p), glow);
            ksBlows.RemoveAll(b => KtClock - b.Clock > 1.4f || KtClock < b.Clock);
            foreach (var b in ksBlows)
            {
                EfBegin(b.At, 6f);
                KsSlammed(b.At, b.R, KtClock - b.Clock, b.Seed, glow);
                EfEnd();
            }
            foreach (var fx in FxOf(FxKind.KusariHit))
            {
                if (fx.Kind != FxKind.KusariHit)
                    continue;
                EfBegin(fx.Pos, 24f);
                KsStrike(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), (fx.Pos2 - fx.Pos).Angle, fx.Radius, fx.T, (int)(fx.Pos.X * 7f + fx.Pos.Y * 13f), glow);
                EfEnd();
            }
        }

        /// What `k` was doing `clock` then, between the two frames round it. False: before what this screen saw.
        static bool KsThen(KsBody k, ref int i, float clock, out byte move, out float t, out V2 pos)
        {
            move = 0; t = 0f; pos = default(V2);
            var w = k.Was;
            while (i < w.Count - 2 && w[i + 1].Clock < clock)
                i++;
            if (w.Count < 2 || clock < w[i].Clock)
                return false;
            KsWas a = w[i], b = w[i + 1];
            float f = Mathf.Clamp01((clock - a.Clock) / Mathf.Max(1e-4f, b.Clock - a.Clock));
            pos = V2.Lerp(a.Pos, b.Pos, f);
            move = b.Move;
            t = a.Move == b.Move && b.T >= a.T ? Mathf.Lerp(a.T, b.T, f) : Mathf.Max(0f, b.T - (b.Clock - clock));
            return true;
        }

        void KsStrokes(Player p, KsBody k, bool glow)
        {
            float u = p.Def.BodyR / 18f * MsHeroU, now = KtClock, reach = game.KusariCutFar(p);
            KtAxes(k.Aim, out V2 dir, out V2 side);
            ksPath.Clear(); ksTail.Clear();
            bool any = false;
            foreach (var w in k.Was)
                any |= w.Move != 0;
            if (!any)
                return;
            const float dt = 1f / 900f;
            int at = 0;
            for (int i = Mathf.CeilToInt(KsLife / dt); i >= 0; i--)
            {
                float age = i * dt;
                if (!KsThen(k, ref at, now - age, out byte move, out float t, out V2 pos))
                    continue;
                bool lit = KsLit(move, t), wLit = KsWeightLit(move, t);
                if (!lit && !wLit && ksPath.Count == 0 && ksTail.Count == 0)
                    continue;
                KsPose(move, t, ksV);
                if (lit || ksPath.Count > 0)
                {
                    Vector3 hand = KsHand(ksV, KtHand), way = KtWay(ksV[KtBlade], ksV[KtBlade + 1]), root, tip;
                    if (KsSickleAt(p, move, t, KsOut(ksV, hand + way * 8f, u), out Vector3 spot))
                    {
                        float a = KsSpin(move, t);
                        Vector3 x = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), y = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                        root = spot - x * 6f; tip = spot + (x * -5f + y * 19f) * KsSickle;
                    }
                    else
                    {
                        root = KsOut(ksV, hand + way * 10f, u); tip = KsOut(ksV, hand + way * 32f, u);
                        Vector3 d = tip - new Vector3(0f, 0f, 30f * u);  // (longer the flatter it goes: as far as it cuts)
                        float len = Mathf.Max(1f, d.magnitude), flat = new Vector2(d.x, d.y).magnitude / len;
                        tip += d * (Mathf.Max(len, Mathf.Lerp(len * 1.15f, reach, flat * flat)) / len - 1f);
                        root = Vector3.Lerp(root, tip, 0.25f);
                    }
                    float e = lit ? 1f : 0f;
                    Vector3 far = KsArena(tip, pos, dir, side);
                    if (i == 0 || ksPath.Count == 0 || e != ksPath[ksPath.Count - 1].E || (far - ksPath[ksPath.Count - 1].Tip).sqrMagnitude >= 12f)  // (else it hardly moved)
                        ksPath.Add(new KtPath { In = KsArena(root, pos, dir, side), Tip = far, T = now - age, E = e });
                }
                if ((wLit || ksTail.Count > 0) && i % 3 == 0)
                {
                    KsWeightAt(p, move, t, KsHang(KsOut(ksV, KsHand(ksV, KtLeft), u), now), Vector3.zero, out Vector3 w);
                    ksTail.Add(new KnTrail { At = KsArena(wLit ? w : KsV(0f, 0f, 0f), pos, dir, side), T = now - age, E = wLit ? 1f : 0f });
                    if (!wLit)  // (its tail ends where it landed)
                    {
                        var end = ksTail[ksTail.Count - 1];
                        end.At = ksTail[ksTail.Count - 2 < 0 ? 0 : ksTail.Count - 2].At;
                        ksTail[ksTail.Count - 1] = end;
                    }
                }
            }
            if (ksPath.Count > 1)
            {
                EfBegin(p.Disp);
                KsInk(glow);
                EfEnd();
            }
            if (ksTail.Count > 1)
            {
                EfBegin(p.Disp);
                KsTailInk(glow);
                EfEnd();
            }
        }

        static Vector3 KsArena(Vector3 px, V2 from, V2 dir, V2 side) => new Vector3(from.X + dir.X * px.x + side.X * px.y, from.Y + dir.Y * px.x + side.Y * px.y, Mathf.Max(1.5f, px.z));

        /// The sickle's stroke: a loaded brush, its hairs parting as it dries, bright along its edge.
        void KsInk(bool glow)
        {
            const int hairs = 9;
            for (int i = 1; i < ksPath.Count; i++)
            {
                KtPath p = ksPath[i - 1], q = ksPath[i];
                float a = p.E * Mathf.Clamp01(1f - (KtClock - p.T) / KsLife), c = q.E * Mathf.Clamp01(1f - (KtClock - q.T) / KsLife);
                if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f)
                    continue;
                KtSlice(p, q);
                if (!glow)
                {
                    for (int k = 0; k < hairs; k++)
                    {
                        float f = (float)k / hairs, dry = Hash01(k * 7.31f) * 0.4f + 0.5f * (1f - f), pa = Mathf.Clamp01((a - dry) * 4f), qa = Mathf.Clamp01((c - dry) * 4f);
                        if (pa + qa < 0.02f)
                            continue;
                        float u0 = 0.3f + 0.7f * f, u1 = 0.3f + 0.7f * (k + 1.06f) / hairs;
                        Rgba col = KsDeep.Mix(KusariLilac, f * f);
                        TmStrip(Vector3.Lerp(p.In, p.Tip, u0), Vector3.Lerp(q.In, q.Tip, u0), Vector3.Lerp(q.In, q.Tip, u1), Vector3.Lerp(p.In, p.Tip, u1), col.WithAlpha(0.8f * pa), col.WithAlpha(0.8f * qa), col.WithAlpha(0.8f * qa), col.WithAlpha(0.8f * pa));
                    }
                    TmStrip(Vector3.Lerp(p.In, p.Tip, 0.93f), Vector3.Lerp(q.In, q.Tip, 0.93f), q.Tip, p.Tip, KsHot.WithAlpha(a), KsHot.WithAlpha(c), KsHot.WithAlpha(c), KsHot.WithAlpha(a));
                }
                else
                    TmStrip(Vector3.Lerp(p.In, p.Tip, 0.6f), Vector3.Lerp(q.In, q.Tip, 0.6f), q.Tip, p.Tip, KusariLilac.WithAlpha(0f), KusariLilac.WithAlpha(0f), KusariLilac.WithAlpha(0.4f * c), KusariLilac.WithAlpha(0.4f * a));
            }
        }

        /// The weight's: a comet's tail.
        void KsTailInk(bool glow)
        {
            knSmooth.Clear();
            for (int i = 0; i < ksTail.Count; i += 2)
                knSmooth.Add(ksTail[i]);
            if (knSmooth[knSmooth.Count - 1].T != ksTail[ksTail.Count - 1].T)
                knSmooth.Add(ksTail[ksTail.Count - 1]);
            if (glow)
                KnStrip(30f, KusariLilac, 0.3f, KsLife);
            else
            {
                KnStrip(19f, KsDeep, 0.7f, KsLife);
                KnStrip(11f, KusariLilac, 0.85f, KsLife);
                KnStrip(3.6f, KsHot, 1f, KsLife);
            }
        }

        /// A blow: a white core, spikes the way it went, ink flung on.
        void KsStrike(Vector3 at, float dir, float k, float a, int seed, bool glow)
        {
            float life = 0.2f + 0.08f * k, u = a / life;
            V2 c = new V2(at.x, at.y);
            Vector3 way = new Vector3(Mathf.Cos(dir), Mathf.Sin(dir), 0f), across = new Vector3(-way.y, way.x, 0f), up = Vector3.forward;
            if (a < 0.55f && !glow)  // ink, falling
                for (int i = 0; i < 9; i++)
                {
                    float sp = 60f + 130f * Mathf.Abs(EfNoise(seed + i * 3)), z = at.z + (70f + 60f * EfNoise(seed + i * 5)) * a - 420f * a * a;
                    if (z < 1f)
                        continue;
                    V2 q = c + V2.FromAngle(dir + 0.9f * EfNoise(seed + i * 7)) * (sp * a * k);
                    EfBall(q, z, (1.4f + 1.5f * Mathf.Abs(EfNoise(seed + i * 11))) * Mathf.Sqrt(k) * (1f - a / 0.6f), KusariLilac.Mix(KsDeep, 0.3f).WithAlpha(1f), 7);
                }
            if (u >= 1f)
                return;
            float fade = (1f - u) * (1f - u), grow = KnUp(u * 1.4f);
            if (glow)
            {
                EfPuff(c, at.z, (15f + 24f * grow) * k, KusariLilac.WithAlpha(0.55f * fade));
                return;
            }
            EfPuff(c, at.z, (12f - 6f * u) * k, KsHot.WithAlpha(0.95f * fade));
            for (int i = 0; i < 8; i++)
            {
                float g = i * MathX.Tau / 8f + EfNoise(seed + i), w = 0.5f + 0.5f * EfNoise(seed + i * 3);
                Vector3 d = (way * (1.1f + 0.4f * EfNoise(seed + i * 7)) + (across * Mathf.Cos(g) + up * Mathf.Sin(g)) * w * 1.2f).normalized;
                float l0 = (5f + 28f * grow) * k, l1 = l0 + (18f + 8f * EfNoise(seed + i * 13)) * k * (1f - u);
                Vector3 p = at + d * l0, q = at + d * l1;
                if (p.z > 0f && q.z > 0f)
                    EfBar(p, q, 3.2f * k * (1f - u), 0.4f, KsHot.WithAlpha(fade), KusariLilac.WithAlpha(fade));
            }
        }

        /// The floor struck: cracks inked into it, a wave standing on it, slabs and dust.
        void KsSlammed(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), KusariLilac.WithAlpha(0.7f * fade * fade));
                EfWave(at, r * grow, 24f * fade + 4f, KusariLilac.WithAlpha(0.45f * fade));
                return;
            }
            EfDown();
            Circle(at, r * 0.4f * KnUp(a / 0.08f), new Rgba(0.03f, 0.02f, 0.07f, 0.55f * cool), 28);
            for (int i = 0; i < 9; i++)
            {
                float g = i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), len = r * (0.75f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f);
                V2 was = at;
                for (int k = 1; k <= 4; k++)
                {
                    V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + i * 9 + k)) * (len * k / 4f);
                    Line(was, q, 4.4f - 0.9f * k, new Rgba(0.03f, 0.02f, 0.07f, 0.85f * cool));
                    if (a < 0.5f)
                        Line(was, q, 1.8f - 0.35f * k, KusariLilac.WithAlpha(1f - a / 0.5f));
                    was = q;
                }
            }
            EfUp();
            if (u < 1f)
            {
                EfWave(at, r * grow, 26f * fade + 5f, KusariLilac.WithAlpha(0.9f * fade));
                EfWave(at, r * grow * 0.97f, 11f * fade + 3f, KsHot.WithAlpha(fade));
            }
            for (int i = 0; i < 10; i++)
            {
                float g = i * MathX.Tau / 10f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / 0.75f);
                if (v < 1f)
                    EfPuff(at + V2.FromAngle(g) * (r * (0.35f + 0.6f * KnUp(v))), 5f + 13f * v, r * (0.12f + 0.13f * v), new Rgba(0.5f, 0.5f, 0.6f, 0.28f * (1f - v)));
            }
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11), z = (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 80f);
                if (z < 0f || a > 0.7f)
                    continue;
                EfUp(z + 3f);
                EfRock(at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp), 2.6f + 1.8f * sp, seed + i, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.28f, 0.37f), new Rgba(0.55f, 0.56f, 0.7f), KusariLilac.WithAlpha(0.6f), 1f);
            }
        }
    }
}
