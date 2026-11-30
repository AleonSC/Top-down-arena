using UnityEngine;

namespace Arena
{
    /// The Fireball's variants (Core/ElementBalls.cs) held in the hand. In flight, charging and swirling: BallChargeLook.cs.
    public partial class ArenaApp
    {
        void DrawHeldWaterball(Player p, float t, int hold)
        {
            MCirc(12f, 0f, 9f, Hx(0x3aa0ff, 0.3f), 14); MCirc(12f, 0f, 6f, Hx(0x2f7fe0), 12); MCirc(13f, -1.5f, 2.6f, Hx(0xd8f2ff), 10);
            for (int i = 0; i < 4; i++) { float a = t * 3.5f + i * 1.57f; MArc(12f, 0f, 8f, a, a + 0.8f, 1.3f, Hx(0x9fd8ff, 0.8f)); }
        }

        void DrawHeldEarthball(Player p, float t, int hold)
        {
            MCirc(12f, 0f, 7.5f, Hx(0x54412f), 10); MCirc(11.5f, -0.5f, 6.4f, Hx(0xb8844d), 10); MCirc(10f, -2f, 2.6f, Hx(0xdcb37a), 8);
            float g = 0.6f + 0.4f * Mathf.Sin(t * 5f);
            MLine(9f, 1f, 14f, -1f, 1.2f, Hx(0xffa83f, g)); MLine(14f, -1f, 16f, 2.5f, 1.2f, Hx(0xffa83f, g));
            for (int i = 0; i < 3; i++) { float a = t * 2f + i * 2.09f; MCirc(12f + Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f, 1.4f, Hx(0x9a7a58), 5); }
        }
    }
}
