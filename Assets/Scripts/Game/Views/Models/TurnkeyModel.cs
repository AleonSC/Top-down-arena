using UnityEngine;

namespace Arena
{
    /// The Turnkey in the 3D view: the prison's janitor in mustard overalls and a beanie, a ring of brass keys swinging at his hip, a Floor Mine on his
    /// back and his hammer, modelled, rigged and animated in Blender (Tools/Blender/Turnkey.blend; FigureMesh.cs draws it). Here: which clip it is in,
    /// its colours and the sparks. He scurries off with a look back at you; he kneels to set a trap and taps it home with his hammer; he drives a peg with
    /// three blows for a Cell Door.
    public partial class ArenaApp
    {
        static readonly Vector3 TurnkeyPeg = new Vector3(6.45f, -30.46f, 9.53f), TurnkeyTrap = new Vector3(12.5f, 0f, 4.4f);  // the top of the peg in his fist, and of the trap, at rest (turnkey.py)
        const float TurnkeyStride = 104.5f;  // the ground a cycle of his run covers (turnkey.py run: 2 * HALF / STANCE)
        static readonly float[] TurnkeyTaps = { 0.52f, 0.76f }, TurnkeyBlows = { 0.27f, 0.57f, 0.87f };  // when his hammer lands (turnkey.py plant, nail)

        void MsTurnkey(Enemy e, Rgba col, float t)
        {
            var m = PrisonBlender ? FigureMesh.Get("Turnkey") : null;
            if (m == null)
            {
                MsTurnkeySolid(e, col, t);
                return;
            }
            bool planting = e.Phase == 2, building = e.Phase == 3;
            float going = FigureStep(e, out var step), work = planting ? 1f - Mathf.Clamp01(e.PhaseT / Game.TurnkeyPlant) : building ? 1f - Mathf.Clamp01(e.PhaseT / Game.TurnkeyBuild) : 0f;
            FigurePose(m, "Idle", t * 0.28f + e.Id * 0.37f);
            FigureGait(m, step, TurnkeyStride, going, "Run");
            if (planting || building)
                FigurePose(m, planting ? "Plant" : "Build", work);
            else if (going > 0f)  // a look back over his shoulder now and then, as he runs
            {
                float look = MathX.Fmod(t * 0.55f + e.Id * 0.37f, 1f), yaw = Mathf.Clamp01(Mathf.Min(look, 0.34f - look) * 12f) * going * ((e.Id & 1) == 0 ? 0.55f : -0.55f), s = Mathf.Sin(yaw), c = Mathf.Cos(yaw);
                int o = m.BoneOf("head") * 4;
                float x = fgRot[o], y = fgRot[o + 1], z = fgRot[o + 2], w = fgRot[o + 3];
                FigureTurn(o, c * x - s * y, c * y + s * x, c * z + s * w, c * w - s * z, 1f);
            }
            FigureEase(step, t, building ? 50f : planting ? 34f : 18f);

            Rgba ink = MsBoot, cloth = TurnkeyOveralls, under = new Rgba(0.36f, 0.4f, 0.5f), glove = new Rgba(0.34f, 0.28f, 0.2f), mine = new Rgba(0.42f, 0.46f, 0.32f), lamp = new Rgba(0.4f, 0.08f, 0.06f).Mix(AlarmRed, MathX.Fmod(t * 0.9f + e.Id * 0.3f, 1f) < 0.25f ? 1f : 0f);
            FigurePaint(m);
            msGloss = 0.1f;
            FigureCol(m, "Shirt", under);
            FigureCol(m, "Overalls", cloth);
            FigureCol(m, "Patch", cloth.Mix(ink, 0.35f), 1.4f);
            FigureCol(m, "Strap", new Rgba(0.5f, 0.4f, 0.2f), 1.6f);
            FigureCol(m, "Skin", OfficerSkin);
            FigureCol(m, "Stubble", OfficerSkin.Mix(ink, 0.36f), 0.6f);
            FigureCol(m, "Mouth", OfficerSkin.Mix(ink, 0.75f), 1.6f, false);
            FigureCol(m, "Hair", TurnkeyHair, 0.8f);
            FigureCol(m, "Brow", TurnkeyHair, 1.4f);
            FigureCol(m, "Eye", new Rgba(0.96f, 0.94f, 0.9f), 0.8f, false);
            FigureCol(m, "Pupil", ink, 1.6f, false);
            FigureCol(m, "Knit", TurnkeyBeanie.Mix(col, 0.15f), 0.6f);
            FigureCol(m, "Brim", col.Mix(ink, 0.06f), 1f);
            FigureCol(m, "Red", new Rgba(0.85f, 0.25f, 0.2f), 1.8f);
            FigureCol(m, "Sole", ink.Mix(MsSteel, 0.12f));
            msGloss = 0.3f;
            FigureCol(m, "Glove", glove);
            FigureCol(m, "Cuff", glove.Mix(Rgba.White, 0.16f), 0.6f);
            FigureCol(m, "Boot", MsLeather, 0.4f);
            FigureCol(m, "Wood", new Rgba(0.55f, 0.4f, 0.22f));
            msGloss = 0.6f;
            FigureCol(m, "Mine", mine, 0.8f);
            FigureCol(m, "Light", lamp, 2f, false);
            msGloss = 1f;
            FigureCol(m, "Brass", KeyBrass, 1.2f);
            FigureCol(m, "Steel", MsSteel, 2f);
            FigureCol(m, "Iron", MsSteel.Mix(ink, 0.45f), 0.4f);
            if (building)
                FigureCol(m, "Peg", MsSteel, 0.4f);
            if (planting)
            {
                msGloss = 0.4f;
                FigureCol(m, "Trap", mine.Mix(ink, 0.2f));
                FigureCol(m, "Plate", mine.Mix(Rgba.White, 0.16f), 0.6f);
                FigureCol(m, "TrapLight", work > TurnkeyTaps[1] ? AlarmRed : new Rgba(0.4f, 0.08f, 0.06f), 1.2f, false);
            }
            FigureDraw(m);
            if (!planting && !building)
                return;

            float each = planting ? Game.TurnkeyPlant : Game.TurnkeyBuild;  // a burst of sparks at each blow
            Vector3 hit = planting ? FigureSpot(m, "trap", TurnkeyTrap) : FigureSpot(m, "fistR", TurnkeyPeg);
            foreach (float at in planting ? TurnkeyTaps : TurnkeyBlows)
            {
                float u = (work - at) * each / 0.16f;
                if (u < 0f || u >= 1f)
                    continue;
                float size = (planting ? 2.6f : 3.8f) * (1f - u);
                MsGlow(hit.x, hit.y, hit.z, size, size, size, KeyBrass.Mix(Rgba.White, 0.5f).WithAlpha(1f - u));
                for (int k = 0; k < 7; k++)
                {
                    float a = (k + OrbHash(e.Id + k * 7 + (int)(at * 100f))) * MathX.Tau / 7f, far = (planting ? 5f : 9f) * (0.6f + 0.8f * OrbHash(e.Id + k * 13));
                    Vector3 dir = V3(Mathf.Cos(a), Mathf.Sin(a), 0.7f), p = hit + dir * (far * u);
                    p.z -= 5f * u * u;
                    MsLimb(p, p + dir * (3f * (1f - u)), 0.5f * (1f - u) + 0.1f, 0.1f, KeyBrass.Mix(Rgba.White, 0.4f * (1f - u)), 4);
                }
            }
        }

        static readonly Rgba TurnkeyHair = new Rgba(0.3f, 0.22f, 0.16f);
    }
}
