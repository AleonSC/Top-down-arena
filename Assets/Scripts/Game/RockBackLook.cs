using UnityEngine;

namespace Arena
{
    /// Somebody too heavy to move, pushed or pulled (FxKind.RockBack; rules: Core/RockBack.cs): the figure tips back on the heel it's driven onto and comes down again,
    /// slower and heavier than the flinch a blow gives (Bodies.cs: EnemyLean adds the two), with dust off that heel and grit off the floor where the other foot comes down.
    public partial class ArenaApp
    {
        const float RockKick = 9.5f, RockSpring = 150f, RockDamp = 11f, RockMost = 0.55f;  // (RockKick: how fast the hardest tips it; RockMost: radians, about 30 degrees)
        const float RockHeel = 0.55f;  // how far off its middle the heel is, against its radius

        /// Juice's new-effects pass.
        void RockSee(Effect fx, Player me)
        {
            if (fx.Kind != FxKind.RockBack || !seenEnemies.TryGetValue((int)fx.Pos2.Y, out var s) || s.E == null)
                return;
            var e = s.E;
            V2 way = V2.FromAngle(fx.Pos2.X);
            float hard = Mathf.Clamp01(fx.Radius);
            s.RockV += way * (RockKick * hard * flinchK);
            if (FxCalm)
                return;
            V2 heel = e.Disp + way * (e.Radius * 0.75f), side = way.Orthogonal();
            int n = 3 + (int)(9f * hard);
            for (int i = 0; i < n; i++)
            {
                float u = Rnd(-1f, 1f), life = Rnd(0.35f, 0.75f);
                AddPart(new Part { Kind = PDust, Pos = heel + side * (u * e.Radius * 0.6f), Vel = way * Rnd(20f, 50f + 90f * hard) + side * (u * 60f), Life = life, Max = life,
                    Size = Rnd(4f, 6f + 5f * hard), Col = new Rgba(0.62f, 0.6f, 0.64f, 0.45f) });
            }
            if (hard > 0.6f && me != null && trauma < 0.3f && me.Pos.DistanceTo(fx.Pos) < 700f)
                Shake(0.1f * hard);
        }

        /// SeeEnemy, after the flinch: the spring that brings it down on both feet again.
        void RockOn(Enemy e, EnemySeen s, float dt)
        {
            if (s.Rock.LengthSq < 1e-6f && s.RockV.LengthSq < 1e-4f)
            {
                s.Rock = s.RockV = V2.Zero;
                return;
            }
            bool up = s.Rock.Dot(s.RockV) > 0f;
            while (dt > 0f)
            {
                float h = Mathf.Min(dt, 1f / 60f);
                s.RockV += (s.Rock * -RockSpring - s.RockV * RockDamp) * h;
                s.Rock = (s.Rock + s.RockV * h).LimitLength(RockMost);
                dt -= h;
            }
            if (!up || s.RockTop < s.Rock.Length)
                s.RockTop = Mathf.Max(s.RockTop, s.Rock.Length);
            if (!up && s.Rock.Length < 0.05f && s.RockTop > 0.18f)  // (the foot it was lifted off comes down)
            {
                if (!FxCalm)
                    Puff(e.Disp - s.RockV.Normalized() * (e.Radius * -0.6f), s.RockV.Normalized() * -1f, 5);
                s.RockTop = 0f;
            }
        }

        /// EnemyLean: tipped about the heel, `tip` (the flinch's) on top.
        void RockLean(Enemy e, EnemySeen s)
        {
            float a = s.Rock.Length, c = Mathf.Cos(a), k = Mathf.Sin(a), t = s.Tip.Length;
            V2 way = a > 1e-4f ? s.Rock / a : new V2(1f, 0f);
            Vector3 up = new Vector3(way.X * k + s.Tip.X, way.Y * k + s.Tip.Y, c - 0.3f * t);
            M3Lean(Tipped(new V2(1f, 0f), way, c, k), Tipped(new V2(0f, 1f), way, c, k), up, new Vector3(way.X * (1f - c), way.Y * (1f - c), k) * (e.Radius * RockHeel));
        }
    }
}
