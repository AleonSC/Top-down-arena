using UnityEngine;

namespace Arena
{
    /// The bends (bmWarp) Figures.shader works out by itself: what it needs to know of each, in the figure's pose (GpuModels.cs). Each is written twice, here as
    /// the numbers of the one in C# (BmClothAt, RobeAt, DvWormAt, DvMawAt, QnSacAt), and there as Cloth, Robe, Worm, Maw and Sac: a change goes in both.
    /// A new one: a kind in GmWarpKind, its numbers and how far it reaches in GmWarpSet, its function in the shader.
    public partial class ArenaApp
    {
        const int GmCloth = 1, GmRobe = 2, GmWorm = 3, GmMaw = 4, GmSac = 5;  // (Figures.shader's Vert)
        int gmRobeAt = -1, gmWormAt = -1;  // where this figure's robe's and worm's numbers are already (several groups share them); -1: nowhere yet

        /// Which of them the next group is bent by; 0: it isn't bent, -1: some way the shader doesn't know.
        int GmWarpKind()
        {
            if (bmWarp == null)
                return 0;
            if (bmWarpWay == null)
                return bmWarp == bmcWarp ? GmCloth : bmWarp == robeWarp ? robePushed ? GmRobe : GmCloth : -1;
            return bmWarp == dvBodyWarp ? GmWorm : bmWarp == dvMawWarp ? GmMaw : bmWarp == qnSac ? GmSac : -1;
        }

        /// Its numbers into gmSets: where they start. `reach`: how far from its figure's origin it can come, at most.
        int GmWarpSet(int kind, GmShape s, out float reach)
        {
            switch (kind)
            {
                case GmWorm: return GmWormSet(s, out reach);
                case GmMaw: return GmMawSet(s, out reach);
                case GmSac: return GmSacSet(s, out reach);
            }
            Vector3 hung = bmRoot.O + bmcDrift;
            reach = Mathf.Sqrt(Mathf.Max(bmcOn.O.sqrMagnitude, hung.sqrMagnitude)) + s.Reach * Mathf.Max(1f, bmcWide) + bmcPull.magnitude + 1.1f * Mathf.Abs(bmcWave) + 1.4f * bmcRag;
            if (kind == GmCloth)
                return GmClothSet(0);
            reach += robeFar;
            if (gmRobeAt < 0)
            {
                gmRobeAt = GmClothSet(robePush.Length);
                for (int i = 0, at = gmRobeAt + 8; i < robePush.Length; i++)
                {
                    Vector3 by = robePush[i], n = robeNet[i];
                    gmSets[at + i] = new Vector4(by.x, by.y, by.z, Mathf.Sqrt(n.x * n.x + n.y * n.y));
                }
            }
            return gmRobeAt;
        }

        int GmSetRoom(int texels)
        {
            while (gmSets.Length < gmSetN + texels)
                System.Array.Resize(ref gmSets, gmSets.Length * 2);
            int at = gmSetN;
            gmSetN += texels;
            return at;
        }

        /// A frame as three rows: where x, y and z of its own go, and its origin.
        void GmRows(int at, in BmBone b)
        {
            gmSets[at] = new Vector4(b.X.x, b.Y.x, b.Z.x, b.O.x); gmSets[at + 1] = new Vector4(b.X.y, b.Y.y, b.Z.y, b.O.y); gmSets[at + 2] = new Vector4(b.X.z, b.Y.z, b.Z.z, b.O.z);
        }

        /// How cloth hangs (BmClothSet), and room for `more`.
        int GmClothSet(int more)
        {
            int at = GmSetRoom(8 + more);
            GmRows(at, bmcOn);
            GmRows(at + 3, new BmBone { O = bmRoot.O + bmcDrift, X = bmRoot.X, Y = bmRoot.Y, Z = bmRoot.Z });
            gmSets[at + 6] = new Vector4(bmcPull.x, bmcPull.y, bmcPull.z, bmcT * 4.5f % MathX.Tau);
            gmSets[at + 7] = new Vector4(bmcWide, bmcRag, bmcWave, bmcHang);
            return at;
        }

