using UnityEngine;

namespace Arena
{
    /// The Duelist and his decoys made in Blender (Docs/BlenderModels.md; Tools/Blender/duelist.py) in the 3D view, in place of the figure
    /// built in code (MsMaestro, SculptedOmens.cs), posed from the same MaestroPose: a fencer, side on behind his sword, his free hand up
    /// behind him, who coils, lunges, guards, salutes, bows and loses half his mask. (Without his moves' file: with it, DuelMoves.cs poses him.)
    public partial class ArenaApp
    {
        bool BmDuelist(Enemy e, MaestroPose m, float t)
        {
            if (BmBoss("Duelist") == null)
                return false;
            if (DlMoves)
            {
                DlFigure(e, m, t);  // (Blender's moves: DuelMoves.cs)
                return true;
            }
            var d = e.Duel;
            bool shift = d != null && d.TransT > 0f, stagger = d != null && d.StaggerT > 0f && !shift, line = d != null && d.Dash != DuelDash.None && !shift;
            bool warn = line && d.DashWarn > 0f, dash = line && !warn, guard = !line && !shift && Game.DuelGuarding(e), salute = m.Up && !dash;
            bool carve = m.Carve > 0f && m.Carve < 1f, last = m.Last;
            float breath = Mathf.Sin(t * 2.6f + e.Id), ba = m.Face - m.BladeAng;  // (the blade's angle from his facing, + toward his left)
            MsWalk(e, out float swing, out float amt, out V2 mv);
            if (dash || salute || stagger || m.Bow > 0.1f || carve)
                amt = 0f;
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, e.Facing - m.Face);  // (he spins once as he carves his circle)

