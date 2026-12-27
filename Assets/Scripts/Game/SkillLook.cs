using UnityEngine;

namespace Arena
{
    /// How the skill rewards look (Docs/SkillRewards.md): the perfect dodge's afterimage with its ring, a counter hit's burst, the
    /// broken ring round an enemy left open by a perfect parry (Core/PerfectDodge.cs, CounterHits.cs), the words over your own ones,
    /// the Flow bar on the HUD (HudModes.cs; Core/Flow.cs) and the boss grades' stamps (Core/BossGrades.cs).
    public partial class ArenaApp
    {
        static readonly Rgba DodgeIce = new Rgba(0.75f, 0.96f, 1f), CounterHot = new Rgba(1f, 0.62f, 0.25f), OpenGold = new Rgba(1f, 0.86f, 0.42f);

        // --- In the world -------------------------------------------------------------------------------

        /// A perfect dodge (Pos the spot left, Pos2 the player's id and aim): their afterimage splits in two where the hit went
        /// through, and a ring opens round it.
        void DrawPerfectDodgeFx(Effect fx, float f, float t)
        {
            Player p;
            if (!game.Players.TryGetValue((int)fx.Pos2.X, out p))
                return;
            float fade = 1f - f, e = EaseOut3(f);
            Rgba col = fx.Color.WithAlpha(1f);
            V2 keepAt = p.Disp, side = V2.FromAngle(fx.Pos2.Y).Orthogonal();
            float keepAim = p.Aim, r = p.Def.BodyR;
            p.Aim = fx.Pos2.Y;
            for (int i = -1; i <= 1; i += 2)
            {
                p.Disp = fx.Pos + side * (i * 9f * e);
                DrawPlayerModel(p, r, t, col.Mix(DodgeIce, 0.6f).WithAlpha(0.5f * fade * fade));
            }
            p.Disp = keepAt;
            p.Aim = keepAim;
            IndRim(fx.Pos, r + 4f + 26f * e, 3f * fade + 0.4f, DodgeIce.WithAlpha(fade), 32, 2f + 10f * fade);  // (Views/Models/Indicators.cs)
            IndRim(fx.Pos, r + 2f + 14f * e, 1.6f * fade + 0.3f, col.WithAlpha(0.8f * fade), 28, 1f + 5f * fade);
            if (f < 0.6f)  // a thin line through the split, the way the hit went
            {
                float k = 1f - f / 0.6f;
                V2 d = V2.FromAngle(fx.Pos2.Y) * (r + 18f + 24f * e);
                Line(fx.Pos - d, fx.Pos + d, 2.2f * k, Rgba.White.WithAlpha(0.9f * k));
            }
            // The dodge given back: a mark running round the player's own feet, wherever they are now.
            IndClock(p.Disp, r + 7f, 2.4f, DodgeIce.WithAlpha(0.9f * fade), Mathf.Clamp01(f * 2.2f), 28);
        }

        /// A counter hit (Pos the enemy, Radius its size, Pos2 the player's id and the way the hit went): a hard white star and four
        /// chips flung out, over a ring that snaps shut on it.
        void DrawCounterHitFx(Effect fx, float f)
        {
            float fade = 1f - f, e = EaseOut3(f), r = fx.Radius;
            if (f < 0.35f)
            {
                float k = 1f - f / 0.35f;
                for (int i = 0; i < 4; i++)
                {
                    V2 d = V2.FromAngle(fx.Pos2.Y + MathX.Pi / 4f + i * MathX.Pi / 2f), s = d.Orthogonal();
                    float len = r * (i % 2 == 0 ? 2.1f : 1.5f) * (0.7f + 0.3f * k);
                    VTri(fx.Pos + s * (5f * k), Rgba.White.WithAlpha(k), fx.Pos + d * len, CounterHot.WithAlpha(k), fx.Pos - s * (5f * k), Rgba.White.WithAlpha(k));
                }
            }
            IndRim(fx.Pos, r + 18f - 12f * e, 3.5f * fade + 0.5f, CounterHot.WithAlpha(fade), 28, 2f + 10f * fade);  // (Views/Models/Indicators.cs)
            for (int i = 0; i < 8; i++)
            {
                float an = fx.Pos2.Y + (Hash01(i * 2.7f) - 0.5f) * 2.2f;
                V2 d = V2.FromAngle(an), at = fx.Pos + d * (r + (24f + 46f * Hash01(i * 1.3f + 0.6f)) * e);
                Line(at - d * (9f * fade), at, 2.2f * fade + 0.3f, (i % 3 == 0 ? Rgba.White : CounterHot).WithAlpha(fade));
            }
        }