        /// The Devourer's body: what's in it, its ten rings, its spine as laid, its skin.
        int GmWormSet(GmShape s, out float reach)
        {
            float far = 0f, skin = 0f;
            for (int i = 0; i <= DevourSteps; i++)
                far = Mathf.Max(far, bmdLaid[i].O.sqrMagnitude);
            for (int i = 0; i < 80; i++)
                skin = Mathf.Max(skin, dvLoose[i * 3] * dvLoose[i * 3] + dvLoose[i * 3 + 1] * dvLoose[i * 3 + 1] + dvLoose[i * 3 + 2] * dvLoose[i * 3 + 2]);
            reach = Mathf.Sqrt(far) + 1.2f * Mathf.Sqrt(skin) + 1.28f * s.Wide * (1.03f + Mathf.Abs(dvFat) + Mathf.Abs(dvLumpBig) + Mathf.Abs(dvBulgeBig) + Mathf.Abs(dvHeld)) + Mathf.Max(s.Ahead, Mathf.Max(0f, s.Behind - DevourFar[9]) * 1.1f);
            if (gmWormAt >= 0)
                return gmWormAt;
            int at = gmWormAt = GmSetRoom(3 + 10 + 3 * (DevourSteps + 1) + 80);
            gmSets[at] = new Vector4(dvFat, dvT * 2.5f % MathX.Tau, dvLump, dvLumpBig);
            gmSets[at + 1] = new Vector4(dvBulge, dvBulgeBig, dvHeld, dvFrom);
            gmSets[at + 2] = new Vector4(dvTo, 0f, 0f, 0f);
            for (int i = 0; i < 10; i++)
                gmSets[at + 3 + i] = new Vector4(DevourFar[i], DevourThick[i], dvGirth[i], 0f);
            for (int i = 0; i <= DevourSteps; i++)
                GmRows(at + 13 + 3 * i, bmdLaid[i]);
            for (int i = 0, k = at + 13 + 3 * (DevourSteps + 1); i < 80; i++)
                gmSets[k + i] = new Vector4(dvLoose[i * 3], dvLoose[i * 3 + 1], dvLoose[i * 3 + 2], 0f);
            return at;
        }

        /// Its maw, or a ring of teeth gone bmdSpin round.
        int GmMawSet(GmShape s, out float reach)
        {
            reach = bmdMouth.O.magnitude + s.Reach * (1.1f + 0.44f * bmdOpen + Mathf.Abs(bmdExtra)) + 8f + 5f * bmdOpen;
            int at = GmSetRoom(4);
            GmRows(at, bmdMouth);
            gmSets[at + 3] = new Vector4(bmdSpin, Mathf.Clamp01(bmdOpen), bmdExtra, bmdT * 5f % MathX.Tau);
            return at;
        }

        /// The Hive Queen's sac: her waist, then ring by ring.
        int GmSacSet(GmShape s, out float reach)
        {
            float most = 0f;
            int at = GmSetRoom(4 + QnRings * (4 + QnRound));
            GmRows(at, qnBody);
            gmSets[at + 3] = new Vector4(qnBig, qnHigh, qnMid[0].x, (QnRings - 1) / (qnMid[0].x - qnMid[QnRings - 1].x));
            for (int r = 0, k = at + 4; r < QnRings; r++)
            {
                Vector3 x = qnX[r], y = qnY[r], z = qnZ[r], off = qnOff[r];
                gmSets[k++] = new Vector4(qnMid[r].x, qnMid[r].z, qnWide[r], qnTall[r]);
                gmSets[k++] = new Vector4(x.x, x.y, x.z, off.x); gmSets[k++] = new Vector4(y.x, y.y, y.z, off.y); gmSets[k++] = new Vector4(z.x, z.y, z.z, off.z);
                for (int i = 0; i < QnRound; i++)
                {
                    Vector3 by = QnOff(r, i);
                    most = Mathf.Max(most, by.sqrMagnitude);
                    gmSets[k++] = new Vector4(by.x, by.y, by.z, 0f);
                }
            }
            reach = s.Reach * Mathf.Max(1f, Mathf.Max(qnBig, qnHigh)) + Mathf.Max(qnBody.O.magnitude, 1.5f * Mathf.Sqrt(most));
            return at;
        }
    }
}