            // on guard as he strafes, then what each move makes of it
            Vector3 front = V3(7.6f, -6.8f, 4.2f), rear = V3(-8.4f, 9.4f, 4.2f);
            float rearYaw = 0.75f, drop = 0.35f * breath - 0.2f, ahead = 0f, lean = 0.05f, twist = 0.42f, roll = 0f, nod = 0f, look = -0.36f, heel = 0f;
            Vector3 R = V3(17f, -10.5f, 29.5f + 0.7f * breath), L = V3(-10f, 17f, 45f + 0.5f * breath), dir = V3(1f, 0.08f, 0.10f), left = V3(0.75f, -0.35f, 0.55f), leftUp = V3(-0.35f, -0.75f, 0.1f);
            if (last)  // low, his hand to his side
            {
                drop = -2.6f; lean = 0.24f + 0.02f * breath; twist = 0.5f; nod = -0.12f; front = V3(9.5f, -6.4f, 4.2f); rear = V3(-10.5f, 9f, 4.2f);
                R = V3(18f, -8f, 26f); dir = V3(1f, 0.02f, -0.04f);
                L = V3(7.5f, 8.8f, 23.5f); left = V3(0.5f, -0.85f, 0.1f); leftUp = V3(0.8f, 0.5f, 0.2f);
            }
            if (shift && !salute && !carve && m.Bow <= 0f)  // running to the middle, his sword trailing
            {
                lean = 0.22f; twist = 0f; look = 0f; R = V3(4f, -17f, 22f); dir = V3(Mathf.Cos(ba), Mathf.Sin(ba), -0.35f); L = V3(10f, 12f, 27f);
                left = V3(0.8f, -0.3f, 0.4f); leftUp = V3(0f, 0.6f, 0.8f);
            }
            if (guard)  // the blade across his front
            {
                drop -= 1.6f; lean = 0.02f; twist = 0.22f; look = -0.18f; nod = -0.05f;
                R = V3(15.5f, -10f, 29f); dir = V3(Mathf.Cos(ba) * 0.95f, Mathf.Sin(ba) * 0.95f, 0.32f);
            }
            if (warn)  // coiled over his back leg, the point on the line
            {
                float k = TEase(Mathf.Clamp01(1.3f - d.DashWarn / 0.6f));
                drop = -4.2f * k; ahead = -4.5f * k; lean = -0.16f * k; twist = 0.42f + 0.38f * k; look = -twist * 0.9f; nod = -0.08f;
                R = Vector3.Lerp(R, V3(-1f, -15f, 34.5f), k); dir = V3(1f, 0.10f, -0.05f); front = V3(9f, -6f, 4.2f);
            }
            else if (dash)  // full length
            {
                drop = -5.6f; ahead = 4.5f; lean = 0.42f; twist = 0.75f; look = -0.62f; nod = -0.32f; heel = 0.35f;
                front = V3(17.5f, -4.6f, 4.2f); rear = V3(-14.5f, 8f, 5.4f); rearYaw = 0.5f;
                R = V3(33f, -4f, 28f); dir = V3(1f, 0f, 0f);
                L = V3(-15f, 14f, 33f); left = V3(-0.85f, 0.2f, 0.3f); leftUp = V3(0f, 0.3f, 0.9f);
            }
            else if (salute)  // heels together, the blade before his face
            {
                drop = 1.6f; lean = -0.04f; twist = 0.12f; look = -0.1f; nod = 0.02f; front = V3(3f, -4.4f, 4.2f); rear = V3(-2.4f, 4.6f, 4.2f); rearYaw = 0.6f;
                R = V3(11.5f, -3.4f, 31f); dir = V3(0.08f, 0.02f, 1f);
                L = V3(-5f, 13f, 17.5f); left = V3(-0.2f, 0.1f, -1f); leftUp = V3(-0.3f, 0.9f, 0f);
            }
            else if (stagger)  // thrown off balance: his point on the floor, a hand to his mask
            {
                float sway = Mathf.Sin(t * 5.2f);
                drop = -1.8f; ahead = -1.5f; lean = 0.20f + 0.08f * Mathf.Sin(t * 3.7f); roll = 0.14f * sway; twist = -0.1f + 0.15f * sway; look = 0.1f; nod = 0.30f; front = V3(5f, -10f, 4.2f); rear = V3(-7f, 10f, 4.2f);
                R = V3(10f, -19f, 22f + sway); dir = V3(0.70f, -0.35f, -0.42f);
                L = V3(13f, 5.5f, 38f); left = V3(-0.35f, -0.55f, 0.75f); leftUp = V3(0.9f, 0.1f, 0.4f);
            }
            else if (carve)  // round once, the point drawing his circle
            {
                drop = -3.4f; lean = 0.24f; roll = -0.10f; twist = -0.2f; look = -0.2f; front = V3(8f, -8f, 4.2f); rear = V3(-9f, 8f, 4.2f); heel = 0.2f;
                R = V3(6f, -20f, 18f); dir = V3(Mathf.Cos(ba), Mathf.Sin(ba), -0.32f); L = V3(-6f, 20f, 36f); left = V3(-0.3f, 0.9f, 0.3f); leftUp = V3(0f, -0.3f, 0.9f);
            }
            if (m.Bow > 0f)  // a deep bow, sword arm swept out behind, a hand on his heart
            {
                float k = m.Bow;
                lean = Mathf.Lerp(lean, 0.82f, k); twist *= 1f - k; look *= 1f - k; nod = 0.18f * k; ahead = -2.5f * k; drop = Mathf.Lerp(drop, -1.6f, k);
                front = Vector3.Lerp(front, V3(9.5f, -5f, 4.2f), k); rear = Vector3.Lerp(rear, V3(-6f, 6f, 4.2f), k);
                R = Vector3.Lerp(R, V3(-3f, -21f, 27f), k); dir = V3(Mathf.Cos(ba), Mathf.Sin(ba), 0.15f);
                L = Vector3.Lerp(L, V3(17f, -2f, 25f), k); left = V3(0.1f, -1f, 0.1f); leftUp = V3(0.9f, 0f, 0.4f);
            }
            var hips = bmRoot.Turn(V3(0f, 0f, 17f), lean * 0.25f, twist * 0.4f, 0f, V3(ahead, 0f, drop));
            var body = hips.Turn(V3(0f, 0f, 18.5f), lean * 0.75f, twist * 0.6f, roll);
            var head = body.Turn(V3(0.4f, 0f, 37.4f), nod - lean * 0.6f, look, -roll * 0.5f);
            BmHang("hips", hips);
            BmHang("body", body);

