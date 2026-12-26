using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// How low walls look (Core/LowWalls.cs has the rules): from above a slim slab in the wall colour with a rail down its middle, so it reads as lower than
    /// the walls; in the 3D view a waist-high block (MsLowWall, through the kit). It rises out of the floor when it's built or stands again, and
    /// bursts into slabs when a Heavy or a boss goes through (FxKind.LowWallSmash). Bodies hop over it: Game.LowWallLift, in LiftOf and HeroAloft.
    public partial class ArenaApp
    {
        const int MsLowWallIds = 100000000;  // (over MsThingIds: a zone's id never gets there)
        const float LowWallRise = 0.35f;     // seconds to come up out of the floor

        readonly Dictionary<V2, float> lowUp = new Dictionary<V2, float>();  // when each standing piece came up (Time.time)
        readonly List<V2> lowDown = new List<V2>();
        bool lowFirst;

        /// How far up out of the floor a piece is, 0 to 1.
        float LowWallUp(Solid s)
        {
            if (!lowUp.TryGetValue(s.Pos, out float at))
                lowUp[s.Pos] = at = lowFirst ? Time.time - 1f : Time.time;  // (the first ones seen stand already)
            float k = Mathf.Clamp01((Time.time - at) / LowWallRise);
            return 1f - (1f - k) * (1f - k);
        }

        void DrawLowWalls()
        {
            var walls = game.LowWallsNow;
            if (lowUp.Count > walls.Length)  // (smashed, or another map: it comes up again when it's back)
            {
                lowDown.Clear();
                foreach (var at in lowUp.Keys)
                    if (!System.Array.Exists(walls, w => w.Pos.X == at.X && w.Pos.Y == at.Y))
                        lowDown.Add(at);
                foreach (var at in lowDown)
                    lowUp.Remove(at);
            }
            lowFirst = lowUp.Count == 0;
            foreach (var s in walls)
            {
                if (game.FogHidesStill(s.Pos))
                    continue;
                float up = LowWallUp(s);
                if (MsThings)
                    MsLowWall(s, up);
                else if (Pv3D ? !PvOffScreen(s.Pos.X - s.HW, s.Pos.Y - s.HH, 0f, s.Pos.X + s.HW, s.Pos.Y + s.HH, Game.LowWallHigh) : WallSeen(s.Pos.X - s.HW, s.Pos.Y - s.HH, s.Pos.X + s.HW, s.Pos.Y + s.HH))
                    LowWallFlat(s, up * WallBrightness);
            }
        }

        /// From above: a slab narrower than its body, a crisp edge, and a dashed rail along the top.
        void LowWallFlat(Solid s, float a)
        {
            float x = s.Pos.X - s.HW, y = s.Pos.Y - s.HH, w = s.HW * 2f, h = s.HH * 2f;
            FillRect(x, y, w, h, Slate.WithAlpha(a));
            FillRect(x, y, w, h, Ink.WithAlpha(0.13f * a));
            OutlineRect(x, y, w, h, 7f, Ink.WithAlpha(0.08f * a));
            OutlineRect(x, y, w, h, 1.5f, Ink.WithAlpha(0.7f * a));
            bool tall = s.HH > s.HW;
            V2 along = tall ? new V2(0f, 1f) : new V2(1f, 0f), across = along.Orthogonal();
            float len = Mathf.Max(s.HW, s.HH) - 7f, wide = Mathf.Min(s.HW, s.HH) - 6f;
            int n = Mathf.Max(1, Mathf.RoundToInt(len * 2f / 24f));
            for (int i = 0; i < n; i++)
            {
                V2 p = s.Pos + along * (-len + len * 2f * (i + 0.18f) / n), q = s.Pos + along * (-len + len * 2f * (i + 0.82f) / n);
                Quad(p - across * wide, q - across * wide, q + across * wide, p + across * wide, Ink.WithAlpha(0.3f * a));
                Line(p, q, 2f, NeonCore.WithAlpha(0.85f * a));
            }
        }

        /// The 3D view: a bevelled block on a plinth under a cap, ribbed down its sides, a lit line along both edges of its top.
        void MsLowWall(Solid s, float up)
        {
            float half = Mathf.Max(s.HW, s.HH);
            Rgba ink = Ink;
            int hue = ((int)(ink.R * 15f) << 8) + ((int)(ink.G * 15f) << 4) + (int)(ink.B * 15f);
            int id = MsLowWallIds + ((Mathf.RoundToInt(s.Pos.X) * 7919 + Mathf.RoundToInt(s.Pos.Y) * 104729) & 0x3ffffff);
            if (!MsThingBegin(id, s.Pos, 0f, 1f, ink, half + 12f, hue + ((int)(up * 20f) << 12)))
                return;
            float h = Mathf.Max(2f, Game.LowWallHigh * up), hw = s.HW, hh = s.HH;
            Rgba body = Slate.Mix(ink, 0.08f), cap = Slate.Mix(ink, 0.05f), trim = Slate.Mix(ink, 0.3f), lit = ink.Mix(NeonCore, 0.45f);
            bool tall = hh > hw;
            float thick = Mathf.Min(hw, hh), edge = thick - 2.4f;
            int n = Mathf.Max(1, Mathf.RoundToInt(half / 18f));  // (block by block, half a floor square each: a long face would sort wrongly against its ends)
            float w = half / n;
            msGloss = 0.7f;
            for (int i = 0; i < n; i++)
            {
                float at = -half + w * (2 * i + 1);
                m3Bias = 0f;
                LowWallBox(tall, at, 0f, h * 0.5f, w - 2.4f, thick - 2.2f, h * 0.5f, 1.2f, body);
                m3Bias = 0.5f;
                LowWallBox(tall, at, 0f, 1.7f, w, thick, 1.7f, 0.8f, trim);
                LowWallBox(tall, at - w + 1.3f, 0f, h * 0.5f, 1.3f, thick - 0.9f, h * 0.5f - 1.5f, 0.6f, trim);
                LowWallBox(tall, at + w - 1.3f, 0f, h * 0.5f, 1.3f, thick - 0.9f, h * 0.5f - 1.5f, 0.6f, trim);
                m3Bias = 1f;
                LowWallBox(tall, at, 0f, h - 1.4f, w - 0.2f, thick - 0.4f, 1.5f, 0.6f, cap);
                m3Bias = 2f;
                for (int k = -1; k <= 1; k += 2)
                    LowWallBox(tall, at, k * edge, h + 0.3f, i == 0 || i == n - 1 ? w - 2f : w, 0.8f, 0.5f, 0.2f, lit);
            }
            m3Bias = 0f;
            MsThingEnd();
        }

        /// A box of it: `at` along its length and `off` across it, half as long and thick as `len` and `thick`.
        void LowWallBox(bool tall, float at, float off, float z, float len, float thick, float hz, float round, Rgba col)
        {
            if (tall) MsBox(off, at, z, thick, len, hz, round, col);
            else MsBox(at, off, z, len, thick, hz, round, col);
        }

        /// FxKind.LowWallSmash (Pos its middle, Pos2 half its size): a flash along it, dust, and its slabs thrown out, tumbling and fading.
        void DrawLowWallSmash(Effect fx, float f)
        {
            float hw = fx.Pos2.X, hh = fx.Pos2.Y, a = 1f - f * f, e = 1f - (1f - f) * (1f - f);
            bool tall = hh > hw;
            V2 along = tall ? new V2(0f, 1f) : new V2(1f, 0f), across = along.Orthogonal();
            float len = Mathf.Max(hw, hh);
            if (f < 0.2f)
                Line(fx.Pos - along * len, fx.Pos + along * len, Mathf.Min(hw, hh) * 2.4f, NeonCore.WithAlpha(0.6f * (1f - f / 0.2f)));
            int n = Mathf.Clamp(Mathf.RoundToInt(len * 2f / 11f), 6, 20);
            for (int i = 0; i < n; i++)
            {
                float h1 = Hash01(i * 7.3f + fx.Pos.X), h2 = Hash01(i * 3.1f + fx.Pos.Y + 5f), h3 = Hash01(i * 5.7f + 11f);
                V2 way = (across * ((i & 1) == 0 ? 1f : -1f) + along * (h1 - 0.5f)).Normalized();
                V2 at = fx.Pos + along * (len * (2f * (i + 0.5f) / n - 1f)) + way * ((24f + 52f * h2) * e);
                float size = 4.5f + 5f * h3, spin = h1 * MathX.Tau + (h2 - 0.5f) * 9f * e, z = 6f + (16f + 26f * h3) * 4f * f * (1f - f) * (1f - f * 0.4f);
                if (!fxReduced && (i & 1) == 0)
                    Circle(at, 5f + 9f * e, DustColor.WithAlpha(0.2f * (1f - f)), 10);
                Rgba col = Slate.Mix(Ink, 0.45f).WithAlpha(a);
                if (EfShard(EfV(at, z), size * 1.3f, spin, col, 0.6f))
                    continue;
                V2 u = V2.FromAngle(spin) * size, v = u.Orthogonal() * 0.6f, top = new V2(0f, -z * 0.35f);
                Quad(at - u - v + top, at + u - v + top, at + u + v + top, at - u + v + top, col);
                Line(at - u - v + top, at + u - v + top, 1.3f, Ink.WithAlpha(0.8f * a));
            }
        }
    }
}