        /// The additive pass: both effects' burst of light.
        void DrawSkillGlow()
        {
            foreach (var fx in FxOf(FxKind.PerfectDodge))
                if (fx.T < 0.3f)
                    GlowDisc(fx.Pos, 44f, DodgeIce, 0.45f * (1f - fx.T / 0.3f));
            foreach (var fx in FxOf(FxKind.CounterHit))
                if (fx.T < 0.25f)
                    GlowDisc(fx.Pos, fx.Radius + 30f, CounterHot, 0.6f * (1f - fx.T / 0.25f));
        }

        /// Round an enemy left open by a perfect parry: a broken gold ring, its pieces turning, and cracks through its middle (the 3D view's: ElOpened,
        /// Views/Models/EffectsStatus.cs).
        void DrawOpenMark(V2 pos, float r, float t)
        {
            float beat = 0.75f + 0.25f * Mathf.Sin(t * 11f), rr = r + 7f;
            for (int i = 0; i < 4; i++)
            {
                float a = t * 1.6f + i * MathX.Pi / 2f, off = i % 2 == 0 ? 2.5f : 0f;
                Arc(pos, rr + off, 2.6f, OpenGold.WithAlpha(beat), 8, a, 0.95f);
            }
            DrawOpenCrack(pos, r, 1.8f, OpenGold.WithAlpha(0.85f * beat));
        }

        /// The crack through it, `w` px wide.
        void DrawOpenCrack(V2 pos, float r, float w, Rgba col)
        {
            V2 last = pos - V2.FromAngle(0.6f) * (r * 0.8f);
            for (int i = 1; i <= 4; i++)
            {
                V2 next = pos + V2.FromAngle(0.6f) * (r * (0.4f * i - 0.8f)) + V2.FromAngle(0.6f).Orthogonal() * (i == 4 ? 0f : (i % 2 == 0 ? 0.22f : -0.22f) * r);
                Line(last, next, w, col);
                last = next;
            }
        }

        // --- Over the world -----------------------------------------------------------------------------

        /// The word over your own perfect dodge and counter hits, rising and fading.
        void DrawSkillWords()
        {
            foreach (var fx in game.Effects)
            {
                bool dodge = fx.Kind == FxKind.PerfectDodge;
                if (!dodge && fx.Kind != FxKind.CounterHit || (int)fx.Pos2.X != game.MyId)
                    continue;
                float f = Mathf.Clamp01(fx.T / Mathf.Max(0.01f, fx.Dur)), a = Mathf.Clamp01((1f - f) * 2.5f);
                V2 at = ToUi(fx.Pos);
                float y = at.Y - (dodge ? 34f : fx.Radius * UiWorldScale + 26f) - 14f * EaseOut3(f);
                Ui.Shadowed(new Rect(at.X - 120f, y - 11f, 240f, 22f), dodge ? "PERFECT" : "COUNTER", f < 0.12f ? 19 : 16, (dodge ? DodgeIce : CounterHot).ToColor().WithAlpha(a));
            }
        }

        // --- The Flow bar ---------------------------------------------------------------------------------------

        readonly HudText flowText = new HudText();

