using UnityEngine;

namespace Arena
{
    /// The Warden as a real model in the camera views (Docs/Views.md, the owner's first boss, Dec 12), from DrawWardenBody
    /// (WardenBodyLook.cs) in place of its stood-up card: boots and legs walking, the greatcoat (its tails flaring as he dashes
    /// and charges), the belt and buckle, the coat's lit chest, the crimson collar, the gold epaulettes, his head and the peaked
    /// cap with its crimson band and gold badge, crouching with his poses. His arms and what he holds (the baton, shotgun, keys,
    /// radio, gas can) are the top-down pose's own, lying at chest height (`pvEnemyLid`), so every move reads as from above.
    /// In the body units of the top-down look (wdU = r / 30; x along his facing, y to his right, z up).
    public partial class ArenaApp
    {
        const float WdChestZ = 36f;  // where his arms lie

        /// The model for this frame's pose (its frame: wdPos, wdF, wdS, wdU); false: the card as before.
        bool PvWardenModel(Enemy e, float crouch, float flare, float t)
        {
            if (!pvProject || pvMode != 1 || wdSil || !PvModelBegin(wdPos))
                return false;
            mO = wdPos; mDir = wdF; mSide = wdS; mU = wdU;
            mAlpha = 1f; mWhite = 0f; mTintA = 0f;
            M3Begin();
            float drop = crouch * 7f, sh = 1f - crouch * 0.12f;  // (a crouch: lower and narrower)
            Rgba coat = Wd(WdCoat), lit = Wd(WdCoatLit), dark = Wd(WdCoat.Mix(GuardInk, 0.45f)), boot = Wd(WdGlove);

            // boots and legs, swinging along the move
            M3Walk(e.Id, out float swing, out float amt, out V2 mv);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 7f * amt;
                float ox = mv.X * k, oy = mv.Y * k, lift = Mathf.Max(0f, swing * s) * 3f * amt;
                M3Box(ox * 0.5f, s * 8f + oy * 0.5f, 10f - drop * 0.5f, 4.2f, 4f, 7f - drop * 0.5f, dark);
                M3Box(ox + 1.5f, s * 8f + oy, 2.2f + lift, 6.5f, 4.6f, 2.2f, boot);
            }

            // the greatcoat: its skirt, the tails behind (flaring), the torso and its lit chest
            float hip = 15f - drop;
            M3Cyl(0f, 0f, hip, 13f, 12f, 12f, 12, coat);
            float tf = flare * 7f;
            M3OBox(new Vector3(-10f - tf, 0f, hip + 4f - tf * 0.4f), Vector3.right, Vector3.up, Vector3.forward,
                new Vector3(5f + tf * 0.6f, 15f + flare * 5f, 6f), dark);
            M3Box(0f, 0f, hip + 18f, 12f, 21f * sh, 7f, coat);
            m3Bias = 0.4f;
            M3Box(2.5f, 0f, hip + 18.5f, 9.6f, 15f * sh, 6f, lit);
            M3Box(0f, 0f, hip + 11.8f, 12.6f, 21.6f * sh, 1.3f, Wd(WdPeak));  // the belt
            M3Box(12.8f, 0f, hip + 11.8f, 0.6f, 2.6f, 1.4f, Wd(WdGold));     // its buckle
            M3Box(3f, 0f, hip + 25.5f, 9f, 11f, 1.5f, Wd(WdTrim));           // the crimson collar
            for (int s = -1; s <= 1; s += 2)
                M3Box(-1f, s * 21f * sh, hip + 25.8f, 5.5f, 3.6f, 1.4f, Wd(WdGold));  // the epaulettes
            m3Bias = 0f;

            // the head and the cap: crown, crimson band, the peak out front, the badge
            float hx = 3f + crouch * 3f, hz = hip + 27f;
            M3Cyl(hx, 0f, hz, 8f, 7.5f, 9f, 14, Wd(new Rgba(0.74f, 0.58f, 0.47f)));
            M3Cyl(hx - 1f, 0f, hz + 8f, 11.5f, 12.5f, 6f, 20, Wd(WdCrown));
            m3Bias = 0.3f;
            M3Cyl(hx - 1f, 0f, hz + 8f, 11.7f, 11.9f, 1.8f, 20, Wd(WdTrim.Mix(GuardInk, 0.3f)));
            M3Box(hx + 11.5f, 0f, hz + 8.3f, 5f, 9.5f, 0.7f, Wd(WdPeak));
            M3Box(hx + 11.2f, 0f, hz + 11f, 0.6f, 2.4f, 2.4f, Wd(WdGold));
            m3Bias = 0f;
            M3Flush();
            PvModelEnd();
            pvMode = 3;  // (his arms and what he holds, drawn next, lie at chest height)
            pvLift = (WdChestZ - drop) * wdU;
            pvTopShift = V2.Zero;
            pvEnemyLid = true;
            return true;
        }
    }
}
