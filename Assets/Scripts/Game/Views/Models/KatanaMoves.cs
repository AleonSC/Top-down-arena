using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arena
{
    /// The Katana's moves in the 3D view, where the whole body does the cut and the blade goes up, down and round it instead of flat
    /// (Docs/KatanaMoves3D.md; the rules: Core/Katana.cs). The small cuts are quick draws: the blade lives in its scabbard and the first of
    /// them, and the dash, are drawn from it, one-handed. The big ones take both hands and the weight of the body.
    /// A move is a few poses in time (KtMoves, one line a step: channel, then "time values" after each other), run through smoothly (KtClip), each step
    /// starting from where the last left you. The body takes it in BmHero and HeroLean, the sword in DrawKatanaIdle; the stroke behind the blade
    /// (KtTrails) is its real path through the air, in ink.
    public partial class ArenaApp
    {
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
            TmBlade = 24,        // B: the way the left hand's sabre points (the Twin Blades: TwinMoves.cs)
            TmCut = 26,          // E: how much light that one leaves
            KtN = 27;
        const string KtNames = "hhhbbglllyprucnwsRRRLLLeBBE";
        const float KtHips = 20f;     // the body turns round this height
        const float KtLong = 42f;     // the blade
        const float KtIn = 0.045f, KtOut = 0.3f;  // s: from the last step's pose into this one's; back to the guard

        internal sealed class KtClip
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

            /// What goes on in it from `a` to `b`, as a clip of its own.
            public KtClip Part(float a, float b)
            {
                var c = new KtClip("") { End = b - a };
                for (int k = 0; k < KtN; k++)
                {
                    if (T[k] == null)
                        continue;
                    List<float> t = c.T[k] = new List<float> { 0f }, v = c.V[k] = new List<float> { At(k, a, 0f) };
                    for (int i = 0; i < T[k].Count; i++)
                        if (T[k][i] > a + 0.004f && T[k][i] < b - 0.004f)
                        {
                            t.Add(T[k][i] - a);
                            v.Add(V[k][i]);
                        }
                    t.Add(b - a);
                    v.Add(At(k, b, 0f));
                }
                return c;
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

            /// The same for a move with no pose at 0: from `was` on to its first pose, without a stop there; what it says nothing of goes to `rest`.
            public float From(int k, float t, float rest, float was)
            {
                var ts = T[k];
                if (ts == null)
                    return was + (rest - was) * KtSoft(t / 0.14f);
                var vs = V[k];
                if (t >= ts[0] && (t >= ts[ts.Count - 1] || ts.Count > 1 && t >= ts[1]) || ts[0] < 0.005f)
                    return At(k, t, rest);
                float d0 = (vs[0] - was) / ts[0], d1 = ts.Count > 1 ? (vs[1] - vs[0]) / (ts[1] - ts[0]) : 0f, d2 = ts.Count > 2 ? (vs[2] - vs[1]) / (ts[2] - ts[1]) : 0f, mid = Slope(d0, d1);
                return t < ts[0] ? Ease(was, vs[0], 0f, mid, ts[0], t / ts[0]) : Ease(vs[0], vs[1], mid, Slope(d1, d2), ts[1] - ts[0], (t - ts[0]) / (ts[1] - ts[0]));
            }

            static float Ease(float from, float to, float a, float b, float h, float u)
            {
                float u2 = u * u, u3 = u2 * u;
                return (2f * u3 - 3f * u2 + 1f) * from + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * to + (u3 - u2) * h * b;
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

        sealed class KtBody
        {
            public readonly float[] From = new float[KtN], Now = new float[KtN], Was = new float[KtN];
            public WeaponId Weapon;     // whose moves (a menu's figure changes weapons)
            public int Step, Count = -1;
            public float At, Clock = -99f, Aim;
            public V2 Disp;
            public byte Fang;     // the Twin Blades: Player.FangOut as last seen (TwinMoves.cs)
            public bool Stepped;  // it is in (or just out of) a step
            public readonly List<KtPath> Path = new List<KtPath>(), Path2 = new List<KtPath>();  // (2: a left hand's sabre, TwinMoves.cs)
            public float Rate = 1f;     // how fast the move plays (GreatswordMoves.cs)
            public float Began;         // the game's own clock as it started
            public V2 Scrape; public float ScrapeT = -9f;  // where and when the Greatsword's point was last on the floor
            public float Legs = 0.45f;  // s into a step its feet are the move's own
            public float Knees;         // how far out its knees point, crossed under it (radians)
            public float LegsOn = 1f, Loose;  // how far they are; how much of its walk's sway its body keeps (SummonerMoves.cs)
            public bool Heads;          // its head has moves of its own (TmBlade: round, up)
            public bool Walks;          // less of them the faster it walks (KnightMoves.cs)
            public float Stand;         // how far a cast has its feet (KnightCasts.cs)
            public readonly float[] Over = new float[KtN]; public float Off;  // a Ninja's cast laid on Now, and how far its hands are off the sword for it (NinjaKatana.cs)
            public BmBone Head = BmBone.Root;  // its head as last drawn, in the figure's units (what sits on it: MsOniForm)
        }
        readonly Dictionary<int, KtBody> ktBodies = new Dictionary<int, KtBody>();

        /// The moves' clock: the effects' (UpdateJuice), in a run and in a preview that plays a game; a lone figure in a menu goes by the wall's.
        float KtClock => PwLone ? Time.unscaledTime : juiceClock;

        /// `p`'s with the weapon in hand, a new one if it has none (each menu preview's figure has its own: pwSalt).
        KtBody KtBodyFor(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!ktBodies.TryGetValue(key, out var b) || b.Weapon != p.Weapon.Id)
                ktBodies[key] = b = new KtBody { Weapon = p.Weapon.Id };
            return b;
        }

        /// Moving this way: the 3D view (a menu's preview too), the Katana in hand.
        bool KtHas(Player p) => In3D && fxOn && p != null && p.Weapon != null && !ExkOn(p) && (p.Weapon.Id == WeaponId.Katana || TmHas(p) || GfHas(p)) && !p.Downed;

        bool KtOn(Player p) => KtHas(p) && WpReady;

        /// Its pose this frame (the body, then the sword, ask); null: drawn as from above (KatanaLook.cs).
        KtBody KtOf(Player p)
        {
            KcOff(p, true);  // (what a Knight casts, laid over it: KnightCasts.cs)
            NjOff(p, true);  // (and a Ninja with the Katana: NinjaKatana.cs)
            return NjLay(p, KcLay(p, KtPose(p)));
        }

        KtBody KtPose(Player p) => DtGunner(p) ? DtGunnerPose(p) : DzOn(p) ? DzOf(p).K : CvOn(p) ? CvOf(p).K : MdcOn(p) ? MdcOf(p).K : FkOn(p) ? FkOf(p).K : CwOn(p) ? CwOf(p).K : RrOn(p) ? RrOf(p).K : PmPouring(p) ? PmOf(p).K : TgOn(p) ? TgOf(p).K : DqOn(p) ? DqOf(p).K : OaOn(p) ? OaOf(p).K : NjOn(p) ? NjOf(p).K : BearOn(p) ? BearBodyOf(p).K : SmOn(p) ? SmBodyOf(p).K : KnOn(p) ? KnOf(p) : KmSetOf(p) != null ? (KmOn(p) ? KmOf(p).K : null) : HmHas(p) ? (WpReady ? HmBodyOf(p).K : null) : GfHas(p) ? (GfOn(p) ? GfOf(p) : null) : !KtOn(p) ? null : ktBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) && b.Weapon == p.Weapon.Id && b.Clock == KtClock ? b : KtTick(p);

        /// UpdateJuice, before anything is drawn (a dash's ghosts move `Disp` about as they draw).
        void KtTickAll()
        {
            foreach (var p in game.Players.Values)
            {
                KcOff(p);
                NjOff(p);
            }
            foreach (var p in game.Players.Values)
                if (NjHas(p))
                    NjTick(p);  // (NinjaMoves.cs)
                else if (GfHas(p))
                    GfTick(p);  // (GreatswordMoves.cs: from above too)
                else if (KtHas(p))
                    KtTick(p);
                else if (KnHas(p))
                    KnTick(p);  // (KnuckleMoves.cs)
                else if (BearHas(p))
                    BearTick(p);  // (BearMoves.cs)
                else if (SmHas(p))
                    SmTick(p);  // (SummonerMoves.cs)
                else if (KmOn(p))
                    KmOf(p);  // (KnightMoves.cs)
                else if (HmHas(p))
                    HmTick(p);  // (HemoMoves.cs)
                else if (CmHas(p) && WpReady)
                    CmTick(p);  // (SpellMoves.cs)
            GfCarry();  // who's on a Greatsword's blade
            BfCarry();  // ...and in a Blood Brawler's claws (BloodBoxer3D.cs)
            OaCarry();  // ...and between Out of Ammo's rifles (AmmoMoves.cs)
            OhCarry();  // ...and on the arteries of a Vein Tithe (OpenHeartMoves.cs)
            SgCarry();  // ...and in a Mag Dump's grip (SmgMoves.cs)
        }

        KtBody KtTick(Player p)
        {
            if (TmHas(p))
                return TmTick(p);
            var b = KtBodyFor(p);
            float now = KtClock;
            if (b.Count < 0 || now - b.Clock > 0.2f || now < b.Clock)
            {
                b.Stepped = false; b.Step = p.KatanaStep; b.Count = p.KatanaCount;
                b.Clock = now; b.Aim = p.Aim; b.Disp = p.Disp; b.At = now - 9f;
                b.Path.Clear();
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
            }
            b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            while (b.Path.Count > 0 && now - b.Path[0].T > KtLife)
                b.Path.RemoveAt(0);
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

        /// Where its feet stand in the guard (WalkMotion.cs).
        static void KtStand(out V2 right, out V2 left)
        {
            var c = KtClipOf(0);
            right = new V2(c.At(KtFootR, 0f, 0f), c.At(KtFootR + 1, 0f, 0f)); left = new V2(c.At(KtFootL, 0f, 0f), c.At(KtFootL + 1, 0f, 0f));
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

        /// A bone of the figure as the whole body's turn carries it (KtBodyLean), for what is drawn after it.
        static BmBone KtCarried(float[] v, BmBone b)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return new BmBone { O = KtTurn(v, b.O - hips) + hips + new Vector3(0f, 0f, v[KtUp]), X = KtTurn(v, b.X), Y = KtTurn(v, b.Y), Z = KtTurn(v, b.Z) };
        }

        static Vector3 KtUnturn(float[] v, Vector3 d) =>
            new Vector3(Vector3.Dot(d, KtTurn(v, Vector3.right)), Vector3.Dot(d, KtTurn(v, Vector3.up)), Vector3.Dot(d, KtTurn(v, Vector3.forward)));

        /// The figure's frame in the arena: ahead, and to its right, as the poses have it (V2.Axes gives the left).
        static void KtAxes(float aim, out V2 dir, out V2 right)
        {
            V2.Axes(aim, out dir, out V2 left);
            right = -left;
        }

        /// A place in the figure's frame, in the arena (z up).
        static Vector3 KtAt(float[] v, V2 at, float aim, float u, Vector3 p)
        {
            KtAxes(aim, out V2 dir, out V2 side);
            return KtAt(v, at, dir, side, u, p);
        }

        static Vector3 KtAt(float[] v, V2 at, V2 dir, V2 side, float u, Vector3 p)
        {
            Vector3 d = KtTurn(v, p - new Vector3(0f, 0f, KtHips));
            float z = (d.z + KtHips + v[KtUp]) * u;
            return new Vector3(at.X + (dir.X * d.x + side.X * d.y) * u, at.Y + (dir.Y * d.x + side.Y * d.y) * u, 0.5f * (z + Mathf.Sqrt(z * z + 60f)));  // (never under the floor)
        }

        /// HeroLean: the whole figure (and again its sword) turned, tipped and lifted by the move. False: not one of these.
        bool KtBodyLean(Player p)
        {
            var b = KtOf(p);
            if (b == null || !(b.Stepped && KtClock - b.At < 0.3f) && DodgeK(p, out _, out _))
                return false;  // (a Dodge has its own move)
            KtAxes(p.Aim, out V2 dir, out V2 side);
            KtLeanBy(b.Now, dir, side, p.Def.BodyR / 18f * MsHeroU);
            return true;
        }

        void KtLeanBy(float[] v, V2 dir, V2 side, float u)
        {
            Vector3 up = KtTurn(v, Vector3.forward);
            Vector3 z = KtArena(up, dir, side);
            M3Lean(KtArena(KtTurn(v, new Vector3(dir.X, side.X, 0f)), dir, side), KtArena(KtTurn(v, new Vector3(dir.Y, side.Y, 0f)), dir, side), z,
                new Vector3(0f, 0f, (KtHips + v[KtUp]) * u) - z * (KtHips * u));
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
            KtAxes(p.Aim, out V2 dir, out V2 side);
            float off = b.Off;
            Vector3 hand = KtV(v, KtHand), held = hand - KtV(b.Over, KtHand), x = KtWay(v[KtBlade] - b.Over[KtBlade], v[KtBlade + 1] - b.Over[KtBlade + 1]);
            if (off > 0f)  // (a cast has the hands: it waits in its scabbard)
            {
                var g = KtClipOf(0);
                var belt = KtBelt(v);
                Vector3 to = belt.At(new Vector3(g.At(KtHand, 0f, 0f), g.At(KtHand + 1, 0f, 0f), g.At(KtHand + 2, 0f, 0f))), way = belt.Way(KtWay(g.At(KtBlade, 0f, 0f), g.At(KtBlade + 1, 0f, 0f)));
                held = Vector3.Lerp(held, to, off);
                x = Vector3.Lerp(x, way, off);
                x = x.sqrMagnitude < 0.01f ? way : x.normalized;
            }
            Vector3 o = held - x * 4.5f, left = Vector3.Lerp(KtV(v, KtLeft), hand - x * 7f, v[KtGrip]);
            // its edge the way it cuts; at rest, down
            var was = b.Was;
            float t = KtClock;
            KtShown(b, t - 0.012f, was);
            for (int i = KtYaw; i < KtUp; i++)
                was[i] += b.Over[i];
            Vector3 cut = (1f - off) * KtUnturn(v, KtTurn(v, held + x * KtLong) - KtTurn(was, KtV(was, KtHand) + KtWay(was[KtBlade], was[KtBlade + 1]) * KtLong));
            Vector3 edge = Vector3.Lerp(new Vector3(0f, 0f, -1f), cut.normalized, Mathf.Clamp01(cut.magnitude / 5f));
            Vector3 y = Vector3.Cross(Vector3.forward, x).normalized, z = Vector3.Cross(x, y);
            float roll = Mathf.Atan2(-Vector3.Dot(edge, z), -Vector3.Dot(edge, y));
            float lit = Mathf.Clamp01(v[KtCut]);
            wpHot = lit > 0.4f ? col.Mix(Rgba.White, 0.35f).WithAlpha(1f) : default(Rgba);
            KtPart("KatanaBlade", o + x * 12.5f, x, roll, KtLong / 100f, u, dir, side);
            wpHot = default(Rgba);
            KtPart("Katana", o, x, roll, 1f, u, dir, side);
            KtArm(1, hand, Vector3.Lerp(x, NjUp, off).normalized, u, dir, side);
            KtArm(-1, left, Vector3.Lerp(v[KtGrip] > 0.5f ? x : Vector3.Lerp(new Vector3(-0.93f, -0.15f, -0.33f), x, v[KtGrip]).normalized, NjUp, off).normalized, u, dir, side);
            ktSaya = p.Id;
            WpDone();
            return true;
        }
        int ktSaya = -1;  // whose scabbard goes with the parts waiting (WpFlush)

        void KtPart(string part, Vector3 at, Vector3 x, float roll, float sx, float u, V2 dir, V2 side, float size = 1f, float alpha = 1f)
        {
            var g = WpFind(part, wpP.Kit);
            if (g != null)
                wpItems.Add(new WpItem { G = g, At = KtArena(new Vector3(at.x, at.y, at.z - MsHeldZ), dir, side) * u, X = KtArena(x, dir, side), Roll = roll, Px = u * size, Sx = sx, A = alpha, Tint = Rgba.White, Hot = wpHot });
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
            if (b.Off > 0f)  // (a cast: it goes with the belt)
            {
                var belt = KtBelt(b.Now);
                m = Vector3.Lerp(m, belt.At(m), b.Off);
                d = Vector3.Lerp(d, belt.Way(d), b.Off).normalized;
            }
            Rgba lacquer = new Rgba(0.1f, 0.1f, 0.15f), gold = new Rgba(0.84f, 0.65f, 0.32f);
            msGloss = 0.9f;
            MsLimb(m, m + d * (KtLong - 2f), 2.1f, 1.5f, lacquer, 8);
            MsLimb(m - d * 0.6f, m + d * 1.6f, 2.5f, 2.5f, gold, 8);
            MsLimb(m + d * (KtLong - 5f), m + d * (KtLong - 1.4f), 1.9f, 1.6f, gold, 8);
            MsLimb(m + d * 8f, m + d * 11f, 2.5f, 2.4f, p.Def.Color.Darkened(0.2f), 8);  // (its cord, in the role's colour)
            msGloss = 0.25f;
        }

        // --- The ink behind the blade -------------------------------------------------------------------------------------------

        const float KtLife = 0.192f;  // how long a stroke lasts
        static readonly Rgba KtInkCol = new Rgba(0.035f, 0.04f, 0.075f);

        /// Every swordsman's trails: `glow`: the additive pass (what shines), else the world's (what covers).
        void KtTrails(bool glow)
        {
            if (!Ef3D)
                return;
            PmDraw(glow);  // (the Twin Pistols': PistolMoves.cs)
            TgDraw(glow);  // (the Twin Rifle's: TwinRifleMoves.cs)
            RrDraw(glow);  // (the Riot Repeater's: RiotMoves.cs)
            FkDraw(glow);  // (the Flak Cannon's: FlakMoves.cs)
            DtDraw(glow);  // (the Deployable Turret's: DeployTurret3D.cs)
            CwDraw(glow);  // (the Calling weapons': CallingMoves.cs)
            DqDraw(glow);  // (the Double Barrel's: DoubleBarrelMoves.cs)
            LbDraw(glow);  // (the Lightbringer's shafts, column and sunburst: LightbringerFxLook.cs)
            VgDraw(glow);  // (the Vowguard's thrown shield, lance, halo and wall: VowguardFxLook.cs)
            LnDraw(glow);  // (the Lance's moves: LanceFxLook.cs)
            RpDraw(glow);  // (the Rapier's: RapierMoves.cs)
            NodDraw(glow);  // (the Nodachi's wake and what its moves throw up: NodachiFxLook.cs)
            NunDraw(glow);  // (the Nunchaku's wakes, wheels and what its moves throw up: NunchakuFxLook.cs)
            TtDraw(glow);  // (the Twin Tessen's wakes, paper, silks and petals: TwinTessenFxLook.cs)
            BoDraw(glow);  // (the Bo Staff's wake and what its moves throw up: BoStaffFxLook.cs)
            TnDraw(glow);  // (the Treant Rod's: TreantRodMoves.cs)
            FumaDraw(glow);  // (the Fuma Shuriken's wake, wire and what its moves throw up: FumaMoves.cs)
            ZpDraw(glow);  // (Living Bolt's ball lightning: BallLightning.cs)
            ThdDraw(glow);  // (Lightning Rod's thundercloud: Thunderhead.cs)
            CrpDraw(glow);  // (Sacrificial Ritual's: CrimsonReaper.cs)
            BglDraw(glow);  // (the Blood Golem's: BloodGolemMoves.cs)
            RwDraw(glow);  // (the Blood Widow's: BloodWidowLook.cs)
            BshDraw3D(glow);  // (the Blood Shell's: BloodShellFxLook.cs)
            HcDraw(glow);  // (Aeroaegis's storm and the shots it sends back: AeroaegisFxLook.cs)
            IaDraw(glow);  // (Ice Armor's: IceArmorLook.cs)
            OaDraw(glow);  // (Out of Ammo's: AmmoMoves.cs)
            SrDraw(glow);  // (the Shuriken's: StarMoves.cs)
            TbDraw(glow);  // (the Thug's: ThugMoves.cs)
            ScDraw(glow);  // (the Scattergun's: ScatterMoves.cs)
            NmDraw(glow);  // (the Grenade Launcher's: NadeMoves.cs)
            DzDraw(glow);  // (the Tank Soldier's Bulldoze: BulldozeMoves.cs)
            CvDraw(glow);  // (the Tank Soldier's Deployable Cover: RampartMoves.cs)
            MdcDraw(glow);  // (the Healer Soldier's four: HealerSoldierMoves.cs)
            CfDraw(glow);  // (the ability cards anyone can find: CardPlainMoves.cs)
            DsDraw(glow);  // (the DPS Soldier's four: DpsSoldierFx.cs, StrikeFx.cs)
            BpDraw(glow);  // (the Tank Soldier's Barrier: BarrierPlates.cs)
            IlDraw(glow);  // (the Tank Soldier's Roar: IronLion.cs)
            BkDraw(glow);  // (the Bulwark Barrier's: BulwarkMoves.cs)
            HbDraw(glow);  // (the Halberd's: HalberdMoves.cs)
            CnDraw(glow);  // (the Censer's: CenserMoves.cs)
            WgDraw(glow);  // (Wind Clash's: WindClashLook.cs)
            HkDraw(glow);  // (the Warhammer's: HammerMoves.cs)
            QlDraw(glow);  // (the Quarterstaff's: StaffMoves.cs)
            EmDraw(glow);  // (the Embolus Spears': EmbolusLook.cs)
            ShDraw(glow);  // (the Storm Hammer's: StormFxLook.cs)
            SerpentDraw(glow);  // (the Ofuda's Paper Serpent and Torii Gates: SerpentMoves.cs)
            ExkDraw(glow);  // (Excalibur's: ExcaliburMoves.cs)
            KsFx(glow);  // (the Kusarigama's: KusariMoves.cs)
            BearDraw(glow);  // (the Bear Totem's: BearMoves.cs)
            KnDraw(glow);  // (the Arc Knuckles': KnuckleMoves.cs)
            SmDraw(glow);  // (the Summoner's: SummonerMoves.cs)
            HmDraw(glow);  // (the Hemomancer's hands: HemoMoves.cs)
            BlDraw(glow);  // (the Blood Lash's: BloodLashFxLook.cs)
            OhDraw(glow);  // (the Vein Tithe's heart: OpenHeartMoves.cs)
            CmDraw(glow);  // (an Elementalist's hands: SpellMoves.cs)
            GuDraw(glow);  // (the Guard's smash and bat: GuardLook.cs)
            foreach (var p in game.Players.Values)
            {
                var b = BearHas(p) || KmOn(p) ? null : KtOf(p);  // (KmTrails: KnightMoves.cs)
                if (b != null && (b.Path.Count > 1 || b.Path2.Count > 1))
                {
                    EfBegin(p.Disp);
                    if (GfHas(p))
                        GfTrails(b, glow);
                    else if (TmHas(p))
                        TmTrails(b, glow);
                    else
                        KtInk(b, glow);
                    EfEnd();
                }
            }
        }

        static Rgba KtLight(bool rose) => rose ? Game.KatanaRose : Game.KatanaSteel;

        /// How much of a point of the path is left: bright at the blade, gone at the tail.
        float KtLeft01(KtPath q) => q.E * Mathf.Clamp01(1f - (KtClock - q.T) / KtLife);

        const int KtHairs = 9;

        /// Ink: a loaded brush: solid at the blade, its hairs parting as it dries, a line of the move's light along its edge.
        void KtInk(KtBody b, bool glow)
        {
            const float from = 0.48f;  // (a stroke of its outer half: what's under it still shows)
            for (int i = 1; i < b.Path.Count; i++)
            {
                KtPath p = b.Path[i - 1], q = b.Path[i];
                float a = KtLeft01(p), c = KtLeft01(q);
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
    }
}
