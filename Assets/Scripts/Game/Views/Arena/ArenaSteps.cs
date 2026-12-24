using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The arena glitching round the players in the 3D view (Docs/Views.md "The sector crashes"): the floor under their feet as they walk, and how a
    /// wall in front of you opens (View.cginc's PvGlitch). Previews only so far: the owner picks (`ARGLITCH=walk`, Tools/Preview/ShotGlitch.cs).
    public partial class ArenaApp
    {
        public enum PvOpening { Soft, Blocks, Rows, Hologram }   // a wall in front of you: a soft hole and your outline; or it glitches open, no outline
        public enum ArStepLook { None, Tiles, Patch, Sparks }    // the floor: the tiles you step on; a patch round your feet; only their lines
        public static PvOpening PvOpens = PvOpening.Soft;
        public static ArStepLook ArSteps = ArStepLook.None;

        const float ArStepReach = 15f, ArPatchR = 62f, ArPatchBit = 12.5f;
        readonly Dictionary<long, float> arStepped = new Dictionary<long, float>();  // a tile (half a floor square): when it was last stood on
        readonly List<long> arStepGone = new List<long>();

        /// Over the floor, under all that lies on it.
        void ArFootsteps()
        {
            if (ArSteps == ArStepLook.None)
                return;
            float w = FloorStep, h = FloorStepY, now = Time.time;
            foreach (var p in game.Players.Values)
            {
                if (p.Downed)
                    continue;
                if (ArSteps == ArStepLook.Patch) { ArPatch(p.Disp); continue; }
                int x0 = Mathf.FloorToInt((p.Disp.X - ArStepReach) / w), x1 = Mathf.FloorToInt((p.Disp.X + ArStepReach) / w), y0 = Mathf.FloorToInt((p.Disp.Y - ArStepReach * 0.6f) / h), y1 = Mathf.FloorToInt((p.Disp.Y + ArStepReach * 0.6f) / h);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        arStepped[(long)y << 32 | (uint)x] = now;
            }
            arStepGone.Clear();
            foreach (var kv in arStepped)
            {
                int x = (int)(uint)kv.Key, y = (int)(kv.Key >> 32);
                float dice = ArDice(x * w, y * h, 131), age = now - kv.Value - 0.25f - dice * 0.5f;  // (below 0: still down)
                if (age > 0.3f) { arStepGone.Add(kv.Key); continue; }
                float tx0 = x * w, ty0 = y * h;
                if (!ArStepFloor(tx0 + w * 0.5f, ty0 + h * 0.5f))
                    continue;
                if (ArSteps == ArStepLook.Sparks) ArSpark(tx0, ty0, w, h, now - kv.Value, dice);
                else ArStepTile(tx0, ty0, w, h, age);
            }
            foreach (long k in arStepGone)
                arStepped.Remove(k);
        }

        bool ArStepFloor(float x, float y) => arNow == null || ArOnFloor(x, y);  // (the plain walls stand over what lies under them)

        void ArStepTile(float x, float y, float w, float h, float age)
        {
            float back = Mathf.Clamp01(age / 0.3f);  // (rendering back in: a flash, then its picture)
            if (back < 0.35f)
            {
                float on = 0.9f + 0.1f * Mathf.Sin(Time.time * 17f + x);
                ArFlat(x, y, x + w, y + h, 0f, new Color(0.03f, 0.055f, 0.08f, 0.88f));
                var line = ArGlass.WithAlpha(0.34f * on);
                ArFlat(x, y, x + 1.2f, y + h, 0f, line); ArFlat(x, y, x + w, y + 1.2f, 0f, line);
                float d = ArBeat(x, y, 6f, 133, out float u);
                if (d < 0.4f)
                {
                    float ry = y + h * (0.1f + d * 1.9f);
                    ArFlat(x, ry, x + w * (0.4f + u * 0.6f), ry + 2.6f, 0f, (d < 0.15f ? ArFringe : ArGlass).WithAlpha(0.32f));
                }
            }
            if (age > 0f)
            {
                bool was = ArGlow();
                ArFlat(x, y, x + w, y + h, 0f, ArGlass.WithAlpha(0.13f * (1f - back)));
                pvGlowNow = was;
            }
        }

        /// The floor's bits round a pair of feet, gone the likelier the nearer.
        void ArPatch(V2 at)
        {
            const float b = ArPatchBit;
            int x0 = Mathf.FloorToInt((at.X - ArPatchR) / b), x1 = Mathf.FloorToInt((at.X + ArPatchR) / b), y0 = Mathf.FloorToInt((at.Y - ArPatchR) / b), y1 = Mathf.FloorToInt((at.Y + ArPatchR) / b);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x * b, py = y * b, near = 1f - (new V2(px + b * 0.5f, py + b * 0.5f) - at).Length / ArPatchR;
                    if (near <= 0f || !ArStepFloor(px + b * 0.5f, py + b * 0.5f))
                        continue;
                    float d = ArDice(px, py, 135) * 0.7f + ArBeat(px, py, 5f, 137, out _) * 0.3f;
                    if (near < d * 0.75f)
                    {
                        if (near > d * 0.75f - 0.07f) ArFlat(px, py, px + b, py + b, 0f, (d < 0.45f ? ArFringe : ArGlass).WithAlpha(0.2f));
                        continue;
                    }
                    ArFlat(px, py, px + b, py + b, 0f, new Color(0.03f, 0.055f, 0.08f, 0.88f));
                    if ((x & 1) == 0) ArFlat(px, py, px + 1f, py + b, 0f, ArGlass.WithAlpha(0.26f));
                    if ((y & 1) == 0) ArFlat(px, py, px + b, py + 1f, 0f, ArGlass.WithAlpha(0.26f));
                }
        }

        /// Its picture stays: its edges light up, and a row or two slips.
        void ArSpark(float x, float y, float w, float h, float age, float dice)
        {
            float k = 1f - Mathf.Clamp01(age / 0.55f);
            if (k <= 0f)
                return;
            bool was = ArGlow();
            var line = ArGlass.WithAlpha(0.42f * k);
            ArFlat(x, y, x + w, y + 1.4f, 0f, line); ArFlat(x, y + h - 1.4f, x + w, y + h, 0f, line);
            ArFlat(x, y, x + 1.4f, y + h, 0f, line); ArFlat(x + w - 1.4f, y, x + w, y + h, 0f, line);
            for (int i = 0; i < 2; i++)
            {
                float d = ArBeat(x + i * 31f, y, 8f, 139, out _), ry = y + h * (0.12f + 0.76f * d), rx = x + w * 0.5f * ArDice(x, y + i * 7f + Mathf.Floor(Time.time * 8f), 141);
                ArFlat(rx, ry, rx + w * 0.5f, ry + 2.4f, 0f, (i == 0 ? ArGlass : ArFringe).WithAlpha(0.34f * k));
            }
            pvGlowNow = was;
        }
    }
}
