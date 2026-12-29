using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arena
{
    /// The Blood Brawler in the 3D view (Core/BloodBrawler.cs and BloodBrawlerPuppet.cs have the rules; BloodBrawlerLook.cs the look from above, the
    /// feel of the hits and what both share). The hands and the boxer are Tools/Blender/weapon_brawler.py's (WeaponsBrawler.bytes).
    ///   hands    phantom hands that close, open and claw (BxHand), through each move's poses (BxTrack, BxMoves), out of wherever they were
    ///   boxer    while the string is going a horned phantom stands behind them (BxBody): his chest after the leading hand, an arm to each, your cords
    ///            in his back. With nobody to fight, and through the Puppet Flail, he's gone and the cords run to the hands
    ///   blows    a hoop across the way each went and the blood out of the far side (BxImpact); the Uppercut's furrow; the Heart Rip's heart
    ///   flail    the claws on the puppet as it goes round (BxFlail), its sweep, where it will land (your own), the crater (BxCrater); a heavy one hammered
    /// BfCarry (UpdateJuice) puts the puppet where its own clock has it, on every screen.
    /// FxCalm: fewer drops, no dust. Preview: Tools/Preview/brawlermock.sh today todayflail todayhammer.
    public partial class ArenaApp
    {
        const string BxFile = "WeaponsBrawler";
        static readonly Rgba BxMid = Hx(0xb3162c), BxDust = Hx(0x8a6a62), BxEdge = new Rgba(1f, 0.55f, 0.6f), BxPit = new Rgba(0.06f, 0f, 0.02f);

        /// Are the parts there, and is this a view that shows them?
        bool BxHas => Pv3D && PvHeroes && HeroBlender && WpFind("PhantomClaw", Kit.Hemomancer, BxFile) != null;

        static float BxH(int i) => Hash01(i * 7 + 5);
        static float BxTurn(float a, float b) => Mathf.Repeat(b - a + 180f, 360f) - 180f;  // (degrees, the short way)
        static float BxOut(float x) { x = 1f - Mathf.Clamp01(x); return 1f - x * x * x; }
        static float BxIn(float x) { x = Mathf.Clamp01(x); return x * x * x; }
        static float BxSoft(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static V2 BxXY(Vector3 v) => new V2(v.x, v.y);
        static readonly Vector3 BxUp = new Vector3(0f, 0f, 1f);

        // ---- A hand: where it is, how it's turned, what shape it makes ---------------------------------------------------------

        struct BxHand
        {
            public Vector3 P;
            public float Yaw, Pitch, Roll, S;  // degrees; its size
            public char Shape;                 // f fist, p open palm, c claw

            public Vector3 Way
            {
                get
                {
                    float c = Mathf.Cos(Pitch * Mathf.Deg2Rad);
                    return new Vector3(Mathf.Cos(Yaw * Mathf.Deg2Rad) * c, Mathf.Sin(Yaw * Mathf.Deg2Rad) * c, Mathf.Sin(Pitch * Mathf.Deg2Rad));
                }
            }

            public BxHand As(char shape)
            {
                Shape = shape;
                return this;
            }

            public Vector3 Wrist => P - Way * (15f * S);

            public BxHand Toward(BxHand b, float k) => new BxHand
            {
                P = Vector3.Lerp(P, b.P, k), Yaw = Yaw + (b.Yaw - Yaw) * k, Pitch = Pitch + (b.Pitch - Pitch) * k,
                Roll = Roll + (b.Roll - Roll) * k, S = S + (b.S - S) * k, Shape = k < 0.5f ? Shape : b.Shape,
            };

            /// How far it is from `b`, and `k` of such a difference added on.
            public BxHand Less(BxHand b) => new BxHand { P = P - b.P, Yaw = BxTurn(b.Yaw, Yaw), Pitch = Pitch - b.Pitch, Roll = BxTurn(b.Roll, Roll), S = S - b.S };

            public BxHand Plus(BxHand b, float k)
            {
                var r = this;
                r.P += b.P * k;
                r.Yaw += b.Yaw * k;
                r.Pitch += b.Pitch * k;
                r.Roll += b.Roll * k;
                r.S += b.S * k;
                return r;
            }
        }

        /// A hand's way through a move: "t x y z yaw pitch roll size shape,..." (s; x ahead, y to the right, z off the floor; the shape stays till it's
        /// given again), through its poses without swinging past any.
        sealed class BxTrack
        {
            readonly float[] T;
            readonly float[][] V;
            readonly char[] Sh;

            public BxTrack(string poses)
            {
                var keys = poses.Split(',');
                T = new float[keys.Length];
                V = new float[keys.Length][];
                Sh = new char[keys.Length];
                for (int i = 0; i < keys.Length; i++)
                {
                    var q = keys[i].Trim().Split(' ');
                    T[i] = float.Parse(q[0], CultureInfo.InvariantCulture);
                    V[i] = new float[7];
                    for (int k = 0; k < 7; k++)
                        V[i][k] = float.Parse(q[k + 1], CultureInfo.InvariantCulture);
                    Sh[i] = q.Length > 8 ? q[8][0] : i > 0 ? Sh[i - 1] : 'f';
                }
            }

            static float Slope(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);

            float Of(int k, float t)
            {
                int n = T.Length, i = 0;
                if (t <= T[0])
                    return V[0][k];
                if (t >= T[n - 1])
                    return V[n - 1][k];
                while (t >= T[i + 1])
                    i++;
                float h = T[i + 1] - T[i], u = (t - T[i]) / h, d = (V[i + 1][k] - V[i][k]) / h, u2 = u * u, u3 = u2 * u;
                float a = i > 0 ? Slope((V[i][k] - V[i - 1][k]) / (T[i] - T[i - 1]), d) : 0f;
                float b = i + 2 < n ? Slope(d, (V[i + 2][k] - V[i + 1][k]) / (T[i + 2] - T[i + 1])) : 0f;
                return (2f * u3 - 3f * u2 + 1f) * V[i][k] + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * V[i + 1][k] + (u3 - u2) * h * b;
            }

            public BxHand At(float t)
            {
                int i = 0;
                while (i + 1 < T.Length && t >= T[i + 1])
                    i++;
                return new BxHand { P = new Vector3(Of(0, t), Of(1, t), Of(2, t)), Yaw = Of(3, t), Pitch = Of(4, t), Roll = Of(5, t), S = Of(6, t), Shape = Sh[i] };
            }
        }

        /// Out of a frame: round `o`, ahead along `ang`, `z` higher.
        static BxHand BxSet(V2 o, float ang, float z, BxHand h)
        {
            V2 d = V2.FromAngle(ang), n = BsRight(d), p = o + d * h.P.x + n * h.P.y;
            h.P = new Vector3(p.X, p.Y, Mathf.Max(3f, h.P.z + z));
            h.Yaw += ang * Mathf.Rad2Deg;
            return h;
        }

        // ---- The poses ----------------------------------------------------------------------------------------------------------

        // [move][0 left, 1 right] in its target's frame, in the move's own seconds (Game.BfMoves has when each lands). A wind-up starts while the
        // other hand is still landing.
        static readonly BxTrack[][] BxMoves =
        {
            new[]  // the guard
            {
                new BxTrack("0 -62 -25 30 8 0 25 1"),
                new BxTrack("0 -72 28 27 -10 0 -25 1"),
            },
            new[]  // Left Jab
            {
                new BxTrack("0 -66 -22 30 6 0 20 1,.026 -80 -24 31 6 0 10 .95,.077 -15 -3 27 0 0 95 1.3,.105 -11 -2 27 0 0 100 1.28,.2 -62 -26 32 8 0 25 1"),
                new BxTrack("0 -76 30 28 -10 0 -25 1,.1 -88 40 32 -18 0 -45 1,.22 -98 46 36 -24 6 -70 1.05"),
            },
            new[]  // Right Cross
            {
                new BxTrack("0 -60 -25 31 8 0 25 1,.126 -84 -30 34 12 0 35 1,.28 -70 -28 26 8 -6 30 1"),
                new BxTrack("0 -98 46 36 -24 6 -70 1.05,.05 -112 50 38 -26 6 -80 1.1,.126 -13 3 27 -4 -4 -170 1.55,.165 -4 -2 25 8 -5 -178 1.5,.28 -52 26 14 -6 -10 -80 1.05"),
            },
            new[]  // Uppercut
            {
                new BxTrack("0 -66 -27 28 8 0 25 1,.16 -56 -30 36 14 0 35 1,.36 -44 -26 16 8 10 20 1"),
                new BxTrack("0 -60 28 12 -14 -8 -60 1.05,.07 -66 26 5 -16 4 -60 1.15,.125 -36 14 5 -14 26 -80 1.3,.162 -9 2 20 0 74 -90 1.7,.21 -4 0 74 0 80 -90 1.75,"
                    + ".27 -8 2 84 0 74 -90 1.5,.36 -44 24 30 -10 20 -50 1.05"),
            },
            new[]  // Double Rise
            {
                new BxTrack("0 -40 -26 0 12 14 40 1,.085 -40 -24 -12 14 30 60 1.15,.147 -9 -4 -2 4 76 90 1.6,.19 -5 -4 34 0 80 90 1.6,.3 -30 -22 30 10 40 60 1.1,.42 -58 -26 6 10 0 25 1"),
                new BxTrack("0 -48 26 6 -12 0 -40 1,.16 -52 32 -12 -20 20 -60 1.1,.2 -34 20 -14 -14 40 -80 1.3,.252 -8 3 0 -2 78 -90 1.9,.3 -3 2 44 0 80 -90 1.9,"
                    + ".36 -14 6 48 -4 66 -80 1.5,.42 -60 28 12 -10 0 -30 1.05"),
            },
            null,  // Flurry: BxFlurry
            new[]  // Grab & Reel
            {
                new BxTrack("0 -52 -40 28 24 4 60 1.05 p,.07 -34 -56 32 62 4 85 1.35,.132 -3 -19 25 58 -4 90 1.3 c,.2 -6 -18 27 40 10 90 1.25,.33 -12 -18 30 30 18 90 1.2,.44 -44 -30 30 14 0 50 1.05 p"),
                new BxTrack("0 -52 40 28 -24 4 -60 1.05 p,.07 -34 56 32 -62 4 -85 1.35,.132 -3 19 25 -58 -4 -90 1.3 c,.2 -6 18 27 -40 10 -90 1.25,.33 -12 18 30 -30 18 -90 1.2,.44 -56 34 32 -14 0 -50 1.05"),
            },
            new[]  // Heart Rip
            {
                new BxTrack("0 -44 -30 30 14 0 50 1.05 p,.1 -26 -34 44 40 -10 70 1.25,.15 -4 -18 34 48 -28 84 1.25 c,.42 -5 -18 34 48 -28 84 1.25,.47 -14 -34 36 40 0 70 1.2 p,.6 -60 -30 32 10 0 25 1 f"),
                new BxTrack("0 -64 34 32 -14 4 -50 1.1 c,.13 -104 44 46 -20 -8 -40 1.3,.17 -108 42 46 -18 -10 -30 1.35,.21 -9 3 26 -2 -6 -90 1.4,.3 -4 1 25 0 -4 -190 1.3,.385 -4 1 25 0 0 -270 1.3,"
                    + ".45 -66 22 58 -4 38 -200 1.45,.56 -74 20 62 -4 62 -180 1.45,.62 -74 20 61 -4 66 -180 1.6 f,.8 -72 26 34 -8 10 -60 1.05"),
            },
        };
        const float BxRipCrush = 0.6f, BxRipOver = 0.2f;  // the claw closes on the heart; how long past its end the Heart Rip is still drawn

        // Something too heavy to lift: both fists together, up and down on it twice (Game.PuppetPound1, 2).
        static readonly BxTrack[] BxHammer =
        {
            new BxTrack("0 -62 -25 30 8 0 25 1 f,.18 -34 -12 108 0 10 60 1.5,.3 -28 -10 122 0 24 70 1.7,.42 -8 -9 30 0 -58 80 1.8,.5 -9 -9 34 0 -52 80 1.75,.68 -30 -11 138 0 14 70 2.1,.76 -28 -11 148 0 24 70 2.3,"
                + ".86 -6 -11 28 0 -64 80 2.5,.98 -8 -11 32 0 -58 80 2.35,1.16 -62 -25 30 8 0 25 1"),
            new BxTrack("0 -72 28 27 -10 0 -25 1 f,.18 -34 12 108 0 10 -60 1.5,.3 -28 10 122 0 24 -70 1.7,.42 -8 9 30 0 -58 -80 1.8,.5 -9 9 34 0 -52 -80 1.75,.68 -30 11 138 0 14 -70 2.1,.76 -28 11 148 0 24 -70 2.3,"
                + ".86 -6 11 28 0 -64 -80 2.5,.98 -8 11 32 0 -58 -80 2.35,1.16 -72 28 27 -10 0 -25 1"),
        };

        static readonly float[] BxFlurryY = { -9f, 8f, -3f, 11f, -11f, 2f }, BxFlurryZ = { 32f, 22f, 38f, 30f, 19f, 28f };

        /// Where the Flurry's `i`th straight lands.
        static BxHand BxFlurryAt(int i)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            bool last = i == 5;
            return new BxHand { P = new Vector3(last ? -10f : -15f, BxFlurryY[i], BxFlurryZ[i]), Yaw = side * -5f, Roll = -side * 95f, S = last ? 1.75f : 1.2f, Shape = 'f' };
        }

        /// The Flurry: six straights from where each hand is drawn back to, higher and lower, the last from behind his ear.
        static BxHand BxFlurry(int s, float t)
        {
            var m = Game.BfMoves[5];
            float side = s == 0 ? -1f : 1f;
            var h = BxMoves[0][s].At(0f);
            h.P = new Vector3(-70f, side * 26f, 30f);
            h.Roll = -side * 25f;
            for (int i = s; i < 6; i += 2)
            {
                float a = t - m.HitAt[i] * m.Dur, was = i < 2 ? -0.075f : -0.1f;
                if (a < was || a > 0.075f)
                    continue;
                float k = a < 0f ? BxIn(1f - a / was) : 1f - BxSoft(a / 0.075f);
                h = h.Toward(BxFlurryAt(i), k);
                if (i == 5 && a < 0f)
                {
                    float w = Mathf.Sin(Mathf.Clamp01(1f - a / was) * MathX.Pi) * (1f - k);
                    h.P += new Vector3(-34f * w, 12f * w, 10f * w);
                }
            }
            return h;
        }

        static BxHand BxPose(int step, int s, float t) => step == 5 ? BxFlurry(s, t) : BxMoves[step][s].At(t);

        /// By your sides, ahead of you.
        static BxHand BxRest(int s, float t)
        {
            float b = Mathf.Sin(t * 3f) * 2.5f;
            return s == 0 ? new BxHand { P = new Vector3(40f, -26f, 31f + b), Yaw = 6f, Roll = 25f, S = 1f, Shape = 'f' }
                : new BxHand { P = new Vector3(34f, 27f, 29f - b), Yaw = -8f, Roll = -25f, S = 1f, Shape = 'f' };
        }

        // ---- Per player ---------------------------------------------------------------------------------------------------------

        struct BxMark { public Vector3 P; public float T; }

        sealed class BxState
        {
            public readonly BxHand[] H = new BxHand[2], Off = new BxHand[2];  // Off: how far they were from the move they're blending into (a flail: where they were)
            public readonly List<BxMark>[] Trail = { new List<BxMark>(), new List<BxMark>() };
            public Effect Move, Grab;      // the blow the hands are in; the last flail
            public float At = -1f;
            public Vector3 Body;           // the boxer's chest
            public float Twist, Lean, Show;
            public int OnId;               // who they're on, and where that last was (it may be dead before the move is over)
            public V2 On;
            public float OnUp;
        }

        /// The Puppet Flail `p` is in: from its grab's effect, on this screen's own clock.
        sealed class BfPuppet
        {
            public Effect Fx;
            public int Turns;
            public float Arc;
            public V2 From, To;
            public bool Seen, Off;         // the host's word on it has come; it was cut short
        }

        struct BfHeld { public int Id; public float Z; }
        readonly List<BfHeld> bfHeld = new List<BfHeld>();

        /// UpdateJuice, once the poses are in: who's in someone's claws is where the swing has it now.
        void BfCarry()
        {
            bfHeld.Clear();
            foreach (var p in game.Players.Values)
            {
                if (p.Downed || p.Weapon.Id != WeaponId.BloodBrawler)
                    continue;
                if (!bfFists.TryGetValue(p.Id, out var st))
                    bfFists[p.Id] = st = new BfFists();
                var fx = BfLatest(p, Game.BfCodeGrab, Game.BfCodeGrab);
                if (fx == null)
                {
                    st.Puppet = null;
                    continue;
                }
                var u = st.Puppet;
                if (u == null || u.Fx != fx)
                    st.Puppet = u = new BfPuppet { Fx = fx, Turns = Mathf.Max(0, Mathf.RoundToInt((fx.Dur - Game.PuppetOver(1)) / Game.PuppetRound) + 1), From = fx.Pos, To = fx.Pos, Arc = (fx.Pos - p.Disp).Angle };
                if (p.PuppetT > 0f)
                {
                    u.To = u.Seen && !session.IsHost ? V2.Lerp(u.To, p.PuppetTo, 1f - Mathf.Exp(-20f * Time.deltaTime)) : p.PuppetTo;
                    u.Arc = p.PuppetArc;
                    u.From = p.PuppetFrom;
                    u.Seen = true;
                }
                else if (u.Seen && fx.T < Game.PuppetLands(u.Turns) - 0.1f)
                    u.Off = true;
                if (u.Off || u.Turns == 0 || fx.T < Game.PuppetGrab || fx.T >= Game.PuppetLands(u.Turns) || !game.Enemies.TryGetValue((int)fx.Pos2.X, out var e) || e.Hp <= 0f)
                    continue;
                e.Disp = Game.PuppetAt(p.Disp, u.From, u.Arc, u.Turns, u.To, fx.T);
                bfHeld.Add(new BfHeld { Id = e.Id, Z = Game.PuppetHigh(fx.T, u.Turns) });
            }
        }

        /// How high the claws have it (LiftOf). From above, nothing is lifted.
        float BfLift(Enemy e)
        {
            if (Pv3D)
                foreach (var h in bfHeld)
                    if (h.Id == e.Id)
                        return h.Z;
            return 0f;
        }

        /// The Puppet Flail `p`'s fists are busy with (null: none).
        static BfPuppet BfFlailOf(BfFists st) => st.Puppet != null && !st.Puppet.Off && st.Puppet.Fx.T < st.Puppet.Fx.Dur ? st.Puppet : null;

        // ---- Drawing them -------------------------------------------------------------------------------------------------------

        void BxDrawHand(BxHand h, bool left, Rgba rim, float a = 1f)
        {
            if (a <= 0.03f || h.S < 0.05f)
                return;
            wpMirror = left;
            wpTint = Rgba.White.Mix(rim, 0.15f);
            WpLoose(h.Shape == 'p' ? "PhantomPalm" : h.Shape == 'c' ? "PhantomClaw" : "PhantomFist", BxXY(h.P), h.Yaw * Mathf.Deg2Rad, h.P.z, a, 1.05f * h.S, h.Roll * Mathf.Deg2Rad,
                Mathf.Tan(Mathf.Clamp(h.Pitch, -80f, 80f) * Mathf.Deg2Rad), edge: a < 0.9f ? new Rgba(1f, 0.3f, 0.4f) : BxEdge, file: BxFile);
            wpMirror = false;
        }

        /// The blood a fast hand leaves in the air: wide at the fist, torn into strands at its tail.
        void BxTrail(List<BxMark> tr, float s)
        {
            float len = 0f;
            for (int i = 1; i < tr.Count; i++)
                len += (tr[i].P - tr[i - 1].P).magnitude;
            float k = Mathf.Clamp01((len - 14f) / 50f);
            if (k <= 0.02f)
                return;
            int n = tr.Count - 1;
            for (int i = 1; i <= n; i++)
            {
                float u0 = (i - 1f) / n, u1 = i / (float)n;
                Vector3 a = tr[i - 1].P, b = tr[i].P;
                EfStick(a, b, 20f * s * (1f - u0), 20f * s * (1f - u1), BxMid.WithAlpha(0.6f * k * (1f - u0)), BsDark.WithAlpha(0.6f * k * (1f - u1)));
                for (int j = -1; j <= 1; j++)
                {
                    float o = j * 7f * s;
                    EfStick(a + BxUp * (o * (1f + 0.4f * u0)), b + BxUp * (o * (1f + 0.4f * u1)), 3.4f * s * (1f - u0), 3.4f * s * (1f - u1),
                        (j == 0 ? BsHot : BsBright).WithAlpha(0.8f * k * (1f - u0)), BsRedC.WithAlpha(0.5f * k * (1f - u1)));
                }
            }
        }

        static Vector3 BxCordAt(Vector3 a, Vector3 b, float sag, float q)
        {
            Vector3 p = a + (b - a) * q;
            p.z = Mathf.Max(2f, p.z - sag * 4f * q * (1f - q));
            return p;
        }

        /// A cord of two veins wound round each other from your hand to `b`; `pulse` 0-1: a beat of blood on its way to the fist; `taut` 0-1.
        void BxCord(Vector3 a, Vector3 b, float t, float pulse, float taut, float w = 1f)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 6f || w < 0.05f)
                return;
            Vector3 f = d / len, s = BxAcross(f), u = Vector3.Cross(s, f);
            int n = Mathf.Clamp((int)(len / 9f), 5, FxCalm ? 14 : 30);
            float sag = (1f - taut) * Mathf.Min(16f, len * 0.12f);
            bool beats = pulse > 0f && pulse < 1f;
            for (int k = 0; k < 2; k++)
            {
                Vector3 p = a;
                float w0 = 1f;
                for (int i = 1; i <= n; i++)
                {
                    float q = i / (float)n, an = q * len * 0.11f - t * 5f + k * MathX.Pi, r = 2.5f * w * Mathf.Sin(q * MathX.Pi);
                    float g = beats ? Mathf.Exp(-(q - pulse) * (q - pulse) * 160f) : 0f, wide = (2.6f + 0.8f * Mathf.Sin(q * 40f)) * w * (1f + 1.6f * g);
                    Vector3 at = BxCordAt(a, b, sag, q) + (s * Mathf.Cos(an) + u * Mathf.Sin(an)) * (r + 1.6f * g);
                    Rgba c = (k == 0 ? BsRedC : BxMid).Mix(BsHot, g * 0.8f);
                    EfStick(p, at, w0, wide, c, c);
                    p = at;
                    w0 = wide;
                }
            }
            if (beats)
            {
                Vector3 p = BxCordAt(a, b, sag, pulse);
                EfPuff(BxXY(p), p.z, 8f * w, BsBright.WithAlpha(0.6f));
            }
        }

        /// A way across `way`.
        static Vector3 BxAcross(Vector3 way) => Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? new Vector3(1f, 0f, 0f) : BxUp).normalized;

        void BxHoop(Vector3 c, Vector3 way, float r, float w, Rgba col)
        {
            Vector3 s = BxAcross(way), u = Vector3.Cross(s, way), p = c + s * r;
            const int segs = 24;
            for (int i = 1; i <= segs; i++)
            {
                float a = MathX.Tau * i / segs;
                Vector3 q = c + s * (Mathf.Cos(a) * r) + u * (Mathf.Sin(a) * r);
                if (q.z > 0.5f && p.z > 0.5f)
                    EfStick(p, q, w, w, col, col);
                p = q;
            }
        }

        /// A blow landing `a` s ago: a small white heart, hoops standing across the way it went, the blood knocked out of the far side.
        void BxImpact(Vector3 at, Vector3 way, float a, float size, int seed)
        {
            const float life = 0.34f;
            if (a < 0f || a > life)
                return;
            way = way.normalized;
            float k = a / life, e = BxOut(k * 1.3f), f = 1f - k;
            Vector3 s = BxAcross(way), u = Vector3.Cross(s, way);
            if (a < 0.07f)
            {
                float q = 1f - a / 0.07f;
                EfBall(BxXY(at), at.z, 7f * size * q, Rgba.White);
                for (int i = 0; i < 6; i++)
                {
                    float an = i * MathX.Tau / 6f + seed;
                    Vector3 o = s * Mathf.Cos(an) + u * Mathf.Sin(an) - way * 0.25f;
                    EfStick(at + o * (6f * size), at + o * ((12f + 16f * BxH(seed + i)) * size), 3.2f * size * q, 0.4f, Rgba.White, BsHot.WithAlpha(0.2f));
                }
            }
            BxHoop(at + way * (10f * size * e), way, (8f + 24f * e) * size, 4.6f * size * f * f + 0.4f, BsBright.WithAlpha(f));
            BxHoop(at + way * (24f * size * e), way, (5f + 15f * e) * size, 2.6f * size * f * f + 0.3f, BsHot.WithAlpha(f * 0.8f));
            int n = (int)((8f + 5f * size) * (FxCalm ? 0.5f : 1f));
            for (int i = 0; i < n; i++)
            {
                float an = i * 2.4f + seed, open = 0.18f + 0.5f * BxH(seed + i * 3), l = (24f + 44f * BxH(seed + i)) * size, drop = 60f * a * a * (1f + BxH(i));
                Vector3 d = (way + (s * Mathf.Cos(an) + u * Mathf.Sin(an)) * open).normalized;
                Vector3 h = at + d * (l * e + 6f), b = at + d * (l * BxOut(k * 0.8f - 0.12f) * 0.8f + 2f);
                h.z = Mathf.Max(1f, h.z - drop);
                b.z = Mathf.Max(1f, b.z - drop * 0.6f);
                EfStick(h, b, (4.2f + 2.4f * BxH(i + 9)) * size * f + 0.3f, 0.5f, BsRedC.Mix(BsHot, 0.5f * f * BxH(i + 4)), BsDark.WithAlpha(0.5f * f));
                if (i % 2 == 0)
                    EfBall(BxXY(h), h.z, (1.6f + 1.8f * BxH(i + 2)) * size * f + 0.3f, BsRedC);
            }
        }

        /// The floor broken `a` s ago: a dent, cracks with blood in them running out of it, the dust and the wave.
        void BxCrater(V2 at, float R, float a, int seed)
        {
            if (a < 0f || a > Game.BfCrashFx)
                return;
            float e = BxOut(a / 0.18f), fade = Mathf.Clamp01((Game.BfCrashFx - a) / 0.6f), big = R / 90f;
            EfDown();
            Circle(at, R * 0.62f * e, BsDark.WithAlpha(0.55f * fade), 30);
            Circle(at, R * 0.36f * e, BxPit.WithAlpha(0.7f * fade), 26);
            for (int i = 0; i < 11; i++)
            {
                float an = i * MathX.Tau / 11f + 0.3f * BxH(seed + i);
                V2 p = at + V2.FromAngle(an) * (R * 0.2f);
                for (int j = 0; j < 4; j++)
                {
                    an += (BxH(seed + i * 5 + j) - 0.5f) * 0.9f;
                    V2 q = p + V2.FromAngle(an) * (R * (0.17f + 0.12f * BxH(i + j)) * e);
                    Line(p, q, (6f - 1.4f * j) * big, BxPit.WithAlpha(0.85f * fade));
                    Line(p, q, (2.6f - 0.6f * j) * big, BsRedC.Mix(BsBright, Mathf.Clamp01(1f - a * 2f)).WithAlpha(0.9f * fade));
                    p = q;
                }
            }
            EfUp(EfHand);
            float w = Mathf.Clamp01(1f - a / 0.45f), o = BxOut(a / 0.4f);
            if (w > 0f)
            {
                EfWave(at, R * (0.35f + 0.75f * o), R * 0.42f * w, BsRedC.WithAlpha(0.95f * w), 44);
                EfWave(at, R * (0.2f + 0.6f * o), R * 0.7f * w * (1f - w * 0.4f), BsBright.WithAlpha(0.6f * w), 40, 0.3f);
                EfHoop(at, 3f, R * (0.4f + 0.85f * BxOut(a / 0.35f)), 5f * w, BsHot.WithAlpha(w), 44);
            }
            for (int i = 0; i < (FxCalm ? 10 : 26); i++)
            {
                V2 d = V2.FromAngle(i * 2.4f + seed);
                float v = R * (0.5f + 1.6f * BxH(seed + i + 11)), up = 90f + 190f * BxH(seed + i + 23), b = Mathf.Max(0f, a - 0.055f);
                float za = 6f + up * a - 330f * a * a, zb = 6f + up * b - 330f * b * b;
                if (za >= 0f)
                    EfStick(EfV(at + d * (R * 0.25f + v * a), Mathf.Max(0.5f, za)), EfV(at + d * (R * 0.25f + v * b), Mathf.Max(0.5f, zb)), 5.4f * big, 0.6f, BsRedC.Mix(BsHot, 0.3f * BxH(i)), BsDark.WithAlpha(0.3f));
            }
            float s = a / 0.8f;
            for (int i = 0; i < 9 && s < 1f && !FxCalm; i++)
                EfPuff(at + V2.FromAngle(i * 0.7f) * (R * (0.45f + 0.7f * BxOut(s))), 7f + 12f * s, (11f + 13f * s) * big, BxDust.WithAlpha(0.42f * (1f - s)));
        }

        /// The heart he tears out, beating in the claw until it closes.
        void BxHeart(Player p, BxHand h, float t, float crush)
        {
            Vector3 at = h.P + h.Way * (17f * h.S);
            float beat = Mathf.Max(0f, Mathf.Sin(t * 21f)), s = 11f * (1f + 0.16f * beat) * (1f - 0.55f * crush);
            if (crush < 0.98f)
                MsHeartForm(7300 + p.Id, BxXY(at), s, at.z - s * 0.9f, BsRedC.Mix(BsHot, 0.2f * beat + 0.5f * crush), beat * 0.6f, t, 1f);
            for (int i = 0; i < 5; i++)
            {
                float an = i * 1.25f + t;
                Vector3 o = new Vector3(Mathf.Cos(an), Mathf.Sin(an), 0f), a = at + o * 6f - BxUp * 4f;
                EfStick(a, a + o * 5f - BxUp * (12f + 8f * BxH(i)), 2.4f, 0.5f, BxMid, BsDark.WithAlpha(0.4f));
            }
        }

        // ---- The boxer ----------------------------------------------------------------------------------------------------------

        int bxPart, bxFrame = -1;

        void BxPart(string part, Vector3 at, Vector3 way, float px, float sx, float a)
        {
            var g = WpReady ? WpFind(part, Kit.Hemomancer, BxFile) : null;
            if (g == null)
                return;
            if (bxFrame != Time.frameCount)
            {
                bxFrame = Time.frameCount;
                bxPart = 0;
            }
            WpBegin(BxXY(at), 0f, MsHeroU, BxEdge, out var keep);
            mAlpha = a;
            WpDraw(new WpItem { G = g, Px = px, Sx = sx, Tint = Rgba.White }, V3(0f, 0f, at.z / mU), way, px / mU);
            MsEnd(MsHeroIds - 4500000 - bxPart++, 0f, 0);
            WpEnd(keep);
        }

        /// Him behind his fists, square to `c`: his chest turned with whichever hand is further on and carried after them, an arm to each. Gives where
        /// your cords go in, at his back.
        void BxBody(BxState st, Vector3 c, float ang, float dt, float t, bool first, out Vector3 backL, out Vector3 backR)
        {
            V2 ahead = V2.FromAngle(ang), right = BsRight(ahead);
            Vector3 f = EfV(ahead, 0f), n = EfV(right, 0f), pl = st.H[0].P, pr = st.H[1].P;
            float fl = Vector3.Dot(pl - c, f), fr = Vector3.Dot(pr - c, f), lead = Mathf.Max(fl, fr), low = Mathf.Min(pl.z, pr.z), high = Mathf.Max(pl.z, pr.z);
            Vector3 want = c + f * Mathf.Clamp(lead - 48f, -86f, -36f) + n * Mathf.Clamp(Vector3.Dot((pl + pr) * 0.5f - c, n) * 0.6f, -16f, 16f);
            want.z = 47f - Mathf.Clamp(24f - low, 0f, 16f) * 0.8f + Mathf.Clamp(high - 52f, 0f, 40f) * 0.55f + 1.6f * Mathf.Sin(t * 3f);
            float twist = Mathf.Clamp((fl - fr) * 0.62f, -52f, 52f), lean = Mathf.Clamp((lead + 40f) * 0.55f, -10f, 26f) - Mathf.Clamp(high - 60f, 0f, 30f) * 0.9f, k = first ? 1f : 1f - Mathf.Exp(-26f * dt);
            st.Body = Vector3.Lerp(first ? want : st.Body, want, k);
            st.Twist += (twist - st.Twist) * k;
            st.Lean += (lean - st.Lean) * k;

            const float S = 1.02f;
            float le = st.Lean * Mathf.Deg2Rad;
            V2 facing = V2.FromAngle(ang + st.Twist * Mathf.Deg2Rad);
            Vector3 fwd = EfV(facing, 0f), side = EfV(BsRight(facing), 0f), bx = fwd * Mathf.Cos(le) - BxUp * Mathf.Sin(le), bz = fwd * Mathf.Sin(le) + BxUp * Mathf.Cos(le);
            Vector3 back = st.Body + (bz * 8f - bx * 11f) * S;
            backL = back - side * (8f * S);
            backR = back + side * (8f * S);
            float a = st.Show;
            if (a < 0.04f)
                return;
            Circle(BxXY(st.Body), 17f, new Rgba(0f, 0f, 0f, 0.35f * a), 18);
            BxPart("BoxerBust", st.Body, bx, S, 1f, a);
            Vector3 look = c - st.Body - bz * (24f * S);
            look.z *= 0.5f;
            BxPart("BoxerHead", st.Body + (bx * 2f + bz * 14.5f) * S, Vector3.Lerp(bx, look.normalized, 0.6f), S * 1.05f, 1f, a);
            for (int j = -1; j <= 1; j += 2)
            {
                var h = st.H[j < 0 ? 0 : 1];
                Vector3 sh = st.Body + (side * (j * 20f) + bz * 6f) * S, wr = h.Wrist, d = wr - sh;
                float len = d.magnitude, r = Mathf.Max(23f, len * 0.5f + 0.6f), bend = Mathf.Sqrt(Mathf.Max(0f, r * r - len * len * 0.25f)), thick = S * (0.85f + 0.15f * h.S);
                Vector3 way = d / Mathf.Max(1f, len), pole = side * (j * 0.75f) - BxUp * 0.8f - fwd * 0.2f;
                pole = (pole - way * Vector3.Dot(pole, way)).normalized;
                Vector3 el = (sh + wr) * 0.5f + pole * bend;
                BxPart("BoxerUpper", sh, el - sh, S, (el - sh).magnitude / (20f * S), a);
                BxPart("BoxerFore", el, wr - el, thick, (wr - el).magnitude / (20f * thick), a);
                EfBall(BxXY(el), el.z, 5.4f * a, BxMid);
            }
        }

        // ---- All of it ----------------------------------------------------------------------------------------------------------

        /// DrawBsFists in the 3D view. False: draw them as from above.
        bool DrawBloodBoxer(Player p, BfFists st0, float t)
        {
            if (!BxHas)
                return false;
            var st = st0.Boxer ?? (st0.Boxer = new BxState());
            bool first = st.At < 0f || t < st.At || t - st.At > 0.5f;
            float dt = first ? 0f : Mathf.Min(0.1f, t - st.At);
            st.At = t;
            EfEnd();
            EfAir();
            var rim = BloodRim(p.Id);
            Vector3 handL = BxRoot(p, -1), handR = BxRoot(p, 1);

            var flail = BfFlailOf(st0);
            Effect move = BfLatest(p, 1, Game.BfSteps);
            if (flail != null && move != null && move.T > flail.Fx.T)
                move = null;  // (it was grabbed out of that move)
            int step = 0;
            float tm = 0f;
            if (move != null)
            {
                step = BfCode(move);
                tm = move.T * BfSpeed(move, step);
                if (tm > Game.BsStepTime(step) + (step == 7 ? BxRipOver : 0.02f))
                    move = null;
                else
                    flail = null;
            }
            int onId = move != null ? (int)move.Pos2.X : p.BsTarget != 0 && p.BsT > 0f ? p.BsTarget : 0;
            Enemy on = null;
            if (onId != 0 && game.Enemies.TryGetValue(onId, out on) && on.Hp > 0f)
            {
                st.On = on.Disp;
                st.OnUp = LiftOf(on);
            }
            else if (move == null)
                onId = 0;
            else if (st.OnId != onId)
            {
                st.On = move.Pos;
                st.OnUp = 0f;
            }
            st.OnId = onId;

            // where the hands go
            float ang = p.Aim, pulseL = 0f, pulseR = 0f, was = 0f;
            var c = EfV(p.Disp + V2.FromAngle(p.Aim) * 120f, 24f);
            if (flail != null)
            {
                BxFlail(p, st, flail, t);
                ang = flail.Arc;
            }
            else
            {
                if (onId != 0)
                {
                    ang = (st.On - p.Disp).Angle;
                    c = EfV(st.On, 24f + st.OnUp);
                }
                float lift = step == 3 && move != null ? 0f : st.OnUp;  // (the Uppercut starts at the floor and follows it up by itself)
                if (move != null && move != st.Move)  // out of wherever they were
                    for (int s = 0; s < 2; s++)
                        st.Off[s] = st.H[s].Less(BxSet(st.On, ang, lift, BxPose(step, s, 0f)));
                was = move != null ? 1f - BxSoft(tm / (Game.BsHitDelay(step) * 0.92f)) : 0f;
                float k = first ? 1f : 1f - Mathf.Exp(-13f * dt);
                for (int s = 0; s < 2; s++)
                {
                    if (move != null)
                    {
                        st.H[s] = BxSet(st.On, ang, lift, BxPose(step, s, tm)).Plus(st.Off[s], was);
                        continue;
                    }
                    BxHand h;
                    if (onId != 0)
                    {
                        float w = t * 7f, sd = s == 0 ? 1f : -1f;
                        h = BxMoves[0][s].At(0f);
                        h.P += new Vector3(sd * 4f * Mathf.Cos(w), 3f * Mathf.Sin(w), 3f * Mathf.Sin(w * 2f + s));
                        h = BxSet(st.On, ang, lift, h);
                    }
                    else
                        h = BxSet(p.Disp, ang, 0f, BxRest(s, t + p.Id));
                    st.H[s] = first ? h : st.H[s].Plus(h.Less(st.H[s]), k);
                    st.H[s].Shape = 'f';
                }
                if (move != null)
                {
                    var m = Game.BfMoves[step];
                    for (int i = 0; i < m.HitAt.Length; i++)
                    {
                        float q = (tm - m.HitAt[i] * m.Dur) / 0.13f + 1f;
                        if (q <= 0f || q >= 1f)
                            continue;
                        bool left = step == 1 || (step == 4 || step == 5) && i % 2 == 0;
                        if (left || step == 6)
                            pulseL = q;
                        if (!left || step == 6)
                            pulseR = q;
                    }
                }
            }
            st.Move = move;
            for (int s = 0; s < 2; s++)
            {
                var tr = st.Trail[s];
                if (first)
                    tr.Clear();
                if (dt > 0f || first)
                    tr.Insert(0, new BxMark { P = st.H[s].P, T = t });
                while (tr.Count > 2 && t - tr[tr.Count - 1].T > 0.11f)
                    tr.RemoveAt(tr.Count - 1);
            }

            // him, your cords, the hands
            float show = flail == null && onId != 0 ? 1f : 0f;
            st.Show = Mathf.MoveTowards(st.Show, show, dt / (show > 0f ? 0.09f : 0.22f));
            BxBody(st, c, ang, dt, t, first, out var backL, out var backR);
            Vector3 toL = Vector3.Lerp(st.H[0].Wrist, backL, st.Show), toR = Vector3.Lerp(st.H[1].Wrist, backR, st.Show);
            BxCord(handL, toL, t, pulseL, Mathf.Clamp01((toL - handL).magnitude / 150f), Mathf.Lerp(0.7f + 0.3f * st.H[0].S, 0.8f, st.Show));
            BxCord(handR, toR, t + 1f, pulseR, Mathf.Clamp01((toR - handR).magnitude / 150f), Mathf.Lerp(0.7f + 0.3f * st.H[1].S, 0.8f, st.Show));
            for (int s = 0; s < 2; s++)
            {
                BxTrail(st.Trail[s], st.H[s].S);
                Circle(BxXY(st.H[s].P), 10f * st.H[s].S, new Rgba(0f, 0f, 0f, 0.32f * Mathf.Clamp01(1.4f - st.H[s].P.z / 80f)), 14);
                BxDrawHand(st.H[s], s == 0, rim);
            }
            if (move != null)
                BxMoveMore(p, st, step, tm, ang, t, rim);
            else if (on != null && flail == null)
            {
                EfDown();
                DrawBsMark(on.Disp, on.Radius, Mathf.Clamp01(p.BsT / 0.4f), t);
                EfUp(EfHand);
            }
            BxBlows(p, rim);
            EfEnd();
            EfZone(p.Disp);
            return true;
        }

        Vector3 BxRoot(Player p, int s)
        {
            V2 at = HmFrom(p, s, BsHand(p) + BsRight(V2.FromAngle(p.Aim)) * (3f * s), out float z);
            return EfV(at, z);
        }

        /// What a move has besides its hands and its hits: the Flurry's storm of fists, the Uppercut's furrow, the Heart Rip's heart.
        void BxMoveMore(Player p, BxState st, int step, float tm, float ang, float t, Rgba rim)
        {
            V2 dir = V2.FromAngle(ang), right = BsRight(dir);
            if (step == 5)
                for (int i = 0; i < 6; i++)
                {
                    float a = tm - Game.BsHitDelay(5, i);
                    if (a > 0.012f && a < 0.17f)
                        BxDrawHand(BxSet(st.On, ang, st.OnUp, BxFlurryAt(i)), i % 2 == 0, rim, 0.55f * (1f - a / 0.17f));
                }
            if (step == 3 && tm > 0.05f)
            {
                float a = tm - 0.05f, k = Mathf.Clamp01(1f - (a - 0.12f) / 0.3f), g = Mathf.Clamp01(a / 0.1f), up = tm - Game.BsHitDelay(3);
                V2 p0 = st.On - dir * 66f + right * 26f, p1 = st.On - dir * 12f + right * 3f, head = V2.Lerp(p0, p1, g);
                EfDown();
                Line(p0, head, 9f, BxPit.WithAlpha(0.7f * k));
                Line(p0, head, 3.4f, BsRedC.WithAlpha(0.9f * k));
                EfUp(EfHand);
                for (int i = 0; i < 9 && i / 9f <= g && !FxCalm; i++)
                {
                    float q = i / 9f, b = a - q * 0.1f, z = 3f + (150f + 90f * BxH(i + 7)) * b - 520f * b * b;
                    if (z > 1f && b < 0.45f)
                        EfBall(V2.Lerp(p0, p1, q) + right * ((BxH(i) - 0.5f) * 150f * b) - dir * (60f * b * BxH(i + 3)), z, 2.6f * (1f - b * 1.6f), i % 2 == 0 ? BsRedC : BxDust);
                }
                if (up > 0f && up < 0.28f)
                    EfWave(st.On, 14f + 40f * BxOut(up / 0.25f), 22f * (1f - up / 0.28f), BsRedC.WithAlpha(0.8f), 30);
            }
            if (step != 7)
                return;
            Vector3 fw = EfV(dir, 0f), rt = EfV(right, 0f), body = EfV(st.On, 25f + st.OnUp);
            var hand = st.H[1];
            if (tm > 0.24f && tm < 0.42f)  // it digs
                for (int i = 0; i < 6; i++)
                {
                    float an = i * 1.05f + tm * 30f;
                    Vector3 q = body - fw * 9f;
                    EfStick(q, q + (rt * Mathf.Cos(an) + BxUp * Mathf.Sin(an)) * (12f + 9f * BxH(i + (int)(tm * 60f))) - fw * 8f, 3f, 0.5f, BsBright, BsDark.WithAlpha(0.3f));
                }
            if (tm > 0.405f && tm < BxRipCrush + 0.1f)
            {
                BxHeart(p, hand, tm, BxSoft((tm - 0.57f) / 0.06f));
                if (tm < 0.56f)  // the strings it leaves
                    for (int i = -1; i <= 1; i++)
                        BxCord(body, hand.P + rt * (i * 4f), t + i, 0f, 1f - 0.5f * Mathf.Abs(i), Mathf.Clamp01((0.56f - tm) / 0.12f));
            }
            BxImpact(hand.P + hand.Way * 14f, BxUp, tm - BxRipCrush, 1.25f, 91);
        }

        /// Every hit of `p`'s still to be seen, each on its own clock: a move's (an echo's with the fists that land it), the flail's.
        void BxBlows(Player p, Rgba rim)
        {
            foreach (var fx in FxOf(FxKind.BsBlow))
            {
                if (fx.Kind != FxKind.BsBlow || (int)fx.Pos2.Y != p.Id)
                    continue;
                int code = BfCode(fx), step = code % 10;
                bool echo = code > Game.BfCodeEcho && code <= Game.BfCodeEcho + Game.BfSteps;
                V2 at = fx.Pos;
                float up = 0f;
                if (code != Game.BfCodeCrash && game.Enemies.TryGetValue((int)fx.Pos2.X, out var e))
                {
                    at = e.Disp;
                    up = LiftOf(e);
                }
                float ang = (at - p.Disp).Angle;
                V2 dir = V2.FromAngle(ang);
                Vector3 fw = EfV(dir, 0f), rt = EfV(BsRight(dir), 0f), body = EfV(at, 25f + up);
                if (code == Game.BfCodeBash)
                    BxImpact(body, rt + fw * 0.6f + BxUp * 0.2f, fx.T, 1.3f, (int)fx.Pos2.X);
                else if (code == Game.BfCodePound)
                    BxImpact(body, fw * 0.3f - BxUp, fx.T, 2f, 40);
                else if (code == Game.BfCodeCrash)
                {
                    BxCrater(at, Game.PuppetCrater, fx.T, 5);
                    BxImpact(EfV(at, 14f), BxUp, fx.T, 2.2f, 41);
                }
                if (!echo && (code < 1 || code > Game.BfSteps))
                    continue;
                var m = Game.BfMoves[step];
                float tm = fx.T * BfSpeed(fx, step), size = echo ? 0.7f : 1f;
                if (echo && tm < m.Dur)
                    for (int s = 0; s < 2; s++)
                        BxDrawHand(BxSet(at, ang, step == 3 ? 0f : up, BxPose(step, s, tm)), s == 0, rim, 0.45f * Mathf.Min(1f, Mathf.Min(tm / 0.05f, (m.Dur - tm) / 0.08f)));
                for (int i = 0; i < m.HitAt.Length; i++)
                {
                    float a = tm - m.HitAt[i] * m.Dur;
                    if (a < 0f)
                        break;
                    int seed = step * 11 + i;
                    switch (step)
                    {
                        case 1: BxImpact(body - fw * 9f, fw, a, 0.95f * size, seed); break;
                        case 2: BxImpact(body - fw * 9f, fw, a, 1.35f * size, seed); break;
                        case 3: BxImpact(body - fw * 9f, BxUp + fw * 0.25f, a, 1.45f * size, seed); break;
                        case 4: BxImpact(body - fw * 9f, BxUp + fw * 0.25f, a, (1.2f + 0.3f * i) * size, seed); break;
                        case 5: BxImpact(BxSet(at, ang, up, BxFlurryAt(i)).P + fw * 10f, fw, a, (i == 5 ? 1.5f : 0.7f) * size, seed); break;
                        case 6:
                            BxImpact(body - rt * 13f, rt, a, 0.75f * size, seed);
                            BxImpact(body + rt * 13f, -rt, a, 0.75f * size, seed + 1);
                            break;
                        default:
                            if (i == 0) BxImpact(body - fw * 9f, fw, a, 1.3f * size, seed);
                            else BxImpact(body - fw * 8f, BxUp * 0.6f - fw, a, 1.7f * size, seed);
                            break;
                    }
                }
            }
        }

        // ---- The Puppet Flail ---------------------------------------------------------------------------------------------------

        void BxFlail(Player p, BxState st, BfPuppet u, float t)
        {
            float T = u.Fx.T, lands = Game.PuppetLands(u.Turns), home = BxSoft((T - lands - 0.12f) / 0.18f);
            if (st.Grab != u.Fx)  // out of wherever they were
            {
                st.Grab = u.Fx;
                st.Off[0] = st.H[0];
                st.Off[1] = st.H[1];
            }
            bool alive = game.Enemies.TryGetValue((int)u.Fx.Pos2.X, out var e) && e.Hp > 0f;
            if (u.Turns == 0)  // hammered where it stands
            {
                V2 at = alive ? e.Disp : u.To;
                float ang = (at - p.Disp).Angle, tall = alive ? Mathf.Max(0f, e.Radius - 14f) * 0.9f + LiftOf(e) : 0f;
                for (int s = 0; s < 2; s++)
                {
                    var h = BxSet(at, ang, tall, BxHammer[s].At(T));
                    h = BxFrom(st.Off[s], h, BxSoft(T / 0.18f));
                    st.H[s] = BxFrom(h, BxSet(p.Disp, p.Aim, 0f, BxRest(s, t + p.Id)), home);
                }
                return;
            }
            float spun = Game.PuppetSpun(u.Turns), turn = u.Arc + Game.PuppetTurn(T, u.Turns);
            V2 c = Game.PuppetAt(p.Disp, u.From, u.Arc, u.Turns, u.To, Mathf.Min(T, lands));
            if (alive && T < Game.PuppetGrab)
                c = e.Disp;
            float z = Game.PuppetHigh(Mathf.Min(T, lands), u.Turns) + 25f, o = Mathf.Clamp01((T - spun) / Game.PuppetDrop), hug = alive ? Mathf.Max(15f, e.Radius * 1.05f) : 13f;
            float yaw = (T < spun ? turn : (u.To - p.Disp).Angle) * Mathf.Rad2Deg, pitch = 60f * Mathf.Sin(o * MathX.Pi);
            V2 d = V2.FromAngle(yaw * Mathf.Deg2Rad), n = BsRight(d);
            for (int s = 0; s < 2; s++)
            {
                float sd = s == 0 ? -1f : 1f, near = Mathf.Clamp01(T / Game.PuppetGrab), wide = 26f * Mathf.Sin(near * MathX.Pi);
                var h = new BxHand
                {
                    P = EfV(c + n * (sd * (hug + wide)) - d * 7f, z), Yaw = yaw - sd * 46f, Pitch = pitch, Roll = -sd * 90f, S = 1.4f, Shape = T < Game.PuppetGrab * 0.85f ? 'p' : 'c',
                };
                if (near < 1f)
                {
                    h = BxFrom(st.Off[s], h, BxOut(near));
                    h.Shape = near < 0.85f ? 'p' : 'c';
                }
                st.H[s] = home > 0f ? BxFrom(h, BxSet(p.Disp, p.Aim, 0f, BxRest(s, t + p.Id)), home) : h;
            }
            if (!alive && T >= Game.PuppetGrab && T < lands)  // it died in them: a clot of its blood instead
                for (int i = 0; i < 5; i++)
                    EfBall(c + V2.FromAngle(i * 1.26f + t * 4f) * 6f, z + 5f * Mathf.Sin(i * 2f + t * 9f), 7f, i % 2 == 0 ? BsRedC : BxMid);
            if (T > Game.PuppetYank && T < spun + 0.06f)  // its sweep
            {
                float a0 = Mathf.Max(u.Arc, turn - 2.3f), k = Mathf.Clamp01((spun + 0.06f - T) / 0.06f);
                EfSweep(p.Disp, 84f, 138f, a0, turn, 40f, 48f, BxMid.WithAlpha(0.6f * k), BsBright.WithAlpha(0.95f * k), 8f, 34);
                if (turn - a0 > 0.7f)
                    EfSweep(p.Disp, 40f, 82f, a0 + 0.7f, turn, 36f, 44f, BsDark.WithAlpha(0.35f * k), BsRedC.WithAlpha(0.6f * k), 4f, 28);
                for (int i = 0; i < 18 && !FxCalm; i++)
                {
                    float q = BxH(i), a = turn - q * 2.4f;
                    if (a > u.Arc)
                        EfBall(p.Disp + V2.FromAngle(a) * (128f + 46f * q * BxH(i + 5)), 42f - 40f * q * q, 3.4f * (1f - q), BsRedC);
                }
            }
            if (p.Id == game.MyId && T > Game.PuppetYank && T < lands)  // where it will come down
            {
                float g = Mathf.Clamp01((T - Game.PuppetYank) / 0.2f);
                EfDown();
                Circle(u.To, Game.PuppetCrater, BsDark.WithAlpha(0.16f * g), 40);
                Arc(u.To, Game.PuppetCrater, 2.5f, BsBright.WithAlpha(0.75f * g), 48);
                EfUp(EfHand);
            }
        }

        /// `a` on its way to `b`, turning the short way.
        static BxHand BxFrom(BxHand a, BxHand b, float k) => k >= 1f ? b : a.Plus(b.Less(a), k).As(k < 0.5f ? a.Shape : b.Shape);
    }
}
