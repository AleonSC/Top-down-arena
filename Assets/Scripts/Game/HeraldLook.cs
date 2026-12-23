using UnityEngine;

namespace Arena
{
    /// How the Storm Herald's fight looks (Herald.cs): rain and wind streaks in the Gale, a darker sky in the
    /// Supercell, lightning rods and the arcs between them, ball lightning and its arcs, the Conductor's ring, the
    /// last stand's spokes, and the glow round the Herald itself (its body: HeraldBodyLook.cs). Built from the mockup in
    /// Docs/Mockups/storm-herald-3-phase.html.
    public partial class ArenaApp
    {
        static readonly Rgba StormBlue = new Rgba(0.56f, 0.82f, 1f);
        static readonly Rgba StormWhite = new Rgba(0.85f, 0.93f, 1f);
        static readonly Rgba StormViolet = new Rgba(0.75f, 0.6f, 1f);

        static Enemy FindHerald(Game g)
        {
            foreach (var e in g.Enemies.Values)
                if (e.Type == EnemyType.StormHerald && e.Herald != null && !g.IsSpawning(e))
                    return e;
            return null;
        }

        /// On the floor: the Supercell's dark sky, then rain (slanting with the Gale's wind) and wind streaks.
        void DrawHeraldFloor(float t)
        {
            var e = FindHerald(game);
            if (e == null)
                return;
            var s = e.Herald;
            V2 lo = game.BossLo, hi = game.BossHi;  // over the arena's box (the hub's when none is up)
            float bw = hi.X - lo.X, bh = hi.Y - lo.Y, more = bw * bh / (Game.Width * Game.Height);  // (a bigger arena: as much rain to the square)
            if (s.Stage == HeraldStage.Supercell && s.TransT <= 0f)
                FillRect(lo.X, lo.Y, bw, bh, new Rgba(0.02f, 0.01f, 0.06f, 0.35f));
            if (s.Stage == HeraldStage.Gathering || s.TransT > 0f)
                return;
            float wind = s.Wind;
            float slant = s.Stage == HeraldStage.Gale ? wind * 24f : 6f;
            var rain = new Rgba(0.6f, 0.72f, 0.95f, 0.16f);
            for (int k = 0, n = Mathf.RoundToInt(90f * more); k < n; k++)
            {
                float x = lo.X + Fmod(k * 197f + t * (s.Stage == HeraldStage.Gale ? wind * 260f : 40f), bw + 200f) - 100f;
                float y = lo.Y + Fmod(k * 131f + t * 700f, bh + 100f) - 50f;
                Line(new V2(x, y), new V2(x + slant, y + 26f), 1.5f, rain);
            }
            if (s.Stage != HeraldStage.Gale || s.Wind == 0)
                return;
            var streak = new Rgba(0.75f, 0.85f, 1f, 0.2f);
            for (int k = 0, n = Mathf.RoundToInt(24f * more); k < n; k++)
            {
                float y = lo.Y + 60f + (k * 37f) % (bh - 120f), sp = 300f + (k % 5) * 60f;
                float x = lo.X + Fmod(k * 271f + t * sp * wind, bw + 300f) - 150f;
                Line(new V2(x, y), new V2(x + wind * (60f + (k % 3) * 30f), y), 2f, streak);
            }
        }

        static float Fmod(float a, float b) => MathX.Fmod(a, b);

