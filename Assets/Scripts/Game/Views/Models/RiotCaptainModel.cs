using UnityEngine;

namespace Arena
{
    /// The Riot Captain in the 3D view: a heavy old officer in a navy greatcoat behind a curved riot shield, modelled, rigged and animated
    /// in Blender (Tools/Blender/RiotCaptain.blend; FigureMesh.cs draws it). Here: which clip each of its moves is in, what its hands hold
    /// (baton, gas canister, whistle, shotgun), its colours of the moment, and the stars and whistle calls round it.
    public partial class ArenaApp
    {
        static readonly Rgba CapCoat = new Rgba(0.17f, 0.23f, 0.45f), CapHat = new Rgba(0.13f, 0.17f, 0.35f), CapSkin = new Rgba(0.72f, 0.48f, 0.36f), CapHair = new Rgba(0.68f, 0.68f, 0.72f),
            CapLining = new Rgba(0.55f, 0.1f, 0.13f), CapBlack = new Rgba(0.1f, 0.1f, 0.13f), CapWood = new Rgba(0.46f, 0.27f, 0.14f), CapPlate = new Rgba(0.5f, 0.61f, 0.86f), CapRim = new Rgba(0.27f, 0.35f, 0.56f);

        static readonly Vector3 CapPea = new Vector3(6.4f, -38.19f, 18.18f);  // his whistle in his right fist, at rest (riot_captain.py: HOLD(-1) + PEA)

