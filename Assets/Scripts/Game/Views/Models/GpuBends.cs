using UnityEngine;

namespace Arena
{
    /// The bends (bmWarp) Figures.shader works out by itself: what it needs to know of each, in the figure's pose (GpuModels.cs). Each is written twice, here as
    /// the numbers of the one in C# (BmClothAt, RobeAt, DvWormAt, DvMawAt, QnSacAt, BmHungAt and WbCoat,
    /// EcFireAt, EcFaceAt, BmStreamAt, SgDiscAt, DlClothAt, WpWaveAt, WpFlapAt, BmMawInRobe, BmGutAt, CultRibbonAt, AbCurve, AbDragonCurve, SdHinge, GnBend), and there
    /// as Cloth, Robe, Worm, Maw, Sac, Hung, Fire, Face, Stream, Disc, Sheet, Bent (the small ones) and Curve, Dragon: a change goes in both.
    /// A new one: a kind in GmWarpKind, its numbers and how far it reaches in GmWarpSet, its function in the shader.
    public partial class ArenaApp
    {
        const int GmCloth = 1, GmRobe = 2, GmWorm = 3, GmMaw = 4, GmSac = 5, GmHung = 6, GmCoat = 7, GmFire = 8, GmFace = 9, GmStream = 10, GmDisc = 11, GmSheet = 12,
            GmRipple = 13, GmFlap = 14, GmBow = 15, GmGut = 16, GmRibbon = 17, GmGape = 18, GmCurve = 19, GmDragon = 20, GmHinge = 21;  // (Figures.shader's Vert)
        int gmRobeAt = -1, gmWormAt = -1, gmDragonAt = -1;  // where this figure's robe's, worm's and dragon's numbers are already (several groups share them); -1: nowhere yet

        /// Which of them the next group is bent by; 0: it isn't bent, -1: some way the shader doesn't know.
        int GmWarpKind()
        {
            if (bmWarp == null)
                return 0;
            if (bmWarpWay == null)
                return bmWarp == bmcWarp ? GmCloth : bmWarp == robeWarp ? robePushed ? GmRobe : GmCloth : bmWarp == wbCoat ? GmCoat : bmWarp == ecFire ? GmFire : bmWarp == ecFace ? GmFace
                    : bmWarp == bmsWarp ? GmStream : bmWarp == sgDisc ? GmDisc : bmWarp == wpWaves ? GmRipple : bmWarp == wpFlaps ? GmFlap : bmWarp == gnBend ? GmBow
                    : bmWarp == bmgWarp ? GmGut : bmWarp == cmRibbon ? GmRibbon : bmWarp == bmpWarp ? GmGape : -1;
            return bmWarp == dvBodyWarp ? GmWorm : bmWarp == dvMawWarp ? GmMaw : bmWarp == qnSac ? GmSac : bmWarp == bcCloth ? GmHung : bmWarp == dlCloth ? GmSheet : bmWarp == abWarp ? GmCurve : bmWarp == abDgWarp ? GmDragon : bmWarp == sdHinge ? GmHinge : -1;
        }

