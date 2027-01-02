using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// A robe's skirt kept outside the legs under it (BmHero's robed classes): the cloth hangs and trails as BmCloth has it, then every part of it a knee, a
    /// shin or a shoe would come through is pushed out past that leg, tight from the belt to where it's pushed and hanging down from there.
    /// Worked out on a coarse net round the skirt (RobeRows down by RobeCols round), which its corners then follow, so folds, lining, panels and runes keep
    /// their order. Nothing is kept from a frame to the next. A shoe's toes may show under the hem. Check: `Tools/RenderCheck/juice.sh robes`.
    public partial class ArenaApp
    {
        const int RobeRows = 9, RobeCols = 24, RobeBalls = 20;
        const float RobeRoom = 1.1f;                      // between a leg and the cloth
        const float RobeTight = 0.9f, RobeHang = 0.22f;   // how fast the cloth comes back in above what pushes it (toward the belt), and under it, a unit down
        const float RobeRound = 3.5f;                     // how much rounder than a leg the cloth goes over it (pulled to a point, one layer would cut through another)
        const float RobeOver = 0.2f;                      // how much further cloth goes for each unit it lies out from the inmost

        // The legs as balls, in the figure's frame: their middles and how big; and the skirt's net: how far each knot of it is pushed
        readonly Vector3[] robeBall = new Vector3[RobeBalls];
        readonly float[] robeBallR = new float[RobeBalls];
        int robeBallN, robeShoeN;
        readonly BmBone[] robeShoe = new BmBone[2];       // the shoes: the ankle, x ahead, z up from the sole
        float robeThick;
        readonly Vector3[] robePush = new Vector3[RobeRows * RobeCols];
        readonly Vector3[] robeRow = new Vector3[RobeCols];
        readonly float[] robeWide = new float[RobeCols];
        Vector3[] robeNet;                                // (the skirt's net at rest)
        bool robePushed;
        float robeFar;                                    // (the furthest any of it is pushed)
        System.Func<Vector3, float, Vector3> robeWarp;

        static readonly Vector2[] robeWays = RobeWays();
        static readonly Dictionary<BmPart, Vector3[]> robeNets = new Dictionary<BmPart, Vector3[]>();

        static Vector2[] RobeWays()
        {
            var w = new Vector2[RobeCols];
            for (int i = 0; i < RobeCols; i++)
                w[i] = new Vector2(Mathf.Cos(MathX.Tau * i / RobeCols), Mathf.Sin(MathX.Tau * i / RobeCols));
            return w;
        }

        /// A skirt's inside as it was modelled: a knot each 1 / (RobeRows - 1) of its weight down and each 1 / RobeCols round it.
        static Vector3[] RobeNetOf(BmPart p)
        {
            if (robeNets.TryGetValue(p, out var net))
                return net;
            robeNets[p] = net = new Vector3[RobeRows * RobeCols];
            var r = new float[net.Length]; var z = new float[RobeRows]; var n = new int[RobeRows];
            for (int i = 0; i < r.Length; i++)
                r[i] = 99f;
            for (int i = 0; i < p.V.Length; i++)
            {
                Vector3 v = p.V[i];
                float at = p.W[i] * (RobeRows - 1), far = Mathf.Sqrt(v.x * v.x + v.y * v.y);
                int row = Mathf.RoundToInt(at), col = Mathf.RoundToInt(RobeTurn(v)) % RobeCols;
                z[row] += v.z; n[row]++;
                for (int a = Mathf.Max(0, Mathf.FloorToInt(at)); a <= Mathf.Min(RobeRows - 1, Mathf.FloorToInt(at) + 1); a++)
                    for (int b = -1; b <= 1; b++)
                    {
                        int k = a * RobeCols + (col + b + RobeCols) % RobeCols;
                        r[k] = Mathf.Min(r[k], far);
                    }
            }
            for (int a = 0; a < RobeRows; a++)
                for (int b = 0; b < RobeCols; b++)
                {
                    int k = a * RobeCols + b;
                    if (r[k] > 90f)  // (a torn hem's gap: as the row above it)
                        r[k] = a > 0 ? r[k - RobeCols] : 6f;
                    float down = n[a] > 0 ? z[a] / n[a] : a > 0 ? net[k - RobeCols].z - 2.2f : 20f;
                    net[k] = new Vector3(robeWays[b].x * r[k], robeWays[b].y * r[k], down);
                }
            return net;
        }

        /// Which way round the skirt a place is, in columns of its net.
        static float RobeTurn(Vector3 v)
        {
            float a = Mathf.Atan2(v.y, v.x) * (RobeCols / MathX.Tau);
            return a < 0f ? a + RobeCols : a;
        }

        void RobeBall(Vector3 at, float r)
        {
            if (robeBallN < RobeBalls)
            {
                robeBall[robeBallN] = at; robeBallR[robeBallN++] = r;
            }
        }

        /// No legs yet.
        void RobeLegs(float thick)
        {
            robeBallN = robeShoeN = 0;
            robeThick = thick;
        }

        /// A leg under the robe, as BmHero has just drawn it: its shin up to the knee, its shoe along `point` with the sole away from `up`.
        void RobeLeg(Vector3 knee, Vector3 foot, Vector3 point, Vector3 up)
        {
            float thick = robeThick;
            if (robeShoeN < robeShoe.Length)
                robeShoe[robeShoeN++] = new BmBone { O = foot, X = point, Y = Vector3.Cross(up, point), Z = up };
            Vector3 shin = (knee - foot).normalized;
            RobeBall(foot + shin * 7.6f, 2.8f); RobeBall(foot + shin * 5f, 3f); RobeBall(foot + shin * 2.4f, 2.8f);
            RobeBall(foot - point * 1.2f * thick - up * 1.2f * thick, 2.5f * thick); RobeBall(foot + point * 1.4f * thick - up * 1.3f * thick, 2.4f * thick);
            // The toes stay under the hem while they're low; lifted, they take it with them
            for (int i = 0; i < 2; i++)
            {
                Vector3 toe = foot + point * ((i == 0 ? 4.4f : 7f) * thick) - up * ((i == 0 ? 2.1f : 1.9f) * thick);
                float k = Mathf.Clamp01((toe.z - (i == 0 ? 1.8f : 1.6f)) / 2.4f);
                RobeBall(toe, (i == 0 ? 1.9f : 1.4f) * thick - 7f * (1f - k * k * (3f - 2f * k)));
            }
        }

        /// The skirt and what's on it (`trim`), hung as BmCloth hangs them, round the legs RobeLeg told of.
        void BmRobe(string skirt, string trim, Rgba trimCol, BmBone on, Vector3 top, Vector3 pull, float wave, float t)
        {
            BmClothSet(on, top, pull, wave, t, 1f, 0.8f, 0f);
            RobePushes(RobeNetOf(bmM.Part(skirt, 0)));
            robeWarp = robeWarp ?? RobeAt;
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = robeWarp;
            BmDraw(bmM.Part(skirt, bmLv));
            if (HeroTrim(trim, trimCol))
            {
                BmDraw(bmM.Part(trim, bmLv), 1f, 0.2f);
                bmTint = Rgba.White;
            }
            bmWarp = null;
        }

        void RobePushes(Vector3[] net)
        {
            robeNet = net;
            robePushed = false;
            robeFar = 0f;
            gmRobeAt = -1;
            Vector3 feet = Vector3.zero;
            for (int i = 0; i < robeBallN; i++)
                feet += robeBall[i];
            feet /= Mathf.Max(1, robeBallN);
            for (int a = 0; a < RobeRows; a++)
            {
                float w = a / (RobeRows - 1f);
                Vector3 mid = Vector3.zero;
                for (int b = 0; b < RobeCols; b++)
                    mid += robeRow[b] = BmClothAt(net[a * RobeCols + b], w);
                mid /= RobeCols;
                // What the legs take up at this height, seen from a middle between the cloth's own and theirs: how far they reach each way
                Vector2 to = new Vector2(feet.x - mid.x, feet.y - mid.y) * (0.5f * w);
                if (to.magnitude > 4f)
                    to *= 4f / to.magnitude;
                float cx = mid.x + to.x, cy = mid.y + to.y;
                for (int b = 0; b < RobeCols; b++)
                    robeWide[b] = 1f;
                for (int i = 0; i < robeBallN; i++)
                {
                    float x = robeBall[i].x - cx, y = robeBall[i].y - cy, over = mid.z - robeBall[i].z, r = robeBallR[i], far = Mathf.Max(0.1f, Mathf.Sqrt(x * x + y * y));
                    float round = Mathf.Min(RobeRound, 0.5f * far), off = over > 0f ? RobeTight * Mathf.Max(0f, over - 0.5f * r) : RobeHang * Mathf.Max(0f, -over - 0.5f * r);
                    x *= 1f - round / far; y *= 1f - round / far; r += round + RobeRoom - off;
                    for (int b = 0; b < RobeCols; b++)
                        robeWide[b] = Mathf.Max(robeWide[b], x * robeWays[b].x + y * robeWays[b].y + r);
                }
                float ease = Mathf.Clamp01(w * 4f);
                for (int b = 0; b < RobeCols; b++)
                {
                    float dx = robeRow[b].x - cx, dy = robeRow[b].y - cy, r = Mathf.Max(0.1f, Mathf.Sqrt(dx * dx + dy * dy)), need = 99f;
                    dx /= r; dy /= r;
                    for (int c = 0; c < RobeCols; c++)  // (the cloth goes straight from one leg to the other)
                    {
                        float along = robeWays[c].x * dx + robeWays[c].y * dy;
                        if (along > 0.15f)
                            need = Mathf.Min(need, robeWide[c] / along);
                    }
                    float push = Mathf.Max(0f, need - r) * ease;
                    robePushed |= push > 0.01f;
                    var by = new Vector3(dx * push, dy * push, 0.12f * w * push);  // (its hem comes up a little as it's pushed out)
                    if (a >= RobeRows - 2)
                        by.z += RobeOverToes(robeRow[b] + by);
                    robePushed |= by.z > 0.01f;
                    robePush[a * RobeCols + b] = by;
                    robeFar = Mathf.Max(robeFar, (1f + 1.5f * RobeOver) * by.magnitude);
                }
            }
        }

        /// How far the hem has to come up at `at` to lie on the toes that are under it.
        float RobeOverToes(Vector3 at)
        {
            float lift = 0f;
            for (int i = 0; i < robeShoeN; i++)
            {
                var shoe = robeShoe[i];
                Vector3 d = at - shoe.O;
                float ahead = (d.x * shoe.X.x + d.y * shoe.X.y) / robeThick, side = Mathf.Abs(d.x * shoe.Y.x + d.y * shoe.Y.y) / robeThick;
                if (ahead < 0f || ahead > 11f || side > 4.5f)
                    continue;
                float top = shoe.O.z + (shoe.X.z * ahead + 0.9f) * robeThick, on = Mathf.Clamp01((4.5f - side) / 2f) * Mathf.Clamp01((11f - ahead) / 2f);
                lift = Mathf.Max(lift, Mathf.Min(3.5f, top - at.z) * on);
            }
            return lift;
        }

        Vector3 RobeAt(Vector3 p, float w)
        {
            Vector3 v = BmClothAt(p, w);
            if (!robePushed || w <= 0f)
                return v;
            float row = w * (RobeRows - 1), col = RobeTurn(p);
            int a = Mathf.Min(RobeRows - 2, (int)row), b = (int)col % RobeCols, b1 = (b + 1) % RobeCols;
            float i = row - a, j = col - (int)col;
            Vector3 up = robePush[a * RobeCols + b] * (1f - j) + robePush[a * RobeCols + b1] * j, low = robePush[(a + 1) * RobeCols + b] * (1f - j) + robePush[(a + 1) * RobeCols + b1] * j;
            // What lies over the inmost cloth (a second skirt, a panel) goes a little further, or the one under it would show through where both are pulled tight
            Vector3 n = robeNet[(i < 0.5f ? a : a + 1) * RobeCols + (j < 0.5f ? b : b1)];
            float over = Mathf.Clamp(Mathf.Sqrt(p.x * p.x + p.y * p.y) - Mathf.Sqrt(n.x * n.x + n.y * n.y), 0f, 1.5f);
            return v + (up * (1f - i) + low * i) * (1f + RobeOver * over);
        }
    }
}
