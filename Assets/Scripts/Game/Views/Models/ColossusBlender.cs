using UnityEngine;

namespace Arena
{
    /// The Colossus made in Blender (Docs/BlenderModels.md; Tools/Blender/colossus.py) in the 3D view, in place of the figure built in code
    /// (MsColossus, SculptedBeasts.cs), with its poses: its fists go where that one's do, and its back, hips, head and jaw go with them.
    public partial class ArenaApp
    {
        static readonly Rgba ColLava = new Rgba(1f, 0.42f, 0.10f), ColCold = new Rgba(0.10f, 0.07f, 0.06f), ColChar = new Rgba(0.50f, 0.42f, 0.42f), ColChip = new Rgba(0.60f, 0.45f, 0.31f);

        bool BmColossus(Enemy e, float t)
        {
            if (BmBoss("Colossus") == null)
                return false;
            if (CoMoves)  // (animated in Blender: ColMoves.cs)
            {
                CoFigure(e, t);
                return true;
            }
            var c = e.Colossus;
            var st = c != null ? c.Stage : ColStage.Awakening;
            bool stagger = c != null && c.Stagger, kneel = st == ColStage.LastStand || stagger, molten = st >= ColStage.MoltenCore;
            bool charging = c != null && c.ChargeLeft > 0f, bracing = c != null && c.ChargeWarn > 0f && !charging;
            bool roaring = c != null && c.TransT > 0f, dazed = c != null && (c.DazeT > 0f || stagger) && !roaring, holds = c != null && c.HoldT > 0f;
            var ring = c != null ? ColFreshRing(c, e) : null;
            var thrown = c != null && !charging ? ColFreshThrow(c, e) : null;
            float up = ring != null && ring.Warn > 0f ? TEase(1f - ring.Warn / Game.RingWarn) : 0f;                                      // both fists over its head
            float slam = ring != null && ring.Warn <= 0f ? TEase(3f * (1f - (ring.Radius - e.Radius - 6f) / ColSlamShow)) : 0f;             // and down
            float brace = bracing ? TEase(1f - c.ChargeWarn / Game.ColChargeWarn) : 0f, beat = Mathf.Sin(t * (molten ? 6f : 2.6f));
            float lift = holds ? TEase((Game.ColHoldTime - c.HoldT) / 0.35f) : 0f, fling = thrown != null ? 1f - thrown.T / 0.3f : 0f;
            float flingTo = thrown != null ? MathX.WrapPi(e.Facing - (thrown.Pos - thrown.From).Angle) : 0f;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            if (kneel || dazed || roaring || bracing)
                amt = 0f;

            // its stone: charred round the lava from the Molten Core on, its light dying while it's dazed
            float melt = molten ? 1f : roaring && c.TransTo == ColStage.MoltenCore ? 1f - c.TransT / Game.ColTransTime : 0f;
            bmTint = Rgba.White.Mix(ColChar, melt);
            bmHot = ColLava.Mix(LavaCore, 0.3f + 0.25f * beat).WithAlpha(0.75f * melt);

            // hips and back: how each move takes them
            float drop = Mathf.Abs(swing) * amt, back = 0f, hip = 0f, pitch = 0.05f + 0.015f * Mathf.Sin(t * 1.7f), yaw = -0.12f * swing * amt, roll = 0f, nod = -0.40f, look = 0f, jaw = 0f;
            if (kneel) { drop = -8.6f; back = -2f; pitch = stagger ? 0.42f : 0.32f; nod = stagger ? 0.05f : -0.62f; }
            if (charging) { drop += 2f * Mathf.Sin(t * 13f) - 3.5f; pitch = 0.62f; hip = 0.18f; nod = -0.95f; jaw = 0.35f; }
            else if (bracing) { drop = -4.5f * brace; back = -4f * brace; pitch = Mathf.Lerp(pitch, 0.40f, brace); hip = 0.12f * brace; nod = -0.40f - 0.35f * brace; jaw = 0.2f * brace; }
            else if (roaring) { drop += 0.6f; pitch = -0.26f; nod = -0.80f; jaw = 0.50f + 0.08f * Mathf.Sin(t * 31f); }
            else if (up > 0f) { pitch = Mathf.Lerp(pitch, kneel ? 0f : -0.24f, up); nod -= 0.1f * up; jaw = 0.35f * up; drop += (kneel ? 2f : 1f) * up; }
            else if (slam > 0f) { pitch = Mathf.Lerp(pitch, 0.58f, slam); hip = 0.10f * slam; drop -= (kneel ? 0f : 4f) * slam; nod = Mathf.Lerp(nod, -0.70f, slam); jaw = 0.3f * slam; }
            else if (lift > 0f) { pitch -= 0.10f * lift; roll = c.HoldSide * 0.13f * lift; look = c.HoldSide * 0.2f * lift; }
            else if (fling > 0f) { yaw += Mathf.Clamp(flingTo, -1f, 1f) * 0.35f * fling; pitch += 0.10f * fling; }
            if (dazed) { roll = 0.09f * Mathf.Sin(t * 2.4f); pitch += 0.10f; nod = 0.12f + 0.08f * Mathf.Sin(t * 3.1f); look = 0.25f * Mathf.Sin(t * 2.4f); jaw = 0.25f; }
            Vector3 shake = roaring || bracing ? V3(Mathf.Sin(t * 53f), Mathf.Cos(t * 47f), 0f) * (roaring ? 0.8f : 0.5f * brace) : Vector3.zero;
            var hips = BmBone.Root.Turn(V3(-0.6f, 0f, 18f), hip, 0.10f * swing * amt, 0.05f * swing * amt, V3(back, 0f, drop) + shake);
            var chest = hips.Turn(V3(-1f, 0f, 20f), pitch, yaw, roll);
            BmHang("hips", hips);
            BmHang("chest", chest);
            BmHang("heart", chest.Turn(Vector3.zero, -0.1f, 0f, 0f, V3(12.4f, 0f, 30.4f)), 0f, (st == ColStage.LastStand ? 1.4f : molten ? 1.2f : 0.95f) + 0.06f * beat);
            if (st >= ColStage.Crumbling || stagger && c.Break > 0.3f)
                BmHang("rift", chest);
            if (melt > 0.4f)
            {
                BmHang("lava", chest);
                Vector3 g = chest.At(V3(15f, 0f, 30.8f));
                MsGlow(g.x, g.y, g.z, 9f + beat, 9f + beat, 9f + beat, LavaHot.WithAlpha(0.20f * melt));
            }

            // legs: walking, braced, or folded under it
            for (int s = -1; s <= 1; s += 2)
            {
                string n = s < 0 ? "L" : "R";
                if (kneel)
                {
                    BmHang("shin" + n, BmBone.Root.Turn(V3(0.8f, s * 11.2f, 12f), 1.50f, -s * 0.10f, 0f, V3(1.5f, s * 1.2f, -5.6f)));
                    BmHang("thigh" + n, BmBone.Root.Turn(V3(0f, s * 9.6f, 15.2f), 0.3f, 0f, 0f, V3(0.5f, s * 0.8f, -4.6f)));
                    continue;
                }
                float k = swing * s * 7.5f * amt, high = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3.2f : 0f) * amt;
                Vector3 step = V3(mv.X * k, mv.Y * k, high) + V3((bracing ? (s < 0 ? -9f : 3f) * brace : slam > 0f ? s * -3f * slam : 0f), roaring ? s * 1.6f : 0f, 0f);
                BmHang("shin" + n, BmBone.Root.Turn(V3(0f, s * 11.2f, 0f), -0.05f * high - 0.012f * step.x, s * 0.06f, 0f, step));
                BmHang("thigh" + n, BmBone.Root.Turn(V3(0f, s * 9.6f, 15.2f), 0f, 0f, 0f, step * 0.5f + V3(back, 0f, drop) * 0.55f));
            }