        /// Its numbers into gmSets: where they start. `reach`: how far from its figure's origin it can come, at most.
        int GmWarpSet(int kind, GmShape s, out float reach)
        {
            switch (kind)
            {
                case GmWorm: return GmWormSet(s, out reach);
                case GmMaw: return GmMawSet(s, out reach);
                case GmSac: return GmSacSet(s, out reach);
                case GmHung: return GmHungSet(s, bcOn, bcTrail * bcTrails, bcSide, bcGap, 0f, bcAt, bcOf.Loose, bcRow, bcOf.Clips.Columns, 0.5f, out reach);
                case GmCoat: return GmHungSet(s, BmBone.Root, Vector3.zero, 1, 0.10f, 0.26f, wbCoatAt, wbMove.Loose, 0, wbClips.Columns, 0.6f - wbHipO.z, out reach);
                case GmFire: return GmFireSet(s, out reach);
                case GmFace: return GmFaceSet(s, out reach);
                case GmStream: return GmStreamSet(s, out reach);
                case GmDisc: return GmDiscSet(out reach);
                case GmSheet: return GmSheetSet(s, out reach);
                case GmRipple: reach = s.Reach + 9f * Mathf.Abs(wpWave); return GmNumbers(wpWave, wpWaveT * 9f % MathX.Tau, wpWaveT * 7f % MathX.Tau);
                case GmFlap: reach = s.Reach * 1.5f; return GmNumbers(wpBeat);
                case GmBow: reach = s.Reach + 4f * Mathf.Abs(wpWave); return GmNumbers(wpWave);
                case GmHinge: reach = s.Reach + 13f; return GmNumbers(Mathf.Cos(sdOpen), Mathf.Sin(sdOpen));
                case GmGut: reach = 2f * s.Reach + 40f; return GmNumbers((bmgT * 9f + bmgWave) % MathX.Tau);
                case GmRibbon:
                    reach = cmR + Mathf.Abs(cmZ) + 6f + s.Reach * (0.7f + Mathf.Abs(cmTall));
                    int ribbon = GmNumbers(cmFrom % MathX.Tau, cmWide, cmR, cmT * 3f % MathX.Tau);
                    GmNumbers(cmZ, cmTall, cmT * 2f % MathX.Tau);
                    return ribbon;
                case GmCurve: return GmCurveSet(s, out reach);
                case GmDragon: return GmDragonSet(s, out reach);
            }
            Vector3 hung = bmRoot.O + bmcDrift;
            reach = Mathf.Sqrt(Mathf.Max(bmcOn.O.sqrMagnitude, hung.sqrMagnitude)) + s.Reach * Mathf.Max(1f, bmcWide) + bmcPull.magnitude + 1.1f * Mathf.Abs(bmcWave) + 1.4f * bmcRag;
            if (kind == GmCloth)
                return GmClothSet(0);
            if (kind == GmGape)
            {
                reach += Mathf.Abs(bmpGape);
                int robe = GmClothSet(1);
                gmSets[robe + 8] = new Vector4(bmpGape, 0f, 0f, 0f);
                return robe;
            }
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

        int GmNumbers(float x, float y = 0f, float z = 0f, float w = 0f)
        {
            int at = GmSetRoom(1);
            gmSets[at] = new Vector4(x, y, z, w);
            return at;
        }

        /// The curve a straight group is laid along (AbAlong): how long and thick the group is, then each step's place and frame.
        int GmCurveSet(GmShape s, out float reach)
        {
            float far = 0f;
            int at = GmSetRoom(1 + 4 * (AbSteps + 1));
            gmSets[at] = new Vector4(abLen, abThick, AbSteps, 0f);
            for (int i = 0, k = at + 1; i <= AbSteps; i++, k += 4)
            {
                Vector3 p = abAt[i], x = abAx[i], y = abAy[i], z = abAz[i];
                far = Mathf.Max(far, p.sqrMagnitude);
                gmSets[k] = new Vector4(p.x, p.y, p.z, 0f); gmSets[k + 1] = new Vector4(x.x, x.y, x.z, 0f); gmSets[k + 2] = new Vector4(y.x, y.y, y.z, 0f); gmSets[k + 3] = new Vector4(z.x, z.y, z.z, 0f);
            }
            reach = Mathf.Sqrt(far) + s.Wide * Mathf.Abs(abThick) + Mathf.Max(s.Behind, Mathf.Max(0f, s.Ahead - abLen));
            return at;
        }

        /// A length of the dragon's body: where along it, how long, and its spine, which all its lengths share: each node's place and girth.
        int GmDragonSet(GmShape s, out float reach)
        {
            float far = 0f, wide = 0f;
            for (int i = 0; i < abDgN; i++)
            {
                far = Mathf.Max(far, abDgAt[i].sqrMagnitude);
                wide = Mathf.Max(wide, abDgWide[i]);
            }
            reach = Mathf.Sqrt(far) + s.Wide * wide * 0.1f + 9f * abDgLong;
            if (gmDragonAt < 0)
            {
                gmDragonAt = GmSetRoom(abDgN);
                for (int i = 0; i < abDgN; i++)
                {
                    Vector3 p = abDgAt[i];
                    gmSets[gmDragonAt + i] = new Vector4(p.x, p.y, p.z, abDgWide[i]);
                }
            }
            int at = GmSetRoom(1);
            gmSets[at] = new Vector4(abDgFrom, abDgLong, abDgN, at - gmDragonAt);
            return at;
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

        /// Cloth hung as Blender's simulated one has it (a boss's robe, cape or shroud, the Warden's coat): what it's on, how it trails, its columns' gap in front (`wider` toward
        /// its hem), then its rows' heights, then how far each spot of them has gone; never under `floor`.
        int GmHungSet(GmShape s, in BmBone on, Vector3 trail, int side, float gap, float wider, float[] heights, float[] loose, int row, int cols, float floor, out float reach)
        {
            int n = heights.Length, spots = (n - 1) * cols, at = GmSetRoom(5 + n + spots);
            GmRows(at, on);
            gmSets[at + 3] = new Vector4(trail.x, trail.y, trail.z, side);
            gmSets[at + 4] = new Vector4(gap, wider, cols, n);
            for (int i = 0; i < n; i++)
                gmSets[at + 5 + i] = new Vector4(heights[i], floor, 0f, 0f);
            reach = on.O.magnitude + s.Reach + trail.magnitude + GmSpots(at + 5 + n, loose, row * cols, 1, spots);
            return at;
        }

        /// How far `count` spots of a simulated cloth have gone, every `step`th from `first` on; the furthest.
        float GmSpots(int at, float[] loose, int first, int step, int count)
        {
            float most = 0f;
            for (int i = 0, k = first * 3; i < count; i++, k += step * 3)
            {
                float x = loose[k], y = loose[k + 1], z = loose[k + 2];
                most = Mathf.Max(most, x * x + y * y + z * z);
                gmSets[at + i] = new Vector4(x, y, z, 0f);
            }
            return Mathf.Sqrt(most);
        }

        /// A flame or a loop of the Eclipse's: what it's on, how long it is, how it sways, its strip.
        int GmFireSet(GmShape s, out float reach)
        {
            int rows = ecS.Clips.Rows, cols = ecS.Clips.Columns, at = GmSetRoom(4 + rows);
            GmRows(at, ecOn);
            gmSets[at + 3] = new Vector4(1f / EcFireTall(ecStrip), ecLong, ecSway, rows);
            reach = ecOn.O.magnitude + GmLongest(ecOn) * (s.Reach * Mathf.Max(1f, ecLong) + Mathf.Abs(ecSway) + GmSpots(at + 4, ecS.Loose, ecStrip, cols, rows));
            return at;
        }

        /// The Eclipse's face: what it's on, its brows, cheeks and chin.
        int GmFaceSet(GmShape s, out float reach)
        {
            int at = GmSetRoom(4);
            GmRows(at, ecOn);
            gmSets[at + 3] = new Vector4(ecBrow, ecPuff, ecChin, 0f);
            reach = ecOn.O.magnitude + GmLongest(ecOn) * (s.Reach + 4.6f * Mathf.Abs(ecBrow) + 5.2f * Mathf.Abs(ecPuff) + Mathf.Abs(ecChin));
            return at;
        }

        /// A hero's ribbons, plume or scarf: what they're on, how they trail and wave.
        int GmStreamSet(GmShape s, out float reach)
        {
            int at = GmSetRoom(5);
            GmRows(at, bmsOn);
            gmSets[at + 3] = new Vector4(bmsPull.x, bmsPull.y, bmsPull.z, bmsWave);
            gmSets[at + 4] = new Vector4(bmsT * 6f % MathX.Tau, bmsT * 5f % MathX.Tau, 0f, 0f);
            reach = bmsOn.O.magnitude + GmLongest(bmsOn) * (s.Reach + 2.3f * Mathf.Abs(bmsWave)) + bmsPull.magnitude;
            return at;
        }

        /// The Singularity's disc: its middle and frame, how far round it is, its spots.
        int GmDiscSet(out float reach)
        {
            int rows = sgS.Clips.Rows, cols = sgS.Clips.Columns, at = GmSetRoom(4 + rows * cols);
            GmRows(at, new BmBone { O = sgC, X = sgFig.X, Y = sgFig.Y, Z = sgFig.Z });
            gmSets[at + 3] = new Vector4(MathX.Fmod(sgRound, MathX.Tau), cols, rows, 0f);
            reach = sgC.magnitude + GmLongest(sgFig) * GmSpots(at + 4, sgS.Loose, 0, 1, rows * cols);
            return at;
        }

        /// The Duelist's cape, or his coat's tails: what it hangs on, how it trails, how ragged it is, then each node of the sheet: its place, the way down it, the way out of it.
        int GmSheetSet(GmShape s, out float reach)
        {
            if (dlNew)
                GmOntoSheet(s);
            int nodes = dlRows * dlCols, at = GmSetRoom(5 + 3 * nodes);
            float far = 0f;
            GmRows(at, dlOn);
            gmSets[at + 3] = new Vector4(dlTrail.x, dlTrail.y, dlTrail.z, dlRag);
            gmSets[at + 4] = new Vector4(dlRows, dlCols, 0f, 0f);
            for (int i = 0, k = at + 5; i < nodes; i++, k += 3)
            {
                Vector3 p = dlP[i], u = dlU[i], v = dlV[i];
                far = Mathf.Max(far, p.x * p.x + p.y * p.y + p.z * p.z);
                gmSets[k] = new Vector4(p.x, p.y, p.z, 0f); gmSets[k + 1] = new Vector4(u.x, u.y, u.z, 0f); gmSets[k + 2] = new Vector4(v.x, v.y, v.z, 0f);
            }
            reach = dlOn.O.magnitude + Mathf.Max(s.Reach, Mathf.Sqrt(far) + s.Wide) + dlTrail.magnitude;  // (Wide: how far off the sheet its corners are, GmOntoSheet)
            return at;
        }

        const float GmFineSpot = 128f;  // how finely a corner's place on the sheet is kept: in so many parts of a node

        /// Once for each of those groups: its corners as they stand on the sheet at rest (how far along it, across it and off it), and where on it, in place of how
        /// much they bend: the node and the part of the way to the next, down and across, as one number; -1: on his chest.
        void GmOntoSheet(GmShape s)
        {
            s.Wide = 0f;
            for (int i = 0; i < s.V.Length; i++)
            {
                var q = DlSpotOf(s.V[i], s.On[i].z);
                dlOf.Add(q);
                s.On[i].z = -1f;
                if (q.Node < 0)
                    continue;
                int down = Mathf.Min((int)((q.Node / dlCols + q.Kr) * GmFineSpot), (int)((dlRows - 1) * GmFineSpot) - 1), across = Mathf.Min((int)((q.Node % dlCols + q.Kc) * GmFineSpot), (int)((dlCols - 1) * GmFineSpot) - 1);
                s.On[i].z = down * (dlCols * GmFineSpot) + across;
                Vector3 n = s.N[i], e = s.Edge[i];
                s.V[i] = q.Off;
                s.N[i] = V3(Vector3.Dot(n, q.T), Vector3.Dot(n, q.B), Vector3.Dot(n, q.N));
                s.Edge[i] = new Vector4(Vector3.Dot(e, q.T), Vector3.Dot(e, q.B), Vector3.Dot(e, q.N), s.Edge[i].w);
                s.Wide = Mathf.Max(s.Wide, q.Off.magnitude);
            }
        }

        static float GmLongest(in BmBone b) => Mathf.Sqrt(Mathf.Max(b.X.sqrMagnitude, Mathf.Max(b.Y.sqrMagnitude, b.Z.sqrMagnitude)));
    }
}
