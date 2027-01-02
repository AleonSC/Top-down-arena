using UnityEngine;

namespace Arena
{
    /// An arriving room's sealed door in the 3D view (its flat look: ArrivingRoomLook.cs): a blast door filling the doorway, the wall cut out behind it
    /// (PvDoorway, MysteryDoorModel.cs). Two steel leaves meet at a glowing seam, gold hazard stripes across both faces and along the top, a post at each
    /// end with a gold clamp gripping its leaf. The leaves slide into the wall to open; then the posts go into the floor.
    /// Its frame: x out through the doorway, y along the wall, z up.
    public partial class ArenaApp
    {
        const int MsBlastIds = 1970000000;  // (theirs, for the kept triangles: + a number from where it is)

        static readonly Rgba BlastLeaf = new Rgba(0.25f, 0.27f, 0.31f), BlastPost = new Rgba(0.36f, 0.38f, 0.43f), BlastBand = new Rgba(0.09f, 0.095f, 0.115f);

        /// The door at c, `half` to each side, `across` out through it. `open`: 0 shut .. 1 its leaves in the wall; `flash` washes it white; `sink`: 0 .. 1 its
        /// posts gone into the floor. False: not in the 3D view's figures, so the look draws its own.
        bool MsBlastDoor(V2 c, V2 across, float half, float open, float pulse, float flash, float sink = 0f)
        {
            if (!MsFigures)
                return false;
            if (sink >= 1f || !YardBegin(c, c, half + 20f, PvWallH + 10f))
                return true;
            float face = across.Angle;
            int id = MsBlastIds + (Mathf.RoundToInt(c.X) * 7919 + Mathf.RoundToInt(c.Y) * 104729 & 0xfffff), phase = (int)(open * 200f) + 256 * (int)(pulse * 12f) + 8192 * (int)(sink * 60f);
            pvWallNow = true;  // (it stands in for the wall: whoever it hides is outlined through it)
            MsBegin(c, face, 1f, ArrivalGold.Mix(BlastPost, 0.45f), half);
            mWhite = 0.7f * flash;
            m3Rise = -(PvWallH + 6f) * sink * sink;
            msStands = true;
            bool again = MsAgain(id, face, phase);
            msStands = false;
            if (!again)
            {
                BlastDoorSolids(half, Rooms.WallT / 2f, open, pulse);
                MsEnd(id, face, phase);
            }
            m3Rise = 0f; m3Bias = 0f; mWhite = 0f;
            PvModelEnd();
            pvWallNow = false;
            return true;
        }

        /// `wt`: half the wall's thickness.
        void BlastDoorSolids(float half, float wt, float open, float pulse)
        {
            const float post = 6f;                       // half a post's width
            float top = PvWallH - 5f, inner = half - 2f * post, gap = inner * open, len = inner - gap, x = wt - 3f;
            Rgba gold = ArrivalGold.Darkened(0.08f), hot = ArrivalHot.Mix(ArrivalGold, 0.55f - 0.4f * pulse);
            for (int s = -1; s <= 1; s += 2)
            {
                msGloss = 0.5f;
                m3Bias = 0f;
                MsBox(0f, s * (half - post), PvWallH * 0.5f, wt + 2f, post, PvWallH * 0.5f, 1.6f, BlastPost);
                if (len < 2f)
                    continue;
                MsBox(0f, s * (gap + len * 0.5f), top * 0.5f, x, len * 0.5f, top * 0.5f, 1.2f, BlastLeaf);
                m3Bias = 1f;
                for (int f = -1; f <= 1; f += 2)
                {
                    for (int r = 0; r < 2; r++)          // a rail along its foot and its head
                        MsBox(f * (x + 0.8f), s * (gap + len * 0.5f), r == 0 ? 6f : top - 6f, 1.4f, len * 0.5f, 3.2f, 0.8f, BlastPost);
                    MsBox(f * (x + 0.4f), s * (gap + len * 0.5f), top * 0.5f, 0.8f, len * 0.5f, BlastStripeH + 1.6f, 0f, BlastBand);
                }
                m3Bias = 2f;
                BlastStripes(s, gap, len, x, top, gold);
                m3Bias = 3f;
                msGloss = 0.8f;
                if (open <= 0f)
                    for (int f = -1; f <= 1; f += 2)     // the clamp: from its post over the leaf's edge
                        MsBox(f * (wt + 2.5f), s * (half - 13f), top * 0.5f, 3f, 12f, 8f, 1.6f, gold);
                MsBox(0f, s * (gap + 1f), top * 0.5f + 0.4f, x + 1.4f, 1f, top * 0.5f + 0.4f, 0f, BlastPost);
                m3Bias = 4f;
                for (int f = -1; f <= 1; f += 2)         // the seam's light, on both faces and over the top
                    MsVein(V3(f * (x + 1.8f), s * (gap + 0.6f), 2f), V3(f * (x + 1.8f), s * (gap + 0.6f), top), 1.3f, hot);
                MsVein(V3(-x, s * (gap + 0.6f), top + 1.2f), V3(x, s * (gap + 0.6f), top + 1.2f), 1.3f, hot);
            }
            m3Bias = 0f;
        }

        const float BlastStripeH = 11f;  // half the height of the stripes' band

        /// A leaf's gold stripes, leaning in to the seam from both sides, cut off where the leaf ends: on both faces and along its top.
        void BlastStripes(int s, float gap, float len, float x, float top, Rgba gold)
        {
            const float every = 19f, wide = 4.6f, lean = 6f;  // (a stripe's half width, and how far each of its ends leans)
            msPlain = true;
            for (float u = 5f + wide + lean; u + wide + lean < len; u += every)
            {
                float y = s * (gap + u);
                for (int f = -1; f <= 1; f += 2)
                    MsBox(V3(f * (x + 1.4f), y, top * 0.5f), Vector3.right, Vector3.up, V3(0f, s * lean / BlastStripeH, 1f), V3(0.6f, wide, BlastStripeH), 0f, gold);
                MsBox(V3(0f, y, top + 0.5f), V3(1f, s * lean / x, 0f), Vector3.up, Vector3.forward, V3(x - 3f, wide, 0.6f), 0f, gold);
            }
            msPlain = false;
        }
    }
}
