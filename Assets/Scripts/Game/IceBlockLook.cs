using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The faceted block of ice round a frozen enemy, seen from above, and when each one froze (its countdown ring; the 3D view's block uses it too).
    public partial class ArenaApp
    {
        const float IceBlockTime = 3f;  // the ring counts this long a freeze down
        static readonly Rgba IceBlockPale = new Rgba(0.88f, 0.96f, 1f);
        readonly Dictionary<int, Vector2> frozenSeen = new Dictionary<int, Vector2>();  // per enemy: when it froze and last frame

        /// A frozen enemy's faceted ice block, with a ring counting its freeze down (WorldEnemies.cs; the 3D view: Views/Models/EffectsIce.cs).
        void DrawIceBlockFacets(Enemy e, V2 pos, float r, float t)
        {
            frozenSeen.TryGetValue(e.Id, out var seen);
            float start = seen.x;
            if (t - seen.y > 0.5f || start <= 0f)
                start = t;  // newly frozen
            frozenSeen[e.Id] = new Vector2(start, t);
            float left = Mathf.Clamp01(1f - (t - start) / IceBlockTime);
            float s = r + 13f;
            V2[] h = new V2[6];
            for (int i = 0; i < 6; i++)
                h[i] = pos + V2.FromAngle(0.5f + MathX.Tau * i / 6f) * s;
            SetColor(new Rgba(0.75f, 0.92f, 1f, 0.55f));
            for (int i = 0; i < 6; i++)
                Tri(pos, h[i], h[(i + 1) % 6]);
            for (int i = 0; i < 6; i++)
                Line(h[i], h[(i + 1) % 6], 2f, Rgba.White.WithAlpha(0.9f));
            SetColor(new Rgba(1f, 1f, 1f, 0.3f));
            Tri(pos + new V2(-s * 0.5f, -s * 0.85f), pos + new V2(0f, -s * 0.2f), pos + new V2(-s * 0.9f, -s * 0.1f));
            SetColor(new Rgba(0.24f, 0.47f, 0.75f, 0.3f));
            Tri(pos + new V2(s * 0.9f, s * 0.1f), pos + new V2(s * 0.3f, s * 0.85f), pos + new V2(0f, s * 0.2f));
            Line(pos + new V2(-s * 0.55f, -s * 0.4f), pos + new V2(-s * 0.15f, -s * 0.7f), 1.5f, Rgba.White.WithAlpha(0.7f));
            if (left > 0f && left < 1f)
                IndClock(pos, r + 18f, 2.2f, IceBlockPale.WithAlpha(0.9f), left, 24);
        }
    }
}
