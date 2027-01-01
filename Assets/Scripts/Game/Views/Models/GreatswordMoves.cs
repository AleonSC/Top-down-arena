using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Greatsword's whole-body moves (Core/GreatswordChain.cs, GreatswordSkewer.cs): poses in time like the Katana's (KatanaMoves.cs, whose
    /// clips, body and arms these use), one clip a Game.GreatMove, played at the player's own rate.
    ///   - The sword is GfSize times its model's size, and its point drags: it leaves a groove in the floor, hot where it was fast (GfFloor).
    ///   - Its wake (GfTrails) is steel, gold for the Crater and the throw.
    ///   - Who's skewered rides on the blade that is drawn (GfCarry), then flies off it. One too heavy for that has it stuck in them: GreatswordWrench.cs.
    /// From above (GfHas without In3D) the same poses are drawn flat: GreatswordLook.cs.
    public partial class ArenaApp
    {
        const float GfSize = 1.4f, GfLong = 130f, GfLife = 0.2f, GfGroove = 1.1f;
        static readonly string[] GfMoves =
        {
            // the guard: the blade dragging on the floor behind its right
            "h 0 2 14 18|b 0 152 -7|g 0 1|c 0 4|n 0 18|w 0 26|s 0 5|R 0 -8 9|L 0 10 -7",
            // 1 Heave: hauled off the floor and across, the body thrown after it
            "h 0 2 14 18,.09 -2 16 18,.15 18 14 21,.19 22 2 25,.24 12 -12 32,.33 0 -14 40,.42 -4 -10 44|b 0 152 -7,.09 158 -7,.15 80 -6,.19 0 2,.24 -84 14,.33 -140 34,.42 -165 48|g 0 1"
              + "|c 0 4,.09 9,.19 7,.3 1,.42 2|n 0 18,.09 34,.19 24,.3 0,.42 -6|w 0 26,.09 44,.19 -6,.26 -42,.42 -46|s 0 5,.09 14,.24 -14,.42 -8|y .08 0,.26 -26,.42 -30"
              + "|R 0 -8 9,.12 -8 9 4,.22 14 8 0,.42 14 8|L 0 10 -7,.2 -4 -9,.42 -6 -9|e .1 0,.13 1,.25 1,.31 0",
            // 2 Topple: its own weight takes it over the head and down the other side
            "h 0 -4 -10 44,.07 -4 6 52,.12 8 12 48,.17 23 2 27,.21 16 -10 17,.33 8 -13 17|b 0 -165 48,.07 -215 74,.12 -290 52,.17 -358 6,.21 -430 -8,.33 -462 -8|g 0 1"
              + "|c 0 2,.08 -2,.18 11,.33 9|n 0 -6,.08 -22,.18 38,.33 34|w 0 -46,.08 24,.18 -14,.23 -38,.33 -44|s 0 -8,.1 12,.21 -14,.33 -12|y 0 -30,.1 0,.22 -34,.33 -36|u 0 0,.09 4,.17 0"
              + "|R 0 14 8,.33 13 9|L 0 -6 -9,.1 -2 -8 6,.18 -13 -9 0,.33 -13 -9|e .1 0,.13 1,.215 1,.27 0",
            // 3 Rebound: bitten into the floor, it kicks back the way it came
            "h 0 8 -13 17,.04 8 -14 16,.09 22 -2 24,.13 18 14 32,.19 4 17 41,.27 -2 14 46|b 0 -462 -8,.04 -466 -9,.09 -360 4,.13 -268 22,.19 -222 44,.27 -206 60|g 0 1"
              + "|c 0 9,.05 11,.12 4,.27 0|n 0 34,.05 38,.12 12,.27 -10|w 0 -44,.05 -50,.12 30,.27 44|s 0 -12,.12 12,.27 10|y 0 -36,.05 -40,.14 24,.27 32|R 0 13 9,.12 -2 10 5,.2 -10 10|L 0 -13 -9,.1 6 -9 4,.17 13 -8|e .045 0,.06 1,.15 1,.2 0",
            // 4 Mill: two chops crossing, over one shoulder and then the other
            "h 0 -2 14 46,.06 6 11 50,.12 23 1 27,.16 14 -12 16,.22 -2 -17 27,.28 0 -9 50,.34 23 0 28,.38 15 14 17,.46 3 17 17|b 0 154 60,.06 90 70,.12 2 6,.16 -74 -8,.22 -158 6,.28 -170 74,.31 -110 62,.34 -4 8,.38 70 -8,.46 118 -7|g 0 1"
              + "|c 0 0,.06 -2,.13 10,.22 5,.28 -2,.35 10,.46 8|n 0 -10,.06 -16,.13 36,.22 14,.28 -16,.35 36,.46 28|w 0 44,.12 -10,.17 -40,.27 -34,.34 10,.39 38,.46 42|s 0 10,.15 -14,.26 -6,.37 14,.46 10"
              + "|y 0 32,.14 -20,.24 -34,.36 24,.46 30|R 0 -10 10,.08 2 9 7,.14 14 9,.46 -4 9|L 0 13 -8,.14 -10 -9,.28 0 -9 7,.35 14 -9,.46 14 -9|e .08 0,.095 1,.165 1,.21 0,.29 0,.31 1,.385 1,.42 0",
            // 5 Whirl: three turns, faster and faster, hanging off the end of it
            "h 0 3 17 17,.08 8 20 20,.2 13 19 23,.5 13 19 27,.6 8 20 18|b 0 118 -7,.08 96 -4,.2 78 1,.36 76 6,.5 80 2,.6 112 -7|g 0 1|y 0 30,.08 0,.2 -330,.34 -700,.48 -1050,.6 -1080"
              + "|c 0 8,.12 3,.3 1,.5 4,.6 10|n 0 28,.12 4,.3 -10,.5 0,.6 30|w 0 42,.1 10,.5 10,.6 40|s 0 10,.12 -14,.5 -18,.6 10|r .08 0,.18 -14,.28 13,.39 -12,.5 0|p .08 0,.23 9,.34 -9,.44 7,.54 0|u .1 0,.25 4,.45 4,.52 0"
              + "|R 0 -4 9,.1 2 5,.5 2 5,.6 -8 9|L 0 14 -9,.14 -8 -14 6,.48 -8 -15 7,.6 11 -8|e .05 0,.08 1,.5 1,.56 0",
            // 6 Skyrip: up off the floor through them, and it takes the body with it
            "h 0 8 20 18,.06 2 16 16,.12 22 7 18,.16 22 2 38,.21 8 3 52,.32 0 5 54|b 0 112 -7,.06 138 -8,.12 18 -8,.16 4 40,.21 0 96,.32 0 128|g 0 1|c 0 10,.08 12,.17 -2,.32 -2|n 0 30,.08 40,.16 6,.24 -26,.32 -24|w 0 40,.08 40,.16 0,.32 6"
              + "|u .11 0,.2 24,.32 36|y 0 0,.08 14,.18 0|p .1 0,.32 -14|R 0 -8 9,.15 8 7 0,.2 7 6 9,.32 -6 6 6|L 0 11 -8,.14 4 -7 0,.22 -8 -6 1,.32 -12 -6 6|e .08 0,.1 1,.215 1,.28 0",
            // 7 Cartwheel: over in the air, the sword a wheel
            "h 0 0 5 54,.1 10 4 52,.2 22 1 38,.3 20 2 40,.4 4 4 54|b 0 0 128,.1 0 100,.2 0 40,.3 0 40,.4 0 112|g 0 1|p 0 -14,.08 0,.2 150,.32 340,.4 352|u 0 36,.15 50,.28 50,.4 42|c 0 -2,.2 4,.4 0|n 0 -24,.12 10,.24 34,.4 -16|w 0 6,.4 4"
              + "|R 0 -6 6 6,.15 6 6 15,.3 5 6 14,.4 7 7 9|L 0 -12 -6 6,.15 4 -6 16,.3 0 -6 12,.4 -8 -7 6|e .07 0,.1 1,.32 1,.38 0",
            // 8 Crater: all of it, into the floor; then wrenched out
            "h 0 4 4 54,.05 4 3 56,.09 22 1 40,.12 25 0 17,.42 24 0 16,.52 20 2 15,.58 22 3 16,.7 12 12 24,.9 2 14 18|b 0 0 112,.05 0 118,.09 0 30,.12 0 -9,.42 0 -9,.52 3 -8,.58 0 -9,.68 60 14,.78 120 6,.9 152 -7|g 0 1"
              + "|u 0 42,.05 42,.12 0|p 0 -8,.12 0|c 0 0,.06 -2,.13 14,.4 13,.5 10,.58 13,.7 5,.9 4|n 0 -16,.05 -26,.12 52,.4 46,.5 20,.58 44,.68 -6,.9 18|w 0 4,.12 0,.6 0,.75 34,.9 26|s .6 0,.9 5"
              + "|R 0 7 7 9,.12 15 10 0,.6 15 10,.8 -8 9|L 0 -8 -7 6,.12 -14 -11 0,.6 -14 -11,.8 10 -7|e .055 0,.07 1,.13 1,.2 0",
            // 9 Skewer and Hurl: through them, up overhead, round once and away
            "h 0 2 14 18,.12 -8 13 26,.19 27 2 25,.32 27 2 25,.42 20 3 22,.6 9 4 50,.8 6 5 52,.92 4 14 46,1.02 23 4 34,1.1 14 -13 24,1.3 8 -13 20,1.5 2 14 18|b 0 152 -7,.12 14 0,.19 0 0,.32 0 0,.42 0 4,.6 0 62,.8 4 70,.92 84 46,1.02 4 16,1.1 -88 -4,1.3 -110 -6,1.5 -208 -7|g 0 1"
              + "|y .72 0,.86 -130,1.02 -360|c 0 4,.12 7,.2 9,.32 8,.42 12,.6 2,.86 4,1.03 10,1.5 4|n 0 18,.12 4,.2 40,.42 42,.6 -14,.84 -16,1.03 40,1.3 30,1.5 18|w 0 26,.12 40,.2 -20,.6 0,.9 30,1.1 -40,1.5 26|s .8 0,.95 10,1.1 -14,1.5 5"
              + "|R 0 -8 9,.2 -12 9,.8 -10 9,1.02 14 9,1.5 -8 9|L 0 10 -7,.12 6 -7 5,.2 17 -7,.8 10 -8,1.02 -12 -9,1.5 10 -7|e .12 0,.13 1,.2 1,.26 0,.9 0,.93 1,1.09 1,1.16 0",
            // 10 Wrench: stuck fast in one too big to lift: both feet up against it, three heaves, and over backward as it comes out
            "h 0 27 2 25,.08 27 2 25,.14 24 3 27,.2 14 4 30,.28 20 3 28,.32 21 3 28,.38 11 4 32,.44 17 2 29,.55 5 3 36,.6 16 3 44,.68 15 2 52,.8 8 6 44,.9 8 14 22,.98 2 14 18"
              + "|b 0 0 0,.1 0 0,.2 8 -12,.28 -2 -14,.38 -10 -20,.44 2 -20,.52 0 -30,.58 0 34,.66 0 88,.67 152 88,.78 152 50,.9 152 -4,.98 152 -7|g 0 1"
              + "|p .1 0,.2 -16,.28 -14,.38 -25,.44 -22,.55 -38,.62 -90,.74 -250,.88 -360,.98 -360|u .1 0,.18 7,.5 11,.56 14,.68 46,.76 42,.89 0|c 0 9,.2 11,.28 13,.38 9,.44 12,.55 3,.66 10,.8 6,.9 15,.98 4"
              + "|n 0 42,.1 34,.2 -2,.28 12,.38 -8,.44 6,.55 -26,.66 30,.8 24,.9 34,.98 18|w 0 -20,.2 12,.28 -8,.38 16,.44 -6,.55 10,.7 0,.9 30,.98 26|s 0 0,.2 8,.28 -4,.38 -9,.44 4,.55 0,.9 8,.98 5"
              + "|R 0 -12 9,.1 -8 9 6,.18 23 8 8,.55 22 8 8,.64 12 7 14,.78 8 7 13,.89 -8 9 0|L 0 17 -7,.14 17 -7 0,.24 23 -7 3,.55 23 -7 3,.64 10 -7 10,.78 8 -7 8,.89 11 -8 0|e .52 0,.55 1,.76 1,.84 0",
        };
        static readonly KtClip[] gfClips = new KtClip[GfMoves.Length];
        static KtClip GfClipOf(int i) => gfClips[i] ?? (gfClips[i] = new KtClip(GfMoves[i]));
        static readonly int[] GfRound = { KtYaw, KtPitch, KtRoll, KtBlade };

        struct GfMark { public V2 A, B; public float T, Hot; }
        readonly List<GfMark> gfMarks = new List<GfMark>();

        /// Moving this way, in either view.
        bool GfHas(Player p) => fxOn && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.Greatsword && !p.Downed && !ExkOn(p);

        /// On a figure: the 3D view, a menu's preview too.
        bool GfOn(Player p) => GfHas(p) && In3D && WpReady;

        KtBody GfOf(Player p) => ktBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) && b.Weapon == p.Weapon.Id && b.Clock == KtClock ? b : GfTick(p);

        /// Where its feet stand in the guard.
        static void GfStand(out V2 right, out V2 left)
        {
            var c = GfClipOf(0);
            right = new V2(c.At(KtFootR, 0f, 0f), c.At(KtFootR + 1, 0f, 0f)); left = new V2(c.At(KtFootL, 0f, 0f), c.At(KtFootL + 1, 0f, 0f));
        }

        /// The pose at `t`: the move's, out of the last one and back into the guard.
        static void GfShown(KtBody b, float t, float[] v)
        {
            KtClip g = GfClipOf(0), c = GfClipOf(b.Step);
            float s = (t - b.At) * b.Rate, back = b.Step == 0 ? 1f : KtSoft((s - c.End) / 0.3f), into = KtSoft((t - b.At) / (b.Step == 0 ? 0.25f : 0.045f));
            for (int k = 0; k < KtN; k++)
            {
                float rest = g.At(k, 0f, 0f), at = c.At(k, s, rest);
                if (k == KtYaw || k == KtPitch || k == KtRoll || k == KtBlade)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                v[k] = at + (rest - at) * back;
            }
            float breath = Mathf.Sin(t * 2.6f) * back;
            v[KtHand + 2] += 0.4f * breath; v[KtCrouch] += 0.4f * breath;
            if (into < 1f)
                for (int k = 0; k < KtN; k++)
                    v[k] = b.From[k] + (v[k] - b.From[k]) * into;
        }

        void GfGo(KtBody b, int move, float at, float rate)
        {
            System.Array.Copy(b.Now, b.From, KtN);
            b.Step = move; b.At = at; b.Rate = rate; b.Began = game.AnimT; b.Stepped = move > 0;
            var c = GfClipOf(move);
            b.Legs = c.End / rate;
            foreach (int k in GfRound)  // (the short way round)
                b.From[k] -= 360f * Mathf.Round((b.From[k] - (c.T[k] == null ? 0f : c.V[k][0])) / 360f);
        }

        KtBody GfTick(Player p)
        {
            int count = p.Combo >> 3;
            var b = KtBodyFor(p);
            float now = KtClock;
            if (b.Count < 0 || now - b.Clock > 0.2f || now < b.Clock)
            {
                b.Path.Clear(); b.Path2.Clear();
                b.Step = 0; b.At = now - 9f; b.Rate = 1f; b.Stepped = false;
                b.Count = count; b.Clock = now; b.Aim = p.Aim; b.Disp = p.Disp;
                GfShown(b, now, b.Now);
            }
            if (count != b.Count && p.GreatStep > 0 && p.GreatStep < GfMoves.Length)
                GfGo(b, p.GreatStep, Mathf.Max(b.Clock, now - 0.02f), p.GreatStep >= GfSkewer ? 1f : game.GreatRate(p));
            else if (b.Stepped && b.Step != GfSkewer && p.ParryActive)
                GfGo(b, 0, now, 1f);  // (the parry took it back)
            else if (b.Stepped && b.Step == GfSkewer && p.Skewered.Count == 0 && now - b.At > 0.36f && now - b.At < Game.SkewerHurl - 0.12f)
                GfGo(b, 0, now, 1f);  // (no one on it, or they fell off)
            else if (b.Stepped && b.Step == GfWrench && p.Skewered.Count == 0 && now - b.At > 0.1f && now - b.At < Game.WrenchRip - 0.1f)
                GfGo(b, 0, now, 1f);  // (let go of, or they got away)
            b.Count = count;

            if (b.Stepped)  // (a hit-pause stops the picture, not the game: caught up, so the next hit lands with the blade)
                b.At -= Mathf.Clamp(game.AnimT - b.Began - (now - b.At), 0f, 0.5f * Mathf.Clamp(now - b.Clock, 0f, 0.05f));
            float dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f), u = p.Def.BodyR / 18f * MsHeroU, turn = MathX.WrapPi(p.Aim - b.Aim);
            int n = b.Stepped && now - b.At < b.Legs ? Mathf.Clamp(Mathf.CeilToInt(dt / 0.0021f), 1, 20) : 1;
            for (int i = 1; i <= n; i++)
            {
                float f = (float)i / n, t = now - dt * (1f - f);
                GfShown(b, t, b.Now);
                V2 at = b.Disp + (p.Disp - b.Disp) * f;
                float aim = b.Aim + turn * f, e = b.Now[KtCut];
                Vector3 h = KtV(b.Now, KtHand), way = KtWay(b.Now[KtBlade], b.Now[KtBlade + 1]), tip = KtAt(b.Now, at, aim, u, h + way * GfLong);
                if (!PwLone)
                    GfScrape(b, tip, t);
                if (e <= 0.01f && (b.Path.Count == 0 || b.Path[b.Path.Count - 1].E <= 0f))
                    continue;
                b.Path.Add(new KtPath
                {
                    In = KtAt(b.Now, at, aim, u, h + way * 26f), Tip = tip, Far = KtAt(b.Now, at, aim, u, h + way * (GfLong + 6f)),
                    T = t, E = Mathf.Max(0f, e), Rose = b.Step == (int)Game.GreatMove.Crater || b.Step == GfSkewer && t - b.At > 0.5f || b.Step == GfWrench,
                });
            }
            b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            while (b.Path.Count > 0 && now - b.Path[0].T > GfLife)
                b.Path.RemoveAt(0);
            return b;
        }
        const int GfSkewer = (int)Game.GreatMove.Skewer, GfWrench = (int)Game.GreatMove.Wrench;

        /// Its point on the floor cuts a groove, hot where it's fast.
        void GfScrape(KtBody b, Vector3 tip, float t)
        {
            if (tip.z >= 11f)
                return;
            V2 q = new V2(tip.x, tip.y);
            float far = q.DistanceTo(b.Scrape);
            if (t - b.ScrapeT > 0.03f || far > 60f)
                b.Scrape = q;  // (just come down)
            else if (far > 5f)
            {
                gfMarks.Add(new GfMark { A = b.Scrape, B = q, T = t, Hot = Mathf.Clamp01(far / Mathf.Max(0.002f, t - b.ScrapeT) / 900f) });
                b.Scrape = q;
            }
            else
                return;
            b.ScrapeT = t;
        }

        /// The sword and both arms, to WpFlush. False: drawn from above (GreatswordLook.cs).
        bool GfSword(Player p)
        {
            if (!GfOn(p))
                return false;
            var b = GfOf(p);
            if (!WpPose(p.Disp, 1f, "Greatsword", p))
                return false;
            var v = b.Now;
            var was = b.Was;
            GfShown(b, KtClock - 0.012f, was);
            float u = p.Def.BodyR / 18f * MsHeroU;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            Vector3 hand = KtV(v, KtHand), x = KtWay(v[KtBlade], v[KtBlade + 1]), o = hand - x * 13f;
            // its edge the way it cuts; at rest, down
            Vector3 cut = KtUnturn(v, KtTurn(v, hand + x * GfLong) - KtTurn(was, KtV(was, KtHand) + KtWay(was[KtBlade], was[KtBlade + 1]) * GfLong));
            Vector3 edge = Vector3.Lerp(new Vector3(0f, 0f, -1f), cut.normalized, Mathf.Clamp01(cut.magnitude / 5f));
            Vector3 y = Vector3.Cross(Vector3.forward, x).normalized, z = Vector3.Cross(x, y);
            float roll = Mathf.Atan2(Vector3.Dot(edge, z), Vector3.Dot(edge, y));
            KtPart("Greatsword", o, x, roll, 1f, u, dir, side, GfSize);
            wpHot = v[KtCut] > 0.4f ? Rgba.White.WithAlpha(0.75f) : default(Rgba);
            KtPart("GreatswordBlade", o + x * (19f * GfSize), x, roll, 0.98f * GfShown(p, KtAt(v, p.Disp, p.Aim, u, o + x * (19f * GfSize)), u), u, dir, side, GfSize);
            wpHot = default(Rgba);
            KtArm(1, hand, x, u, dir, side);
            KtArm(-1, Vector3.Lerp(KtV(v, KtLeft), hand - x * 12f, v[KtGrip]), x, u, dir, side);
            WpDone();
            return true;
        }

        // --- Who is on the blade --------------------------------------------------------------------------------------------------

        struct GfRider { public float Z, T; public bool Off; }
        readonly Dictionary<int, GfRider> gfRiders = new Dictionary<int, GfRider>();  // enemy id -> how high it's drawn, since when; Off: thrown
        readonly List<int> gfGone = new List<int>();

        /// UpdateJuice, once the poses are in: everyone skewered is where the blade is drawn, and the thrown come down.
        void GfCarry()
        {
            float now = juiceClock;
            foreach (var p in game.Players.Values)
            {
                if (p.Skewered.Count == 0 || !GfHas(p))
                    continue;
                var b = GfOf(p);
                float u = p.Def.BodyR / 18f * MsHeroU;
                Vector3 tip = KtAt(b.Now, p.Disp, p.Aim, u, KtV(b.Now, KtHand) + KtWay(b.Now[KtBlade], b.Now[KtBlade + 1]) * GfLong);
                for (int i = 0; i < p.Skewered.Count; i++)
                    if (game.Enemies.TryGetValue(p.Skewered[i], out var e))
                    {
                        if (GfStuckFast(p, e))
                        {
                            GfStuckIn(p, b, e);
                            continue;
                        }
                        float k = Game.SkewerAlong(i, p.Skewered.Count);
                        V2 at = p.Disp + (new V2(tip.x, tip.y) - p.Disp) * k;
                        float on = KtSoft((now - b.At - Game.SkewerHit) / 0.1f);  // (drawn onto it as it goes in)
                        e.Disp += (at - e.Disp) * on;
                        gfRiders[e.Id] = new GfRider { Z = Mathf.Max(0f, Mathf.Lerp(26f * u, tip.z, k) - e.Radius * 1.4f) * on, T = now };
                    }
            }
            if (gfRiders.Count == 0)
                return;
            gfGone.Clear();
            gfGone.AddRange(gfRiders.Keys);
            foreach (int id in gfGone)
            {
                var r = gfRiders[id];
                if (now - r.T > Game.SkewerFlight || now < r.T)
                    gfRiders.Remove(id);
                else if (!r.Off && r.T < now)
                    gfRiders[id] = new GfRider { Z = r.Z, T = r.T, Off = true };
            }
        }

        /// On a blade, or just thrown off it.
        bool GfRides(Enemy e) => gfRiders.ContainsKey(e.Id);

        /// How high the blade has it, or its throw (LiftOf). From above, nothing is lifted.
        float GfLift(Enemy e)
        {
            if (!Pv3D || gfRiders.Count == 0 || !gfRiders.TryGetValue(e.Id, out var r))
                return 0f;
            float k = r.Off ? Mathf.Clamp01((juiceClock - r.T) / Game.SkewerFlight) : 0f;
            return r.Z * (1f - k * k);
        }

        // --- The wake and the floor -----------------------------------------------------------------------------------------------

        void GfTrails(KtBody b, bool glow)
        {
            for (int i = 1; i < b.Path.Count; i++)
            {
                KtPath p = b.Path[i - 1], q = b.Path[i];
                float a = p.E * Mathf.Clamp01(1f - (juiceClock - p.T) / GfLife), c = q.E * Mathf.Clamp01(1f - (juiceClock - q.T) / GfLife);
                if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f) continue;
                KtSlice(p, q);
                Rgba moon = q.Rose ? GreatGold : GreatMoon, deep = q.Rose ? new Rgba(0.8f, 0.36f, 0.1f) : new Rgba(0.2f, 0.34f, 0.7f), white = new Rgba(1f, 1f, 1f);
                // torn into bands, thinner as it ages: the wake of something heavy
                float ta = 1f - a, tc = 1f - c;
                Vector3 p0 = Vector3.Lerp(p.In, p.Far, 0.12f + 0.6f * ta), q0 = Vector3.Lerp(q.In, q.Far, 0.12f + 0.6f * tc), p1 = Vector3.Lerp(p.In, p.Far, 0.92f), q1 = Vector3.Lerp(q.In, q.Far, 0.92f);
                if (!glow)
                {
                    TmStrip(p0, q0, q.Far, p.Far, deep.WithAlpha(0f), deep.WithAlpha(0f), deep.Mix(moon, 0.55f).WithAlpha(0.7f * c), deep.Mix(moon, 0.55f).WithAlpha(0.7f * a));
                    for (int k = 0; k < 4; k++)
                    {
                        float u = 0.45f + 0.13f * k, w = 0.018f + 0.012f * k, ka = Mathf.Clamp01(a * 1.5f - 0.5f + 0.12f * k), kc = Mathf.Clamp01(c * 1.5f - 0.5f + 0.12f * k);
                        TmStrip(Vector3.Lerp(p.In, p.Far, u), Vector3.Lerp(q.In, q.Far, u), Vector3.Lerp(q.In, q.Far, u + w), Vector3.Lerp(p.In, p.Far, u + w), white.WithAlpha(0.4f * ka), white.WithAlpha(0.4f * kc), white.WithAlpha(0.4f * kc), white.WithAlpha(0.4f * ka));
                    }
                    TmStrip(p1, q1, q.Far, p.Far, moon.WithAlpha(0.2f * a), moon.WithAlpha(0.2f * c), white.WithAlpha(c), white.WithAlpha(a));
                }
                else
                    TmStrip(Vector3.Lerp(p.In, p.Far, 0.5f), Vector3.Lerp(q.In, q.Far, 0.5f), q.Far, p.Far, moon.WithAlpha(0f), moon.WithAlpha(0f), moon.WithAlpha(0.3f * c), moon.WithAlpha(0.3f * a));
            }
        }

        /// The grooves and the sparks off them.
        void GfFloor()
        {
            while (gfMarks.Count > 0 && (juiceClock - gfMarks[0].T > GfGroove || juiceClock < gfMarks[0].T))
                gfMarks.RemoveAt(0);
            if (gfMarks.Count == 0)
                return;
            if (Ef3D)
            {
                EfBegin(gfMarks[gfMarks.Count - 1].B);
                EfDown();
            }
            foreach (var m in gfMarks)
            {
                float age = juiceClock - m.T, f = 1f - age / GfGroove, hot = m.Hot * Mathf.Clamp01(1f - age / 0.35f);
                Line(m.A, m.B, 5f, new Rgba(0.02f, 0.02f, 0.03f, 0.55f * f));
                if (hot > 0.02f)
                {
                    Line(m.A, m.B, 3.2f, new Rgba(1f, 0.55f, 0.18f, 0.9f * hot));
                    Line(m.A, m.B, 1.4f, new Rgba(1f, 0.95f, 0.75f, hot));
                }
            }
            if (!Ef3D)
                return;
            EfUp();
            for (int i = 0; i < gfMarks.Count && !FxCalm; i += 2)
            {
                var m = gfMarks[i];
                float age = juiceClock - m.T;
                if (age > 0.3f || m.Hot < 0.35f)
                    continue;
                float r1 = Hash01(m.T * 91.7f), r2 = Hash01(m.T * 37.3f), rise = 130f + 160f * Hash01(m.T * 53.9f);
                V2 on = (m.B - m.A).Normalized(), way = on * (90f + 160f * r1) + on.Orthogonal() * ((r2 - 0.5f) * 160f);
                float was = Mathf.Max(0f, age - 0.035f);
                EfStick(EfV(m.B + way * was, Mathf.Max(1f, 3f + rise * was - 620f * was * was)), EfV(m.B + way * age, Mathf.Max(1f, 3f + rise * age - 620f * age * age)),
                    0.4f, 1.8f, new Rgba(1f, 0.5f, 0.15f, 0f), new Rgba(1f, 0.86f, 0.5f, 1f - age / 0.3f));
            }
            EfEnd();
        }
    }
}
