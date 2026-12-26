using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arena
{
    /// The Katana's moves in the 3D view, where the whole body does the cut and the blade goes up, down and round it instead of flat
    /// (Docs/KatanaMoves3D.md; the rules: Core/Katana.cs). The small cuts are quick draws: the blade lives in its scabbard and the first of
    /// them, and the dash, are drawn from it, one-handed. The big ones take both hands and the weight of the body.
    /// A move is a few poses in time (KtMoves, one line a step: channel, then "time values" after each other), run through smoothly (KtClip), each step
    /// starting from where the last left you. The body takes it in BmHero and HeroLean, the sword in DrawKatanaIdle; the light behind the blade
    /// (KtTrails) is its real path through the air: 0 moonlight, 1 ink, 2 petals (F1, World, "Katana trail").
    public partial class ArenaApp
    {
        static int katanaTrail = -1;

        internal static int KatanaTrail
        {
            get => katanaTrail >= 0 ? katanaTrail : katanaTrail = Mathf.Clamp(PlayerPrefs.GetInt("katana_trail", 0), 0, 2);
            set { katanaTrail = value; PlayerPrefs.SetInt("katana_trail", value); PlayerPrefs.Save(); }
        }

        static readonly string[] KatanaTrailNames = { "moonlight", "ink", "petals" };

        // --- The channels of a pose --------------------------------------------------------------------------------------------
        // In the figure's frame, its units: x ahead, y to its right, z up. Degrees.

        const int KtHand = 0,    // h: the right hand
            KtBlade = 3,         // b: the way the blade points: round (0 ahead, 90 to its right), up
            KtGrip = 5,          // g: the left hand is on the grip too
            KtLeft = 6,          // l: where the left hand is otherwise
            KtYaw = 9,           // y: the whole body turned (to its right)
            KtPitch = 10,        // p: tipped forward
            KtRoll = 11,         // r: tipped to its right
            KtUp = 12,           // u: off the floor
            KtCrouch = 13,       // c: the hips down
            KtLean = 14,         // n: the chest forward
            KtTwist = 15,        // w: the chest and hips turned to its right
            KtSide = 16,         // s: the chest leaning to its right
            KtFootR = 17,        // R: its right foot (x, y, up)
            KtFootL = 20,        // L: its left
            KtCut = 23,          // e: how much light the blade leaves
            KtN = 24;
        const string KtNames = "hhhbbglllyprucnwsRRRLLLe";
        const float KtHips = 20f;     // the body turns round this height
        const float KtLong = 42f;     // the blade
        const float KtIn = 0.045f, KtOut = 0.3f;  // s: from the last step's pose into this one's; back to the guard

        sealed class KtClip
        {
            public readonly List<float>[] T = new List<float>[KtN], V = new List<float>[KtN];
            public float End;

            public KtClip(string s)
            {
                foreach (var part in s.Split('|'))
                {
                    string q = part.Trim();
                    if (q.Length == 0)
                        continue;
                    int at = KtNames.IndexOf(q[0]), wide = KtNames.LastIndexOf(q[0]) - at + 1;
                    foreach (var key in q.Substring(1).Split(','))
                    {
                        var n = key.Trim().Split(' ');
                        float t = float.Parse(n[0], CultureInfo.InvariantCulture);
                        End = Mathf.Max(End, t);
                        for (int i = 0; i < wide; i++)
                        {
                            if (T[at + i] == null)
                            {
                                T[at + i] = new List<float>();
                                V[at + i] = new List<float>();
                            }
                            T[at + i].Add(t);
                            V[at + i].Add(i + 1 < n.Length ? float.Parse(n[i + 1], CultureInfo.InvariantCulture) : 0f);
                        }
                    }
                }
            }

            /// Channel `k` at `t`: through its poses without swinging past any of them.
            public float At(int k, float t, float rest)
            {
                var ts = T[k];
                if (ts == null)
                    return rest;
                var vs = V[k];
                int n = ts.Count;
                if (t <= ts[0])
                    return vs[0];
                if (t >= ts[n - 1])
                    return vs[n - 1];
                int i = 0;
                while (t >= ts[i + 1])
                    i++;
                float h = ts[i + 1] - ts[i], u = (t - ts[i]) / h, d = (vs[i + 1] - vs[i]) / h;
                float a = i > 0 ? Slope((vs[i] - vs[i - 1]) / (ts[i] - ts[i - 1]), d) : 0f, b = i + 2 < n ? Slope(d, (vs[i + 2] - vs[i + 1]) / (ts[i + 2] - ts[i + 1])) : 0f;
                float u2 = u * u, u3 = u2 * u;
                return (2f * u3 - 3f * u2 + 1f) * vs[i] + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * vs[i + 1] + (u3 - u2) * h * b;
            }

            static float Slope(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);
        }

        // --- The moves ---------------------------------------------------------------------------------------------------------

        /// The guard, then each move by its Game.KatanaStep: the five quick slashes, Engetsu, the Momentum Burst, the dash. A quick slash is over in
        /// 0.11 s; the rest of its line is the blade going home, seen when nothing follows it.
        static readonly string[] KtMoves =
        {
            "h 0 11 -9 20.5|b 0 -171 -19|l 0 5 -9.5 19|c 0 3.5|n 0 16|w 0 -20|R 0 8 5|L 0 -8 -6",
            // 1: out of the scabbard, across them to its right
            "h 0 11 -9 20.5,.015 14 -9 21,.045 24 0 25,.075 19 14 28,.11 13 17 31,.2 12 18 32,.28 18 2 27,.34 16 -8 23,.4 11 -9 20.5"
                + "|b 0 -171 -19,.015 -150 -12,.055 20 2,.085 85 18,.11 100 28,.2 104 30,.28 20 32,.34 -140 8,.4 -171 -19|l 0 5 -9.5 19,.06 -6 -12 19,.2 -7 -13 19,.32 5 -9.5 19"
                + "|c 0 3.5,.03 5.5,.11 5,.2 4,.4 3.5|n 0 16,.04 26,.11 22,.4 16|w 0 -26,.02 -34,.07 22,.11 28,.2 28,.32 -10,.4 -20|s .02 -6,.07 6,.2 3,.4 0"
                + "|R 0 8 5,.04 13 5,.2 13 5,.4 8 5|L 0 -8 -6,.04 -11 -6,.2 -11 -6,.4 -8 -6|e .01 0,.02 1,.08 1,.11 0",
            // 2: down off that shoulder to its low left
            "h 0 12 17 34,.02 13 15 37,.05 24 3 26,.08 18 -9 17,.11 13 -12 16,.2 12 -12 17,.32 11 -9 20.5|b 0 100 34,.02 92 48,.05 22 10,.08 -66 -26,.11 -90 -32,.2 -98 -28,.32 -171 -19"
                + "|l 0 -6 -13 19,.3 5 -9.5 19|c .02 3,.08 6.5,.2 5,.32 3.5|n .02 10,.08 30,.2 24,.32 16|w 0 28,.02 32,.08 -26,.2 -28,.32 -20|s .02 8,.08 -7,.32 0"
                + "|R 0 13 5,.32 8 5|L 0 -11 -6,.32 -8 -6|e .01 0,.025 1,.08 1,.11 0",
            // 3: flat, back across at the waist
            "h 0 13 -12 18,.02 12 -13 21,.05 25 0 24,.08 17 15 24,.11 12 19 24,.2 11 19 25,.28 17 2 26,.33 16 -8 23,.38 11 -9 20.5"
                + "|b 0 -96 -16,.02 -110 -2,.05 -8 0,.08 80 0,.11 106 0,.2 110 4,.28 20 28,.33 -140 8,.38 -171 -19|l 0 -2 -14 21,.2 -7 -13 19,.3 5 -9.5 19"
                + "|c .02 6,.08 8,.2 6,.38 3.5|n .02 22,.08 26,.2 22,.38 16|w 0 -28,.02 -36,.08 28,.2 30,.31 -10,.38 -20|R 0 13 6,.38 8 5|L 0 -12 -7,.38 -8 -6|e .01 0,.025 1,.08 1,.11 0",
            // 4: from the floor, up through them to its high left
            "h 0 12 18 19,.02 11 17 16,.05 24 3 26,.08 16 -8 37,.11 12 -10 40,.2 11 -10 39,.32 11 -9 20.5|b 0 104 -20,.02 106 -36,.05 18 6,.08 -62 46,.11 -84 58,.2 -88 56,.32 -171 -19"
                + "|l 0 -7 -13 19,.3 5 -9.5 19|c .02 7.5,.08 1.5,.2 2,.32 3.5|n .02 28,.08 2,.2 4,.32 16|w 0 32,.02 34,.08 -24,.2 -26,.32 -20|s .02 10,.08 -8,.32 0"
                + "|R 0 13 6,.32 8 5|L 0 -12 -7,.32 -8 -6|e .01 0,.025 1,.08 1,.11 0",
            // 5: both hands, straight down the middle: the beat to parry on
            "h 0 10 -8 41,.025 4 0 48,.055 21 1 37,.085 24 0 21,.11 21 -2 16,.24 20 -3 16,.33 15 -9 21,.42 11 -9 20.5|b 0 -64 66,.025 -6 114,.055 0 36,.085 0 -26,.11 -6 -36,.24 -10 -36,.34 -130 -18,.42 -171 -19"
                + "|g 0 0,.02 1,.24 1,.32 0|l 0 5 -9.5 19|u 0 0,.03 3.5,.08 0|c .03 0,.09 8.5,.24 7,.42 3.5|n .025 -12,.09 36,.24 30,.42 16|w 0 -14,.04 0,.24 -4,.42 -20"
                + "|R 0 12 5,.07 16 5,.24 16 5,.42 8 5|L 0 -10 -6,.07 -13 -6,.24 -13 -6,.42 -8 -6|e .02 0,.032 1,.09 1,.125 0",
            // Engetsu: a step, and round with it, level, the blade at the end of both arms
            "h 0 6 -11 17,.05 20 -4 23,.1 24 4 26,.21 24 3 28,.32 10 8 40,.42 8 9 42,.52 17 -4 27,.62 11 -9 20.5|b 0 -114 -28,.05 -36 -2,.1 24 2,.21 24 4,.32 60 56,.42 56 62,.52 -90 14,.62 -171 -19|g 0 1,.46 1,.54 0"
                + "|y .02 0,.07 75,.18 295,.26 360|c 0 7,.06 8,.2 6,.32 1,.62 3.5|n .06 18,.2 12,.32 -4,.62 16|w .05 -10,.2 8,.32 20,.42 20,.62 -20|s .08 -8,.2 -6,.32 0|R .05 13 9,.4 13 9,.62 8 5|L .05 -12 -9,.4 -12 -9,.62 -8 -6"
                + "|l 0 5 -9.5 19|e .03 0,.05 1,.21 1,.27 0",
            // the Momentum Burst: over the head, off the floor, and into it
            "h 0 12 7 38,.07 3 1 50,.115 -1 0 54,.15 15 0 46,.18 22 0 18,.32 22 0 18,.42 17 -8 25,.5 11 -9 20.5|b 0 40 60,.07 8 112,.115 0 142,.15 0 74,.18 0 -40,.32 0 -40,.42 -112 -10,.5 -171 -19|g 0 1,.33 1,.41 0"
                + "|u 0 0,.06 1,.12 8,.15 7,.18 0|c 0 3,.05 6,.11 -1,.18 11.5,.32 11,.5 3.5|n 0 0,.115 -26,.18 50,.32 44,.5 16|w 0 14,.07 0,.32 0,.5 -20|R 0 12 8 0,.06 11 8 0,.12 6 6 7,.18 15 7 0,.32 15 7 0,.5 8 5 0"
                + "|L 0 -11 -8 0,.06 -11 -8 0,.12 -9 -5 5,.18 -14 -7 0,.32 -14 -7 0,.5 -8 -6 0|l 0 5 -9.5 19|e .11 0,.13 1,.18 1,.23 0",
            // the dash: drawn through them and past, the arm flung wide; then home
            "h 0 11 -9 20.5,.02 14 -9 21,.05 24 1 24,.08 17 18 25,.13 7 23 25,.25 6 23 23,.32 18 2 27,.38 16 -8 23,.46 11 -9 20.5"
                + "|b 0 -171 -19,.02 -150 -12,.075 55 6,.13 116 10,.25 124 2,.32 20 32,.38 -140 8,.43 -171 -19|l 0 5 -9.5 19,.08 -7 -12 18,.25 -8 -13 19,.36 5 -9.5 19"
                + "|c 0 4,.03 8,.1 8.5,.25 6,.46 3.5|n 0 18,.03 34,.1 36,.25 22,.46 16|w 0 -26,.03 -40,.09 32,.25 38,.36 -10,.46 -20|s .03 -6,.1 8,.25 4,.46 0"
                + "|R 0 8 5,.04 15 5,.25 13 5,.46 8 5|L 0 -8 -6,.04 -14 -6,.25 -12 -6,.46 -8 -6|e .02 0,.035 1,.1 1,.15 0",
        };
        static readonly KtClip[] ktClips = new KtClip[KtMoves.Length];
        static readonly float[] KtReach = { 100f, 100f, 100f, 100f, 100f, 130f, 0f, 0f };  // px: how far each step's cut goes (its light reaches it)

        static KtClip KtClipOf(int i) => ktClips[i] ?? (ktClips[i] = new KtClip(KtMoves[i]));  // 0 the guard, 1 + Game.KatanaStep a move

        // --- A player's pose now ----------------------------------------------------------------------------------------------

        struct KtPath { public Vector3 In, Tip, Far; public float T, E; public bool Rose; }
        struct KtPetal { public Vector3 At, V; public float T, Life, Size, Spin; public bool Rose; }

        sealed class KtBody
        {
            public readonly float[] From = new float[KtN], Now = new float[KtN], Was = new float[KtN];
            public int Step, Count = -1;
            public float At, Clock = -99f, Aim;
            public V2 Disp;
            public bool Stepped;  // it is in (or just out of) a step
            public readonly List<KtPath> Path = new List<KtPath>();
            public readonly List<KtPetal> Petals = new List<KtPetal>();
        }
        readonly Dictionary<int, KtBody> ktBodies = new Dictionary<int, KtBody>();

        /// Moving this way: the 3D view, the Katana in hand.
        bool KtHas(Player p) => In3D && fxOn && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.Katana && !p.Downed;

        bool KtOn(Player p) => KtHas(p) && WpReady && pwSalt == 0;

        /// Its pose this frame (the body, then the sword, ask); null: drawn as from above (KatanaLook.cs).
        KtBody KtOf(Player p) => !KtOn(p) ? null : ktBodies.TryGetValue(p.Id, out var b) ? b : KtTick(p);

        /// UpdateJuice, before anything is drawn (a dash's ghosts move `Disp` about as they draw).
        void KtTickAll()
        {
            foreach (var p in game.Players.Values)
                if (KtHas(p))
                    KtTick(p);
        }

        KtBody KtTick(Player p)
        {
            if (!ktBodies.TryGetValue(p.Id, out var b))
                ktBodies[p.Id] = b = new KtBody();
            float now = juiceClock;
            if (b.Count < 0 || now - b.Clock > 0.2f || now < b.Clock)
            {
                b.Stepped = false; b.Step = p.KatanaStep; b.Count = p.KatanaCount;
                b.Clock = now; b.Aim = p.Aim; b.Disp = p.Disp; b.At = now - 9f;
                b.Path.Clear(); b.Petals.Clear();
                KtGuard(b, now, b.Now);
            }
            if (p.KatanaCount != b.Count)
            {
                System.Array.Copy(b.Now, b.From, KtN);
                b.At = Mathf.Max(b.Clock, now - 0.02f);
                b.Stepped = true;
                b.Step = p.KatanaStep; b.Count = p.KatanaCount;
                var c = KtClipOf(1 + b.Step);
                foreach (int k in KtRound)
                    b.From[k] -= 360f * Mathf.Round((b.From[k] - (c.T[k] == null ? 0f : c.V[k][0])) / 360f);
            }

            // From the last frame to this one in small steps, for the blade's path through the air
            float dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f), u = p.Def.BodyR / 18f * MsHeroU;
            int n = b.Stepped && now - b.At < 0.5f ? Mathf.Clamp(Mathf.CeilToInt(dt / 0.0021f), 1, 20) : 1;
            float turn = MathX.WrapPi(p.Aim - b.Aim), reach = b.Stepped ? KtReach[b.Step] : 0f;
            for (int i = 1; i <= n; i++)
            {
                float f = (float)i / n, t = now - dt * (1f - f);
                KtShown(b, t, b.Now);
                float e = b.Now[KtCut];
                if (e <= 0.01f && (b.Path.Count == 0 || b.Path[b.Path.Count - 1].E <= 0f))
                    continue;
                V2 at = b.Disp + (p.Disp - b.Disp) * f;
                float aim = b.Aim + turn * f;
                Vector3 hand = KtV(b.Now, KtHand), way = KtWay(b.Now[KtBlade], b.Now[KtBlade + 1]);
                b.Path.Add(new KtPath
                {
                    In = KtAt(b.Now, at, aim, u, hand + way * 14f), Tip = KtAt(b.Now, at, aim, u, hand + way * (8f + KtLong)), T = t, E = Mathf.Max(0f, e), Rose = b.Step == Game.KatanaMoon || b.Step == Game.KatanaBurstStep,
                    Far = KtAt(b.Now, at, aim, u, hand + way * (reach > 0f ? Mathf.Max(8f + KtLong, reach / u - 16f) : 8f + KtLong + 7f)),
                });
                if (KatanaTrail == 2 && e > 0.5f && b.Petals.Count < 90 && b.Path.Count % 3 == 0)
                    KtShed(b, t);
            }
            b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            while (b.Path.Count > 0 && now - b.Path[0].T > KtLife)
                b.Path.RemoveAt(0);
            for (int i = b.Petals.Count - 1; i >= 0; i--)
            {
                var q = b.Petals[i];
                if (now - q.T > q.Life)
                {
                    b.Petals.RemoveAt(i);
                    continue;
                }
                float s = Mathf.Exp(-dt * 5f);
                q.V = new Vector3(q.V.x * s, q.V.y * s, q.V.z * s - 26f * dt);
                q.At += q.V * dt;
                q.At.z = Mathf.Max(1.2f, q.At.z);
                b.Petals[i] = q;
            }
            return b;
        }
        static readonly int[] KtRound = { KtYaw, KtPitch, KtRoll };

        /// The guard: breathing.
        void KtGuard(KtBody b, float t, float[] v)
        {
            var c = KtClipOf(0);
            for (int k = 0; k < KtN; k++)
                v[k] = c.At(k, 0f, 0f);
            float breath = Mathf.Sin(t * 2.6f);
            v[KtHand + 2] += 0.35f * breath; v[KtCrouch] += 0.35f * breath; v[KtLeft + 2] += 0.35f * breath;
        }

        /// The pose at `t`: the step's, out of the last one and back into the guard.
        void KtShown(KtBody b, float t, float[] v)
        {
            KtGuard(b, t, v);
            float s = t - b.At;
            if (b.Stepped)
            {
                var c = KtClipOf(1 + b.Step);
                float back = KtSoft((s - c.End) / KtOut);
                if (back < 1f)
                    for (int k = 0; k < KtN; k++)
                    {
                        float at = c.At(k, s, v[k]), rest = v[k];
                        if (k == KtYaw || k == KtPitch || k == KtRoll)
                            rest += 360f * Mathf.Round((at - rest) / 360f);
                        v[k] = at + (rest - at) * back;
                    }
            }
            float into = KtSoft(s / KtIn);
            if (into < 1f)
                for (int k = 0; k < KtN; k++)
                    v[k] = b.From[k] + (v[k] - b.From[k]) * into;
        }

        static float KtSoft(float u)
        {
            u = Mathf.Clamp01(u);
            return u * u * (3f - 2f * u);
        }

        static Vector3 KtV(float[] v, int k) => new Vector3(v[k], v[k + 1], v[k + 2]);

        static Vector3 KtWay(float round, float up)
        {
            round *= Mathf.Deg2Rad; up *= Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(up) * Mathf.Cos(round), Mathf.Cos(up) * Mathf.Sin(round), Mathf.Sin(up));
        }

        /// A way in the figure's frame, turned with its whole body.
        static Vector3 KtTurn(float[] v, Vector3 d)
        {
            float c = Mathf.Cos(v[KtYaw] * Mathf.Deg2Rad), s = Mathf.Sin(v[KtYaw] * Mathf.Deg2Rad);
            d = new Vector3(d.x * c - d.y * s, d.x * s + d.y * c, d.z);
            c = Mathf.Cos(v[KtRoll] * Mathf.Deg2Rad); s = Mathf.Sin(v[KtRoll] * Mathf.Deg2Rad);
            d = new Vector3(d.x, d.y * c + d.z * s, d.z * c - d.y * s);
            c = Mathf.Cos(v[KtPitch] * Mathf.Deg2Rad); s = Mathf.Sin(v[KtPitch] * Mathf.Deg2Rad);
            return new Vector3(d.x * c + d.z * s, d.y, d.z * c - d.x * s);
        }

        static Vector3 KtUnturn(float[] v, Vector3 d) =>
            new Vector3(Vector3.Dot(d, KtTurn(v, Vector3.right)), Vector3.Dot(d, KtTurn(v, Vector3.up)), Vector3.Dot(d, KtTurn(v, Vector3.forward)));

        /// A place in the figure's frame, in the arena (z up).
        static Vector3 KtAt(float[] v, V2 at, float aim, float u, Vector3 p)
        {
            V2.Axes(aim, out V2 dir, out V2 side);
            Vector3 d = KtTurn(v, p - new Vector3(0f, 0f, KtHips));
            float z = (d.z + KtHips + v[KtUp]) * u;
            return new Vector3(at.X + (dir.X * d.x + side.X * d.y) * u, at.Y + (dir.Y * d.x + side.Y * d.y) * u, 0.5f * (z + Mathf.Sqrt(z * z + 60f)));  // (never under the floor)
        }

        /// HeroLean: the whole figure (and again its sword) turned, tipped and lifted by the move. False: not one of these.
        bool KtBodyLean(Player p)
        {
            var b = KtOf(p);
            if (b == null || !(b.Stepped && juiceClock - b.At < 0.3f) && DodgeK(p, out _, out _))
                return false;  // (a Dodge has its own move)
            var v = b.Now;
            float u = p.Def.BodyR / 18f * MsHeroU;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            Vector3 up = KtTurn(v, Vector3.forward);
            Vector3 z = KtArena(up, dir, side);
            M3Lean(KtArena(KtTurn(v, new Vector3(dir.X, side.X, 0f)), dir, side), KtArena(KtTurn(v, new Vector3(dir.Y, side.Y, 0f)), dir, side), z,
                new Vector3(0f, 0f, (KtHips + v[KtUp]) * u) - z * (KtHips * u));
            return true;
        }

        static Vector3 KtArena(Vector3 d, V2 dir, V2 side) => new Vector3(dir.X * d.x + side.X * d.y, dir.Y * d.x + side.Y * d.y, d.z);

        /// The sword and both arms, to WpFlush. False: drawn as from above.
        bool KtSword(Player p, Rgba col)
        {
            var b = KtOf(p);
            if (b == null || !WpPose(p.Disp, 1f, "Katana", p))
                return false;
            var v = b.Now;
            float u = p.Def.BodyR / 18f * MsHeroU;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            Vector3 hand = KtV(v, KtHand), x = KtWay(v[KtBlade], v[KtBlade + 1]), o = hand - x * 4.5f, left = Vector3.Lerp(KtV(v, KtLeft), hand - x * 7f, v[KtGrip]);
            // its edge the way it cuts; at rest, down
            var was = b.Was;
            float t = juiceClock;
            KtShown(b, t - 0.012f, was);
            Vector3 cut = KtUnturn(v, KtTurn(v, hand + x * KtLong) - KtTurn(was, KtV(was, KtHand) + KtWay(was[KtBlade], was[KtBlade + 1]) * KtLong));
            Vector3 edge = Vector3.Lerp(new Vector3(0f, 0f, -1f), cut.normalized, Mathf.Clamp01(cut.magnitude / 5f));
            Vector3 y = Vector3.Cross(Vector3.forward, x).normalized, z = Vector3.Cross(x, y);
            float roll = Mathf.Atan2(-Vector3.Dot(edge, z), -Vector3.Dot(edge, y));
            float lit = Mathf.Clamp01(v[KtCut]);
            wpHot = lit > 0.4f ? col.Mix(Rgba.White, 0.35f).WithAlpha(1f) : default(Rgba);
            KtPart("KatanaBlade", o + x * 12.5f, x, roll, KtLong / 100f, u, dir, side);
            wpHot = default(Rgba);
            KtPart("Katana", o, x, roll, 1f, u, dir, side);
            KtArm(1, hand, x, u, dir, side);
            KtArm(-1, left, v[KtGrip] > 0.5f ? x : Vector3.Lerp(new Vector3(-0.93f, -0.15f, -0.33f), x, v[KtGrip]).normalized, u, dir, side);
            ktSaya = p.Id;
            WpDone();
            return true;
        }
        int ktSaya = -1;  // whose scabbard goes with the parts waiting (WpFlush)

        void KtPart(string part, Vector3 at, Vector3 x, float roll, float sx, float u, V2 dir, V2 side)
        {
            var g = WpFind(part, wpP.Kit);
            if (g != null)
                wpItems.Add(new WpItem { G = g, At = KtArena(new Vector3(at.x, at.y, at.z - MsHeldZ), dir, side) * u, X = KtArena(x, dir, side), Roll = roll, Px = u, Sx = sx, A = 1f, Tint = Rgba.White, Hot = wpHot });
        }

        void KtArm(int s, Vector3 at, Vector3 x, float u, V2 dir, V2 side) =>
            wpItems.Add(new WpItem { Arm = s, At = KtArena(new Vector3(at.x, at.y, at.z - MsHeldZ), dir, side) * u, X = KtArena(x, dir, side), A = 1f, Px = 1f, Sx = 1f, Tint = Rgba.White });

        /// WpFlush, among the figure's parts: the scabbard through its belt, lacquer with a gold mouth and tip.
        void KtScabbard(Player p)
        {
            if (ktSaya != p.Id)
                return;
            ktSaya = -1;
            var b = KtOf(p);
            if (b == null)
                return;
                        // held out to meet the blade while the hand is at it, down with the hips and turned with them once it's away
            float away = KtSoft((KtV(b.Now, KtHand) - new Vector3(11f, -9f, 20.5f)).magnitude / 14f) * b.Now[KtGrip], w = b.Now[KtTwist] * 0.4f * Mathf.Deg2Rad;
            Vector3 d = Vector3.Lerp(new Vector3(-0.93f, -0.15f, -0.33f), new Vector3(-0.8f * Mathf.Cos(w), -0.3f - 0.4f * Mathf.Sin(w), -0.42f), away).normalized;
            Vector3 m = Vector3.Lerp(new Vector3(6f, -9.5f, 19f), new Vector3(3f, -9f, 19f - b.Now[KtCrouch] * 0.6f), away);
            Rgba lacquer = new Rgba(0.1f, 0.1f, 0.15f), gold = new Rgba(0.84f, 0.65f, 0.32f);
            msGloss = 0.9f;
            MsLimb(m, m + d * (KtLong - 2f), 2.1f, 1.5f, lacquer, 8);
            MsLimb(m - d * 0.6f, m + d * 1.6f, 2.5f, 2.5f, gold, 8);
            MsLimb(m + d * (KtLong - 5f), m + d * (KtLong - 1.4f), 1.9f, 1.6f, gold, 8);
            MsLimb(m + d * 8f, m + d * 11f, 2.5f, 2.4f, p.Def.Color.Darkened(0.2f), 8);  // (its cord, in the role's colour)
            msGloss = 0.25f;
        }

        // --- The light behind the blade -------------------------------------------------------------------------------------------

        const float KtLife = 0.24f;
        static readonly Rgba KtInkCol = new Rgba(0.035f, 0.04f, 0.075f);

        void KtShed(KtBody b, float t)
        {
            int n = b.Path.Count;
            if (n < 3)
                return;
            var q = b.Path[n - 1];
            Vector3 v = (q.Tip - b.Path[n - 3].Tip) / Mathf.Max(0.002f, q.T - b.Path[n - 3].T);
            float r = Hash01(n * 1.7f + t * 91f), r2 = Hash01(n * 3.1f + t * 57f), r3 = Hash01(n * 5.3f + t * 23f);
            if (v.magnitude > 900f)
                v = v.normalized * 900f;
            b.Petals.Add(new KtPetal
            {
                At = Vector3.Lerp(q.In, q.Tip, 0.35f + 0.75f * r), V = v * (0.12f + 0.22f * r2) + new Vector3((r - 0.5f) * 60f, (r2 - 0.5f) * 60f, 20f + 50f * r3),
                T = t, Life = 0.5f + 0.5f * r3, Size = 2.9f + 2f * r2, Spin = r * 6f, Rose = q.Rose,
            });
        }

        /// Every swordsman's trails: `glow`: the additive pass (what shines), else the world's (what covers).
        void KtTrails(bool glow)
        {
            if (!Ef3D)
                return;
            foreach (var p in game.Players.Values)
            {
                var b = KtOf(p);
                if (b != null && b.Path.Count + b.Petals.Count > 1)
                {
                    EfBegin(p.Disp);
                    if (KatanaTrail == 1)
                        KtInk(b, glow);
                    else
                        KtMoon(b, glow, KatanaTrail == 2 ? 0.55f : 1f);
                    if (!glow)
                        KtPetals(b);
                    EfEnd();
                }
            }
        }

        static Rgba KtLight(bool rose) => rose ? Game.KatanaRose : Game.KatanaSteel;

        /// How much of a point of the path is left: bright at the blade, gone at the tail.
        float KtLeft01(KtPath q, float life) => q.E * Mathf.Clamp01(1f - (juiceClock - q.T) / life);

        /// Moonlight: a clear film the blade leaves, brightest at its point, and beyond it a thin wind out to where the cut reaches.
        void KtMoon(KtBody b, bool glow, float much)
        {
            for (int i = 1; i < b.Path.Count; i++)
            {
                KtPath p = b.Path[i - 1], q = b.Path[i];
                float a = KtLeft01(p, KtLife), c = KtLeft01(q, KtLife);
                if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f)
                    continue;
                Rgba col = KtLight(q.Rose), hot = col.Mix(Rgba.White, 0.6f);
                Vector3 pi = Vector3.Lerp(p.Tip, p.In, 0.1f + 0.9f * a), qi = Vector3.Lerp(q.Tip, q.In, 0.1f + 0.9f * c);  // (thinner as it goes)
                Vector3 pm = Vector3.Lerp(pi, p.Tip, 0.76f), qm = Vector3.Lerp(qi, q.Tip, 0.76f);
                KtSlice(p, q);
                Vector3 P0 = EfCam(pi), Q0 = EfCam(qi), P1 = EfCam(pm), Q1 = EfCam(qm), P2 = EfCam(p.Tip), Q2 = EfCam(q.Tip);
                if (!glow)
                {
                    float k = 0.36f * much;
                    EfQuadCam(P0, Q0, Q1, P1, EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(k * c)), EfInk(col.WithAlpha(k * a)));
                    EfQuadCam(P1, Q1, Q2, P2, EfInk(col.WithAlpha(k * a)), EfInk(col.WithAlpha(k * c)), EfInk(hot.WithAlpha(0.95f * much * c)), EfInk(hot.WithAlpha(0.95f * much * a)));
                    continue;
                }
                float g = 0.55f * much;
                EfQuadCam(P1, Q1, Q2, P2, EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)), EfInk(Rgba.White.WithAlpha(g * c * c)), EfInk(Rgba.White.WithAlpha(g * a * a)));
                Vector3 P3 = EfCam(p.Far), Q3 = EfCam(q.Far);
                EfQuadCam(P2, Q2, Q3, P3, EfInk(col.WithAlpha(0.18f * much * a * a)), EfInk(col.WithAlpha(0.18f * much * c * c)), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)));
                Vector3 P4 = Vector3.Lerp(P2, P3, 0.93f), Q4 = Vector3.Lerp(Q2, Q3, 0.93f);  // (the wind's edge: how far it cuts)
                if ((q.Far - q.Tip).magnitude > 12f)
                    EfQuadCam(P4, Q4, Q3, P3, EfInk(hot.WithAlpha(0.6f * much * a * a)), EfInk(hot.WithAlpha(0.6f * much * c * c)), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)));
            }
        }

        const int KtHairs = 9;

        /// Ink: a loaded brush: solid at the blade, its hairs parting as it dries, a line of the move's light along its edge.
        void KtInk(KtBody b, bool glow)
        {
            const float life = KtLife * 0.8f, from = 0.48f;  // (a stroke of its outer half: what's under it still shows)
            for (int i = 1; i < b.Path.Count; i++)
            {
                KtPath p = b.Path[i - 1], q = b.Path[i];
                float a = KtLeft01(p, life), c = KtLeft01(q, life);
                if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f)
                    continue;
                Rgba col = KtLight(q.Rose);
                bool wide = (q.Far - q.Tip).magnitude > 12f;
                Vector3 pf = wide ? Vector3.Lerp(p.Tip, p.Far, 0.3f) : p.Far, qf = wide ? Vector3.Lerp(q.Tip, q.Far, 0.3f) : q.Far;
                KtSlice(p, q);
                if (!glow)
                {
                    for (int k = 0; k < KtHairs; k++)
                    {
                        float dry = Hash01(k * 7.31f + (q.Rose ? 3.3f : 0f)) * 0.45f + 0.5f * (1f - (float)k / KtHairs), pa = Mathf.Clamp01((a - dry) * 5f), qa = Mathf.Clamp01((c - dry) * 5f);
                        if (pa + qa < 0.02f)
                            continue;
                        float u0 = from + (1f - from) * k / KtHairs, u1 = from + (1f - from) * (k + 1.06f) / KtHairs;
                        EfQuadCam(EfCam(Vector3.Lerp(p.In, pf, u0)), EfCam(Vector3.Lerp(q.In, qf, u0)), EfCam(Vector3.Lerp(q.In, qf, u1)), EfCam(Vector3.Lerp(p.In, pf, u1)),
                            EfInk(KtInkCol.WithAlpha(0.94f * pa)), EfInk(KtInkCol.WithAlpha(0.94f * qa)), EfInk(KtInkCol.WithAlpha(0.94f * qa)), EfInk(KtInkCol.WithAlpha(0.94f * pa)));
                    }
                    Vector3 p1 = Vector3.Lerp(p.In, pf, 0.93f), q1 = Vector3.Lerp(q.In, qf, 0.93f);
                    Rgba rim = col.Mix(Rgba.White, 0.5f);
                    EfQuadCam(EfCam(p1), EfCam(q1), EfCam(qf), EfCam(pf), EfInk(rim.WithAlpha(a)), EfInk(rim.WithAlpha(c)), EfInk(rim.WithAlpha(c)), EfInk(rim.WithAlpha(a)));
                    continue;
                }
                Vector3 g0 = Vector3.Lerp(p.In, pf, 0.86f), g1 = Vector3.Lerp(q.In, qf, 0.86f), h0 = Vector3.Lerp(p.In, pf, 1.05f), h1 = Vector3.Lerp(q.In, qf, 1.05f);
                EfQuadCam(EfCam(g0), EfCam(g1), EfCam(h1), EfCam(h0), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0.5f * c)), EfInk(col.WithAlpha(0.5f * a)));
            }
        }

        void KtSlice(KtPath p, KtPath q)
        {
            Vector3 m = (p.Tip + q.Tip + p.In + q.In) * 0.25f;
            EfSliceAt(new V2(m.x, m.y));
        }

        /// The petals it sheds: frost for the quick cuts, cherry for the big ones, turning over as they fall.
        void KtPetals(KtBody b)
        {
            foreach (var q in b.Petals)
            {
                float age = juiceClock - q.T, a = Mathf.Clamp01((q.Life - age) / 0.2f), s = q.Spin + age * (6f + q.Spin);
                Rgba col = KtLight(q.Rose).Mix(Rgba.White, 0.1f + 0.4f * Mathf.Abs(Mathf.Sin(s)));
                Vector3 x = new Vector3(Mathf.Cos(s), Mathf.Sin(s * 0.7f), 0.5f * Mathf.Sin(s)).normalized * q.Size, y = Vector3.Cross(x.normalized, new Vector3(Mathf.Sin(s * 1.3f), 0.4f, 0.8f)).normalized * (q.Size * 0.7f);
                EfSliceAt(new V2(q.At.x, q.At.y));
                Color ink = EfInk(col.WithAlpha(a)), tip = EfInk(col.Mix(Rgba.White, 0.5f).WithAlpha(a));
                Vector3 l = EfCam(q.At - x), r = EfCam(q.At + x * 0.62f);  // (its stem, and the notch between its two lobes)
                for (int m = -1; m <= 1; m += 2)
                {
                    Vector3 wide = EfCam(q.At + x * 0.2f + y * m), lobe = EfCam(q.At + x + y * (0.55f * m));
                    EfTriCam(l, wide, lobe, ink, tip, tip);
                    EfTriCam(l, lobe, r, ink, tip, tip);
                }
            }
        }
    }
}
