using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arena
{
    /// The Lance's two stances with the whole body (Docs/LanceRework.md; when each move hits and where it takes you: Core/LanceMotion.cs; its light: LanceFxLook.cs).
    /// KnightMoves.cs plays the clips; these have the lance to themselves, in the guards too, and say its bearing and the shield's in the arena's frame.
    /// A move is written in its own time (LanceMotion.Pace of it a second) from the guard it leaves to the guard it comes back to, so only its middle is here.
    public partial class ArenaApp
    {
        /// A move as written: its body (KatanaMoves.cs has the channels), the shield's way ("time ahead right up face size on-its-back"), how far the lance
        /// slides out through the hands ("time px"), and when its point is stuck in the floor, and how far ahead of where you began.
        sealed class LnSays
        {
            public string Body, Shield = "", Slide = "";
            public float PlantFrom = 9f, PlantTo, PlantAt;
        }

        /// A move ready to play.
        sealed class LnPlay
        {
            public KtClip Clip;
            public List<float[]> Shield = new List<float[]>(), Slide = new List<float[]>();
        }

        static class LnMoves
        {
            const string Parts = "hbgyprucnwsRLeE";
            static readonly string[] guards =
            {
                // Shield: planted behind the shield, the lance level over its rim
                "h 0 1 12 31|b 0 0 0|g 0 0|y 0 0|p 0 0|r 0 0|u 0 0|c 0 5|n 0 10|w 0 16|s 0 0|R 0 -10 8 0|L 0 9 -7 0|e 0 0|E 0 0",
                // Rush: the shield on its back, both hands on the lance, low and leaning into it
                "h 0 0 12 21|b 0 0 2|g 0 1|y 0 0|p 0 0|r 0 0|u 0 0|c 0 8|n 0 22|w 0 26|s 0 0|R 0 -12 8 0|L 0 12 -7 0|e 0 0|E 0 0",
            };
            public static readonly float[][] ShieldGuard = { new[] { 17f, -7f, 2f, -4f, 1.2f, 0f }, new[] { 17f, -7f, 2f, -4f, 1.15f, 1f } };

            static readonly LnSays[] says =
            {
                // 1 Rim Jab: a quick thrust over the shield's rim
                new LnSays { Body = "h .08 -8 12 33,.14 17 8 32,.2 16 8 32|b .08 0 4,.14 0 -5,.2 0 -5|w .08 32,.14 -24,.2 -22|c .08 4,.14 9,.2 8|n .08 2,.14 26,.2 23|R .14 -13 9 0,.24 -13 9 0|L .08 10 -7 4,.14 16 -7 0,.24 16 -7 0|e .09 0,.11 1,.19 1,.25 0",
                    Shield = ".08 15 -8 2 -10 1.2 0,.14 21 -9 2 -4 1.2 0,.22 21 -9 2 -4 1.2 0" },
                // 2 Shield Bash: the shield punched into the nearest, who bowls into the next
                new LnSays { Body = "h .1 2 14 30,.17 -9 14 27,.3 -9 14 27|b .1 20 6,.17 34 12,.3 34 12|w .1 -22,.17 40,.3 37|c .1 10,.17 8,.3 8|n .1 2,.17 28,.3 24|R .1 -11 8 0,.17 -15 9 0,.3 -15 9 0|L .1 12 -8 5,.17 23 -8 0,.3 23 -8 0",
                    Shield = ".1 9 -11 0 -18 1.2 0,.17 37 -4 5 2 1.4 0,.27 35 -4 5 2 1.35 0" },
                // 3 Wide Sweep: the shaft flat across the front, batting them to the left
                new LnSays { Body = "h .12 -4 15 34,.19 10 14 30,.24 17 4 27,.3 14 -6 25,.37 11 -8 25|b .12 112 14,.19 50 2,.24 0 -5,.3 -74 -5,.37 -104 -2|y .12 38,.24 0,.3 -32,.37 -38|w .12 34,.24 0,.3 -28,.37 -32|c .12 2,.24 9,.37 9|n .12 -2,.24 20,.3 26,.37 22"
                        + "|s .12 8,.3 -10,.37 -8|R .12 -10 9 0,.24 10 9 4,.3 15 8 0,.4 15 8 0|L .24 -9 -9 0,.4 -9 -9 0|e .14 0,.17 1,.31 1,.38 0",
                    Shield = ".12 15 -10 2 -30 1.15 0,.24 6 -16 2 -70 1.05 0,.37 2 -17 2 -90 1.05 0" },
                // 4 Breaching Thrust: coiled behind the shield, then all of it through them
                new LnSays { Body = "h .14 -8 14 25,.26 -13 14 20,.32 21 5 27,.5 20 5 27|b .26 0 1,.32 0 -1,.5 0 -1|y .14 34,.26 54,.29 32,.33 -18,.5 -16|w .26 34,.33 -30,.5 -27|c .26 16,.33 13,.5 12|n .14 20,.26 30,.33 46,.5 41|u .26 0,.3 6,.33 0"
                        + "|R .26 -14 9 0,.33 -21 6 0,.5 -21 6 0|L .26 10 -8 0,.3 16 -8 8,.33 25 -7 0,.5 25 -7 0|e .28 0,.3 1,.42 1,.5 0",
                    Shield = ".14 18 -7 4 -4 1.25 0,.26 20 -4 4 0 1.35 0,.33 2 -19 3 -70 1.1 0,.5 2 -19 3 -70 1.1 0" },
                // 5 Running Thrust: three strides and the point through the line
                new LnSays { Body = "h .1 -8 13 23,.2 15 8 25,.34 14 8 25|b .1 0 3,.2 0 -1,.34 0 -1|w .1 38,.2 -12,.34 -10|c .1 9,.2 10|n .1 18,.2 38,.34 34|u .1 3,.14 5,.2 0|R .06 8 7 8,.12 14 7 0,.2 -12 8 0,.34 -12 8 0|L .06 -8 -7 0,.13 -10 -7 9,.2 22 -7 0,.34 22 -7 0"
                        + "|e .14 0,.16 1,.28 1,.36 0" },
                // 6 Hoist: one caught on the point, heaved up and pitched into the rest
                new LnSays { Body = "h .08 -6 13 20,.15 14 9 19,.32 6 8 30,.42 0 6 42,.48 8 5 42,.56 20 6 26,.7 18 7 24|b .08 0 0,.15 0 -4,.32 0 40,.42 0 66,.46 0 62,.56 0 -2,.7 0 -4|w .08 36,.15 -8,.42 10,.56 -14,.7 -10|c .15 15,.32 12,.42 2,.56 13,.7 12"
                        + "|n .08 24,.15 36,.32 8,.42 -18,.56 42,.7 36|u .42 0,.49 7,.56 0|R .15 -13 9 0,.42 -13 9 0,.49 2 8 7,.56 16 8 0,.7 16 8 0|L .15 15 -7 0,.56 -9 -8 0,.7 -9 -8 0|e .11 0,.13 1,.2 .4,.44 .5,.48 1,.58 1,.66 0" },
                // 7 Ride Through: couched, head down, right through the crowd
                new LnSays { Body = "h .12 -5 13 20,.2 6 11 21,.52 6 11 21,.62 12 9 23|b .12 0 3,.2 0 0,.52 0 0|w .12 36,.2 14,.52 14|c .12 15,.2 9,.52 9,.6 14|n .12 26,.2 44,.5 44,.6 14,.7 20|s .6 6|u .2 0,.24 5,.28 0,.32 5,.36 0,.4 5,.44 0"
                        + "|R .12 -15 8 0,.2 14 7 8,.28 -14 7 2,.36 14 7 8,.44 -14 7 2,.52 16 8 0,.66 16 8 0|L .12 12 -7 0,.2 -14 -7 2,.28 14 -7 8,.36 -14 -7 2,.44 14 -7 8,.52 -10 -8 0,.66 -10 -8 0|e .18 0,.22 1,.5 1,.58 0" },
                // 8 Timber: the whole lance stood on end, and felled along a line
                new LnSays { Body = "h .1 8 12 20,.26 4 6 46,.38 -2 3 54,.44 -4 3 56,.53 22 5 15,.78 21 5 15|b .1 0 -6,.26 0 62,.38 0 100,.44 0 106,.53 0 -5,.78 0 -5|w .26 6,.53 0,.78 2|c .1 15,.26 4,.38 -3,.44 -2,.53 20,.78 18|n .1 32,.26 2,.38 -20,.44 -24,.53 54,.78 48"
                        + "|u .3 0,.42 20,.46 18,.53 0|R .26 -10 8 0,.42 -10 8 8,.53 17 9 0,.78 17 9 0|L .26 10 -7 0,.42 4 -7 12,.53 -14 -9 0,.78 -14 -9 0|e .43 0,.45 1,.56 1,.64 0" },
                // 9 Pole Vault (into Rush): the point planted, over their heads, both feet into whoever is behind them
                new LnSays { Body = "h .09 -2 12 34,.17 16 6 30,.3 16 2 44,.42 12 0 46,.5 8 4 34,.6 -4 10 26,.72 0 12 22|b .09 0 8,.17 0 -16,.46 0 -84,.52 0 -44,.58 0 -18,.66 0 -4,.78 0 4|g .17 0,.24 1|p .17 0,.3 -34,.42 -62,.54 -30,.64 0|c .09 11,.17 8,.3 0,.5 0,.64 18,.8 12"
                        + "|n .09 20,.17 18,.3 -8,.46 14,.64 30,.8 26|w .17 6,.42 0,.64 10|u .17 0,.3 46,.4 66,.5 60,.58 30,.66 0|R .17 -12 8 0,.3 -6 7 6,.42 12 6 14,.54 24 6 10,.64 10 8 0,.82 -4 8 3|L .17 14 -7 0,.24 4 -7 8,.42 12 -6 14,.54 24 -6 10,.64 12 -8 0|e .1 0,.12 1,.17 0,.56 0,.6 1,.72 1,.8 0",
                    Shield = ".17 15 -10 6 -20 1.2 0,.24 8 -14 8 -50 1.15 0,.46 17 -7 2 -4 1.15 1", PlantFrom = 0.17f, PlantTo = 0.45f, PlantAt = 126f },
                // 10 Hook & Haul (into Shield): one hooked at range and hauled onto the shield as it comes round
                new LnSays { Body = "h .07 -5 13 24,.16 16 9 27,.24 16 9 27,.44 -9 14 31,.56 -11 14 28,.72 -10 14 28|b .07 0 4,.16 0 -1,.24 0 -1,.4 0 8,.5 24 16,.56 36 14,.72 34 13|g .18 1,.26 0|w .07 34,.16 -18,.24 -16,.42 36,.49 -10,.56 40,.72 36|c .16 9,.24 9,.42 15,.56 9,.72 8"
                        + "|n .16 30,.24 28,.42 -8,.56 28,.72 23|R .16 -13 9 0,.5 -13 9 0,.56 -15 9 0,.72 -15 9 0|L .1 12 -7 5,.16 19 -7 0,.42 13 -8 0,.5 14 -8 5,.56 24 -8 0,.72 24 -8 0|e .09 0,.11 1,.2 1,.26 .5,.42 0",
                    Shield = ".18 17 -7 2 -4 1.15 1,.44 12 -10 2 -14 1.25 0,.5 9 -11 1 -16 1.25 0,.56 37 -4 5 2 1.4 0,.68 35 -4 5 2 1.35 0" },
                // 11 The same on one too heavy to haul (into Shield): the point holds, and hauls the knight to it, in the air behind the lance, feet first, then the shield
                new LnSays { Body = "h .07 -5 13 24,.16 16 9 27,.19 18 7 32,.25 8 6 43,.31 9 6 42,.37 17 8 32,.44 -7 14 32,.56 -11 14 28,.72 -10 14 28|b .07 0 4,.17 0 -1,.25 0 57,.31 0 49,.36 0 0,.4 0 -26,.47 14 -8,.5 24 8,.56 38 14,.72 34 13|g .2 1,.3 1,.36 0|w .07 34,.16 -18,.27 -24,.36 10,.46 30,.5 -12,.56 44,.72 36"
                        + "|p .17 0,.25 58,.31 50,.4 -26,.47 -22,.55 8,.64 0|u .17 0,.24 20,.33 27,.42 22,.5 9,.55 0|c .16 9,.25 0,.33 3,.42 12,.56 13,.72 8|n .16 30,.25 10,.33 16,.42 20,.56 32,.72 23"
                        + "|R .16 -13 9 0,.25 -21 7 2,.31 -14 7 8,.4 17 8 8,.48 20 9 5,.55 -15 9 0,.72 -15 9 0|L .1 12 -7 5,.16 19 -7 0,.25 -24 -6 5,.32 -10 -7 12,.4 21 -7 5,.48 23 -8 3,.55 24 -8 0,.72 24 -8 0|e .09 0,.11 1,.38 1,.46 0",
                    Shield = ".2 17 -7 2 -4 1.15 1,.34 14 -10 3 -10 1.25 0,.44 8 -12 4 -26 1.3 0,.5 6 -12 4 -30 1.3 0,.56 40 -3 6 2 1.5 0,.68 36 -4 5 2 1.35 0" },
            };

            public static readonly LnPlay[] Plays = Make();

            static LnPlay[] Make()
            {
                var all = new LnPlay[says.Length];
                for (int i = 0; i < all.Length; i++)
                    all[i] = Read((LanceMove)(i + 1), says[i]);
                return all;
            }

            public static KtClip[] Clips()
            {
                var all = new KtClip[Plays.Length + 2];
                all[0] = new KtClip(guards[0]);
                all[1] = new KtClip(guards[1]);
                for (int i = 0; i < Plays.Length; i++)
                    all[i + 2] = Plays[i].Clip;
                return all;
            }

            static LnPlay Read(LanceMove m, LnSays say)
            {
                float len = LanceMotion.Of(m).Dur * LanceMotion.Pace(m);
                int a = m >= LanceMove.RunningThrust && m != LanceMove.PoleVault ? 1 : 0, b = m >= LanceMove.RunningThrust && !LanceMotion.Hooks(m) ? 1 : 0;
                var from = Split(guards[a]);
                var to = Split(guards[b]);
                var mid = Split(say.Body);
                var body = new List<string>();
                foreach (char c in Parts)
                {
                    mid.TryGetValue(c, out string keys);
                    body.Add(c + " " + from[c] + (keys == null ? "" : "," + keys) + "," + Num(len) + to[c].Substring(1));
                }
                string said = string.Join("|", body.ToArray());
                var play = new LnPlay();
                Keys(play.Shield, ShieldGuard[a], say.Shield, ShieldGuard[b], len);
                Keys(play.Slide, new[] { 0f }, say.Slide, new[] { 0f }, len);

                // The lance's bearing, said as the arena's, in the turning body's frame; and the point that stays in the floor.
                var clip = new KtClip(said);
                var ways = new List<string>();
                var out1 = new List<float[]>();
                float last = 0f;
                int n = Mathf.CeilToInt(len * 90f);
                for (int i = 0; i <= n; i++)
                {
                    float t = len * i / n, round = clip.At(KtBlade, t, 0f) - clip.At(KtYaw, t, 0f), up = clip.At(KtBlade + 1, t, 0f);
                    if (t >= say.PlantFrom && t <= say.PlantTo)
                    {
                        const float big = 1.04f;  // (a Tank's figure)
                        var v = new float[KtN];
                        for (int k = 0; k < KtN; k++)
                            v[k] = clip.At(k, t, 0f);
                        Vector3 hand = KtTurn(v, new Vector3(v[0], v[1], v[2] - KtHips));
                        hand = new Vector3(hand.x, hand.y, hand.z + KtHips + v[KtUp]) * big;
                        float gone = LanceMotion.Of(m).Fwd * Mathf.Clamp01((t / LanceMotion.Pace(m) - LanceMotion.MoveFrom(m)) / LanceMotion.MoveTime(m));
                        Vector3 d = new Vector3(say.PlantAt - gone, 4f, 0f) - hand, w = KtBack(v, d.normalized);
                        round = Mathf.Atan2(w.y, w.x) * Mathf.Rad2Deg;
                        up = Mathf.Asin(Mathf.Clamp(w.z, -1f, 1f)) * Mathf.Rad2Deg;
                        out1.Add(new[] { t, d.magnitude - LanceMotion.Len });
                    }
                    if (i > 0)
                        round += 360f * Mathf.Round((last - round) / 360f);
                    last = round;
                    ways.Add(Num(t) + " " + Num(round) + " " + Num(up));
                }
                if (out1.Count > 0)
                {
                    play.Slide.Clear();
                    play.Slide.Add(new[] { say.PlantFrom - 0.05f, 0f });
                    play.Slide.AddRange(out1);
                    play.Slide.Add(new[] { say.PlantTo + 0.14f, 0f });
                }
                foreach (string part in body)
                    if (part[0] == 'b')
                        said = said.Replace(part, "b " + string.Join(",", ways.ToArray()));
                play.Clip = new KtClip(said);
                return play;
            }

            static string Num(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);

            static Dictionary<char, string> Split(string s)
            {
                var o = new Dictionary<char, string>();
                foreach (string part in s.Split('|'))
                    o[part[0]] = part.Substring(2);
                return o;
            }

            static void Keys(List<float[]> into, float[] from, string mid, float[] to, float len)
            {
                into.Add(Key(0f, from));
                if (mid.Length > 0)
                    foreach (string k in mid.Split(','))
                    {
                        var n = k.Split(' ');
                        var v = new float[n.Length];
                        for (int i = 0; i < v.Length; i++)
                            v[i] = float.Parse(n[i], CultureInfo.InvariantCulture);
                        into.Add(v);
                    }
                into.Add(Key(len, to));
            }

            static float[] Key(float t, float[] v)
            {
                var k = new float[v.Length + 1];
                k[0] = t;
                v.CopyTo(k, 1);
                return k;
            }

            /// A way in the arena's frame, in that of a figure turned by `v` (KtTurn undone).
            static Vector3 KtBack(float[] v, Vector3 d)
            {
                float c = Mathf.Cos(v[KtPitch] * Mathf.Deg2Rad), s = Mathf.Sin(v[KtPitch] * Mathf.Deg2Rad);
                d = new Vector3(d.x * c - d.z * s, d.y, d.z * c + d.x * s);
                c = Mathf.Cos(v[KtRoll] * Mathf.Deg2Rad); s = Mathf.Sin(v[KtRoll] * Mathf.Deg2Rad);
                d = new Vector3(d.x, d.y * c - d.z * s, d.z * c + d.y * s);
                c = Mathf.Cos(v[KtYaw] * Mathf.Deg2Rad); s = Mathf.Sin(v[KtYaw] * Mathf.Deg2Rad);
                return new Vector3(d.x * c + d.y * s, d.y * c - d.x * s, d.z);
            }

            public static float At(List<float[]> ks, float t, int i)
            {
                if (t <= ks[0][0])
                    return ks[0][i];
                for (int k = 1; k < ks.Count; k++)
                    if (t < ks[k][0])
                        return Mathf.Lerp(ks[k - 1][i], ks[k][i], KtSoft((t - ks[k - 1][0]) / (ks[k][0] - ks[k - 1][0])));
                return ks[ks.Count - 1][i];
            }
        }

        static KmSet LnSet() => new KmSet(LnMoves.Clips())
            { Shield = "HeaterShield", OneHand = true, Grip = -19f, Free = true, Guards = 2, Slip = 2f, Wide = 58f, Light = new Rgba(0.72f, 0.92f, 1f), Deep = new Rgba(0.2f, 0.45f, 0.85f), Rare = new Rgba(1f, 0.74f, 0.36f) };

        /// KmMoveOf of the Lance.
        void KmLance(Player p, ref KmMove o)
        {
            o.Clip = o.Guard = p.LanceRush ? 1 : 0;
            var fx = LanceFxOf(p.Id);
            if (fx == null || p.Parrying)
                return;
            var m = LanceMoveOf(fx);
            o.Clip = 1 + (int)m;
            o.T = fx.T * LanceMotion.Pace(m); o.By = fx; o.Into = 0.07f;
            o.Rare = m >= LanceMove.RunningThrust && !LanceMotion.Hooks(m);
        }

        /// How far (degrees) the figure is turned from where its owner aims now: a move goes on the way it was begun.
        float LanceSteer(Player p)
        {
            var fx = p.Weapon.Id == WeaponId.Lance && !p.Parrying ? LanceFxOf(p.Id) : null;
            return fx == null ? 0f : LnTurnTo(p.Aim * Mathf.Rad2Deg, LanceAim(fx, p, LanceMotion.Of(LanceMoveOf(fx)).Dur) * Mathf.Rad2Deg);
        }

        /// Over their heads on the Pole Vault, or hauled in by its own hook: drawn solid, though nothing hits it.
        bool LanceVaults(Player p) => p.Weapon.Id == WeaponId.Lance && LanceFxOf(p.Id) is Effect fx && (LanceMoveOf(fx) == LanceMove.PoleVault || LanceFlies(fx));

        /// The short way round from `a` to `b` (degrees).
        static float LnTurnTo(float a, float b) => Mathf.Repeat(b - a + 180f, 360f) - 180f;

        /// Where a knight's shield is drawn: on its way from where the last move had it.
        sealed class LnHeld
        {
            public readonly float[] Now = new float[7], From = new float[7];  // (the shield's six, and the lance's slide)
            public object By;
            public int Clip = -1;
            public float At = -9f;
        }
        readonly Dictionary<int, LnHeld> lnHeld = new Dictionary<int, LnHeld>();

        /// The lance and shield in the hands of a figure, as its clip has them.
        void LanceHold(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!lnHeld.TryGetValue(key, out var h))
                lnHeld[key] = h = new LnHeld();
            var k = KmOf(p);
            var v = k.K.Now;
            var m = KmMoveOf(p);
            float now = KtClock;
            if (h.Clip < 0)
                h.At = -9f;
            else if (h.Clip != m.Clip || m.Clip >= 2 && !ReferenceEquals(h.By, m.By))
            {
                h.Now.CopyTo(h.From, 0);
                h.At = now;
            }
            h.Clip = m.Clip; h.By = m.By;
            float into = KtSoft((now - h.At) / (m.Clip < 2 ? 0.2f : 0.07f));
            for (int i = 0; i < 7; i++)
            {
                float to = m.Clip < 2 ? (i < 6 ? LnMoves.ShieldGuard[m.Clip][i] : 0f) : i < 6 ? LnMoves.At(LnMoves.Plays[m.Clip - 2].Shield, m.T, i + 1) : LanceSlide(p, m, LnMoves.Plays[m.Clip - 2]);
                h.Now[i] = h.From[i] + (to - h.From[i]) * into;
            }
            if (!WpPose(p.Disp, 1f, "Lance", p))
                return;
            bool cut = v[KtCut] > 0.3f;
            float turn = v[KtYaw] - k.Steer + 0.8f * v[KtTwist] * (1f - 0.3f * h.Now[5]), back = h.Now[5], a = turn * Mathf.Deg2Rad, lean = v[KtLean] * Mathf.Deg2Rad, bx = -11f + 17f * Mathf.Sin(lean), arc = Mathf.Sin(MathX.Pi * back);
            Vector3 at = Vector3.Lerp(new Vector3(h.Now[0], h.Now[1], h.Now[2]), new Vector3(bx * Mathf.Cos(a), bx * Mathf.Sin(a), 14f - v[KtCrouch] * 0.8f), back) + new Vector3(Mathf.Cos(a) * 2f, -16f * arc, 12f * arc);
            float face = Mathf.Lerp(h.Now[3], turn - 180f, back) * Mathf.Deg2Rad, steer = k.Steer * Mathf.Deg2Rad;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X), go = V2.FromAngle(p.Aim + steer), across = new V2(-go.Y, go.X), hR = p.Disp + dir * 14f + side * 6f;
            wpHot = p.LanceRush ? LnEmber.WithAlpha(cut ? 1f : 0.35f) : LnGlow.WithAlpha(cut ? 1f : 0.25f);
            WpAdd("Lance", hR + dir * h.Now[6], dir);
            wpHot = default(Rgba);
            WpAdd("LancePennant", hR + dir * h.Now[6], dir, 1f, 1f, false, 1f);
            V2 hL = p.Disp + go * at.x + across * at.y, way = V2.FromAngle(p.Aim + steer + face);
            wpZ = at.z; wpSlope = Mathf.Tan(lean) * back;
            WpAdd("HeaterShield", hL, way, 0.9f + 0.1f * h.Now[4]);
            wpZ = 0f; wpSlope = 0f;
            WpArm(1, hR, dir);
            wpZ = at.z;
            WpArm(-1, hL, way.Orthogonal());
            wpZ = 0f;
            WpDone();
        }

        /// How far the lance is out through the hands: a hook as far as it was thrown.
        float LanceSlide(Player p, KmMove m, LnPlay play) => m.By is Effect f && LanceFlies(f) ? LnFlySlide(p, f) : m.By is Effect fx && fx.Kind == FxKind.LanceHook
            ? LanceMotion.HookSlide(fx.T, (fx.Pos2 - fx.Pos).Length) : LnMoves.At(play.Slide, m.T, 1);
    }
}