            // arms: each fist where the move wants it, the elbow out behind
            for (int s = -1; s <= 1; s += 2)
            {
                string n = s < 0 ? "L" : "R";
                Vector3 rest = V3(8.2f - swing * s * 6f * amt, s * 27f, 9.4f + 0.4f * Mathf.Sin(t * 1.7f)), bend = V3(-1f, s * 0.35f, -0.2f), fist = rest;
                bool held = holds && s == c.HoldSide;
                if (kneel)
                    rest = fist = stagger ? V3(10f + Mathf.Sin(t * 2.4f + s), s * 21f, 7.4f) : V3(21f, s * 17f, 7.2f);
                if (held)
                {
                    fist = Vector3.Lerp(rest, V3(5.4f, s * 21.5f, 55f), lift);
                    bend = V3(-0.5f, s, 0f);
                }
                else if (up > 0f)
                {
                    fist = Vector3.Lerp(rest, V3(1f, s * 12f, kneel ? 58f : 67f), up);
                    bend = V3(-0.7f, s, 0f);
                }
                else if (slam > 0f)
                {
                    fist = Vector3.Lerp(rest, V3(25f, s * 12.5f, 6.8f), slam);
                    bend = V3(-0.7f, s, 0.3f);
                }
                else if (charging)
                {
                    float run = t * 13f + s * 0.7f;  // (galloping on its knuckles)
                    fist = V3(13f + 14f * Mathf.Sin(run), s * 23f, 7f + 9f * Mathf.Max(0f, Mathf.Cos(run)));
                    bend = V3(-0.8f, s, 0.2f);
                }
                else if (bracing)
                    fist = Vector3.Lerp(rest, V3(-12f, s * 29f, 20f), brace);
                else if (roaring)
                {
                    fist = V3(6f, s * 36f, 50f);
                    bend = V3(-0.4f, s * 0.5f, -1f);
                }
                else if (dazed && !kneel)
                    fist = V3(5f + 2f * Mathf.Sin(t * 2.4f + s), s * 27.5f, 9f);
                else if (fling > 0f && (Mathf.Sin(flingTo) >= 0f) == (s == 1))
                    fist = Vector3.Lerp(rest, V3(Mathf.Cos(flingTo) * 34f, Mathf.Sin(flingTo) * 34f, 38f), fling);
                fist += shake;
                Vector3 sh = chest.At(V3(-1f, s * 21.5f, 38f)), elbow = BmKnee(sh, fist, 10.8f, 21.9f, bend);
                var fore = BmBone.Along(elbow, fist - elbow, bend);
                BmHang("upper" + n, BmBone.Along(sh, elbow - sh, bend));
                BmHang("fore" + n, fore);
                BmHang("fist" + n, fore);
                if (melt > 0.4f)
                {
                    BmHang("veins" + n, fore);
                    BmHang("seams" + n, fore);
                }
                if (slam > 0f || kneel && !stagger && up <= 0f && !held)  // the floor cracked round it
                    MsColCracks(fist, s, slam > 0f ? slam : 0.8f, molten ? ColLava.Mix(LavaCore, 0.4f) : SandDark);
                // its slabs: tipped up by a lifted arm, rattling while it staggers, off as it starts to crumble
                float shrug = Mathf.Clamp01((fist.z - sh.z) / 22f);
                if (st == ColStage.Awakening && MsColPlateOn(e, c, s < 0 ? 0 : 1, stagger, out float loose))
                    BmHang("slab" + n, chest.Turn(V3(-0.6f, s * 14f, 45f), 0.08f * loose * Mathf.Sin(t * 47f), 0f, s * (0.55f * shrug + 0.07f * loose * Mathf.Sin(t * 40f + s)), V3(0f, 0f, 2.5f * shrug + loose * (0.6f + 0.6f * Mathf.Sin(t * 61f + s)))), 1f);
                if (st == ColStage.Awakening && MsColPlateOn(e, c, s < 0 ? 2 : 3, stagger, out loose))
                    BmHang("back" + n, chest.Turn(V3(-12f, s * 8f, 41f), 0.08f * loose * Mathf.Sin(t * 43f + s), 0f, 0.07f * loose * Mathf.Sin(t * 51f), V3(-0.8f, 0f, 0.5f) * loose), 1f);
            }