            // legs: short steps the way he goes, the sword's side first
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 6.5f * amt, up = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3f : 0f) * amt, yaw = s < 0 ? -0.05f : rearYaw;
                Vector3 foot = bmRoot.At((s < 0 ? front : rear) + V3(mv.X * k, mv.Y * k, up)), toe = bmRoot.Way(V3(Mathf.Cos(yaw), Mathf.Sin(yaw), s > 0 ? -heel : 0f));
                foot = BmLimb("thigh", "shin", 9.6f, 8.6f, hips.At(V3(0f, s * 4.4f, 17.4f)), foot, V3(toe.x, toe.y, 0.1f), out _, -1f);
                BmHang(s < 0 ? "footR" : "footL", BmBone.Along(foot, toe - V3(0f, 0f, 0.07f * up), Vector3.forward));
            }

            // the cape and the coat's tails, trailing what he does
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * (5f * amt) + V3(-12f * (m.CapeLen / 1.35f - 1f), 0f, 0f) + (dash ? V3(-25f, 3f, 13f) : warn ? V3(4f, 0f, 0f) : carve ? V3(-4f, -12f, 7f) : Vector3.zero);
            BmCloth("tails", hips, V3(0f, 0f, 18f), trail * 0.45f, 0.7f, t, 1f, 0.6f);
            float off = last ? Mathf.Clamp01(m.LastSince / 0.9f) : 0f, a = mAlpha;
            if (off < 1f)  // (thrown off for the last stand)
            {
                mAlpha *= 1f - off * off;
                BmCloth("cape", body.Turn(V3(0f, 0f, 36f), -0.5f * off, 0f, 0f, V3(-34f, 6f, 9f) * off), V3(-4f, 0f, 36f), trail + V3(-20f, 0f, 16f) * off, 1.3f + 2f * off, t, m.CapeWidth / 0.85f, 0.8f, m.Worn ? 9f : 0f);
                mAlpha = a;
            }

            // his head: the mask on, lifted aside, cracked, or half of it gone
            BmHang("head", head, 0.3f);
            bool bare = m.MaskOff > 0.02f || last && m.LastSince > 0.2f;
            if (bare)
            {
                bmHot = (last ? DuelCrimson : DuelViolet).Mix(Rgba.White, 0.2f).WithAlpha(1f);
                BmHang("face", head, 0.5f);
                bmHot = default(Rgba);
            }
            var mask = head.Turn(V3(5f, 0f, 42f), 0f, 0.5f * m.MaskOff, 0f, V3(4.5f, 9.5f, -1f) * m.MaskOff);
            float fall = last ? Mathf.Clamp01((m.LastSince - 0.2f) / 0.8f) : 0f;
            BmHang("maskL", mask, 0.8f);
            if (fall <= 0f)
                BmHang("maskR", mask, 0.8f);
            else if (fall < 1f)  // its sword side breaking away
                BmHang("maskR", head.Turn(V3(5f, -2f, 42f), 2.2f * fall, -1.2f * fall, -1.6f * fall, V3(5f * fall, -7f * fall, 4f * fall - 40f * fall * fall)), 1.2f);
            if (m.Worn && fall <= 0f)
                BmHang("crack", mask, 0.8f);
            if (m.MaskOff > 0.05f)
            {
                L = Vector3.Lerp(L, mask.At(V3(4.5f, 6.4f, 40.5f)), m.MaskOff); left = V3(0.3f, -0.75f, 0.6f); leftUp = V3(0.9f, 0.4f, 0.1f);
            }
            else
                L = bmRoot.At(L + V3(0f, 0f, drop));

            // his arms: the free hand, the rapier
            for (int s = 1; s >= -1; s -= 2)
            {
                Vector3 sh = body.At(V3(0.2f, s * 10.8f, 33.2f)), h = s > 0 ? L : bmRoot.At(R + V3(0f, 0f, drop)), bend = bmRoot.Way(V3(-0.5f, s, dash && s < 0 ? -0.2f : -0.9f));
                h = BmLimb("upper", "fore", 10.4f, 12.6f, sh, h, bend, out Vector3 end);
                float shrug = Mathf.Clamp((h.z - sh.z) / 16f, -0.15f, 1f);
                BmHang(s > 0 ? "padL" : "padR", body.Turn(V3(0f, s * 7f, 34f), 0f, 0f, s * 0.5f * shrug, V3(0f, 0f, 1.6f * Mathf.Max(0f, shrug) + 0.5f)), 1.6f);
                if (s > 0)
                {
                    BmHang("palm", BmBone.Along(h, bmRoot.Way(left), bmRoot.Way(leftUp)), 0.3f);
                    continue;
                }
                dir = bmRoot.Way(dir).normalized;
                BmHang("fist", BmBone.Along(h, end, dir - end * Vector3.Dot(dir, end) + V3(0f, 0f, 0.3f)), 0.3f);
                BmHang("rapier", BmBone.Along(h, dir, Mathf.Abs(dir.z) > 0.9f ? bmRoot.X : Vector3.forward), 0.4f);
                Vector3 tip = h + dir * 52f;
                float tw = 0.9f + 0.5f * Mathf.Sin(t * 9f);
                if (last)
                    MsLimb(h + dir * 6f, tip, 2.2f, 1.6f, DuelCrimson.WithAlpha(0.3f + 0.12f * Mathf.Sin(t * 6f)), 7);
                MsGlow(tip.x, tip.y, tip.z, tw, tw, tw, Rgba.White);
                if (warn || dash)
                    MsGlow(tip.x, tip.y, tip.z, 3f, 3f, 3f, (m.Worn ? DuelCrimson : DuelSteel).WithAlpha(0.5f));
            }
            MsDuelGhosts(m, t);
            return true;
        }
    }
}
