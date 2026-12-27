using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Light on the figures (the 3D view, Settings > Visual effects > Lighting): the frame's shots, muzzle flashes, blasts and fire
    /// (LightingLook.cs, as they light the walls: PvWallLight) and the bosses' beams light the players, enemies and props near them, on the
    /// side that faces them. Each figure takes the FlMost that reach it best and no wall hides; they go in its pose (GmDrawKept), and
    /// Figures.shader lights its corners with them (Lamps). Only on the graphics card: models posed on the processor keep the one light.
    public partial class ArenaApp
    {
        const int FlMost = 3, GmHead = 3 + 2 * FlMost;  // lights a figure (Figures.shader: LAMPS); a pose's texels before its groups (two a light)
        const float FlHeight = 20f;    // px off the floor: about where shots fly and blasts go up
        const float FlReachK = 1.2f;   // against the light's reach on the floor
        const float FlBeamReach = 150f, FlBeamA = 0.5f;
#pragma warning disable 0649, 0414  // Tools/Preview sets it to compare
        static float flStrength = 5f;  // how strongly they light a figure (0: not at all)
#pragma warning restore 0649, 0414
        const float FlFull = 0.5f;     // the most one light adds, against that

        struct FlBeam { public V2 A, B; public Rgba Col; public float K; }
        readonly List<FlBeam> flBeams = new List<FlBeam>();
        bool flOn;  // the arena is being drawn, its lights gathered (not a menu's preview)
        readonly Vector4[] flAt = new Vector4[FlMost], flCol = new Vector4[FlMost];
        readonly float[] flScore = new float[FlMost];

        /// DrawWorldFrame, after DrawLighting: the figures drawn from here are lit.
        void FlBegin(float t)
        {
            flBeams.Clear();
            flOn = Pv3D && LightsLive && flStrength > 0f;
            if (!flOn)
                return;
            foreach (var e in game.Enemies.Values)
            {
                if (e.Hp <= 0f || game.IsSpawning(e))
                    continue;
                switch (e.Type)
                {
                    case EnemyType.Singularity:
                        if (e.Phase == Game.SingLasers)
                            for (int k = 0, n = Game.SingLaserCount(e); k < n; k++)
                                FlRay(e.Disp, laserAngle + MathX.Tau * k / n, 2000f, new Rgba(1f, 0.2f, 0.25f));
                        break;
                    case EnemyType.Pulsar:
                        if (e.Phase == 2)
                            for (int k = 0; k < 2; k++)
                                FlRay(e.Disp, e.Facing + k * MathX.Pi, Game.PulsarBeamLen, InfRed);
                        break;
                    case EnemyType.DualReaper:
                    {
                        var R = game.Reapers;
                        if (R != null && R.Trans == 0 && R.Turn == ReaperTurn.Lasers && !R.Trapped && R.Leap <= 0f && R.Suck <= 0f && R.TurnT > Game.DualLaserWarm)
                            for (int k = 0; k < 2; k++)
                                FlRay(e.Disp, R.Laser + k * MathX.Pi, 1900f, k == 0 ? DawnCol : DuskCol);
                        break;
                    }
                    case EnemyType.Lich:
                        if (e.Lich != null && e.Lich.SweepOn > 1)
                            FlRay(e.Disp, sweepAngle, Game.LichSweepLen, SpiritCol);
                        break;
                }
            }
            if (game.RoomsOn)
                foreach (var tr in game.RoomTrapList)
                    if (tr.Kind == TrapKind.Laser)
                    {
                        var b = RoomTraps.LaserBeam(tr, game.TrapClock);
                        if (b.Live)
                            flBeams.Add(new FlBeam { A = b.A, B = b.B, Col = LaserRed, K = FlBeamA * 0.7f * GlowK });
                    }
        }

        void FlRay(V2 from, float angle, float len, Rgba col) =>
            flBeams.Add(new FlBeam { A = from, B = from + V2.FromAngle(angle) * len, Col = col, K = FlBeamA * GlowK });

        /// The lights on a figure standing at `feet`, into its pose at `o`: from its feet to the light and one over its reach (0: none),
        /// then its colour times its strength.
        void FlPut(int o, V2 feet)
        {
            for (int i = 0; i < FlMost; i++)
            {
                flScore[i] = 0f;
                flAt[i] = flCol[i] = default(Vector4);
            }
            if (flOn)
            {
                for (int i = 0; i < lightTake; i++)
                    FlTake(lightSrc[i].Pos, lightSrc[i].Reach * FlReachK, lightSrc[i].A, lightSrc[i].Col, feet);
                foreach (var b in flBeams)  // a beam lights from where it passes nearest
                {
                    V2 d = b.B - b.A;
                    float u = Mathf.Clamp01(((feet.X - b.A.X) * d.X + (feet.Y - b.A.Y) * d.Y) / Mathf.Max(1f, d.LengthSq));
                    FlTake(b.A + d * u, FlBeamReach, b.K, b.Col, feet);
                }
            }
            for (int i = 0; i < FlMost; i++)
            {
                gmFrame[o + 2 * i] = flAt[i];
                gmFrame[o + 2 * i + 1] = flCol[i];
            }
        }

        /// This light, if it's among the best for a figure at `feet`: the strongest first.
        void FlTake(V2 at, float reach, float a, Rgba col, V2 feet)
        {
            float dx = at.X - feet.X, dy = at.Y - feet.Y, d2 = dx * dx + dy * dy;
            if (d2 >= reach * reach)
                return;
            float fall = 1f - Mathf.Sqrt(d2) / reach, score = a * fall * fall;
            if (score < 0.01f || score <= flScore[FlMost - 1] || d2 > 100f && PvLightBlocked(at, feet))
                return;
            int i = FlMost - 1;
            for (; i > 0 && score > flScore[i - 1]; i--)
            {
                flScore[i] = flScore[i - 1];
                flAt[i] = flAt[i - 1];
                flCol[i] = flCol[i - 1];
            }
            float k = Mathf.Min(FlFull, a) * flStrength;
            flScore[i] = score;
            flAt[i] = new Vector4(dx, dy, FlHeight, 1f / reach);
            flCol[i] = new Vector4(col.R * k, col.G * k, col.B * k, 0f);
        }
    }
}
