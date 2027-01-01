using UnityEngine;

namespace Arena
{
    /// Living Bolt's plain look (Core/LivingBolt.cs): circles and lines, for Visual effects off and the view from above (retired). The ball lightning itself is the
    /// 3D view's (Views/Models/BallLightning.cs). Also what both share: whose body is hidden (BoltHides) and the share of the time left (BoltLeft).
    public partial class ArenaApp
    {
        bool BoltPlain => !fxOn || !In3D;

        /// You are the ball: no body.
        bool BoltHides(Player p) => !BoltPlain && Game.BoltCharged(p);

        /// The share of the ball's time left, 0..1 (for the gold ring).
        static float BoltLeft(Player p)
        {
            float total = p.BoltAge + p.BoltT - Game.BoltChannel;
            return total > 0.01f ? Mathf.Clamp01(p.BoltT / total) : 0f;
        }

        /// WorldRenderer.DrawPlayerAuras: the channel's ring closing in; then the ball round you, the slam's ring and the time left.
        void DrawLivingBoltAura(Player p, float t)
        {
            if (!BoltPlain || !Game.BoltOn(p))
                return;
            float r = p.Def.BodyR;
            V2 c = p.Disp;
            if (!Game.BoltCharged(p))
            {
                float k = Mathf.Clamp01(p.BoltAge / Game.BoltChannel);
                Arc(c, r + 6f + 50f * (1f - EaseOut3(k)), 2f, Game.BoltCyan.WithAlpha(0.3f + 0.5f * k), 40);
                return;
            }
            float size = r + 6f + 12f * Game.BoltGrowth(p);
            Circle(c, size, Game.BoltCyan.WithAlpha(0.3f), 28);
            Arc(c, size, 2.5f, Game.BoltWhite.WithAlpha(0.8f), 32);
            IndClock(c, size + 6f, 2.5f, Game.BoltGold.WithAlpha(0.85f), BoltLeft(p), 32);
            if (Game.BoltEnding(p))
                Arc(c, Game.BoltSlamRadius, 3f, Game.BoltCyan.WithAlpha(0.9f), 48);
        }

        /// WorldEffects.cs: FxKind.LivingBolt, one hop.
        void DrawLivingBoltFx(Effect fx)
        {
            float f = 1f - Mathf.Clamp01(fx.T / 0.35f);
            if (!BoltPlain || f <= 0f)
                return;
            Line(fx.Pos, V2.Lerp(fx.Pos, fx.Pos2, Game.BoltHeadAt(fx.T)), 2.5f, Game.BoltCyan.WithAlpha(f));
            Arc(fx.Pos2, 14f + 20f * (1f - f), 2f, Game.BoltCyan.WithAlpha(f), 20);
        }

        /// WorldEffects.cs: FxKind.LivingBoltSlam, the end and its small balls.
        void DrawBoltSlamFx(Effect fx)
        {
            if (!BoltPlain)
                return;
            float f = 1f - Mathf.Clamp01(fx.T / 0.5f);
            if (f > 0f)
                Arc(fx.Pos, fx.Radius * EaseOut3(1f - f), 5f * f + 1f, Game.BoltCyan.WithAlpha(f), 48);
            int n = Mathf.RoundToInt(fx.Pos2.Y);
            for (int i = 0; i < n && fx.T < Game.BoltSmallTime; i++)
                Circle(Game.BoltSmallAt(fx.Pos, i, n, fx.T), 7f, Game.BoltWhite.WithAlpha(0.9f), 12);
        }
    }
}
