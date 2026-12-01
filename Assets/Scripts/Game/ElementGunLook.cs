using UnityEngine;

namespace Arena
{
    /// The Flamethrower's variants (Core/ElementGuns.cs): the Water Gun's held nozzle and the Gale Gun's held blower. Their
    /// streams, waves and balls are drawn in FlameStreamLook.cs.
    public partial class ArenaApp
    {
        void DrawHeldWaterGun(Player p, float t, int hold)
        {
            // A pump water gun: a cyan tank on top, a dark body and a brass nozzle with a drip.
            MRect(-6f, -3f, 10f, 6f, MDark); MRect(2f, -2.2f, 20f, 4.4f, Hx(0x2a6f8a)); MCirc(9f, -5.5f, 4.2f, Hx(0x4fd2e8, 0.9f), 10);
            MCirc(9f, -6.5f, 1.4f, Hx(0xe8fbff), 6); MRect(22f, -1.5f, 6f, 3f, Hx(0xc9a14a));
            float drip = Mathf.Repeat(t * 1.6f, 1f);
            MCirc(28f, 2f + drip * 4f, 1.2f * (1f - drip), Hx(0x4fd2e8), 6);
            FtMarkNozzle(p, 28f, 0f);  // the stream starts here (FlameStreamLook.cs)
        }

        void DrawHeldGaleGun(Player p, float t, int hold)
        {
            // A leaf-blower: a grey intake drum with a spinning fan, a long pale tube, and wind curling out of its mouth.
            MRect(-6f, -3f, 10f, 6f, MDark); MCirc(2f, 0f, 6f, Hx(0x5a6470), 12); MCirc(2f, 0f, 4.2f, Hx(0x2a2f36), 10);
            for (int k = 0; k < 3; k++)
            {
                float a = t * 22f + k * 2.094f;
                MLine(2f, 0f, 2f + Mathf.Cos(a) * 4f, Mathf.Sin(a) * 4f, 1.2f, Hx(0xd8e4ee));
            }
            MRect(7f, -2.4f, 20f, 4.8f, Hx(0xb9c7d2)); MRect(25f, -3.2f, 4f, 6.4f, Hx(0x7c8894));
            float c = Mathf.Repeat(t * 3f, 1f);
            MArc(31f + c * 5f, 0f, 2f + c * 3f, -1.2f, 1.2f, 1.2f, Hx(0xe8f7ff, 0.8f * (1f - c)));
            FtMarkNozzle(p, 29f, 0f);  // the stream starts here (FlameStreamLook.cs)
        }
    }
}
