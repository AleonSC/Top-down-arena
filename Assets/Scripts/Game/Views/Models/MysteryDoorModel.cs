using UnityEngine;

namespace Arena
{
    /// A mystery door (MysteryDoorLook.cs) as a real model in the camera views (3D, first person; Docs/Views.md step 4), built from the
    /// solids (Solids.cs); Top-down is never touched (every call is a no-op there). The raised wall is cut where it stands
    /// (PvMysteryDoorCut, from PvWalls). In the 3D view its vault stands there instead (MysteryVault.cs); this is what's left without that model.
    ///   sealed   a dark hologram block the wall's height filling the doorway: its lid carries the flat look (plate, scan lines,
    ///            "?", the tier's pips), each face a glowing outline, scan lines rising up it, a big "?" and the pips facing the camera,
    ///            and corner brackets standing off both faces (tier III: red)
    ///   opening  the brackets clamp in and fade, the marks fade, then its six slats sink into the floor, the middle ones first,
    ///            a white seam on each slat's top as it goes (the Slats of the flat look)
    public partial class ArenaApp
    {
        const float PvMysteryH = PvWallH + 1f;  // (just over the wall's lid, so the door's own lid reads)

        /// One door, from DrawMysteryDoor: true when drawn (its flat plate and brackets left out). Arguments as DrawMysteryDoor's.
        bool PvMysteryDoorModel(MysteryDoor d, float t, float seed, float age, Rgba ink, float pulse, float flick, float brackets, float clamp, float mark)
        {
            if (!pvProject || !PvModelBegin(d.Pos))
                return false;
            V2 c = d.Pos, along = d.Vertical ? new V2(0f, 1f) : new V2(1f, 0f), across = d.Vertical ? new V2(1f, 0f) : new V2(0f, 1f);
            float half = Rooms.DoorW / 2f, wt = Rooms.WallT / 2f + 4f, H = PvMysteryH;
            mO = c; mDir = across; mSide = along; mU = 1f; mAlpha = 1f; mWhite = 0f; mTintA = 0f;
            float face = (pvCam.x - c.X) * across.X + (pvCam.y - c.Y) * across.Y >= 0f ? 1f : -1f;  // the face toward the camera (x)
            float right = pvRight.x * along.X + pvRight.y * along.Y >= 0f ? 1f : -1f;  // the screen's right along the door (y)
            var plate = MysteryDark.Mix(ink, 0.3f * flick);
            var bink = d.Tier == MysteryTier.III && d.Saver == 0 ? MysteryTierInk(MysteryTier.III) : ink;
            bool sealedNow = age < 0f;
            M3Begin();
            if (sealedNow)
            {
                M3Box(0f, 0f, H * 0.5f, wt, half, H * 0.5f, plate);  // the block
                m3Bias = 0.3f;  // (the face's marks over the block)
                float fx = face * (wt + 0.5f);
                M3Glow(new Vector3(fx, -half, 1f), new Vector3(fx, half, 1f), 1.2f, ink);  // its outline
                M3Glow(new Vector3(fx, -half, H - 1f), new Vector3(fx, half, H - 1f), 1.2f, ink);
                M3Glow(new Vector3(fx, -half + 1f, 0f), new Vector3(fx, -half + 1f, H), 1.2f, ink);
                M3Glow(new Vector3(fx, half - 1f, 0f), new Vector3(fx, half - 1f, H), 1.2f, ink);
                for (int k = 0; k < 4; k++)  // scan lines rising up the face
                {
                    float z = H * Mathf.Repeat(t * 0.35f + k / 4f, 1f);
                    if (z > 3f && z < H - 3f)
                        M3Glow(new Vector3(fx, -half + 3f, z), new Vector3(fx, half - 3f, z), 0.6f, MysteryHot2.WithAlpha(0.45f * flick));
                }
                if (mark > 0.02f)
                {
                    float pipAt = half * 0.58f;
                    if (Mystery.Tiers)
                    {
                        M3Pips(fx, -pipAt * right, H * 0.5f, d.Tier, mark);
                        M3Pips(fx, pipAt * right, H * 0.5f, d.Tier, mark);
                    }
                    M3QuestionMark(fx, H * 0.5f, 30f, right, (d.Red ? MysteryDark : ink).WithAlpha(0.6f * mark), 2f);  // (a coloured glow round the white mark)
                    m3Bias = 0.4f;
                    M3QuestionMark(fx + face * 0.6f, H * 0.5f, 30f, right, MysteryMarkInk(d, 0.95f * (0.85f + 0.15f * pulse) * mark), 1f);
                }
                m3Bias = 0f;
            }
            else
            {
                const int n = 6;
                float sh = 2f * half / n;
                for (int i = 0; i < n; i++)  // the slats: each sinks into the floor, a white seam on its top as it goes
                {
                    float from = 0.12f + Mathf.Abs(i - (n - 1) / 2f) * 0.07f, k = MEaseIn((age - from) / 0.3f);
                    if (k >= 1f)
                        continue;
                    float lo = -half + i * sh + 1f, hi = lo + sh - 2f, top = H * (1f - k), glow = Mathf.Sin(Mathf.PI * k);
                    M3Box(0f, (lo + hi) * 0.5f, top * 0.5f, wt, (hi - lo) * 0.5f, top * 0.5f, plate.Mix(ink, 0.4f * glow));
                    m3Bias = 0.3f;
                    M3Glow(new Vector3(face * (wt + 0.5f), lo, top - 1f), new Vector3(face * (wt + 0.5f), hi, top - 1f), 1f, ink);
                    if (k > 0f)
                        M3Glow(new Vector3(-wt, (lo + hi) * 0.5f, top), new Vector3(wt, (lo + hi) * 0.5f, top), 1.2f, new Rgba(1f, 1f, 1f, glow));
                    m3Bias = 0f;
                }
            }
            if (brackets > 0f)  // the corner brackets, standing off both faces (clamping in as it opens)
            {
                float b = 14f, ob = wt + 7f - clamp * 0.6f;
                var bc = bink.WithAlpha(0.95f * brackets);
                foreach (int sa in new[] { -1, 1 })
                    foreach (int sc in new[] { -1, 1 })
                    {
                        float x = sc * ob, y = sa * (half + 4f - clamp);
                        M3Glow(new Vector3(x, y, 1.5f), new Vector3(x, y - sa * b, 1.5f), 1.3f, bc);
                        M3Glow(new Vector3(x, y, 0f), new Vector3(x, y, b), 1.3f, bc);
                        M3Glow(new Vector3(x, y, H - 1.5f), new Vector3(x, y - sa * b, H - 1.5f), 1.3f, bc);
                        M3Glow(new Vector3(x, y, H - b), new Vector3(x, y, H), 1.3f, bc);
                    }
            }
            M3Flush();
            PvModelEnd();
            if (sealedNow)  // the lid: the flat look on top of the block
            {
                PvRaise(c, H + 0.5f, half + 60f);
                DrawMysteryPlate(c, along, across, half, wt, ink, flick, t);
                if (mark > 0.02f)
                    DrawMysteryMarks(d, c, along, half, ink, pulse, mark);
                PvFloor();
            }
            return true;
        }