        void MsCaptain(Enemy e, Rgba col, float t)
        {
            var m = FigureMesh.Get("RiotCaptain");
            if (m == null)
            {
                MsBrute(e, col, t);
                return;
            }
            byte st = e.Phase;
            float left = e.PhaseT;  // (counts down)
            bool dazed = st == Game.CapDazed, low = st == Game.CapLow, charge = st == Game.CapCharging, fans = st == Game.CapFans, gas = st == Game.CapGas, whistle = st == Game.CapWhistle;
            bool enraged = e.MaxHp > 0f && e.Hp < e.MaxHp * 0.5f;
            if (!msSteps.TryGetValue(e.Id, out var step))
                msSteps[e.Id] = step = new MsStep { Last = e.Disp, Frame = Time.frameCount };
            FigurePose(m, "Idle", t * 0.42f + e.Id * 0.37f);
            if (step.Speed >= 6f)
                FigurePose(m, "Walk", step.Way / 36f, Mathf.Clamp01(step.Speed / 40f));
            float rate = 14f;
            if (st == Game.CapWinding)
                FigurePose(m, "Wind", 1f - left / Game.CaptainWindup);
            else if (charge)
            {
                FigurePose(m, "Charge", t * 3.2f);
                rate = 30f;
            }
            else if (dazed)
                FigurePose(m, "Dazed", t * 0.8f);
            else if (low)
                FigurePose(m, "Low", t * 1.6f);
            else if (gas)
            {
                FigurePose(m, "Gas", 1f - left / Game.CaptainGasWindup);
                rate = 40f;
            }
            else if (fans)
            {
                FigurePose(m, "Fire", 1f - left / 0.4f);
                rate = 45f;
            }
            else if (whistle)
            {
                FigurePose(m, "Whistle", t * 2f);
                rate = 18f;
            }
            FigureEase(step, t, rate);

            // which way the shield faces: seen from its face it covers what's behind it, from its back it is covered
            float turned = dazed ? 1.45f : low ? 1.15f : 0f;
            float over = Vector3.Dot(MsDir(V3(Mathf.Cos(turned), Mathf.Sin(turned), 0f)), msEye) > 0f ? 5f : -3f;
            float flash = st == Game.CapWinding ? 0.35f + 0.35f * Mathf.Sin(t * 30f) : charge ? 0.55f : 0f;
            Rgba gold = enraged ? new Rgba(1f, 0.5f, 0.3f) : CaptainGold;
            FigurePaint(m);
            msGloss = 0.2f;
            FigureCol(m, "Coat", CapCoat);
            FigureCol(m, "Lapel", CapCoat.Mix(CapBlack, 0.45f), 0.8f);
            FigureCol(m, "Lining", CapLining, -2f);
            FigureCol(m, "Gold", gold, 2.4f);
            FigureCol(m, "Ribbon", new Rgba(0.8f, 0.16f, 0.18f), 1.8f);
            FigureCol(m, "Skin", enraged ? CapSkin.Mix(new Rgba(0.85f, 0.2f, 0.14f), 0.4f) : CapSkin);
            FigureCol(m, "Hair", CapHair, 0.8f);
            FigureCol(m, "Dark", CapBlack, 1.2f);
            FigureCol(m, "Eye", enraged ? new Rgba(1f, 0.35f, 0.15f) : Rgba.White, 1.4f, false);
            FigureCol(m, "Cap", CapHat, 1f);
            FigureCol(m, "Band", CapBlack, 1.2f);
            FigureCol(m, "Visor", CapBlack, 1.4f);
            FigureCol(m, "Leather", CapBlack.Mix(MsLeather, 0.25f), 0.8f);
            FigureCol(m, "Glove", OfficerGlove);
            FigureCol(m, "Slacks", CapHat.Mix(CapBlack, 0.4f), -4f);  // (its legs, under the skirts)
            FigureCol(m, "Boot", CapBlack, -4f);
            FigureCol(m, "Sole", MsBoot);
            FigureCol(m, "Steel", MsSteel, -2.5f);
            FigureCol(m, "Knuckle", MsSteel.Mix(CapBlack, 0.35f), 2.2f);
            FigureCol(m, "Back", CapRim.Mix(CapBlack, 0.35f), over);
            FigureCol(m, "Face", CapPlate.Mix(Rgba.White, flash), over);
            FigureCol(m, "Rim", CapRim.Mix(Rgba.White, flash * 0.5f), over + 1.8f);
            FigureCol(m, "Glass", new Rgba(0.12f, 0.17f, 0.3f), over + 1f);
            FigureCol(m, "Stripe", gold, over + 4f);
            FigureCol(m, "Letters", Rgba.White, over + 4f);
            FigureCol(m, "Scratch", CapRim, over + 3f);
            FigureCol(m, "Rivet", CapPlate.Mix(Rgba.White, 0.5f), over + 4f);
            if (gas)
            {
                if (left > 0.04f)  // (then it has left the hand)
                {
                    FigureCol(m, "Gas", GasGreen, -0.8f);
                    FigureCol(m, "GasTop", MsSteel, 0.4f);
                }
            }
            else if (fans)
            {
                FigureCol(m, "Gun", MsGun, over + 5f);
                FigureCol(m, "Wood", CapWood, over + 5.4f);
                if (left > 0.25f)
                    FigureCol(m, "Flash", new Rgba(1f, 0.86f, 0.5f), over + 7f, false);
            }
            else if (whistle)
            {
                msGloss = 1f;
                FigureCol(m, "Whistle", KeyBrass.Mix(Rgba.White, 0.2f + 0.2f * Mathf.Sin(t * 40f)), 3f);
                msGloss = 0.2f;
            }
            else
                FigureCol(m, "Baton", CapBlack, 0.4f);
            FigureDraw(m);

            if (dazed)
                for (int k = 0; k < 4; k++)
                {
                    Vector3 p = MsRound(t * 6f + k * MathX.Tau / 4f, 13f, 60f);
                    MsGlow(p.x + 12f, p.y, p.z, 1.8f, 1.8f, 1.8f, new Rgba(1f, 0.95f, 0.6f));
                }
            else if (whistle)  // the call going out over the top of the shield
            {
                Vector3 at = FigureSpot(m, "fistR", CapPea);
                MsGlow(at.x, at.y, at.z, 4.4f + 0.8f * Mathf.Sin(t * 40f), 4.4f, 4.4f, new Rgba(1f, 0.96f, 0.75f, 0.35f));
                for (int k = 0; k < 3; k++)
                {
                    float u = MathX.Fmod(t * 2.2f + k / 3f, 1f), r = 9f + u * 34f, wide = 0.95f - 0.25f * u;
                    MsBand(V3(at.x, at.y, at.z + 3f), V3(1f, 0f, 0.12f), V3(0f, 1f, 0f), r, r + 2.6f + 1.4f * u, new Rgba(0.8f, 0.94f, 1f, 0.95f * (1f - u * u)), -wide, 2f * wide);
                }
            }
        }
    }
}