        /// The score multiplier your Flow gives ("x2.4"), and the bar's colour: the HUD's ink, warming to gold (beating when full).
        string FlowWord(Player p)
        {
            int tenths = Mathf.RoundToInt(Game.FlowMult(p) * 10f);
            return flowText.Cached(tenths) ?? flowText.Set("x" + (tenths / 10f).ToString("0.0"));
        }

        Color FlowColor(Player p)
        {
            float k = p.Flow / Game.FlowMax;
            Color c = k <= 0f ? MiniDim : Color.Lerp(CrtStyle.Ink, CrtStyle.Gold, Mathf.Clamp01(k * 1.5f - 0.2f));
            return p.Flow >= Game.FlowMax - 0.5f && !FxCalm ? Color.Lerp(c, Color.white, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 7f)) : c;
        }

        /// The Flow bar's cells; what a hit just took lingers in red for a moment.
        void FlowCells(Player p, Rect r, int n, float a)
        {
            p.FlowSeen = p.FlowSeen < p.Flow ? p.Flow : Mathf.MoveTowards(p.FlowSeen, p.Flow, Time.unscaledDeltaTime * 45f);
            float k = p.Flow / Game.FlowMax, seen = p.FlowSeen / Game.FlowMax, cw = (r.width - 2f * (n - 1)) / n;
            Color lit = FlowColor(p);
            for (int i = 0; i < n; i++)
            {
                float at = (i + 0.5f) / n;
                Color c = at <= k ? lit : at <= seen ? CrtStyle.HudDanger : lit.ScaleAlpha(0.18f);
                Ui.Fill(new Rect(r.x + i * (cw + 2f), r.y, cw, r.height), c.ScaleAlpha(a));
            }
        }

        // --- Boss grades --------------------------------------------------------------------------------

        static Color GradeColor(BossGrade g) => g == BossGrade.Flawless ? Color.Lerp(CrtStyle.Gold, Color.white, 0.35f) : g == BossGrade.S ? CrtStyle.Gold
            : g == BossGrade.A ? CrtStyle.Good : g == BossGrade.B ? CrtStyle.Steel : CrtStyle.Muted;

        /// Your grade for the boss just beaten (None on any other wave).
        BossGrade MyGrade()
        {
            var line = game.WaveReport == null || !game.BossNow ? null : game.WaveReport.For(game.MyId);
            return line == null ? BossGrade.None : line.Grade;
        }

        /// A grade stamped in a double frame, a little askew in its box: a letter, or FLAWLESS across a wider one. `t` seconds since it
        /// landed: it drops in big, with a flash.
        void DrawGradeStamp(Vector2 mid, BossGrade g, int size, float t, bool calm)
        {
            if (g == BossGrade.None || t < 0f)
                return;
            float q = calm ? 1f : Mathf.Clamp01(t / 0.22f), s = 1f + 0.9f * (1f - WcEase(q)), a = Mathf.Clamp01(q * 1.6f);
            string text = Game.GradeName(g).ToUpperInvariant();
            int fs = Mathf.RoundToInt(size * s);
            float w = (g == BossGrade.Flawless ? Ui.TextWidth(text, size, true) + size * 0.9f : size * 1.5f) * s, h = size * 1.4f * s;
            var c = GradeColor(g);
            var r = new Rect(mid.x - w / 2f, mid.y - h / 2f, w, h);
            Ui.Fill(r, Color.Lerp(CrtStyle.Bg, c, 0.14f).WithAlpha(0.92f * a));
            CrtKit.Frame(r, 2f, c.WithAlpha(a));
            CrtKit.Frame(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), 1f, c.WithAlpha(0.55f * a));
            CrtUi.Text(r, text, fs, c.WithAlpha(a), TextAnchor.MiddleCenter, true, calm);
            float flash = calm ? 0f : 1f - Mathf.Clamp01((t - 0.2f) / 0.3f);
            if (t > 0.2f && flash > 0f)
                Ui.Fill(r, new Color(1f, 1f, 1f, 0.5f * flash));
        }
    }
}
