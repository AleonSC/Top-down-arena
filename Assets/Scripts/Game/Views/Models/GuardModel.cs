using UnityEngine;

namespace Arena
{
    /// The Guard in the 3D view, and its Sergeant: khaki, a tie, a peaked cap and a side-handled nightstick, modelled, rigged and animated in
    /// Blender (Tools/Blender/Guard.blend; FigureMesh.cs draws it). Here: which clip it is in and its colours. Its stick points where
    /// GuardBatonAngle (GuardLook.cs) says all through a swing, as its zone on the floor does.
    public partial class ArenaApp
    {
        public static bool PrisonBlender = true;  // (false: the officers, Turnkey, Rioter and Shiv built in code, as before: the preview's PRISONOLD=1)
        static readonly Rgba OfficerHair = new Rgba(0.24f, 0.15f, 0.1f);
        static readonly Vector3 GuardTip = new Vector3(30.5f, 45.9f, -4f);  // the end of its stick, at rest
        const float GuardStride = 102f, GuardWalk = 64f;  // the ground a cycle of its run, and of its walk, covers (STRIDE, HALF and STANCE, Tools/Blender/guard.py)

        /// The clip its attack is in, how far through it (0-1), and how fast it eases into it.
        static string GuClip(Enemy e, float swing, float wind, out float at, out float rate)
        {
            bool first = Game.BatonSide(e) > 0f;
            rate = 34f;
            switch (e.LarderStage)
            {
                case Game.SmashWinding:
                    const float Up = 1f - Game.SmashFall / Game.SmashWind;
                    float w = Game.SmashWindT(e);
                    bool falls = w > Up;
                    at = falls ? (w - Up) / (1f - Up) : w / Up;
                    rate = falls ? 90f : 26f;
                    return falls ? "Smash" : "Raise";
                case Game.SmashStuck:
                    at = Game.SmashAge(e) / Game.StuckTime;
                    rate = at < 0.12f ? 90f : 34f;
                    return "Stuck";
                case Game.BatWinding:
                    at = Game.BatWindT(e);
                    return "BatWind";
                case Game.BatThrough:
                    at = Game.BatSwingT(e);
                    rate = 90f;
                    return "Bat";
            }
            bool hit = swing >= 0f;
            at = hit ? swing : wind;
            rate = hit ? 90f : 34f;
            return hit ? first ? "SwingA" : "SwingB" : first ? "WindA" : "WindB";
        }

        void MsGuard(Enemy e, Rgba col, float t)
        {
            var m = PrisonBlender ? FigureMesh.Get("Guard") : null;
            if (m == null)
            {
                MsGuardSolid(e, col, t);
                return;
            }
            bool sarge = e.Variant == EnemyVariant.Sergeant, idle = e.LarderStage == Game.LarderIdle;
            float swing = Game.BatonSwingT(e), wind = Game.BatonWindT(e), going = FigureStep(e, out var step), rate = Mathf.Lerp(16f, 34f, going);
            FigurePose(m, "Idle", t * 0.3f + e.Id * 0.37f);
            FigurePose(m, "Walk", step.Way / GuardWalk, going);
            FigurePose(m, "Run", step.Way / GuardStride, Mathf.SmoothStep(0f, 1f, (step.Speed / mU - 95f) / 50f));  // (walking while it draws back: GuardPace)
            if (idle)
                FigurePose(m, "ReadyA", 0f, GuardReady(e), "spine");
            else
            {
                string clip = GuClip(e, swing, wind, out float at, out rate);
                FigurePose(m, clip, at, 1f - 0.8f * going);  // (planted; or its legs run on)
                FigurePose(m, clip, at, 1f, "spine");
            }
            FigureEase(step, t, rate);

            Rgba shirt = new Rgba(0.7f, 0.59f, 0.39f), gold = GuardBadge.Mix(new Rgba(0.9f, 0.5f, 0.1f), 0.35f), ink = MsBoot;
            FigurePaint(m);
            msGloss = 0.12f;
            FigureCol(m, "Shirt", shirt);
            FigureCol(m, "Trim", shirt.Mix(Rgba.White, 0.18f), 1.4f);
            FigureCol(m, "Strap", shirt.Mix(MsSlacks, 0.4f), 1.8f);
            FigureCol(m, "Tie", ink, 2.2f);
            FigureCol(m, "Skin", OfficerSkin);
            FigureCol(m, "Hair", OfficerHair, 0.8f);
            FigureCol(m, sarge ? "Walrus" : "Tash", OfficerHair, 1.6f);
            FigureCol(m, "Eye", new Rgba(0.96f, 0.94f, 0.9f), 0.8f, false);
            FigureCol(m, "Pupil", ink, 1.6f, false);
            FigureCol(m, "Slacks", MsSlacks.Mix(MsNavy, 0.35f));
            FigureCol(m, "Stripe", sarge ? gold : MsSlacks.Mix(GuardShirt, 0.5f), 1.2f);
            FigureCol(m, "Pouch", MsLeather, 1.6f);
            FigureCol(m, "Radio", MsGun, 1.8f);
            FigureCol(m, "Lamp", new Rgba(1f, 0.25f, 0.2f), 2.6f, false);
            FigureCol(m, "Cap", GuardCap.Mix(MsNavy, 0.45f), 0.6f);
            FigureCol(m, "Sole", ink.Mix(MsSteel, 0.12f));
            msGloss = 0.6f;
            FigureCol(m, "Band", sarge ? gold : ink, 0.8f);
            FigureCol(m, "Peak", ink, 1.4f);
            FigureCol(m, "Belt", ink, 0.8f);
            FigureCol(m, "Boot", ink, 0.4f);
            FigureCol(m, "Gold", gold, 2.4f);
            if (sarge)
                FigureCol(m, "Chevron", gold, 2f);
            FigureCol(m, "Stick", GuardBaton.Mix(MsNavy, 0.3f), 0.4f);
            FigureDraw(m);
            wind = Mathf.Max(wind, Mathf.Max(Game.SmashWindT(e), Game.BatWindT(e)));
            if (wind > 0f && swing < 0f)  // the end of it lit as it's drawn back
            {
                Vector3 tip = FigureSpot(m, "fistL", GuardTip);
                float g = 1.5f + 2.6f * wind;
                MsGlow(tip.x, tip.y, tip.z, g, g, g, new Rgba(1f, 0.9f, 0.6f));
            }
        }
    }
}
