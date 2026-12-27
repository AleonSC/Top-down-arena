using UnityEngine;

namespace Arena
{
    /// The padlock in the 3D view, one model for every lock that stands in the arena: in front of an arriving room's sealed doors (gold, ArrivingRoomLook.cs),
    /// in a locked Data Gate (steel, ChallengeLook.cs) and over a Holding Cell's net (red, HoldingCellLook.cs). It hangs upright over its own shadow and light,
    /// swaying round to show both its faces. (The Warden's gates have theirs set in the gate: MsGateLock, WardenYard.cs.)
    public partial class ArenaApp
    {
        const int MsLockIds = 1960000000;  // (theirs, for the kept triangles: + a number from where it is)

        /// A padlock `u` times its own size (22 px wide, 30 tall) hanging `z` px over `at`: its body, its shackle, the light it throws on the floor (`glow` strong).
        /// False: not in the 3D view's figures, so the look draws its own.
        bool MsPadlock(V2 at, float u, float z, Rgba body, Rgba steel, float glow, float t)
        {
            if (!MsFigures)
                return false;
            float seed = at.X * 0.031f + at.Y * 0.017f, lift = z + (fxReduced ? 0f : 1.6f * Mathf.Sin(t * 1.9f + seed));
            if (glow > 0f)
                GlowDisc(at, 34f * u, body, 0.34f * glow);
            Circle(at, 10f * u, new Rgba(0f, 0f, 0f, 0.38f), 16);
            if (!YardBegin(at, at, 16f * u, z + 40f * u))
                return true;
            float face = Mathf.Atan2(-pvFwd.y, -pvFwd.x) - MathX.Pi / 2f + (fxReduced ? 0.35f : 0.62f * Mathf.Sin(t * 0.9f + seed));  // (y: the way its face looks)
            int id = MsLockIds + (Mathf.RoundToInt(at.X) * 7919 + Mathf.RoundToInt(at.Y) * 104729 & 0xfffff), phase = (int)(lift * 2f) + 256 * (int)(body.R * 7f + body.B * 49f);
            MsBegin(at, face, u, body.Mix(steel, 0.3f), z + 34f * u);
            if (!MsAgain(id, face, phase))
            {
                float f = lift / u;
                Rgba dark = body.Darkened(0.32f), lit = body.Mix(Rgba.White, 0.28f), hole = new Rgba(0.05f, 0.04f, 0.05f);
                msGloss = 0.95f;
                for (int k = 0, n = 8; k < n; k++)  // the shackle, its legs down into the body
                {
                    float a = MathX.Pi * k / n, b = MathX.Pi * (k + 1) / n;
                    MsLimb(V3(Mathf.Cos(a) * 6.4f, 0f, f + 20f + Mathf.Sin(a) * 6.8f), V3(Mathf.Cos(b) * 6.4f, 0f, f + 20f + Mathf.Sin(b) * 6.8f), 2f, 2f, steel, 8);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    MsLimb(V3(6.4f * s, 0f, f + 14f), V3(6.4f * s, 0f, f + 20f), 2f, 2f, steel, 8);
                    MsLimb(V3(6.4f * s, 0f, f + 14.6f), V3(6.4f * s, 0f, f + 16.4f), 3f, 2.7f, dark, 8);  // the collars they go in by
                }
                MsBox(0f, 0f, f + 7.6f, 10.6f, 4.6f, 7.6f, 2.6f, body);
                MsBox(0f, 0f, f + 2.3f, 11.2f, 5.2f, 1.5f, 0.9f, dark);  // a band round its foot and its top
                MsBox(0f, 0f, f + 12.9f, 11.2f, 5.2f, 1.4f, 0.9f, dark);
                m3Bias = 3f;
                for (int s = -1; s <= 1; s += 2)  // both faces: the plate, its keyhole, four rivets
                {
                    MsBlob(0f, 4.5f * s, f + 7.7f, 4.6f, 1f, 4.4f, lit);
                    for (int c = 0; c < 4; c++)
                        MsBlob(c % 2 == 0 ? -9f : 9f, 5f * s, f + (c < 2 ? 2.3f : 12.9f), 0.9f, 0.7f, 0.9f, lit);
                }
                m3Bias = 4.5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    MsGlow(0f, 5.4f * s, f + 8.8f, 1.7f, 0.5f, 1.7f, hole);
                    MsVein(V3(0f, 5.4f * s, f + 8.4f), V3(0f, 5.4f * s, f + 5.2f), 0.95f, hole);
                }
                m3Bias = 0f;
                MsEnd(id, face, phase);
            }
            PvModelEnd();
            return true;
        }
    }
}
