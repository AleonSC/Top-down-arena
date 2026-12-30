using UnityEngine;

namespace Arena
{
    /// The Rioter in the 3D view: a shouting prisoner in an orange jumpsuit, a broken cuff on each wrist, modelled, rigged and animated in Blender
    /// (Tools/Blender/Rioter.blend; FigureMesh.cs draws it). Here: which clip it is in and its colours. It sprints at you with its fists pumping, squares up
    /// and throws a haymaker from each side once it's close; one with a bottle holds it lit, draws it back and throws; the Ball and Chain is bent
    /// double, lunging on its free leg and dragging the chained one and its ball after it.
    public partial class ArenaApp
    {
        static readonly Vector3 RioterRag = new Vector3(10.8f, 27.06f, 15.14f);  // the end of the rag in its bottle, at rest
        const float RioterStride = 98f, RioterLurch = 72f;  // the ground a cycle of its run, and of the Ball and Chain's haul, covers (STRIDE and LURCH, Tools/Blender/rioter.py)

        void MsRioter(Enemy e, Rgba col, float t)
        {
            var m = PrisonBlender ? FigureMesh.Get("Rioter") : null;
            if (m == null)
            {
                MsRioterSolid(e, col, t);
                return;
            }
            bool chain = e.Variant == EnemyVariant.BallAndChain, bottle = Game.BottleRioter(e), cock = bottle && e.Phase == 1;
            float going = FigureStep(e, out var step), since = FigurePhase(e, step, t), beat = t * 1.25f + e.Id * 0.27f, fight = FigureClose(e, 46f) * (chain ? 0.8f : 1f), way = step.Way / (chain ? RioterLurch : RioterStride);
            FigurePose(m, chain ? "HaulIdle" : "Idle", t * (chain ? 0.38f : 0.62f) + e.Id * 0.37f);
            FigurePose(m, chain ? "Haul" : "Run", way, going);
            if (!cock)
            {
                if (!chain)
                    FigurePose(m, "Brawl", beat, fight * (1f - going));  // (on its feet it's thrown from the hips; on the run its legs run on)
                FigurePose(m, "Brawl", beat, fight, "spine");
            }
            if (bottle)
                FigurePose(m, "Hold", way, 1f, "uarmL");
            if (cock)
            {
                float k = Mathf.Clamp01(since / Game.BottleWind), into = Mathf.Clamp01(since / 0.1f);
                FigurePose(m, "Cock", k, into * (1f - going));
                FigurePose(m, "Cock", k, into, "spine");
            }
            else if (e.Phase == 2 && since < 0.55f)
            {
                float on = Mathf.Clamp01((0.55f - since) / 0.2f);
                FigurePose(m, "Throw", since / 0.3f, on * (1f - going));
                FigurePose(m, "Throw", since / 0.3f, on, "spine");
            }
            if (Game.HeldUp(e) || step.Tumbles && Game.Airborne(e))
                FigurePose(m, "Run", t * 2.6f + e.Id * 0.3f);  // his legs kick at the air
            FigureEase(step, t, 34f);
            FigureTumble(m, e, step, t);  // over a Thug's head, thrown or bowled over (ThugMoves.cs)

            Rgba dark = col.Mix(MsBoot, 0.4f), pale = RioterNumber.Mix(MsBoot, 0.08f), hair = chain ? new Rgba(0.42f, 0.4f, 0.4f) : e.Id % 3 == 0 ? new Rgba(0.42f, 0.24f, 0.13f) : new Rgba(0.2f, 0.14f, 0.12f), skin = RioterSkin.Mix(new Rgba(0.8f, 0.42f, 0.3f), 0.3f);
            FigurePaint(m);
            msGloss = 0.1f;
            FigureCol(m, "Suit", col.Mix(new Rgba(0.8f, 0.24f, 0.05f), 0.35f));
            FigureCol(m, "Dark", dark, 1f);
            FigureCol(m, "Vest", pale, 1f);
            FigureCol(m, "Patch", pale, 1.2f);
            FigureCol(m, "Skin", skin);
            FigureCol(m, "Buzz", hair.Mix(skin, 0.42f), 0.4f);
            FigureCol(m, "Stubble", hair.Mix(skin, 0.78f), 0.2f);
            FigureCol(m, "Brow", hair.Mix(MsBoot, 0.3f), 1.2f);
            FigureCol(m, "Eye", new Rgba(0.96f, 0.94f, 0.9f), 0.8f, false);
            FigureCol(m, "Pupil", MsBoot, 1.6f, false);
            FigureCol(m, "Mouth", new Rgba(0.3f, 0.05f, 0.07f), 1f, false);
            FigureCol(m, "Teeth", new Rgba(0.9f, 0.87f, 0.78f), 1.6f, false);
            FigureCol(m, bottle ? "Grip" : "Fist", skin);
            FigureCol(m, "Sole", MsBoot.Mix(MsSteel, 0.12f));
            int n = ThugInmate(e), tens = ThugSegs[n / 10 % 10], ones = ThugSegs[n % 10];
            for (int i = 0; i < 14; i++)
                if (((i < 7 ? tens >> i : ones >> (i - 7)) & 1) != 0)
                    FigureCol(m, ThugBars[i], MsBoot, 2f);
            msGloss = 0.4f;
            FigureCol(m, "Boot", MsBoot, 0.4f);
            msGloss = 1f;
            FigureCol(m, "Cuff", MsSteel, 0.8f);
            FigureCol(m, "Zip", MsSteel, 1.6f);
            if (bottle)
            {
                FigureCol(m, "Glass", BottleTell.Mix(MsBoot, 0.35f), 0.4f);
                msGloss = 0.1f;
                FigureCol(m, "Label", pale, 1f);
                FigureCol(m, "Rag", pale.Mix(new Rgba(1f, 0.5f, 0.15f), 0.35f), 0.4f);
            }
            if (chain)
            {
                FigureCol(m, "Chain", MsSteel.Mix(MsGun, 0.35f), 0.6f);
                msGloss = 0.45f;
                FigureCol(m, "Iron", RioterIron);
                msGloss = 0.1f;
                FigureCol(m, "Mark", pale, 1f);
            }
            FigureDraw(m);
            if (bottle)  // the rag alight, brighter as it's drawn back
            {
                Vector3 at = FigureSpot(m, "fistL", RioterRag);
                float lick = Mathf.Sin(t * 23f + e.Id) * 0.35f, g = cock ? 1.35f : 1f;
                MsGlow(at.x, at.y, at.z + 1.4f, 2f * g, 2f * g, (3f + lick) * g, new Rgba(1f, 0.55f, 0.15f));
                MsGlow(at.x + lick * 0.6f, at.y, at.z + (3.6f + lick) * g, 1.1f * g, 1.1f * g, 2.2f * g, new Rgba(1f, 0.85f, 0.4f));
            }
        }

        /// How close an enemy is to the nearest player on their feet: 0 while they are `from` px or more apart (edge to edge), 1 at half that.
        float FigureClose(Enemy e, float from)
        {
            float best = float.MaxValue;
            foreach (var p in game.Players.Values)
                if (!p.Downed)
                    best = Mathf.Min(best, e.Disp.DistanceTo(p.Disp) - p.Def.HitR - e.Radius);
            return Mathf.Clamp01((from - best) / (from * 0.5f));
        }
    }
}
