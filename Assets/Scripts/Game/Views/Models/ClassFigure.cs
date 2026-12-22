using UnityEngine;

namespace Arena
{
    /// The class figure (Docs/Views.md step 4): every class's player model in the camera views (3D, first person: a teammate)
    /// as a standing figure instead of a card, from DrawPlayerModel (CharacterModels.cs):
    ///   body     solids (Solids.cs) in the class's colours (ModelPals) and the role's build (ModelBuild): boots and legs
    ///            walking with the move (M3Walk), hips, the torso, the role's shoulder pads, the neck and the head
    ///   arms     the model's own arms, gloves and held weapon (every weapon's look) lie flat at chest height, along the aim
    ///            (PvFigureArms: the projection's lid mode, as a prop's top)
    ///   head     the class's own top-down head (helmet and visor, pointed hat, hood, helm and plume, wrap and headband) lies on
    ///            top of the head (PvFigureHead), so each class and role reads as it does from above
    /// Left out: the Engineer (its own model, Engineer3D.cs), the Soldier with its own guns (Soldier3D.cs); the Bear Totem, Rocket Drop, Hazard Foam and Out of Ammo poses use it too
    /// poses (their own arms), Tools/Preview's mock bodies. Top-down is never touched (every call is a no-op there).
    public partial class ArenaApp
    {
        const float FigChest = 20f, FigHeadZ = 30f;  // body units (BodyR 18): where the arms lie, the head's middle
        bool figOn;  // a figure is being drawn (PvFigureBegin .. PvFigureEnd)

        /// Start the figure for `p` (its frame already set: mO, mDir, mSide, mU); false: draw the card as before.
        bool PvFigureBegin(Player p, ModelPal K, Rgba RC, float[] sh, int role, float t)
        {
            figOn = false;
            if (!pvProject || pvMode != 1)
                return false;
            if (p.Weapon == null || mTankLook >= 0)
                return false;
            if (!PvModelBegin(mO))
                return false;
            figOn = true;
            float rx = sh[0], ry = sh[1], hr = sh[2], hx = sh[3];
            M3Begin();

            // boots and legs, swinging along the move
            M3Walk(p.Id, out float swing, out float amt, out V2 mv);
            Rgba boot = K.Dark.Mix(new Rgba(0.08f, 0.08f, 0.1f), 0.5f);
            float legY = Mathf.Min(5f, ry * 0.36f);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 4.5f * amt;
                float ox = mv.X * k, oy = mv.Y * k, lift = Mathf.Max(0f, swing * s) * 2f * amt;
                M3Box(ox * 0.5f, s * legY + oy * 0.5f, 7.5f, 3f, 2.8f, 4.5f, K.Dark);
                M3Box(ox + 1f, s * legY + oy, 1.8f + lift, 4.2f, 3.1f, 1.8f, boot);
            }

            // hips, the torso (a belt between), the role's shoulder pads
            M3Box(-0.5f, 0f, 12.5f, rx * 0.5f, ry * 0.62f, 2.2f, K.Dark);
            M3Box(-0.5f, 0f, FigChest - 1f, rx * 0.55f, ry - 3f, 6f, K.Base);
            m3Bias = 0.3f;
            M3Box(-0.5f, 0f, 14.6f, rx * 0.55f + 0.2f, ry - 2.8f, 0.7f, K.Dark);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
                M3Box(-0.5f, s * (ry - 3.2f), FigChest + 5f, 4.2f, 3.4f, 1.3f, RC);

            // neck and head (the class's top-down head lies on top: PvFigureHead)
            M3Box(hx - 0.5f, 0f, FigChest + 6.2f, 2.6f, 2.8f, 1f, K.Dark);
            M3Cyl(hx, 0f, FigChest + 7f, hr * 0.78f, hr * 0.7f, (FigHeadZ - FigChest - 7f) * 2f, 14, K.Base);
            M3Flush();
            return true;
        }

        /// The arms, gloves and weapon (DrawPlayerModel draws them next) lie flat at chest height.
        void PvFigureArms()
        {
            if (!figOn)
                return;
            PvReliefHeld(mO, 18f * mU, (FigChest + 1.5f) * mU);  // (solid: Relief.cs)
            rlSolidA = RlSolidAlpha * Mathf.Min(1f, mAlpha);
        }

        /// The class's head (DrawPlayerModel's ModelHead, next) lies on top of the head.
        void PvFigureHead(float[] sh)
        {
            if (!figOn)
                return;
            PvReliefBegin(mO + mDir * (sh[3] * mU), sh[2] * mU, (FigChest + 7f + (FigHeadZ - FigChest - 7f) * 2f + 0.1f) * mU, 0.55f);  // (a domed cap: Relief.cs)
            rlSolidA = RlSolidAlpha * Mathf.Min(1f, mAlpha);
        }

        /// The launcher on the shoulder (Rocket Drop), over the arms and beside the head.
        void PvFigureShoulder()
        {
            if (figOn)
                PvReliefHeld(mO, 18f * mU, (FigChest + 7f) * mU);
        }

        /// The foam sprayer in a figure's hands, before its head (from above it's drawn over the head).
        void DrawFoamSprayerPv(Player p, float t)
        {
            if (figOn)
                DrawFoamSprayer(p, t);
        }

        /// Back to the card (what's drawn after the body still stands with it).
        void PvFigureEnd()
        {
            if (!figOn)
                return;
            figOn = false;
            PvReliefEnd();
            PvModelEnd();
        }
    }
}
