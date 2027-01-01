using UnityEngine;

namespace Arena
{
    /// The Acupuncture Needles in the view from above (Core/AcupunctureNeedles.cs, Core/StrawDoll.cs). Drawing only. The 3D view's look is NeedleMoves.cs.
    ///   - a needle in flight: a thin steel shaft with a jade bead handle, a faint trail behind it;
    ///   - needles in a teammate (Player.NeedleN) or an enemy (Enemy.NeedlesIn): stuck at the body's edge pointing out the way they came;
    ///   - DrawNeedlesFlat: rings for the palm thrust's bursts, and for everyone bound to a straw doll.
    public partial class ArenaApp
    {
        static readonly Rgba NeedleSteel = new Rgba(0.8f, 0.85f, 0.84f);

        /// One needle: its point at `tip`, its shaft running back along -dir, `len` long, a bead on the handle.
        void DrawAcuNeedle(V2 tip, V2 dir, float len, Rgba bead, float alpha = 1f)
        {
            V2 handle = tip - dir * len;
            Line(handle, tip, 1.6f, NeedleSteel.WithAlpha(alpha));
            Line(tip - dir * 2.5f, tip, 1f, bead.WithAlpha(alpha));
            Circle(handle, 2.3f, bead.WithAlpha(alpha), 8);
            Circle(handle - dir * 0.6f, 0.8f, Rgba.White.WithAlpha(0.7f * alpha), 4);
        }

        /// A needle in flight (WorldShots.DrawNinjaShot).
        void DrawAcuNeedleShot(Bullet b)
        {
            if (Ef3D)
                return;  // (NeedleMoves.cs)
            V2 dir = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized();
            if (fxOn)
            {
                Line(b.Pos - dir * 30f, b.Pos - dir * 8f, 2.2f, Game.NeedleJade.WithAlpha(0.12f));
                Line(b.Pos - dir * 18f, b.Pos - dir * 6f, 1.6f, Game.NeedleJade.WithAlpha(0.25f));
            }
            DrawAcuNeedle(b.Pos + dir * 4f, dir, 12f, Game.NeedleJade);
        }

        /// Where the k-th needle sits round a body: spread round it, the same each time.
        static float NeedleAngle(int k, int id) => k * 2.4f + id * 0.9f + 0.6f;

        /// Needles in a teammate, healing (WorldRenderer, under the HUD bits).
        void DrawNeedlesInPlayer(Player p, float t)
        {
            float r = p.Def.BodyR;
            V2 c = p.Disp;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 8f);
            if (fxOn)
            {
                Arc(c, r + 4f, 3f, Game.NeedleJade.WithAlpha(0.12f + 0.08f * pulse), 28);
                for (int k = 0; k < 3; k++)  // motes rising off you while it heals
                {
                    float f = MathX.Fmod(t * 1.1f + k * 0.33f + p.Id * 0.3f, 1f);
                    V2 at = c + new V2((k - 1f) * r * 0.5f, r * 0.5f - f * r * 1.8f);
                    Circle(at, 2f * (1f - f) + 0.7f, Game.NeedleJade.WithAlpha(0.8f * (1f - f)), 6);
                }
            }
            for (int k = 0; k < p.NeedleN; k++)
            {
                V2 dir = V2.FromAngle(NeedleAngle(k, p.Id));
                DrawAcuNeedle(c + dir * (r - 3f), dir * -1f, 13f, Game.NeedleJade.Mix(Rgba.White, 0.25f * pulse));
            }
        }

        /// Needles in an enemy (WorldEnemies, next to the stuck stars).
        void DrawNeedlesInEnemy(Enemy e, V2 pos, float r)
        {
            for (int k = 0; k < e.NeedlesIn && k < Game.NeedleMax; k++)
            {
                V2 dir = V2.FromAngle(NeedleAngle(k, e.Id));
                DrawAcuNeedle(pos + dir * (r - 3f), dir * -1f, 14f, Game.NeedleJade);
            }
        }

        void DrawNeedlesFlat()
        {
            foreach (var fx in FxOf(FxKind.NeedleBurst))
                if (fx.Kind == FxKind.NeedleBurst && fx.T < 0.45f)
                    Arc(fx.Pos, fx.Radius % 1000f + 40f * (fx.T / 0.45f), 3f * (1f - fx.T / 0.45f) + 0.5f, Game.NeedleJade.WithAlpha(1f - fx.T / 0.45f), 32);
            foreach (var fx in FxOf(FxKind.DollBind))
                if (fx.Kind == FxKind.DollBind && fx.T < Game.DollStabs[3] && ndSeen.TryGetValue((int)fx.Pos2.Y, out var at) && game.Players.TryGetValue((int)fx.Pos2.X, out var p) && NdDoll(p) != null)
                {
                    Arc(at.At, fx.Radius + 9f, 2f, Game.NeedleBlood.WithAlpha(0.9f), 28);
                    Line(p.Disp, at.At, 1.4f, Game.NeedleBlood.WithAlpha(0.6f));
                }
        }
    }
}
