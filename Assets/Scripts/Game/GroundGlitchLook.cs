using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The ground breaking like a bad signal where a blow lands: the Katana's Momentum Burst (KatanaLook.cs). The arena is a program (Views/Arena/ArenaGlitch.cs,
    /// the same dark, cyan and magenta), so its floor doesn't crack: squares of it drop out along jagged paths, their colours pulled apart, rows of it slip
    /// sideways, and it's put back square by square from the rim in. It jumps from picture to picture instead of moving smoothly. Drawing only.
    public partial class ArenaApp
    {
        static readonly Rgba GgVoid = new Rgba(0.03f, 0.055f, 0.085f), GgCyan = new Rgba(0.373f, 0.941f, 1f), GgPink = new Rgba(1f, 0.22f, 0.72f);
        const float GgCell = 5f, GgBeat = 18f;  // a square of the floor; pictures a second
        const int GgArms = 7;
        struct GgSpot { public int X, Y; public float Far; }  // a square that drops out; how far along its path, 0..1
        readonly List<GgSpot> ggSpots = new List<GgSpot>();
        readonly HashSet<int> ggTaken = new HashSet<int>();

        /// On the floor, under everyone (DrawArenaContents).
        void DrawGroundGlitches()
        {
            foreach (var fx in FxOf(FxKind.KatanaBurst))
                if (fx.Kind == FxKind.KatanaBurst)
                    if (GgPick > 0) GroundHolo(fx.Pos, fx.Pos2.Y, fx.Radius, fx.T, fx.Dur); else GroundGlitch(fx.Pos, fx.Pos2.Y, 104f, fx.T, fx.Dur);
        }

        void GroundGlitch(V2 at, float turn, float reach, float age, float life)
        {
            if (age >= life)
                return;
            bool calm = FxCalm;
            int seed = Mathf.RoundToInt(at.X * 7f + at.Y * 131f + turn * 1000f), beat = calm ? 0 : (int)(age * GgBeat);
            float open = calm ? 1f : EaseOut3(Mathf.Clamp01(age / 0.12f)), shut = Mathf.Clamp01((age - 0.3f) / Mathf.Max(0.01f, life - 0.3f)), fade = calm ? 1f - age / life : 1f;
            GgPaths(at, turn, reach, seed);

            // Rows of the floor slipped sideways, the two colours apart.
            for (int i = 0; i < 11 && !calm; i++)
            {
                float y = (Hash01(seed, 900 + i) * 2f - 1f) * reach * 0.85f, half = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y / (reach * reach))) * reach;
                if (Mathf.Abs(y) > reach * open || Hash01(seed + beat, 920 + i) < 0.35f + 0.6f * shut)
                    continue;
                float w = 16f + 44f * Hash01(seed + beat, 940 + i), h = i % 3 == 0 ? 6f : 3f, slip = (Hash01(seed + beat, 960 + i) - 0.5f) * 22f;
                float x = at.X + (Hash01(seed, 980 + i) * 2f - 1f) * (half - w * 0.3f) * 0.7f - w * 0.5f + slip;
                y = Mathf.Floor((at.Y + y) / 3f) * 3f;
                GgBar(x - 4f, y, w, h, GgPink.WithAlpha(0.42f));
                GgBar(x + 4f, y, w, h, GgCyan.WithAlpha(0.42f));
                GgBar(x, y, w, h, GgVoid.WithAlpha(0.72f));
            }

            // The squares that dropped out: first their colours either side, then the dark, then what flickers in it.
            for (int pass = 0; pass < 3; pass++)
                foreach (var s in ggSpots)
                {
                    int id = s.X * 511 + s.Y * 73;
                    float when = (1f - s.Far) * 0.72f + 0.28f * Hash01(seed, id);  // (put back from the rim in)
                    if (s.Far > open || shut > when && !calm)
                        continue;
                    float x = s.X * GgCell, y = s.Y * GgCell, roll = calm ? 0.5f : Hash01(seed + beat * 31, id);
                    bool last = !calm && when - shut < 0.09f;  // lit as it's put back
                    float jolt = age < 0.16f ? 1.7f : 1f, apart = roll < 0.1f ? 6f : 2f * jolt;
                    if (pass == 0)
                    {
                        FillRect(x - apart, y, GgCell, GgCell, GgPink.WithAlpha(0.8f * fade));
                        FillRect(x + apart, y, GgCell, GgCell, GgCyan.WithAlpha(0.8f * fade));
                    }
                    else if (pass == 1)
                        FillRect(x, y, GgCell, GgCell, (last ? GgCyan : GgVoid).WithAlpha((last ? 0.85f : 0.96f) * fade));
                    else if (!last)
                    {
                        if (roll > 0.96f)
                            FillRect(x, y, GgCell, GgCell, Rgba.White.WithAlpha(0.9f * fade));
                        else if (roll > 0.84f)
                            FillRect(x + 1.5f, y + 1.5f, GgCell - 3f, GgCell - 3f, (roll > 0.9f ? GgCyan : GgPink).WithAlpha(0.9f * fade));
                        else
                            FillRect(x, y + 2f, GgCell, 1f, GgCyan.WithAlpha(0.3f * fade));  // (the hologram's lines under the floor)
                    }
                }

            // Loose bits past the cracks, each there for a picture or two.
            for (int i = 0; i < 22 && !calm; i++)
            {
                int b = (beat + i % 3) / 2;
                if (Hash01(seed + b, 700 + i) < 0.4f + 0.6f * shut)
                    continue;
                V2 p = at + V2.FromAngle(Hash01(seed + b, 730 + i) * MathX.Tau) * (reach * (0.35f + 0.85f * Hash01(seed + b, 760 + i)) * open);
                float d = i % 4 == 0 ? GgCell : 3f;
                GgBar(Mathf.Floor(p.X / 3f) * 3f, Mathf.Floor(p.Y / 3f) * 3f, i % 5 == 0 ? d * 3f : d, d, (i % 3 == 0 ? GgPink : i % 3 == 1 ? GgCyan : KatanaBladeSteel).WithAlpha(0.75f));
            }
        }

        /// A piece of it, unless there's no floor there.
        void GgBar(float x, float y, float w, float h, Rgba c)
        {
            if (!FloorTileOnHole(x + w * 0.5f, y + h * 0.5f, 3f))
                FillRect(x, y, w, h, c);
        }

        /// The squares the jagged paths go through, out from where it landed (ggSpots), the same every frame.
        void GgPaths(V2 at, float turn, float reach, int seed)
        {
            ggSpots.Clear();
            ggTaken.Clear();
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    GgTake(at + new V2(dx, dy) * GgCell, 0f);
            for (int k = 0; k < GgArms; k++)
            {
                float an = turn + k * MathX.Tau / GgArms + (Hash01(seed, 10 + k) - 0.5f) * 0.5f, len = reach * (0.62f + 0.38f * Hash01(seed, 30 + k));
                GgPath(at, an, len, 0f, seed + k * 57);
                float fork = 0.35f + 0.25f * Hash01(seed, 50 + k);
                GgPath(at + V2.FromAngle(an) * (len * fork), an + (Hash01(seed, 70 + k) < 0.5f ? -0.85f : 0.85f), len * 0.42f, fork, seed + k * 91 + 7);
            }
        }

        /// One path: straight along the squares for a bit, then a step to the side, like a track on a circuit board.
        void GgPath(V2 at, float an, float len, float from, int seed)
        {
            V2 dir = V2.FromAngle(an), side = dir.Orthogonal(), p = at;
            float off = 0f;
            int n = Mathf.Max(1, (int)(len / (GgCell * 0.5f)));
            for (int j = 1; j <= n; j++)
            {
                if (j % 7 == 0)
                    off = (Hash01(seed, 100 + j) - 0.5f) * GgCell * 6f;
                float far = (float)j / n;
                V2 to = at + dir * (len * far) + side * off;
                V2 bend = Mathf.Abs(dir.X) > Mathf.Abs(dir.Y) ? new V2(p.X, to.Y) : new V2(to.X, p.Y);  // (square corners)
                far = from + (1f - from) * far;
                GgTake(bend, far); GgTake(to, far);
                if (far < 0.16f)
                    GgTake(to + side * GgCell, far);  // thicker near the blow
                p = to;
            }
        }

        void GgTake(V2 p, float far)
        {
            int x = (int)Mathf.Floor(p.X / GgCell), y = (int)Mathf.Floor(p.Y / GgCell);
            if (ggTaken.Add(x * 100003 + y) && !FloorTileOnHole((x + 0.5f) * GgCell, (y + 0.5f) * GgCell, 3f))
                ggSpots.Add(new GgSpot { X = x, Y = y, Far = Mathf.Min(1f, far) });
        }
    }
}