        /// A tier's pips upright on a door's face (x = fx): diamonds in a row along the door round (y, z).
        void M3Pips(float fx, float y, float z, MysteryTier t, float a)
        {
            int n = MysteryPips(t);
            var ink = MysteryTierInk(t, a);
            var dark = MysteryDark.WithAlpha(0.9f * a);
            Vector3 ay = new Vector3(0f, 0.7071f, 0.7071f), az = new Vector3(0f, -0.7071f, 0.7071f);
            for (int j = 0; j < n; j++)
            {
                var p = new Vector3(fx, y + (j - (n - 1) / 2f) * 13f, z);
                M3OBox(p, Vector3.right, ay, az, new Vector3(0.6f, 5f, 5f), dark, false);
                M3OBox(p + new Vector3(Mathf.Sign(fx) * 0.5f, 0f, 0f), Vector3.right, ay, az, new Vector3(0.6f, 3.6f, 3.6f), ink, false);
            }
        }

        /// The flat DrawQuestionMark upright on a door's face (x = fx), round (0, z), `size` tall-ish; `right` is the screen's right along y.
        void M3QuestionMark(float fx, float z, float size, float right, Rgba col, float th)
        {
            float r = size * 0.42f, hz = z + size * 0.35f;
            const int segs = 20;
            const float a0 = -Mathf.PI * 1.05f, sweep = Mathf.PI * 1.55f;
            System.Func<float, Vector3> P = a => new Vector3(fx, right * Mathf.Cos(a) * r, hz - Mathf.Sin(a) * r);  // (the flat look's y runs down)
            for (int i = 0; i < segs; i++)
                M3Glow(P(a0 + sweep * i / segs), P(a0 + sweep * (i + 1) / segs), th, col);
            var bend = P(Mathf.PI * 0.5f);
            M3Glow(bend, bend - new Vector3(0f, 0f, size * 0.32f), th, col);
            float dz = z - size * 0.62f;
            M3Box(fx, 0f, dz, th, th * 1.6f, th * 1.6f, col, false);
        }

