using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Twin Tessen in the hands (Core/TwinTessen.cs; Docs/TessenRework.md): an iron war fan in each, cream paper with a red sun band, dark guard
    /// sticks and a teal iron rim. Each step (FxKind.TessenStep) and each Swallow Dance (Player.TtDanceN) is a press (TtSeen), and both fans and the
    /// body (Views/Models/NinjaMoves.cs) follow its move (TwinTessenPose.cs) from its age, turned the way it was pressed. Here too: the dance's way
    /// drawn (TtSlide), petals flying to who they heal (FxKind.TessenPetals), the flat view's plain sweeps, and under the player Tailwind's streaks,
    /// the Breeze arc over the head (gold and pulsing when full: the next dance passes two more) and the chain's pips.
    /// The fans' wake and what the moves throw up in the 3D view: TwinTessenFxLook.cs.
    public partial class ArenaApp
    {
        static readonly Rgba TtInk = new Rgba(0.23f, 0.15f, 0.13f), TtGuard = new Rgba(0.1f, 0.15f, 0.26f), TtPaperDeep = new Rgba(0.9f, 0.82f, 0.69f);
        float ttOpenL = 0.2f, ttOpenR = 0.2f;  // the fans' openness for the two frames being drawn (set by TtHandPose)

        sealed class TtPress
        {
            public TessenPoses.Move M;
            public float At, Aim, Far = 1f, Wide = 1f;  // when, which way, how much farther and wider than stock it reaches
            public float Stop = 99f;                    // how far into it the parry cut it off
            public V2 O;                                // where its paper is: with you till it's let go (TtLeaves)
            public V2[] Route, Mark;                    // the Swallow Dance's way; where each crane is bound
            public int N;
        }

        sealed class TtView
        {
            public readonly List<TtPress> Presses = new List<TtPress>();
            public readonly List<TtAir>[] Path = { new List<TtAir>(), new List<TtAir>() };  // each fan's way through the air (TwinTessenFxLook.cs)
            public readonly float[][] Fans = { (float[])TessenPoses.RestR.Clone(), (float[])TessenPoses.RestL.Clone() }, From = { (float[])TessenPoses.RestR.Clone(), (float[])TessenPoses.RestL.Clone() };
            public TtPress Now;
            public Effect Fx;
            public int Danced;
            public float Clock = -9f;
            public bool Parry, Slid;
            public V2 Keep;                             // its place, while it's drawn off it (TtSlide)
        }
        readonly Dictionary<int, TtView> ttViews = new Dictionary<int, TtView>();

        bool TtHeld(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.TwinTessen;

        static float TtHash(float x) { float s = Mathf.Sin(x * 12.9898f) * 43758.5453f; return s - Mathf.Floor(s); }

        /// This player's newest step effect, or null.
        Effect TtStepFx(int id)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.TessenStep))
                if (fx.Kind == FxKind.TessenStep && fx.T < fx.Dur && Mathf.RoundToInt(fx.Radius) / 10 == id && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// What `p` has done with its fans, as of this frame, and where they are now (Fans: the right's, the left's; TessenPoses).
        TtView TtSeen(Player p)
        {
            int key = unchecked(p.Id + pwSalt);  // (a menu preview's own)
            float now = KtClock;
            if (!ttViews.TryGetValue(key, out var v))
                ttViews[key] = v = new TtView();
            if (v.Clock == now)
                return v;
            bool lone = PwLone || game == null;
            if (lone || now < v.Clock || now - v.Clock > 0.5f)  // (not seen for a while: at the ready)
            {
                v.Presses.Clear();
                v.Now = null; v.Danced = 0;
                v.Path[0].Clear(); v.Path[1].Clear();
            }
            v.Clock = now;
            if (!lone)
            {
                var fx = TtStepFx(p.Id);
                int step = fx == null ? 0 : Mathf.RoundToInt(fx.Radius) % 10;
                if (fx != v.Fx && step >= 1 && step <= TessenMotion.Steps && fx.T < TessenPoses.Moves[step].Dur)
                {
                    V2 to = fx.Pos2 - fx.Pos;
                    TtBegins(v, new TtPress { M = TessenPoses.Moves[step], At = now - fx.T, O = fx.Pos, Aim = to.Angle, Far = to.Length / 100f, Wide = Game.TtLotusOf(p) / TessenMotion.LoReach });
                }
                v.Fx = fx;
                if (p.TtDanceN > 0 && v.Danced == 0 && p.TtDance != null)
                {
                    var b = new TtPress { Route = (V2[])p.TtDance.Clone(), N = p.TtDanceN, At = now, Aim = p.Aim, O = p.TtDance[0], Far = Game.TtDanceReachOf(p) };
                    b.M = TessenPoses.DanceOf(b.Route, b.N, b.Aim);
                    TtBegins(v, b);
                }
                if (v.Now != null && (p.TtDanceN == 0 && v.Danced > 0 && v.Now.Route != null || p.Parrying && !v.Parry && v.Now.Route == null))
                    v.Now.Stop = Mathf.Min(v.Now.Stop, now - v.Now.At);
                v.Danced = p.TtDanceN;
                v.Parry = p.Parrying;
                v.Presses.RemoveAll(b => now - b.At > b.M.Dur + 1.4f);
                foreach (var b in v.Presses)
                    if (b.Route == null && now - b.At < TtLeaves(b.M.Step))
                        b.O = p.Disp;
            }
            for (int i = 0; i < 2; i++)
            {
                var rest = i == 0 ? TessenPoses.RestR : TessenPoses.RestL;
                float t = v.Now == null ? 99f : Mathf.Max(0f, now - v.Now.At), cut = v.Now == null ? 0f : TessenPoses.Soft((t - v.Now.Stop) / 0.16f);
                for (int c = 0; c < TessenPoses.Channels; c++)
                    v.Fans[i][c] = v.Now == null ? rest[c] : Mathf.Lerp(v.Now.M.Fan(1 - 2 * i, c, t, v.From[i][c]), rest[c], cut);
            }
            return v;
        }

        static void TtBegins(TtView v, TtPress b)
        {
            for (int i = 0; i < 2; i++)
                System.Array.Copy(v.Fans[i], v.From[i], TessenPoses.Channels);
            v.Now = b;
            v.Presses.Add(b);
        }

        /// s into a step: from when its paper stays where it is, and no longer comes along with you.
        static float TtLeaves(int step)
        {
            switch (step)
            {
                case TessenMotion.Unfurl: return TessenMotion.UnTo;
                case TessenMotion.Whirl: return 9f;
                case TessenMotion.Lotus: return TessenMotion.LoAt + 0.03f;
                case TessenMotion.Cranes: return 0.3f;
                default: return TessenMotion.GcGo;
            }
        }

        /// The way its body faces: as it was pressed, and back to the aim by the time the next one counts.
        float TtFacing(Player p)
        {
            var b = TtSeen(p).Now;
            float t = b == null ? 99f : KtClock - b.At;
            if (b == null || t >= b.M.Next)
                return p.Aim;
            float free = b.M.Next - 0.3f;
            return b.Aim + MathX.WrapPi(p.Aim - b.Aim) * Mathf.Max(TessenPoses.Soft((t - free) / 0.3f), TessenPoses.Soft((t - b.Stop) / 0.16f));
        }

        /// DrawArenaContents, first and last: in a Swallow Dance the figure is drawn where the dance has it.
        void TtSlide(bool on)
        {
            if (game == null)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!on)
                {
                    if (ttViews.TryGetValue(unchecked(p.Id + pwSalt), out var was) && was.Slid)
                    {
                        p.Disp = was.Keep;
                        was.Slid = false;
                    }
                    continue;
                }
                if (!TtHeld(p) || p.Downed || LaunchHides(p))
                    continue;
                var v = TtSeen(p);
                if (v.Now == null || v.Now.Route == null)
                    continue;
                float t = KtClock - v.Now.At, home = TessenMotion.DanceShut(v.Now.N) + 0.05f, off = Mathf.Max(TessenPoses.Soft((t - home) / 0.15f), TessenPoses.Soft((t - v.Now.Stop) / 0.1f));
                if (off >= 1f)
                    continue;
                v.Keep = p.Disp;
                v.Slid = true;
                p.Disp = V2.Lerp(TessenMotion.DanceAt(v.Now.Route, v.Now.N, t), p.Disp, off);
            }
        }

        /// The camera stays where your Swallow Dance began (CameraZoom.cs).
        V2 TtCamAt(Player me)
        {
            if (!TtHeld(me) || me.Downed)
                return me.Disp;
            var b = TtSeen(me).Now;
            if (b == null || b.Route == null)
                return me.Disp;
            float t = KtClock - b.At;
            return V2.Lerp(b.Route[0], me.Disp, Mathf.Max(TessenPoses.Soft((t - TessenMotion.DanceShut(b.N) - 0.05f) / 0.2f), TessenPoses.Soft((t - b.Stop) / 0.2f)));
        }

        /// The model's hands (model frame: +x your aim, +y your right) out to each fan, and each fan turned to point along its angle.
        void TtHandPose(Player p, ref float rhx, ref float rhy, ref float lhx, ref float lhy, out float twist, out float climbR, out float climbL)
        {
            var v = TtSeen(p);
            float[] r = p.Downed ? TessenPoses.RestR : v.Fans[0], l = p.Downed ? TessenPoses.RestL : v.Fans[1];
            rhx = r[0]; rhy = r[1];
            lhx = l[0]; lhy = l[1];
            twist = 0f;
            climbR = r[3] * Mathf.Deg2Rad;   // (the right frame turns by -twist + climbR)
            climbL = -l[3] * Mathf.Deg2Rad;  // (the left by twist - climbL)
            ttOpenR = r[6];
            ttOpenL = l[6];
        }

        /// One fan in its hand's frame (pivot in the hand, +x out along the fan): mHeldTube says which hand (1 right).
        void DrawHeldTessen(Player p, float t, int hold)
        {
            float open = Mathf.Clamp(mHeldTube == 1 ? ttOpenR : ttOpenL, 0.12f, 1.25f), half = open * 75f * Mathf.Deg2Rad;
            const float R = 17f;
            const int N = 10;
            // the paper: deep near the pivot, pale out to the rim
            for (int i = 0; i < N; i++)
            {
                float a0 = -half + 2f * half * i / N, a1 = -half + 2f * half * (i + 1) / N;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0), c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                MPoly(TtPaperDeep, 2f * c0, 2f * s0, R * 0.5f * c0, R * 0.5f * s0, R * 0.5f * c1, R * 0.5f * s1, 2f * c1, 2f * s1);
                MPoly(Game.TtPaper, R * 0.5f * c0, R * 0.5f * s0, R * c0, R * s0, R * c1, R * s1, R * 0.5f * c1, R * 0.5f * s1);
            }
            if (open > 0.45f)
                MArc(0f, 0f, R * 0.64f, -half * 0.96f, half * 0.96f, 3.6f, Game.TtSun);  // the red sun band
            int ribs = 7;
            for (int i = 1; i < ribs; i++)  // the ribs
            {
                float a = -half + 2f * half * i / ribs;
                MLine(1.5f * Mathf.Cos(a), 1.5f * Mathf.Sin(a), R * Mathf.Cos(a), R * Mathf.Sin(a), 0.5f, TtInk.WithAlpha(0.45f));
            }
            MArc(0f, 0f, R, -half, half, 1.8f, Game.TtWind);  // the iron rim
            MLine(0f, 0f, R * Mathf.Cos(-half), R * Mathf.Sin(-half), 2.4f, TtGuard);  // the guard sticks
            MLine(0f, 0f, R * Mathf.Cos(half), R * Mathf.Sin(half), 2.4f, TtGuard);
            MCirc(0f, 0f, 1.6f, Game.TtGold, 8);  // the rivet
        }

        /// FxKind.TessenStep in the flat view, or with Visual effects off: each strike's plain sweep as it lands, and the great crane's way.
        void DrawTessenStep(Effect fx)
        {
            int step = Mathf.RoundToInt(fx.Radius) % 10;
            var m = TessenMotion.Of(step);
            if (m == null || Ef3D && fxOn)
                return;
            V2 to = fx.Pos2 - fx.Pos, f = to.Normalized();
            float far = to.Length / 100f;
            V2 c = game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius) / 10, out var p) ? p.Disp : fx.Pos;
            foreach (var h in m.Hits)
            {
                float al = fx.T < h.At ? 0f : 1f - (fx.T - h.At) / 0.25f, half = h.Half * Mathf.Deg2Rad, k = h.Ahead > 0f && p != null ? Game.TtLotusOf(p) : h.Reach * far;
                if (al > 0f)
                    TtSweep(c + f * (h.Ahead * far), k * 0.95f, to.Angle - half, 2f * half * Game.TtEase((fx.T - h.At) / 0.1f + 0.3f), al);
            }
            if (step == TessenMotion.Great && fx.T > TessenMotion.GcGo && fx.T < TessenMotion.GcTo + 0.2f)
                Line(fx.Pos, fx.Pos + f * (TessenMotion.GcAhead(fx.T) * far), TessenMotion.GcWide * 2f, Game.TtPaper.WithAlpha(0.25f * Mathf.Clamp01((TessenMotion.GcTo + 0.2f - fx.T) / 0.2f)));
        }

        /// FxKind.TessenCrane, there too: a spark where each comes down.
        void DrawTessenCrane(Effect fx)
        {
            float a = fx.T - (fx.Dur - Game.TtCraneTail);
            if (Ef3D && fxOn || a < 0f || a > 0.2f)
                return;
            V2 at = game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var e) ? e.Disp : fx.Pos;
            Arc(at, 10f + 90f * a, 3f, Game.TtPaper.WithAlpha(1f - a / 0.2f), 16);
        }

        /// A crescent of paper-white air over a fan's sweep: from `start` through `span`, thickest at the leading edge.
        void TtSweep(V2 c, float r, float start, float span, float al)
        {
            if (Mathf.Abs(span) < 0.05f || al <= 0f)
                return;
            int segs = Mathf.Max(6, (int)(Mathf.Abs(span) * 10f));
            Arc(c, r - 6f, 12f, Game.TtPetal.WithAlpha(0.14f * al), segs, start, span);
            const int K = 5;
            for (int i = 0; i < K; i++)  // brighter and thicker toward the leading edge
            {
                float u0 = i / (float)K, u1 = (i + 1f) / K;
                Arc(c, r, 1f + 3.5f * u1, Game.TtPaper.WithAlpha((0.25f + 0.7f * u1) * al), Mathf.Max(3, segs / K), start + span * u0, span * (u1 - u0));
            }
        }

        /// A filled cone from `c` along `aim`, `half` either side, out to `r`.
        void TtCone(V2 c, float aim, float half, float r, Rgba col)
        {
            if (r < 2f)
                return;
            SetColor(col);
            const int N = 20;
            V2 prev = c + V2.FromAngle(aim - half) * r;
            for (int i = 1; i <= N; i++)
            {
                V2 next = c + V2.FromAngle(aim - half + 2f * half * i / N) * r;
                Tri(c, prev, next);
                prev = next;
            }
        }

        /// One petal: a small pink leaf turned to `rot`.
        void TtPetalAt(V2 at, float rot, float size, float al)
        {
            if (al <= 0.01f)
                return;
            V2 d = V2.FromAngle(rot) * (4.5f * size), n = d.Orthogonal() * 0.5f;
            SetColor(Game.TtPetal.WithAlpha(al));
            Tri(at - d, at + n, at + d);
            Tri(at - d, at + d, at - n);
        }

        /// FxKind.TessenPetals: petals burst out, then curve in to who they heal (Pos2.X; -1: they drift and fade).
        void DrawTessenPetals(Effect fx)
        {
            int target = Mathf.RoundToInt(fx.Pos2.X), n = Mathf.Max(1, Mathf.RoundToInt(fx.Pos2.Y));
            Player from, to;
            V2 o = game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius), out from) ? from.Disp : fx.Pos;
            bool homing = target >= 0 && game.Players.TryGetValue(target, out to);
            to = homing ? game.Players[target] : null;
            float u = Mathf.Clamp01(fx.T / Game.TtPetalFlight), seed = fx.Pos.X + fx.Pos.Y * 0.71f;
            for (int i = 0; i < n; i++)
            {
                float a = i * MathX.Tau / n + TtHash(seed) * MathX.Tau;
                V2 out1 = o + V2.FromAngle(a) * (28f + 46f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.4f)));
                V2 at;
                float al;
                if (homing)
                {
                    float h = Game.TtEase(Mathf.Clamp01((u - 0.25f) / 0.75f));
                    at = V2.Lerp(out1, to.Disp, h);
                    al = fx.T > Game.TtPetalFlight ? 1f - (fx.T - Game.TtPetalFlight) / 0.15f : 1f;
                }
                else
                {
                    at = o + V2.FromAngle(a + u) * (28f + 70f * u);
                    al = 1f - u;
                }
                TtPetalAt(at, a + fx.T * 11f, 1f, al);
            }
            if (homing && fx.T > Game.TtPetalFlight)  // the heal blooming as they land
            {
                float q = (fx.T - Game.TtPetalFlight) / 0.15f;
                Arc(to.Disp, to.Def.BodyR + 4f + 10f * q, 2f, new Rgba(0.36f, 0.95f, 0.54f, 0.8f * (1f - q)), 20);
            }
        }

        /// Under a player: Tailwind's streaks (anyone), and the Twin Tessen's Breeze arc over the head.
        void DrawTessenUnder(Player p, float t)
        {
            if (p.TtTailT > 0f && !p.Downed)  // Tailwind: streaks blowing back off you
            {
                float al = Mathf.Clamp01(p.TtTailT / 0.4f);
                for (int i = -1; i <= 1; i++)
                {
                    float a = p.Aim + MathX.Pi + i * 0.35f, w = Mathf.Sin(t * 20f + i) * 5f;
                    V2 d = V2.FromAngle(a);
                    Line(p.Disp + d * (p.Def.BodyR + 2f), p.Disp + d * (p.Def.BodyR + 14f + w), 1.6f, Game.TtWind.WithAlpha(0.55f * al));
                }
            }
            if (p.Weapon.Id != WeaponId.TwinTessen || p.Downed)
                return;
            bool full = p.TtBreeze >= Game.TtBreezeMax - 0.5f;
            // Breeze over the head: a short arc that fills, gold and pulsing when full
            float f = p.TtBreeze / Game.TtBreezeMax, r = p.Def.BodyR + 11f, a0 = -MathX.Pi / 2f - 0.75f;
            V2 head = p.Disp;
            if (Ef3D)
                IndRing(head, r, 3f, new Rgba(0f, 0f, 0f, 0.35f), 3f, full ? Game.TtGold.WithAlpha(0.75f + 0.25f * Mathf.Sin(t * 8f)) : Game.TtWind.WithAlpha(0.85f), f, 16, a0, 1.5f);
            else
                Arc(head, r, 3f, new Rgba(0f, 0f, 0f, 0.35f), 16, a0, 1.5f);
            if (f > 0f && !Ef3D)
                Arc(head, r, 3f, (full ? Game.TtGold.WithAlpha(0.75f + 0.25f * Mathf.Sin(t * 8f)) : Game.TtWind.WithAlpha(0.85f)), 16, a0, 1.5f * f);
            DrawTessenPips(p, t);
        }

        /// Five diamonds over the head, above the Breeze arc, for the Paper Crane: lit paper for each step done, the fifth (the Great
        /// Crane) bigger and sun red, pulsing when it's next. Hidden while the chain is at its start.
        void DrawTessenPips(Player p, float t)
        {
            int step = TessenMotion.StepOf(p.Combo);
            if (step == 0)
                return;
            V2 c = p.Disp + new V2(0f, -p.Def.BodyR - 21f);
            for (int i = 0; i < TessenMotion.Steps; i++)
            {
                V2 at = c + new V2((i - (TessenMotion.Steps - 1) / 2f) * 9f, 0f);
                bool fin = i == TessenMotion.Steps - 1, lit = i < step, next = fin && step == TessenMotion.Steps - 1;
                float r = fin ? 3.9f : 3f;
                Rgba col = lit ? (fin ? Game.TtSun : Game.TtPaper) : next ? Game.TtSun.WithAlpha(0.55f + 0.45f * Mathf.Sin(t * 14f)) : new Rgba(1f, 1f, 1f, 0.15f);
                IndOver(p, at, r, new Rgba(0f, 0f, 0f, 0.55f), r + 1f, col);
            }
        }

        /// The glow pass: a full Breeze bar.
        void DrawTessenGlow()
        {
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.TwinTessen && !p.Downed && p.TtBreeze >= Game.TtBreezeMax - 0.5f)
                    GlowDisc(p.Disp + V2.FromAngle(-MathX.Pi / 2f) * (p.Def.BodyR + 11f), 14f, Game.TtGold, 0.25f);
        }
    }
}
