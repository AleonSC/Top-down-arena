using UnityEngine;

namespace Arena
{
    /// The Riot Shield in the 3D view: an officer in riot gear, both hands on a wide steel shield with its sides folded back, modelled,
    /// rigged and animated in Blender (Tools/Blender/RiotShield.blend; FigureMesh.cs draws it). Here: which clip it is in, its colours of the
    /// moment, its unit number, the cracks as the shield wears, and the baton off its belt once the shield has broken.
    public partial class ArenaApp
    {
        static readonly Rgba RiotPlate = new Rgba(0.17f, 0.2f, 0.29f), RiotCloth = new Rgba(0.24f, 0.33f, 0.56f), RiotFace = new Rgba(0.56f, 0.69f, 0.94f), RiotRim = new Rgba(0.24f, 0.31f, 0.5f),
            RiotVisor = new Rgba(0.45f, 0.72f, 0.95f), RiotInk = new Rgba(0.09f, 0.12f, 0.22f), RiotHazard = new Rgba(0.98f, 0.74f, 0.2f);

        void MsRiotShield(Enemy e, Rgba col, float t)
        {
            var m = FigureMesh.Get("RiotShield");
            if (m == null)
            {
                MsBrute(e, col, t);
                return;
            }
            byte st = Game.RiotState(e), crack = Game.RiotCrack(e);
            bool broken = crack >= Game.RiotCracked, low = st == Game.RiotLow, lunge = st == Game.RiotLunging;
            float wind = st == Game.RiotWinding ? Mathf.Max(0f, LungeWindT(e, t)) : 0f, own = e.Id * 0.37f;
            if (!msSteps.TryGetValue(e.Id, out var step))
                msSteps[e.Id] = step = new MsStep { Last = e.Disp, Frame = Time.frameCount };
            float going = step.Speed >= 6f ? Mathf.Clamp01(step.Speed / 40f) : 0f, rate = 14f;
            if (broken)
            {
                if (st == Game.RiotStaggered)
                    FigurePose(m, "Stagger", t * 1.1f + own);
                else
                {
                    FigurePose(m, "Flail", t * 2.6f + own);
                    FigurePose(m, "Rush", step.Way / 38f, going);
                    rate = 24f;
                }
            }
            else
            {
                FigurePose(m, "Idle", t * 0.4f + own);
                FigurePose(m, "Walk", step.Way / 38f, going);
                if (st == Game.RiotWinding)
                {
                    FigurePose(m, "Brace", wind);
                    rate = 40f;
                }
                else if (lunge)
                {
                    FigurePose(m, "Bash", t * 4f);
                    rate = 45f;
                }
                else if (low)
                    FigurePose(m, "Low", t * 1.6f + own);
            }
            FigureEase(step, t, rate);

            FigurePaint(m);
            msGloss = 0.35f;
            FigureCol(m, "Fatigue", RiotCloth);
            FigureCol(m, "Plate", RiotPlate, 1.6f);
            FigureCol(m, "Trim", RiotPlate.Mix(MsSteel, 0.25f), 2.4f);
            FigureCol(m, "Visor", RiotVisor, 2f);
            FigureCol(m, "Shine", new Rgba(0.92f, 0.97f, 1f), 4f, false);
            FigureCol(m, "Dark", MsBoot, -0.5f);
            FigureCol(m, "Patch", new Rgba(0.92f, 0.92f, 0.84f), 3f);
            FigureCol(m, "Glove", OfficerGlove, 0.4f);
            FigureCol(m, "Boot", MsBoot, 1f);
            FigureCol(m, "Sole", MsBoot);
            FigureCol(m, "Leather", MsLeather.Mix(MsBoot, 0.6f), 1.2f);
            FigureCol(m, "Steel", MsSteel, 1.6f);
            FigureCol(m, "Radio", MsGun, 2f);
            FigureCol(m, "Lamp", new Rgba(1f, 0.25f, 0.2f), 2.6f, false);
            FigureCol(m, broken ? "Baton" : "BatonHip", MsBoot, 0.6f);
            if (!broken)
            {
                // which way the shield faces: seen from its face it covers what's behind it, from its back it is covered
                float turned = low ? 1.35f : 0f, over = Vector3.Dot(MsDir(V3(Mathf.Cos(turned), Mathf.Sin(turned), 0f)), msEye) > 0f ? 6f : -4f;
                float hot = lunge ? 0.6f : 0.45f * wind;
                Rgba face = RiotFace.Mix(RiotInk, 0.07f * crack).Mix(Rgba.White, hot), dark = RiotInk.Mix(Rgba.White, hot * 0.4f);
                FigureCol(m, "Face", face, over);
                FigureCol(m, "Back", RiotRim.Mix(RiotInk, 0.3f), over);
                FigureCol(m, "Grip", MsBoot, over < 0f ? 1f : 0f);
                FigureCol(m, "Rim", RiotRim.Mix(Rgba.White, lunge ? 0.7f : 0.8f * wind), over + 0.6f);  // (heating to white as the bash comes)
                FigureCol(m, "Rib", face.Mix(RiotRim, 0.35f), over + 2f);
                FigureCol(m, "Glass", new Rgba(0.12f, 0.17f, 0.3f), over + 1f);
                FigureCol(m, "Glint", new Rgba(0.6f, 0.8f, 1f), over + 3f, false);
                FigureCol(m, "Stripe", RiotHazard, over + 3.4f);
                FigureCol(m, "Hazard", dark, over + 4f);
                FigureCol(m, "Rivet", RiotFace.Mix(Rgba.White, 0.5f), over + 4f);
                for (int k = 1; k <= Mathf.Min(crack, 3); k++)
                    FigureCol(m, k == 1 ? "Crack1" : k == 2 ? "Crack2" : "Crack3", RiotInk, over + 4.6f);
                int n = RiotUnit(e), tens = ThugSegs[n / 10 % 10], ones = ThugSegs[n % 10];
                for (int i = 0; i < 14; i++)
                    if (((i < 7 ? tens >> i : ones >> (i - 7)) & 1) != 0)
                        FigureCol(m, ThugBars[i], dark, over + 4f);
            }
            FigureDraw(m);

            if (st == Game.RiotStaggered)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = MsRound(t * 6f + k * MathX.Tau / 3f, 11f, 55f);
                    MsGlow(p.x, p.y, p.z, 1.8f, 1.8f, 1.8f, new Rgba(1f, 0.95f, 0.6f));
                }
        }

        /// The number on its shield, 10-99, the same for as long as it lives (never 88, a hate symbol).
        static int RiotUnit(Enemy e)
        {
            int n = 10 + e.Id * 53 % 90;
            return n == 88 ? 87 : n;
        }
    }
}