        /// Over the floor, under the enemies: rods and their arcs, ball lightning's arcs, the Conductor, the spokes.
        void DrawHeraldHazards(float t)
        {
            var e = FindHerald(game);
            int seed = (int)(t * 14f);
            // Ball lightning arcs to its neighbours whenever two are close.
            foreach (var a in EnemiesOf(EnemyType.BallLightning))
            {
                if (a.Type != EnemyType.BallLightning || game.IsSpawning(a))
                    continue;
                foreach (var b in EnemiesOf(EnemyType.BallLightning))
                    if (b.Type == EnemyType.BallLightning && b.Id > a.Id && !game.IsSpawning(b) && a.Disp.DistanceTo(b.Disp) < Game.BallArcRange)
                        DrawBolt(a.Disp, b.Disp, 2.5f, new Rgba(0.7f, 0.86f, 1f), seed + a.Id * 7 + b.Id);
            }
            if (e == null)
                return;
            var s = e.Herald;
            // Rods: a marked spot while one falls, then the rod.
            foreach (var r in s.Rods)
            {
                if (r.Fall > 0f)
                {
                    float k = 1f - Mathf.Clamp01(r.Fall / Game.RodFall);
                    Circle(r.Pos, 26f * (0.4f + 0.6f * k), new Rgba(0f, 0f, 0f, 0.3f + 0.3f * k), 16);
                    Arc(r.Pos, 26f, 2f, StormBlue.WithAlpha(0.8f), 20);
                    Circle(r.Pos - new V2(0f, (1f - k) * 300f), 6f, StormWhite.WithAlpha(k), 10);
                    continue;
                }
                Circle(r.Pos + new V2(0f, 6f), 12f, new Rgba(0f, 0f, 0f, 0.45f), 14);
                PvThingUp(r.Pos + new V2(0f, 4f), 11f);  // (the 3D view: it stands up, Views/Models/ReliefThings.cs)
                FillRect(r.Pos.X - 5f, r.Pos.Y - 30f, 10f, 34f, new Rgba(0.29f, 0.35f, 0.46f));
                Circle(r.Pos - new V2(0f, 32f), 14f, StormBlue.WithAlpha(0.25f), 14);
                Circle(r.Pos - new V2(0f, 32f), 7f + 1.5f * Mathf.Sin(t * 12f + r.Pos.X), StormWhite, 12);
                PvFloor();
            }
            // Arcs: a dashed flicker first, then the bolt.
            foreach (var a in s.Arcs)
            {
                if (a.A >= s.Rods.Count || a.B >= s.Rods.Count)
                    continue;
                V2 pa = s.Rods[a.A].Pos - new V2(0f, 32f), pb = s.Rods[a.B].Pos - new V2(0f, 32f);
                if (a.T < a.Warn)
                {
                    if (Mathf.Sin(t * 50f) > -0.2f)
                        DashedLine(pa, pb, 2f, new Rgba(0.63f, 0.82f, 1f, 0.25f + 0.35f * a.T / a.Warn));
                }
                else if (Game.ArcLiveNow(a))
                    DrawBolt(pa, pb, 4f, StormWhite, seed + a.A * 11 + a.B);
            }
            // The Conductor's ring follows the marked player.
            Player c;
            if (s.CondId != 0 && game.Players.TryGetValue(s.CondId, out c) && !c.Downed)
            {
                float k = 1f - Mathf.Clamp01(s.CondT / Game.ConductorTime);
                Circle(c.Disp, Game.ConductorRadius, StormViolet.WithAlpha(0.05f + 0.08f * k), 48);
                float blink = 0.6f + 0.4f * Mathf.Sin(t * (10f + 20f * k));
                for (int i = 0; i < 24; i += 2)  // a dashed ring, turning
                    Arc(c.Disp, Game.ConductorRadius, 3f, StormViolet.WithAlpha(blink), 4, t + MathX.Tau * i / 24f, MathX.Tau / 24f);
                for (int i = 0; i < 3; i++)  // sparks crawling over the marked player
                {
                    V2 p0 = c.Disp + V2.FromAngle(t * 9f + i * 2.1f) * 16f;
                    DrawBolt(p0, p0 + V2.FromAngle(t * 23f + i) * 12f, 1.5f, StormViolet, seed + i);
                }
            }
            // The last stand: four spokes turning round the Herald.
            if (s.Stage == HeraldStage.LastStand && s.TransT <= 0f)
                for (int k = 0; k < 4; k++)
                {
                    V2 tip = e.Disp + V2.FromAngle(s.Spin + k * MathX.Pi / 2f) * Game.SpokeLength;
                    DrawBolt(e.Disp, tip, 4f, new Rgba(0.83f, 0.55f, 1f), seed + k * 13, 18);
                }
        }

        /// Jagged lightning from a to b: a soft glow and a bright core. `seed` keeps its shape for a few frames.
        void DrawBolt(V2 a, V2 b, float width, Rgba col, int seed, int segments = 0)
        {
            int n = segments > 0 ? segments : Mathf.Max(4, (int)(a.DistanceTo(b) / 40f));
            V2 side = (b - a).Normalized().Orthogonal(), prev = a;
            for (int k = 1; k <= n; k++)
            {
                float j = k == n ? 0f : (Mathf.Abs(Mathf.Sin(seed * 12.9898f + k * 78.233f) * 43758.5453f) % 1f - 0.5f) * 36f;
                V2 pt = V2.Lerp(a, b, k / (float)n) + side * j;
                Line(prev, pt, width * 3.5f, col.WithAlpha(0.22f));
                Line(prev, pt, width, col);
                prev = pt;
            }
        }

        void DashedLine(V2 a, V2 b, float width, Rgba col)
        {
            float len = a.DistanceTo(b);
            V2 dir = (b - a) / Mathf.Max(1f, len);
            for (float d = 0f; d < len; d += 22f)
                Line(a + dir * d, a + dir * Mathf.Min(len, d + 10f), width, col);
        }

        /// Under the Herald's body (HeraldBodyLook.cs): its storm glow and, in the Gale, a wind sock of streaks.
        void DrawHeraldUnderlay(Enemy e, V2 pos, float r, float t)
        {
            var s = e.Herald;
            int stage = s == null ? 0 : (int)s.Stage;
            Circle(pos, r + 30f, (stage >= 2 ? StormViolet : StormBlue).WithAlpha(0.1f + 0.05f * Mathf.Sin(t * 6f)), 28);  // its storm glow
            if (s != null && s.Wind != 0 && s.TransT <= 0f)  // a wind sock of streaks off its body
                for (int k = 0; k < 3; k++)
                    Line(pos + new V2(-s.Wind * r * 0.5f, (k - 1) * 12f), pos + new V2(s.Wind * (r + 30f + 10f * Mathf.Sin(t * 8f + k)), (k - 1) * 12f), 2f, StormWhite.WithAlpha(0.35f));
        }

        /// Ball lightning's body: a bright core that flickers faster as it's about to pop.
        void DrawBallLightning(Enemy e, V2 pos, float r, float t)
        {
            if (PvSculpted(e))
                return;  // (its figure: Views/Models/SculptedFixtures.cs)
            Circle(pos, r + 11f, StormBlue.WithAlpha(0.18f), 18);
            Circle(pos, r * 0.5f, Rgba.White, 12);
            float age = e.T;
            if (age > Game.BallLife - 0.7f)
                Arc(pos, r + 7f, 2f, Rgba.White.WithAlpha(0.5f + 0.5f * Mathf.Sin(t * 40f)), 18);
            DrawBolt(pos + V2.FromAngle(t * 11f + e.Id) * r, pos + V2.FromAngle(t * 11f + e.Id + 2f) * (r + 6f), 1.5f, StormWhite, (int)(t * 20f) + e.Id, 3);
        }
    }
}
