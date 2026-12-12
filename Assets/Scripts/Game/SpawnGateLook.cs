using UnityEngine;

namespace Arena
{
    /// A single enemy's spawn gate (FxKind.SpawnGate, Core/SpawnGates.cs): a small cousin of the spawn portal's "loading"
    /// gate (SpawnPortalLook.cs). While it opens a 12-segment violet ring fills like a progress bar, bits stream in and the
    /// core square fills in the coming enemy's colour; as the enemy steps out a white flash, then the gate shrinks shut.
    /// It can't be shot: no health bar, no seal.
    public partial class ArenaApp
    {
        void DrawSpawnGate(Effect fx, float f, float t)
        {
            float age = f * fx.Dur;
            float open = Mathf.Clamp01(age / SpawnGates.OpenTime);
            float shut = Mathf.Clamp01((age - SpawnGates.OpenTime) / SpawnGates.CloseTime);
            float R = fx.Radius * (open < 1f ? 0.55f + 0.45f * Mathf.SmoothStep(0f, 1f, open * 2.5f) : 1f - shut);
            if (R < 0.5f)
                return;
            V2 pos = fx.Pos, fwd = (fx.Pos2 - fx.Pos).Length > 1f ? (fx.Pos2 - fx.Pos).Normalized() : new V2(1f, 0f);
            var col = PortalViolet;
            var hot = col.Mix(Rgba.White, 0.55f);
            float fade = 1f - shut, seed = pos.X * 0.37f + pos.Y * 0.11f;
            int id = (int)seed;

            GlowDisc(pos, R * 1.9f, col, (0.08f + 0.1f * open) * fade);
            for (int k = -2; k <= 2; k++)  // the floor grid
            {
                float o = k * R * 0.4f, w = Mathf.Sqrt(Mathf.Max(0f, 1f - (k / 2.6f) * (k / 2.6f))) * R;
                Line(pos + new V2(-w, o), pos + new V2(w, o), 1f, col.WithAlpha(0.2f * fade));
                Line(pos + new V2(o, -w), pos + new V2(o, w), 1f, col.WithAlpha(0.2f * fade));
            }
            const int S = 12;
            float B = R * 1.2f;
            for (int i = 0; i < S; i++)  // the ring, filling as it opens
            {
                float a0 = -MathX.Tau / 4f + MathX.Tau * i / S;
                bool lit = i / (float)S < open;
                Arc(pos, B, lit ? 4f : 2.5f, (lit ? hot : col).WithAlpha((lit ? 0.95f : 0.2f) * fade), 3, a0 + 0.05f, MathX.Tau / S - 0.12f);
            }
            if (open < 1f)
                for (int k = 0; k < 8; k++)  // bits streaming in
                {
                    float ph = (t * 1.6f + PHash(id, k)) % 1f;
                    float a = MathX.Tau * Mathf.Floor(PHash(id, k + 50) * 8f) / 8f;
                    Box(pos + V2.FromAngle(a) * Mathf.Lerp(B * 1.7f, R * 0.25f, ph), 1.5f, hot.WithAlpha(Mathf.Sin(ph * Mathf.PI) * 0.9f));
                }
            float core = R * 0.42f;  // the core: fills in the enemy's colour
            Box(pos, core, PortalCore.WithAlpha(0.9f * fade));
            float h = 2f * core * open;
            Quad(pos + new V2(-core, core), pos + new V2(core, core), pos + new V2(core, core - h), pos + new V2(-core, core - h), fx.Color.WithAlpha(0.75f * fade));
            BoxEdge(pos, core, 1.5f, hot.WithAlpha(fade));
            if (open < 1f)
                for (int k = 0; k < 2; k++)  // the way it will step out
                {
                    float d = B + 8f + k * 9f;
                    V2 tip = pos + fwd * (d + 5f), side = fwd.Orthogonal() * 6f, back = pos + fwd * d;
                    var c = col.WithAlpha((0.7f - k * 0.3f) * open);
                    Line(back + side, tip, 2f, c);
                    Line(back - side, tip, 2f, c);
                }
            if (shut > 0f && shut < 0.5f)  // the enemy steps out: a white flash
                GlowDisc(pos, fx.Radius * (1.6f + shut * 2f), Rgba.White, 0.5f * (1f - shut * 2f));
        }
    }
}