        /// PvWalls: a wall box (into pvBoxes) with every doorway in it that a model fills taken out: mystery doors, and arriving rooms' blast doors (BlastDoor.cs).
        void PvMysteryDoorCut(float x0, float y0, float x1, float y1, int from = 0)
        {
            for (int i = from; PvDoorway(i, out bool shows, out V2 at, out bool vertical, out float half); i++)
            {
                if (!shows)
                    continue;
                float wt = Rooms.WallT / 2f + 4f;
                float hx = vertical ? wt : half, hy = vertical ? half : wt;
                float cx0 = Mathf.Max(x0, at.X - hx), cy0 = Mathf.Max(y0, at.Y - hy), cx1 = Mathf.Min(x1, at.X + hx), cy1 = Mathf.Min(y1, at.Y + hy);
                if (cx1 - cx0 < 1f || cy1 - cy0 < 1f)
                    continue;
                if (vertical)  // (the box's pieces either side of the doorway, its full thickness)
                {
                    if (cy0 > y0 + 0.5f) PvMysteryDoorCut(x0, y0, x1, cy0, i + 1);
                    if (cy1 < y1 - 0.5f) PvMysteryDoorCut(x0, cy1, x1, y1, i + 1);
                }
                else
                {
                    if (cx0 > x0 + 0.5f) PvMysteryDoorCut(x0, y0, cx0, y1, i + 1);
                    if (cx1 < x1 - 0.5f) PvMysteryDoorCut(cx1, y0, x1, y1, i + 1);
                }
                return;
            }
            pvBoxes.Add(new PvRect(x0, y0, x1, y1));
        }

        /// The map's i-th doorway with a model in it, `half` to each side: the sealed mystery doors, the ones opening, the arriving rooms' (`shows` false:
        /// no model in it now). False past the last.
        bool PvDoorway(int i, out bool shows, out V2 at, out bool vertical, out float half)
        {
            shows = vertical = false; at = V2.Zero; half = Rooms.DoorW / 2f;
            if (!game.ExpandingOn)
                return false;
            int sealedDoors = game.MysteryDoors.Count, opening = game.MysteryOpened.Count;
            if (i < sealedDoors + opening)
            {
                var d = i < sealedDoors ? game.MysteryDoors[i] : game.MysteryOpened[i - sealedDoors].Door;
                float age = i < sealedDoors ? 0f : game.AnimT - game.MysteryOpened[i - sealedDoors].At;
                shows = age >= 0f && age < 0.7f;
                at = d.Pos; vertical = d.Vertical;
                return true;
            }
            var arrivals = game.CurrentWorld.Arrivals;
            i -= sealedDoors + opening;
            if (i >= arrivals.Length)
                return false;
            var a = arrivals[i];
            shows = MsFigures && (expOpen || SealShut(a) > 0f);  // (behind the build map the wall is cut at once: cut as the door slams, the arena was laid twice for each room placed)
            at = a.Pos; half = a.W / 2f;
            vertical = a.Vertical;
            return true;
        }
    }
}