            // the head between its shoulders
            var head = chest.Turn(Vector3.zero, nod - (pitch - 0.05f) * 0.35f, look, dazed ? 0.2f * Mathf.Sin(t * 2.4f + 0.8f) : 0f, V3(9.1f, 0f, 42.2f));
            Rgba hot = bmHot;
            if (dazed)
                bmHot = ColCold.WithAlpha(0.85f);
            else if ((roaring || charging || bracing) && melt <= 0f)
                bmHot = LavaCore.WithAlpha(0.7f);
            BmHang("head", head, 0.6f);
            BmHang("jaw", head.Turn(V3(1f, 0f, -1f), jaw), 0.4f);
            bmHot = hot;
            if (dazed)
                MsColDaze(head.At(V3(0f, 0f, 4f)), t);

            if (holds)  // the boulder over its fist, shaking before the throw
            {
                float held = Game.ColHoldTime - c.HoldT, R = ColBoulderSize / mU * (0.5f + 0.5f * lift), angry = held > 0.7f ? 0.25f + 0.25f * Mathf.Sin(t * 24f) : 0f;
                bmTint = bmTint.Mix(new Rgba(1.5f, 0.5f, 0.5f), angry);
                BmHang("boulder", BmBone.Root.Turn(Vector3.zero, 0.3f, c.HoldSide * 0.4f, 0f, V3(5.4f + (held > 0.7f ? Mathf.Sin(t * 50f) * 0.7f : 0f), c.HoldSide * 21.5f, Mathf.Lerp(9f, 59f, lift) + R * 0.86f)), 0f, R / 10f);
            }
            if (st == ColStage.Crumbling && !roaring)
                MsColChips(t, ColChip);
            return true;
        }
    }
}
