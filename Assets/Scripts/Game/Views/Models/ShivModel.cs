using UnityEngine;

namespace Arena
{
    /// The Shiv in the 3D view, both kinds, modelled, rigged and animated in Blender (Tools/Blender/Shiv.blend and TwinShiv.blend; FigureMesh.cs
    /// draws them): hooded, two lit eyes in the dark of it, one long shank; or wiry and shirtless, a red headband and a shank in each hand. Here:
    /// which clip it is in and its colours. It prowls low, coils over its back foot as it winds up, and goes all the way into its thrust.
    public partial class ArenaApp
    {
        static readonly Vector3 ShivEdge = new Vector3(3.1f, 31f, 6f), ShivPoint = new Vector3(14.9f, 42f, -4f);  // along its blade, at rest

        void MsShiv(Enemy e, Rgba col, float t)
        {
            bool hooded = e.Id % 2 == 0;
            var m = PrisonBlender ? FigureMesh.Get(hooded ? "Shiv" : "TwinShiv") : null;
            if (m == null)
            {
                MsShivSolid(e, col, t);
                return;
            }
            float draw = Mathf.Max(0f, LungeWindT(e, t)), going = FigureStep(e, out var step), since = FigurePhase(e, step, t), rate = 18f;
            FigurePose(m, "Idle", t * 0.55f + e.Id * 0.37f);
            FigurePose(m, "Run", step.Way / 73.3f, going);
            if (e.Phase == 2)
            {
                FigurePose(m, "Lunge", Mathf.Clamp01(since / 0.16f));
                rate = 70f;
            }
            else if (draw > 0f)
            {
                float shake = draw > 0.7f ? (draw - 0.7f) * 0.2f * (1f + Mathf.Sin(t * 60f + e.Id)) : 0f;  // (cocked, it trembles)
                FigurePose(m, "Wind", draw - shake);
                rate = 40f;
            }
            FigureEase(step, t, rate);
            FigureTumble(m, e, step, t);  // bowled over by a Thug (ThugMoves.cs)

            Rgba skin = RioterSkin.Mix(new Rgba(0.8f, 0.42f, 0.3f), 0.3f);
            FigurePaint(m);
            msGloss = 0.1f;
            FigureCol(m, "Skin", skin);
            FigureCol(m, "Tape", ThugTape.Mix(MsBoot, 0.12f), 0.6f);
            FigureCol(m, "Sole", MsBoot.Mix(MsSteel, 0.12f));
            if (hooded)
            {
                Rgba marl = col.Mix(MsBoot, 0.42f);
                FigureCol(m, "Hoodie", marl);
                FigureCol(m, "Trim", marl.Mix(MsBoot, 0.35f), 1f);
                FigureCol(m, "String", RioterNumber, 1.6f);
                FigureCol(m, "Pants", new Rgba(0.24f, 0.24f, 0.3f));
                FigureCol(m, "Shade", new Rgba(0.03f, 0.03f, 0.05f), 0f, false);
                FigureCol(m, "Glow", new Rgba(1f, 1f, 0.92f).Mix(ShivRed, 0.55f * draw), 1.2f, false);
            }
            else
            {
                Rgba suit = ThugJumpsuit.Mix(new Rgba(0.8f, 0.24f, 0.05f), 0.35f), hair = new Rgba(0.2f, 0.14f, 0.12f);
                FigureCol(m, "Suit", suit, 0.4f);
                FigureCol(m, "Dark", suit.Mix(MsBoot, 0.25f), 0.4f);
                FigureCol(m, "Ink", new Rgba(0.2f, 0.3f, 0.5f).Mix(skin, 0.15f), 1.4f);
                FigureCol(m, "Band", ShivRed, 1f);
                FigureCol(m, "Buzz", hair.Mix(skin, 0.35f), 0.4f);
                FigureCol(m, "Stubble", hair.Mix(skin, 0.7f), 0.2f);
                FigureCol(m, "Brow", hair.Mix(MsBoot, 0.3f), 1.2f);
                FigureCol(m, "Mouth", new Rgba(0.3f, 0.08f, 0.08f), 1f);
                FigureCol(m, "Eye", new Rgba(0.96f, 0.94f, 0.9f), 0.8f, false);
                FigureCol(m, "Pupil", MsBoot, 1.6f, false);
            }
            msGloss = 0.4f;
            FigureCol(m, "Boot", MsBoot, 0.4f);
            msGloss = 1f;
            FigureCol(m, "Blade", ShivBlade.Mix(Rgba.White, 0.4f * draw), 0.8f);
            FigureDraw(m);
            if (draw > 0.45f)  // a glint runs up the blade as it's cocked
            {
                float g = (draw - 0.45f) / 0.55f, r = 1.2f + 1.8f * g;
                Vector3 at = FigureSpot(m, "fistL", Vector3.Lerp(ShivEdge, ShivPoint, g));
                MsGlow(at.x, at.y, at.z, r, r, r, Rgba.White);
            }
        }
    }
}
