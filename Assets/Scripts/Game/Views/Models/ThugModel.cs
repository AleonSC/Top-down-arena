using UnityEngine;

namespace Arena
{
    /// The Thug in the 3D view: the Heavyweight of ThugLook.cs, modelled, rigged and animated in Blender (Tools/Blender/Thug.blend;
    /// FigureMesh.cs draws it). Here: which clip it is in, and its colours of the moment: skin that flushes and veins that swell as it
    /// loses health, bloodier knuckles, the punching fist glowing as it's drawn back, steel on its shoulders while it's braced, its number.
    /// Its throw and its charge's end: ThugMoves.cs.
    public partial class ArenaApp
    {
        static readonly Rgba HeavySkin = new Rgba(0.68f, 0.44f, 0.31f), HeavyTape = new Rgba(0.68f, 0.64f, 0.55f), HeavySuit = new Rgba(0.86f, 0.4f, 0.1f), HeavyBoot = new Rgba(0.4f, 0.26f, 0.16f),
            HeavyTattoo = new Rgba(0.13f, 0.2f, 0.42f), HeavyVein = new Rgba(0.7f, 0.08f, 0.1f);
        static readonly string[] ThugBars = { "N00", "N01", "N02", "N03", "N04", "N05", "N06", "N10", "N11", "N12", "N13", "N14", "N15", "N16" };

        const float ThugCycle = 50f;  // the ground a cycle of his walk covers (STRIDE, Tools/Blender/thug.py)

        void MsThug(Enemy e, Rgba col, float t)
        {
            var m = FigureMesh.Get("Thug");
            if (m == null)
            {
                MsBrute(e, col, t);
                return;
            }
            float rage = Game.BruteRage(e), wind = Game.PunchWindT(e), jab = Game.PunchJabT(e);
            float brace = !Game.ThugBracing(e) ? 0f : e.LarderStage == Game.ThugAiming ? Mathf.Clamp01(Game.ChargeBuildT(e) * 5f) : 1f;
            if (!msSteps.TryGetValue(e.Id, out var step))
                msSteps[e.Id] = step = new MsStep { Last = e.Disp, Frame = Time.frameCount };
            FigurePose(m, "Idle", t * (0.35f + 0.45f * rage) + e.Id * 0.37f);
            if (step.Speed >= 6f)
                FigurePose(m, "Walk", step.Way / ThugCycle, Mathf.Clamp01(step.Speed / 40f));
            float rate = step.Speed >= 6f ? 34f : 14f;  // (slower, his steps would trail behind the floor)
            if (ThugMovePose(m, e, t, ref rate))
            { }  // lifting, throwing or seeing stars (ThugMoves.cs)
            else if (Game.ThugRushing(e))
            {
                FigurePose(m, "Rush", t * 3.4f);
                rate = 40f;
            }
            else if (brace > 0f)
                FigurePose(m, "Brace", brace);
            else if (jab >= 0f)
            {
                FigurePose(m, "Jab", jab);
                rate = 90f;
            }
            else if (wind > 0f)
            {
                FigurePose(m, "Wind", wind);
                rate = 30f;
            }
            FigureEase(step, t, rate);

            Rgba skin = HeavySkin.Mix(new Rgba(0.85f, 0.18f, 0.12f), 0.5f * rage), blood = new Rgba(0.6f, 0.2f, 0.17f).Mix(new Rgba(0.8f, 0.08f, 0.07f), rage);
            float hot = Mathf.Max(wind * (0.75f + 0.25f * Mathf.Sin(t * 30f)), jab >= 0f ? 0.6f * (1f - jab) : 0f);
            FigurePaint(m);
            msGloss = 0.16f;
            FigureCol(m, "Skin", skin);
            FigureCol(m, "Ink", HeavyTattoo.Mix(skin, 0.12f));
            FigureCol(m, "Lip", skin.Mix(HeavyVein, 0.55f), 1f);
            FigureCol(m, "Top", col.Mix(MsBoot, 0.24f), 1f);
            FigureCol(m, "Suit", HeavySuit, 1.6f);
            FigureCol(m, "Boot", HeavyBoot);
            FigureCol(m, "Sole", MsBoot);
            FigureCol(m, "Tape", HeavyTape, 0.8f);
            FigureCol(m, "TapeP", HeavyTape.Mix(PunchTell, hot), 0.8f);
            FigureCol(m, "Knuckle", blood, 2.8f);
            FigureCol(m, "KnuckleP", blood.Mix(PunchTell, hot), 2.8f);
            FigureCol(m, "Steel", MsSteel, 0.5f);
            FigureCol(m, "Dark", MsBoot, 1.2f);
            FigureCol(m, "Eye", Rgba.White.Mix(new Rgba(1f, 0.3f, 0.12f), rage), 1f, false);
            if (rage > 0.3f)
                FigureCol(m, "Vein", skin.Mix(HeavyVein, Mathf.Clamp01((rage - 0.3f) * 2f)), 1f);
            if (brace > 0.05f && !e.ThugBare)  // (a wall has knocked them off for good)
            {
                float sheen = 0.1f + 0.12f * Mathf.Sin(t * 8f + e.Id);
                FigureCol(m, "Plate", MsSteel.Mix(Rgba.White, sheen), 1f);
                FigureCol(m, "Trim", MsGun, 1.6f);
                FigureCol(m, "Rivet", Rgba.White, 2f);
            }
            int n = ThugInmate(e), tens = ThugSegs[n / 10 % 10], ones = ThugSegs[n % 10];
            for (int i = 0; i < 14; i++)
                if (((i < 7 ? tens >> i : ones >> (i - 7)) & 1) != 0)
                    FigureCol(m, ThugBars[i], RioterNumber.Mix(MsBoot, 0.25f), 3f);
            FigureDraw(m);
        }

        /// The Thug's inmate number, the same in every view.
        static int ThugInmate(Enemy e) => 10 + e.Id * 37 % 90;
    }
}
