using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Warhammer's Swing stance, drawn (the mockup "Warhammer Swing Stance"; rules Core/HammerSwing.cs, motion
    /// Core/HammerSwingMotion.cs). With Visual effects on:
    ///   - held: two-handed, low at your side, head near the floor with brass spikes out on both faces; it rests on the side the
    ///     last step left it, and walks round behind you to the left when the chain starts over (DrawHamStance, from DrawHammerIdle);
    ///     your own also shows a faint dashed arc where the next step reaches;
    ///   - the flip (FxKind.HammerStance): the hammer swings between the shoulder and the low grip, the head turning over twice,
    ///     the spikes growing out (or back in), a brass ring and sparks;
    ///   - each step (FxKind.HammerSwing) from its age: a brass wedge trail with a hot core behind the head, two lagging ghosts of
    ///     the head, a glow on it while it cuts, dust kicked up along its path; the Millstone adds a ring at its reach and a dust
    ///     ring as it ends;
    ///   - a hit (FxKind.HammerSwingHit): a star of short streaks, sparks and a ring, and for your own a hit-pause and a kick.
    /// With Visual effects off a step is a plain brass arc.
    public partial class ArenaApp
    {
        static readonly Rgba HamHot = new Rgba(1f, 0.94f, 0.78f), HamEmber = new Rgba(1f, 0.72f, 0.38f), HamDust = new Rgba(0.69f, 0.6f, 0.48f);
        const float HamFlipMove = Game.HamSwitchTime;  // the flip's movement (the effect lasts a little longer for its ring)
        const int HamTrailN = 14;
        const float HamTrailSpan = 0.09f;

        readonly Dictionary<int, float> hamShown = new Dictionary<int, float>();   // the held hammer's angle off the aim, as drawn (eased)
        readonly Dictionary<int, Effect> hamNewest = new Dictionary<int, Effect>();
        readonly HashSet<Effect> hamKicked = new HashSet<Effect>();               // your own Millstones whose spin has kicked the screen

        static int HamStepOf(Effect fx) => Mathf.Clamp(Mathf.RoundToInt(fx.Radius) % 10, 1, 3);
        static int HamOwnerOf(Effect fx) => Mathf.FloorToInt(fx.Radius / 10f + 0.001f);

        /// The newest step (or flip) of player `id` still playing, or null.
        Effect HamPlaying(int id, FxKind kind)
        {
            Effect best = null;
            foreach (var fx in FxOf(kind))
            {
                if (fx.Kind != kind || fx.T >= (kind == FxKind.HammerStance ? HamFlipMove : fx.Dur))
                    continue;
                int owner = kind == FxKind.HammerStance ? Mathf.RoundToInt(fx.Pos2.X) : HamOwnerOf(fx);
                if (owner == id && (best == null || fx.T < best.T))
                    best = fx;
            }
            return best;
        }

        static float HamEio(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }

        /// The held hammer in the Swing stance, or mid-flip in either direction. True when it drew (or a step is drawing it),
        /// so DrawHammerIdle leaves the Slam stance's pose out.
        bool DrawHamStance(Player p, float t)
        {
            var flip = HamPlaying(p.Id, FxKind.HammerStance);
            if (flip != null)
            {
                DrawHamFlip(p, flip, false);
                return true;
            }
            if (p.HamStance != 1)
            {
                hamShown.Remove(p.Id);
                return false;
            }
            if (HamPlaying(p.Id, FxKind.HammerSwing) != null)
                return true;  // the step draws it (DrawHamStepFx)
            float target = HammerSwingMotion.RestAfter(TwinBladesMotion.StepOf(p.Combo) == 1 ? 1 : 2), cur;
            if (!hamShown.TryGetValue(p.Id, out cur))
                cur = target;
            float diff = target - cur;
            if (Mathf.Sign(cur) != Mathf.Sign(target) && Mathf.Abs(diff) > 0.01f)
                diff += diff < 0f ? MathX.Tau : -MathX.Tau;  // across sides: round behind you, never through your front
            cur += diff * Mathf.Clamp01(Mathf.Clamp(Time.deltaTime, 0.001f, 0.05f) * 9f);
            cur = Mathf.Repeat(cur + MathX.Pi, MathX.Tau) - MathX.Pi;
            hamShown[p.Id] = cur;
            float reach = Game.HamReach(p, 0);
            if (p.Id == game.MyId)
                HamReachHint(p, reach, t);
            wpRest = target > 0f ? 1 : 2;  // (ReadyStance.cs)
            HammerAt(p.Disp, p.Aim + cur + 0.03f * Mathf.Sin(t * 2.2f), HammerSwingMotion.RestLift + 0.02f * Mathf.Sin(t * 2.6f),
                reach * HammerSwingMotion.RestK, 1f, true, p.Def.Color, 1f, 1f);
            wpRest = -1;
            return true;
        }

        /// Your own: a faint dashed brass arc where the next step reaches (the sweep round your front, or the Millstone's ring).
        void HamReachHint(Player p, float reach, float t)
        {
            int next = Game.HamNextStepShown(p);
            bool mill = next == 3;
            float r = mill ? reach * HammerSwingMotion.MillK : reach, span = mill ? MathX.Tau : 2f * HammerSwingMotion.StrikeTo;
            float a0 = mill ? 0f : p.Aim - HammerSwingMotion.StrikeTo;
            const int dashes = 22;
            var col = Game.HamBrass.WithAlpha(0.13f + 0.04f * Mathf.Sin(t * 3f));
            for (int i = 0; i < dashes; i++)
            {
                float f0 = (float)i / dashes;
                IndRim(p.Disp, r, 1.4f, col, 3, 4f, a0 + span * f0, span / dashes * 0.5f);
            }
        }

        /// The flip: the hammer moves between the Slam stance's shoulder pose and the Swing stance's low grip, the head turning
        /// over twice on the way; `light` is the additive pass (a brass ring and a flash on the head).
        void DrawHamFlip(Player p, Effect fx, bool light)
        {
            bool toSwing = Mathf.RoundToInt(fx.Pos2.Y) == 1;
            float u = Mathf.Clamp01(fx.T / HamFlipMove), f = HamEio(u), bump = Mathf.Sin(u * MathX.Pi);
            float d = 16f + Game.MeleeReach(p, p.Weapon.Reach) * 0.65f, reach = Game.HamReach(p, 0);
            HammerArc(0f, d, -0.3f, out float sa, out float sh, out float sr);  // the shoulder pose, off the aim
            float wa = -HammerSwingMotion.Side, wh = HammerSwingMotion.RestLift, wr = reach * HammerSwingMotion.RestK;
            float k = toSwing ? f : 1f - f;
            float a = Mathf.Lerp(sa, wa, k), h = Mathf.Lerp(sh, wh, k) + 0.45f * bump, r = Mathf.Lerp(sr, wr, k) + 10f * bump;
            V2 head = p.Disp + V2.FromAngle(p.Aim + a) * r + new V2(0f, -26f * h);
            if (light)
            {
                float rf = Mathf.Clamp01(fx.T / fx.Dur);
                Arc(p.Disp, 22f + 50f * (1f - (1f - rf) * (1f - rf)), 3f * (1f - rf) + 0.5f, Game.HamBrass.WithAlpha(0.8f * (1f - rf)), 28);
                GlowDisc(head, 26f, Game.HamBrass, 0.5f * bump);
                return;
            }
            hamShown[p.Id] = -HammerSwingMotion.Side;
            float twist = Mathf.Abs(Mathf.Cos(u * MathX.Tau));
            HammerAt(p.Disp, p.Aim + a, h, r, 1f, true, p.Def.Color, Mathf.Clamp01(toSwing ? (u - 0.4f) / 0.6f : 1f - u / 0.6f), Mathf.Max(0.2f, twist));
        }

        /// The Swing stance's brass spikes on both striking faces of the head (`hx` along the handle, `hy` across it).
        void HammerSpikes(V2 head, V2 hx, V2 hy, float spike, float alpha)
        {
            var dark = new Rgba(0.4f, 0.31f, 0.14f, alpha);
            var brass = new Rgba(0.85f, 0.7f, 0.35f, alpha);
            for (int s = -1; s <= 1; s += 2)
            {
                V2 face = head + hy * s, tip = head + hy * (s * (1f + 0.5f * spike));
                SetColor(dark);
                Tri(face - hx * 0.6f, face + hx * 0.6f, tip + hy * (0.06f * s));
                SetColor(brass);
                Tri(face - hx * 0.45f, face + hx * 0.45f, tip);
            }
        }

        /// A Swing stance step (FxKind.HammerSwing), the pose now plus its trail. `light` is the additive pass.
        void DrawHamStepFx(Effect fx, bool light)
        {
            int step = HamStepOf(fx), id = HamOwnerOf(fx);
            float c = fx.T, aim = (fx.Pos2 - fx.Pos).Angle, reach = (fx.Pos2 - fx.Pos).Length;
            Player owner;
            game.Players.TryGetValue(id, out owner);
            V2 o = owner != null ? owner.Disp : fx.Pos;
            if (!fxOn)
            {
                if (!light)
                    DrawHamStepPlain(o, aim, reach, step, c);
                return;
            }
            if (owner != null && (owner.Parrying || owner.HamStance != 1))
                return;  // (the parry took it back, or the hammer flipped)
            Effect cur;
            if (!hamNewest.TryGetValue(id, out cur) || cur == fx || cur.T >= cur.Dur || fx.T < cur.T || !game.Effects.Contains(cur))
                hamNewest[id] = fx;
            else
                return;  // a newer step by the same player has taken over
            float end = HammerSwingMotion.StepTotal(step) - (step == 3 ? HammerSwingMotion.MillRecover : HammerSwingMotion.Recover);
            if (owner != null && c > end)  // coming back to rest: turn to where you are aiming now
            {
                float diff = Mathf.Repeat(owner.Aim - aim + MathX.Pi, MathX.Tau) - MathX.Pi, u = Mathf.Clamp01((c - end) / (HammerSwingMotion.StepTotal(step) - end));
                aim += diff * u * u * (3f - 2f * u);
            }
            var m = HammerSwingMotion.At(step, c);
            Rgba arm = owner != null ? owner.Def.Color : default(Rgba);
            bool mill = step == 3;
            float cut0 = HammerSwingMotion.CutStart(step), cut1 = HammerSwingMotion.CutEnd(step);
            if (light)
            {
                // The trail: a brass wedge from the head in toward you along the path it just cut, a hot core near the head.
                bool wake = KmWakes(owner);  // (its real path instead: Views/Models/KnightMoves.cs)
                float t1 = Mathf.Min(c, cut1 + 0.04f), t0 = Mathf.Max(cut0, t1 - HamTrailSpan);
                if (t1 > t0 && !wake)
                {
                    float fadeOut = c > cut1 ? 1f - Mathf.Clamp01((c - cut1) / 0.12f) : 1f;
                    V2 pHead = V2.Zero, pIn = V2.Zero, pCore = V2.Zero;
                    for (int i = 0; i <= HamTrailN; i++)
                    {
                        float ti = t0 + (t1 - t0) * i / HamTrailN, k = (float)i / HamTrailN;
                        var q = HammerSwingMotion.At(step, ti);
                        V2 dir = V2.FromAngle(aim + q.A);
                        float rr = reach * q.K;
                        V2 head = o + dir * (rr + 8f), inner = o + dir * (rr * 0.38f), core = o + dir * (rr - 6f);
                        if (i > 0)
                        {
                            float a0 = (k - 1f / HamTrailN) * fadeOut, a1 = k * fadeOut;
                            a0 *= a0; a1 *= a1;
                            VTri(pHead, Game.HamBrass.WithAlpha(0.42f * a0), head, Game.HamBrass.WithAlpha(0.42f * a1), inner, Game.HamBrass.WithAlpha(0f));
                            VTri(pHead, Game.HamBrass.WithAlpha(0.42f * a0), inner, Game.HamBrass.WithAlpha(0f), pIn, Game.HamBrass.WithAlpha(0f));
                            Ribbon(pCore, core, 3f + 9f * (k - 1f / HamTrailN), 3f + 9f * k, HamEmber.WithAlpha(0.5f * a0), HamEmber.WithAlpha(0.5f * a1));
                            Ribbon(pHead, head, 1.4f, 1.4f, HamHot.WithAlpha(0.9f * a0), HamHot.WithAlpha(0.9f * a1));
                        }
                        pHead = head; pIn = inner; pCore = core;
                    }
                }
                V2 hd = o + V2.FromAngle(aim + m.A) * (reach * m.K) + new V2(0f, -26f * m.Lift);
                if (m.Pass && !wake)
                    GlowDisc(hd, 30f, HamEmber, 0.55f);
                if (mill && c > cut0 && c < cut1 + 0.2f)  // the Millstone's reach, lit as it goes round
                {
                    float rf = c < cut1 ? Mathf.Clamp01((c - cut0) / 0.08f) : 1f - (c - cut1) / 0.2f;
                    Arc(o, reach * HammerSwingMotion.MillK, 2.5f, Game.HamBrass.WithAlpha(0.35f * rf), 40);
                }
                return;
            }
            // Dust kicked up along the head's path, and the Millstone's ring of dust as it ends.
            uint seed = (uint)(fx.Pos.X * 13f + fx.Pos.Y * 7f) + (uint)step * 101u;
            for (int i = 0; i < 10; i++)
            {
                float ti = Mathf.Lerp(cut0, cut1, (i + Rand01(ref seed)) / 10f), age = c - ti;
                if (age < 0f || age > 0.45f)
                    continue;
                var q = HammerSwingMotion.At(step, ti);
                V2 dir = V2.FromAngle(aim + q.A), side = dir.Orthogonal() * (step == 2 ? 1f : -1f);
                V2 at = o + dir * (reach * q.K) + side * (age * 40f) + new V2(0f, -age * 18f);
                Circle(at, 3f + 5f * age + 2f * Rand01(ref seed), HamDust.WithAlpha(0.5f * (1f - age / 0.45f)), 8);
            }
            if (mill && c > cut1 && c < cut1 + 0.4f)
            {
                float u = (c - cut1) / 0.4f;
                Arc(o, reach * HammerSwingMotion.MillK * (0.95f + 0.25f * u), 6f * (1f - u) + 1f, HamDust.WithAlpha(0.45f * (1f - u)), 40);
            }
            if (m.Pass)  // two lagging ghosts of the head
                for (int g = 2; g >= 1; g--)
                {
                    var gp = HammerSwingMotion.At(step, c - 0.025f * g);
                    if (gp.Pass)
                        HammerAt(o, aim + gp.A, gp.Lift, reach * gp.K, 0.32f / g, false, arm, 1f, 1f);
                }
            HammerAt(o, aim + m.A, m.Lift, reach * m.K, 1f, true, arm, 1f, 1f);
            if (owner != null)
                hamShown[id] = m.A;
            if (mill && id == game.MyId && c >= cut0 && hamKicked.Add(fx))
            {
                hamKicked.RemoveWhere(e => e.T >= e.Dur || !game.Effects.Contains(e));
                Shake(0.08f);  // the Millstone winds into its spin
            }
        }

        /// Visual effects off: the swept part of the arc, plain.
        void DrawHamStepPlain(V2 o, float aim, float reach, int step, float c)
        {
            float cut0 = HammerSwingMotion.CutStart(step), cut1 = HammerSwingMotion.CutEnd(step);
            if (c < cut0 || c > cut1 + 0.15f)
                return;
            float a0 = HammerSwingMotion.At(step, cut0 + 0.0001f).A, a1 = HammerSwingMotion.At(step, Mathf.Min(c, cut1)).A;
            float r = reach * (step == 3 ? HammerSwingMotion.MillK : 1f), fade = c > cut1 ? 1f - (c - cut1) / 0.15f : 1f;
            Arc(o, r, 3f, Game.HamBrass.WithAlpha(0.8f * fade), 24, aim + Mathf.Min(a0, a1), Mathf.Abs(a1 - a0));
        }

        /// A Swing stance hit (FxKind.HammerSwingHit): a star of short bright streaks round where it landed.
        void DrawHamHitFx(Effect fx)
        {
            float u = Mathf.Clamp01(fx.T / fx.Dur), heavy = Mathf.RoundToInt(fx.Pos2.Y) == 3 ? 1.4f : 1f;
            for (int i = 0; i < 6; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 6f + fx.Pos.X * 0.01f);
                float r0 = 8f + 18f * u * heavy, r1 = r0 + 10f * (1f - u) * heavy;
                Line(fx.Pos + d * r0, fx.Pos + d * r1, 2f, HamHot.WithAlpha(1f - u));
            }
        }

        /// The new effect's feel (from EffectFeel, Juice.cs): the flip's sparks, a hit's sparks and ring, and your own kicks.
        void HamFeel(Effect fx, Player me)
        {
            if (fx.Kind == FxKind.HammerStance)
            {
                Sparks(fx.Pos, Game.HamBrass, 14, 170f, 0.35f, 2.2f);
                if (me != null && Mathf.RoundToInt(fx.Pos2.X) == me.Id)
                    Shake(0.05f);
                return;
            }
            if (fx.Kind != FxKind.HammerSwingHit)
                return;
            bool heavy = Mathf.RoundToInt(fx.Pos2.Y) == 3;
            Sparks(fx.Pos, Game.HamSpark, heavy ? 18 : 11, heavy ? 340f : 280f, 0.4f, 2.4f);
            Ring(fx.Pos, heavy ? 44f : 34f, 0.25f, HamHot);
            if (me != null && Mathf.RoundToInt(fx.Pos2.X) == me.Id)
            {
                float more = Mathf.Min(3f, Mathf.Max(0f, fx.Radius - 1f));
                Hold(heavy ? 0.05f : 0.03f, 0.15f);
                Shake((heavy ? 0.12f : 0.07f) + 0.015f * more);
            }
        }
    }
}
