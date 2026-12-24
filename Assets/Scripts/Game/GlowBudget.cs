using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Crowded lights share a budget, so a dense volley stays a set of shots you can read instead of one white blob over you and the
    /// boss (added light piles up: a Lich's ring whited out 9% of the picture round it). Drawing only. On its own, or with a
    /// neighbour or two, a shot glows as before.
    ///   ShareLights   the dynamic lights (LightingLook.cs): where the drawn ones add up past LightShareA, each gives its part of it
    ///   ShotGlowShare the glow pass's halo on ordinary shots: past GlowShareFrom shots' worth close by, they split it
    public partial class ArenaApp
    {
        const float LightShareA = 0.24f;
        const float GlowShareR = 80f, GlowShareFrom = 1.5f;
        const int GlowShareMost = 40;  // (this many neighbours: dim enough, stop counting)

        readonly float[] lightShare = new float[MaxLights];
        readonly Dictionary<int, int> glowCells = new Dictionary<int, int>();  // cell -> its last shot in glowShots
        struct GlowShot { public V2 Pos; public int Next; }  // Next: the shot before it in the same cell, -1 none
        GlowShot[] glowShots = new GlowShot[256];
        int glowShotN;

        /// The first `n` of lightSrc (this frame's drawn lights) turned down where they pile up.
        void ShareLights(int n)
        {
            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                for (int j = 0; j < n; j++)
                {
                    float d = lightSrc[i].Pos.DistanceTo(lightSrc[j].Pos), reach = lightSrc[j].Reach;
                    if (d < reach)
                        sum += lightSrc[j].A * (1f - d / reach);
                }
                lightShare[i] = sum <= LightShareA ? 1f : Mathf.Max(LightShareA, lightSrc[i].A * 0.5f) / sum;
            }
            for (int i = 0; i < n; i++)
                lightSrc[i].A *= Mathf.Min(1f, lightShare[i]);
        }

        static int GlowCell(int cx, int cy) => unchecked(cx * 7919 ^ cy * 104729);

        /// Glow pass, before the shots: where they all are, in cells GlowShareR wide.
        void CountShotGlows()
        {
            glowCells.Clear();
            glowShotN = 0;
            if (glowShots.Length < game.Bullets.Count)
                glowShots = new GlowShot[game.Bullets.Count * 2];
            foreach (var b in game.Bullets.Values)
            {
                int cell = GlowCell(Mathf.FloorToInt(b.Pos.X / GlowShareR), Mathf.FloorToInt(b.Pos.Y / GlowShareR));
                glowShots[glowShotN] = new GlowShot { Pos = b.Pos, Next = glowCells.TryGetValue(cell, out int last) ? last : -1 };
                glowCells[cell] = glowShotN++;
            }
        }

        /// This shot's part of its full glow, 0..1: it falls smoothly as others come near.
        float ShotGlowShare(Bullet b)
        {
            float worth = 0f;
            int seen = 0, cx = Mathf.FloorToInt(b.Pos.X / GlowShareR), cy = Mathf.FloorToInt(b.Pos.Y / GlowShareR);
            for (int x = cx - 1; x <= cx + 1 && seen < GlowShareMost; x++)
                for (int y = cy - 1; y <= cy + 1 && seen < GlowShareMost; y++)
                    if (glowCells.TryGetValue(GlowCell(x, y), out int i))
                        for (; i >= 0 && seen < GlowShareMost; i = glowShots[i].Next)
                        {
                            float d = b.Pos.DistanceTo(glowShots[i].Pos);
                            if (d >= GlowShareR)
                                continue;
                            worth += 1f - d / GlowShareR;  // (itself: 1)
                            seen++;
                        }
            return worth <= GlowShareFrom ? 1f : GlowShareFrom / worth;
        }
    }
}
