using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// MOCKUP (preview only): two new looks for the Tank Elementalist's Flood (Docs/FloodRework.md). FLOODLOOK=swell|spring with floodmock.sh, which hooks them into copies of the game's files.
    ///   swell    Groundswell: a hump of water lifts you, you slam it down and it rolls out as a wave that carries everyone with it; then a sea with rollers
    ///   spring   Wellspring: you drive both fists into the floor, it cracks, and jets burst up through it under everyone; then a pool with springs in it
    /// Its one job is the same in both: throw back, slow, soak. The water has a depth: whoever wades in it stands in it to the shins.
    public partial class Game
    {
        public static readonly string FmLook = (Environment.GetEnvironmentVariable("FLOODLOOK") ?? "").Replace("-close", "");
        public static bool FmOn => FmLook == "swell" || FmLook == "spring";
        public static bool FmSwell => FmLook == "swell";
        public static float FmLead => FmSwell ? 0.5f : 0.3f;   // s from the press to the slam
        public static float FmRoll => FmSwell ? 0.8f : 0.5f;   // s till the water is all the way out

        /// The wave's (or the cracks') way out, 0 to 1, `a` s since the slam.
        public static float FmOut(float a)
        {
            float u = Math.Max(0f, Math.Min(1f, a / FmRoll));
            return 1f - (1f - u) * (1f - u);
        }

        public static float FmReach(Zone z)
        {
            float age = FloodAge(z), over = age - FloodLife(z);
            if (over > 0f)
            {
                float k = Math.Min(1f, over / FloodDrain);
                return z.Radius * (1f - k * k);
            }
            return age <= FmLead ? 0f : z.Radius * (0.16f + 0.84f * FmOut(age - FmLead));
        }

        readonly Dictionary<int, HashSet<int>> fmHit = new Dictionary<int, HashSet<int>>();

        void FmCast(Player p, bool cap, float pw)
        {
            var s = p.Stats;
            AddZone(ZoneKind.Flood, p, p.Pos, (cap ? FloodRadiusMastered : FloodRadius) * s.FloodRadiusMult, FmLead + (cap ? FloodTimeMastered : FloodTime) * pw + s.FloodBonusTime + FloodDrain);
        }

        /// As it reaches each of them, once: the 10 damage, and carried out (swell) or thrown up (spring).
        void FmTick(Zone z)
        {
            float a = FloodAge(z) - FmLead;
            if (a < 0f || a > FmRoll + 0.1f)
                return;
            if (!fmHit.TryGetValue(z.Id, out var hit))
                fmHit[z.Id] = hit = new HashSet<int>();
            float front = FmReach(z);
            foreach (var e in FoesInCircle(z.Pos, front, by: z.Owner))
            {
                bool first = hit.Add(e.Id);
                if (first)
                    HurtEnemy(e, FloodSurgeDamage, z.Owner);
                if (FmSwell)  // carried on its front, all the way
                {
                    float left = front - 10f - e.Pos.DistanceTo(z.Pos) - e.KnockLeft.Length;
                    if (left > 0.5f)
                        PushFoeFrom(e, z.Pos, left);
                }
                else if (first)
                {
                    Launch(e, 0.6f);
                    PushFoeFrom(e, z.Pos, 60f);
                }
            }
        }
    }

    public partial class ArenaApp
    {
        sealed class FmSea
        {
            public Zone Z;
            public VbShow Show;
            public Vector3[] Jets;        // x, y from the middle; z: how high
            public readonly HashSet<int> Up = new HashSet<int>();
        }
        readonly Dictionary<int, FmSea> fmSeas = new Dictionary<int, FmSea>();

        static readonly Rgba FmMid = new Rgba(0.04f, 0.45f, 0.64f), FmFoam = new Rgba(0.93f, 1f, 1f), FmStone = new Rgba(0.30f, 0.32f, 0.38f);
        const float FmDeep = 8f;  // px: how deep it stands

        const string FmSwellCast = "H 0 12 8 22,.1 14 17 6,.2 12 22 9,.34 6 16 50,.43 2 12 57,.5 19 9 6,.85 18 11 6,1.15 13 9 22|F 0 0,.12 0,.34 0,.44 2,1 2|c 0 3,.1 10,.3 1,.42 -1,.51 11,.85 9,1.15 2"
            + "|n 0 8,.1 30,.34 -10,.43 -18,.51 42,.85 32,1.15 6|g .1 -10,.34 22,.43 24,.52 -4|u 0 0,.08 0,.3 40,.42 50,.5 2,.56 0|R .1 -5 8,.34 -3 6,.43 -9 6,.5 -8 10,1 -6 9|L .1 4 -8,.34 3 -6,.43 -6 -6,.5 7 -9,1 6 -8|Q 0 .4,.05 1,.9 1,1.2 0";
        const string FmSpringCast = "H 0 12 8 24,.1 4 13 52,.19 1 10 58,.3 17 7 4,.46 16 7 4,.62 10 19 40,.74 8 22 52,1 9 20 50,1.25 13 9 24|F 0 -1,.46 -1,.6 0|c 0 3,.05 7,.16 -2,.3 12,.46 11,.66 -1,1 0,1.25 2"
            + "|n 0 8,.16 -18,.3 46,.46 42,.66 -14,1 -10,1.25 5|g .16 16,.3 -8,.66 24,1 18|u .05 0,.17 15,.22 14,.3 0|R .1 -4 7,.3 -9 9|L .1 4 -7,.3 8 -9|Q 0 .2,.1 1,1 1,1.25 0";

        // --- What is up ---------------------------------------------------------------------------------------------------------------

        /// The floor pass (DrawFlood): the wet floor under it, and the show it starts.
        void FmPool(Zone z, float t)
        {
            if (!fmSeas.TryGetValue(z.Id, out var sea))
            {
                fmSeas[z.Id] = sea = new FmSea { Z = z };
                FmStart(sea);
            }
            sea.Z = z;
            float age = Game.FloodAge(z), a = age - Game.FmLead, fill = FmFill(z), reach = Game.FmReach(z);
            if (!Game.FmSwell)
            {
                FmCracks(z, a);
                foreach (var e in game.Enemies.Values)  // a jet under everyone it throws up
                    if (e.AirT > 0f && a > 0f && a < 1f && sea.Up.Add(e.Id))
                    {
                        V2 at = e.Disp;
                        float from = KtClock - sea.Show.At, high = 70f;
                        vbNew = sea.Show; vbPin = VbFree; vbReach = 1f;
                        VbAdd(sea.Show.Air, from, from + 0.85f, glow => FmBurst(at, high, 8f, (vbT - from) / 0.85f, e.Id, glow));
                        VbSpurt(from, CbV(at, 8f), Vector3.forward, 10, 260f);
                    }
            }
            if (reach < 4f)
                return;
            const int n = 96;
            Rgba mid = VbFloorC.WithAlpha(0.86f * fill), rim = VbFloorC.Mix(FmMid, 0.25f).WithAlpha(0.6f * fill);
            V2 was = z.Pos + V2.FromAngle(0f) * FmEdge(z, reach, 0f, t);
            for (int i = 1; i <= n; i++)
            {
                V2 now = z.Pos + V2.FromAngle(MathX.Tau * i / n) * FmEdge(z, reach, MathX.Tau * i / n, t);
                VTri(was, rim, now, rim, z.Pos, mid);
                was = now;
            }
            FmWeb(z, reach, t, false);  // the light it lets down on the floor
        }

        static float FmFill(Zone z)
        {
            float age = Game.FloodAge(z);
            return VbS(age - Game.FmLead, 0.02f, 0.5f) * (1f - VbS(age - Game.FloodLife(z), Game.FmSwell ? 0.6f : 0.1f, Game.FloodDrain));  // (the whirl has to show)
        }

        /// How far it reaches that way: a ragged shore that laps.
        static float FmEdge(Zone z, float reach, float g, float t)
        {
            float x = Mathf.Cos(g), y = Mathf.Sin(g), over = Mathf.Clamp01((Game.FloodAge(z) - Game.FloodLife(z)) / Game.FloodDrain), rag = Game.FmSwell ? 0.07f : 0.09f + 0.5f * over;
            return reach * (0.975f + rag * (BwNoise(20f + z.Id + 2.6f * x, 20f + 2.6f * y) - 0.6f) + 0.05f * (BwNoise(30f + 7f * x, 30f + 7f * y + t * 0.5f) - 0.5f) + 0.008f * Mathf.Sin(t * 2.3f + 3f * g));
        }

        /// How high the water stands `d` px from the middle (`p` from it), `crest` 0 to 1 where it tops out.
        float FmHigh(FmSea sea, V2 p, float d, float reach, float t, out float crest)
        {
            var z = sea.Z;
            float age = Game.FloodAge(z), a = age - Game.FmLead, over = age - Game.FloodLife(z), fill = FmFill(z), shore = VbS(reach - d, 0f, 26f), h = FmDeep * fill, chop = BwNoise(20f + p.X * 0.045f, 20f + p.Y * 0.045f + t * 0.9f) - 0.5f;
            crest = 0f;
            if (Game.FmSwell)
            {
                float lump = 0.9f * (BwNoise(20f + p.X * 0.016f, 40f + p.Y * 0.016f + t * 0.12f) - 0.5f), ph = (t * 52f - d) / 74f + lump, s = 0.5f + 0.5f * Mathf.Sin(MathX.Tau * ph);
                s = s * s * s;
                crest = s * VbS(a, 0.9f, 1.6f) * (1f - VbS(over, 0f, 0.3f)) * VbS(d, 12f, 60f);
                h += (10f * crest + 5f * chop) * fill;
                if (over > 0f)  // it goes down a hole in the middle
                    h -= 16f * VbS(over, 0f, 0.4f) * Mathf.Exp(-d * d / 1500f) * fill;
                float hump = a < 0f ? VbS(age, 0.06f, 0.4f) : 1f - VbS(a, 0f, 0.1f);
                if (hump > 0f)  // what lifts you
                    return Mathf.Max(0f, h * shore + 56f * hump * Mathf.Exp(-Mathf.Pow(d / (34f + 20f * hump), 2.4f)) * (1f + 0.3f * chop));
            }
            else
            {
                h += 4f * chop * fill;
                for (int i = 0; i < 5; i++)  // rings out of each spring
                {
                    var j = sea.Jets[FmStays(i)];
                    float q = (p - new V2(j.x, j.y)).Length, w = Mathf.Sin(q * 0.2f - t * 8f + i) * Mathf.Exp(-q / 62f);
                    h += (3.4f * w + 7f * Mathf.Exp(-q * q / 130f)) * fill;
                    crest = Mathf.Max(crest, VbS(w, 0.35f, 0.9f) * 0.8f);
                }
            }
            return Mathf.Max(0f, h * shore);
        }

        static int FmStays(int i) => new[] { 0, 6, 8, 10, 3 }[i];

        void FmStart(FmSea sea)
        {
            var z = sea.Z;
            float lead = Game.FmLead, age = Game.FloodAge(z), R = z.Radius, life = Game.FloodLife(z);
            Vector3 c = CbV(z.Pos, 0f);
            var s = sea.Show = vbNew = new VbShow { Salt = pwSalt, At = KtClock - age, Seed = z.Id, Here = VbFrame.Plain };
            vbShows.Add(s);
            vbPin = VbFree; vbReach = 1f;
            sea.Jets = new Vector3[13];
            for (int i = 0; i < 13; i++)
            {
                int ring = i < 5 ? 0 : 1, n = ring == 0 ? 5 : 8, k = ring == 0 ? i : i - 5;
                V2 at = V2.FromAngle(MathX.Tau * (k + 0.5f * ring + 0.5f * (VbRand(i + 3) - 0.5f)) / n) * (R * (ring == 0 ? 0.4f : 0.78f) * (0.95f + 0.1f * VbRand(i + 9)));
                sea.Jets[i] = new Vector3(at.X, at.Y, 92f + 44f * VbRand(i + 20));
            }
            VbAdd(s.Air, 0f, life + Game.FloodDrain, glow => FmWater(sea, glow));
            if (Game.FmSwell)
            {
                for (int i = 0; i < 9; i++)  // it runs in to you off the floor
                {
                    float g = MathX.Tau * (i + 0.5f * VbRand(i)) / 9f, from = 0.02f * (i % 3);
                    int q = i;
                    VbAdd(s.Air, from, 0.42f, glow =>
                    {
                        float k = VbS(vbT, from, 0.3f), tail = VbS(vbT, 0.12f, 0.42f);
                        if (glow || k - tail < 0.02f) return;
                        CbBegin(c, true);
                        FmTube(v => { float u = Mathf.Lerp(k, tail, v), r = 128f * (1f - u) + 14f, w = g + 1.5f * u * u; return c + new Vector3(r * Mathf.Cos(w), r * Mathf.Sin(w), 3f + 20f * u * u); }, v => 6.5f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.06f + 0.9f * (1f - v))) + 0.3f, 14, 7, v => 0.55f * (1f - v));
                        CbEnd();
                    });
                }
                for (int i = 0; i < 3; i++)  // and ropes of it wind up round you as you go up
                {
                    float g = MathX.Tau * i / 3f;
                    VbAdd(s.Air, 0.14f, 0.54f, glow =>
                    {
                        float k = VbS(vbT, 0.14f, 0.34f), tail = VbS(vbT, 0.36f, 0.54f);
                        if (glow || k - tail < 0.02f) return;
                        CbBegin(c, true);
                        FmTube(v => { float u = Mathf.Lerp(tail, k, v), w = g + 5f * u + vbT * 7f; return c + new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0f) * (44f - 20f * u) + VbV(0f, 0f, 14f + 84f * u); }, v => 4.6f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.05f + 0.92f * v)) + 0.2f, 20, 7, v => 0.8f * v);
                        CbEnd();
                    });
                }
                VbAddFlash(lead, c + VbV(0f, 0f, 14f), 84f);
                VbAdd(s.Air, lead, lead + Game.FmRoll + 0.3f, glow => FmSurge(c, R, vbT - lead, glow));
                VbAdd(s.Air, lead + 0.02f, lead + 0.62f, glow => CbCrown(c, 46f, 62f, (vbT - lead - 0.02f) / 0.6f, 5, glow));
                VbSpray(lead, c + VbV(0f, 0f, 10f), 90, 250f, 330f);
                for (int i = 0; i < 90; i++)  // thrown off the wave's lip on its way, and where it breaks
                {
                    float q = i < 50 ? (i + 0.5f) / 50f : 0.92f, g = i * 2.4f, r = R * (0.16f + 0.84f * Game.FmOut(q * Game.FmRoll));
                    V2 d = V2.FromAngle(g);
                    VbDropAt(lead + q * Game.FmRoll, c + CbV(d * r, 46f - 22f * q), CbV(d * (150f + 90f * VbR(i, 1)), 60f + 130f * VbR(i, 2)), 1.8f + 3.2f * VbR(i, 3) * VbR(i, 4));
                }
                VbAdd(s.Air, life + Game.FloodDrain - 0.25f, life + Game.FloodDrain + 0.5f, glow => CbColumn(c, 62f, (vbT - life - Game.FloodDrain + 0.25f) / 0.75f, glow));
                for (int i = 0; i < 12; i++)
                    VbDropAt(life + Game.FloodDrain + 0.05f, c + VbV(0f, 0f, 30f), CbV(V2.FromAngle(i * 2.4f) * (70f * VbR(i, 11)), 130f + 90f * VbR(i, 12)), 1.4f + 2f * VbR(i, 13));
                return;
            }
            VbAddFlash(lead, c + VbV(14f, 0f, 8f), 62f);
            VbAddRipple(lead, c, 96f);
            VbSpray(lead, c + VbV(0f, 0f, 6f), 40, 190f, 230f);
            VbAdd(s.Air, lead, lead + 1.25f, glow => { if (!glow) FmChunks(z.Pos, R, vbT - lead); });
            for (int i = 0; i < 13; i++)
            {
                var j = sea.Jets[i];
                V2 at = z.Pos + new V2(j.x, j.y);
                float from = lead + 0.05f + 0.42f * new V2(j.x, j.y).Length / R, long_ = 1.05f + 0.25f * VbR(i, 1);
                int q = i;
                VbAdd(s.Air, from, from + long_, glow => FmBurst(at, j.z, 8.5f + 2.5f * VbRand(q + 40), (vbT - from) / long_, q, glow));
                for (int k = 0; k < 9; k++)  // rain off its head
                    VbDropAt(from + 0.25f + 0.5f * VbR(i * 9 + k, 2), CbV(at, j.z * 0.9f), CbV(V2.FromAngle(k * 2.4f + i) * (35f + 75f * VbR(i * 9 + k, 3)), 50f + 110f * VbR(i * 9 + k, 4)), 1.5f + 2.5f * VbR(i * 9 + k, 5) * VbR(i * 9 + k, 6));
            }
            VbAdd(s.Air, lead + 1.1f, life + 0.3f, glow =>
            {
                for (int i = 0; i < 5; i++)  // the springs that stay
                {
                    var j = sea.Jets[FmStays(i)];
                    float ph = Mathf.Repeat(vbT / 1.7f + i * 0.2f * 3f, 1f), gush = Mathf.Exp(-22f * (ph - 0.22f) * (ph - 0.22f)), on = VbS(vbT, lead + 1.1f, lead + 1.6f) * (1f - VbS(vbT, life - 0.1f, life + 0.3f));
                    FmJet(z.Pos + new V2(j.x, j.y), (15f + 40f * gush) * on, (5.5f + 3f * gush) * on, 0.5f + 0.5f * gush, i, glow);
                }
            });
        }

        // --- The water ----------------------------------------------------------------------------------------------------------------

        const int FmGn = 96, FmRn = 22;
        static readonly Vector3[,] fmP = new Vector3[FmGn + 1, FmRn + 1];
        static readonly float[,] fmK = new float[FmGn + 1, FmRn + 1];
        static readonly Color[,] fmC = new Color[FmGn + 1, FmRn + 1];

        void FmWater(FmSea sea, bool glow)
        {
            var z = sea.Z;
            float t = vbT, age = Game.FloodAge(z), a = age - Game.FmLead, over = age - Game.FloodLife(z), fill = FmFill(z), reach = Game.FmReach(z), see = Mathf.Max(fill, a < 0.1f ? 1f : 0f);
            if (Game.FmSwell && a < 0.1f)
                reach = Mathf.Max(reach, 112f * VbS(age, 0f, 0.2f));
            if (reach < 6f || glow)
                return;
            float front = a > 0f && a < Game.FmRoll + 0.35f ? VbS(a, 0.15f, 0.45f) * (1f - VbS(a, Game.FmRoll, Game.FmRoll + 0.35f)) : 0f, spin = VbS(over, 0f, 0.4f);
            for (int i = 0; i <= FmGn; i++)
            {
                float g = MathX.Tau * (i % FmGn) / FmGn, edge = FmEdge(z, reach, g, t);
                V2 dir = V2.FromAngle(g);
                for (int j = 0; j <= FmRn; j++)
                {
                    float k = j / (float)FmRn, d = edge * (1f - Mathf.Pow(1f - k, 1.35f));
                    V2 p = dir * d;
                    float h = FmHigh(sea, p, d, edge, t, out float crest), shore = 1f - VbS(edge - d, 3f, 20f), lace = BwNoise(20f + p.X * 0.11f, 20f + p.Y * 0.11f - t * 0.8f);
                    float foam = Mathf.Max(shore * VbS(lace, 0.12f, 0.5f) * Mathf.Lerp(Game.FmSwell ? 0.35f : 1f, 1f, VbS(a, 0.1f, 0.5f)) + (a < 0f ? 0.8f * VbS(h, 34f, 54f) * VbS(lace, 0.3f, 0.7f) : 0f), crest * VbS(lace, 0.3f, 0.75f) * 0.75f);
                    foam = Mathf.Max(foam, front * VbS(d, edge - 70f, edge - 10f) * VbS(lace, 0.25f, 0.7f));
                    if (spin > 0f && Game.FmSwell)  // foam drawn out in arms round the hole
                    {
                        float arm = 0.5f + 0.5f * Mathf.Sin(3f * g - 9f * (float)Math.Log(1f + d * 0.05f) + t * 9f);
                        foam = Mathf.Max(foam, spin * VbS(arm, 0.55f, 0.95f) * 0.85f);
                    }
                    fmK[i, j] = foam;
                    fmP[i, j] = CbV(z.Pos + p, h + 0.8f);
                }
            }
            Vector3 l = EfToLight.normalized, hv = (l - pvFwd).normalized;
            for (int i = 0; i <= FmGn; i++)
                for (int j = 0; j <= FmRn; j++)
                {
                    Vector3 n = Vector3.Cross(fmP[i, Math.Min(FmRn, j + 1)] - fmP[i, Math.Max(0, j - 1)], fmP[(i + 1) % FmGn, j] - fmP[(i + FmGn - 1) % FmGn, j]);
                    n = n.sqrMagnitude < 1e-3f ? Vector3.forward : n.normalized;
                    if (n.z < 0f) n = -n;
                    var q = fmP[i, j];
                    n = (n + new Vector3(0.5f * (BwNoise(20f + q.x * 0.09f, 20f + q.y * 0.09f + t) - 0.5f), 0.5f * (BwNoise(50f + q.x * 0.09f, 20f + q.y * 0.09f - t) - 0.5f), 0f)).normalized;
                    float w = Mathf.Clamp01(Vector3.Dot(n, l)), s = Mathf.Clamp01(Vector3.Dot(n, hv)), foam = fmK[i, j], tall = VbS(q.z, FmDeep + 2f, FmDeep + 46f);
                    Rgba col = VbDeep.Mix(FmMid, Mathf.Clamp01(3.2f * (w - 0.62f) + 0.15f + 0.3f * tall)).Mix(VbHot, Mathf.Clamp01(0.75f * VbS(w, 0.9f, 1f) * VbS(q.z, FmDeep - 1f, FmDeep + 9f) + 0.35f * tall)).Mix(FmFoam, Mathf.Clamp01(0.75f * Mathf.Pow(s, 70f) + 0.9f * foam));
                    fmC[i, j] = EfInk(col.WithAlpha(Mathf.Clamp01(0.5f + 0.3f * tall + 0.45f * foam) * see));
                }
            CbBegin(CbV(z.Pos, 10f), true);
            for (int i = 0; i < FmGn; i++)
                for (int j = 0; j < FmRn; j++)
                    CbPut(fmP[i, j], fmP[i + 1, j], fmP[i + 1, j + 1], fmP[i, j + 1], fmC[i, j], fmC[i + 1, j], fmC[i + 1, j + 1], fmC[i, j + 1]);
            CbEnd();
            if (a < 0.1f)
                return;
            fmOn = sea;
            FmWeb(z, reach, t, true);
            FmWaders(sea, reach, t);
        }

        FmSea fmOn;

        /// The lace of foam on top of it (and the light it throws on the floor below, `top` false): a web of cells that drift.
        void FmWeb(Zone z, float reach, float t, bool top)
        {
            float cell = top ? 31f : 37f, fill = FmFill(z), over = Game.FloodAge(z) - Game.FloodLife(z), turn = Game.FmSwell && over > 0f ? 3f * over * over : 0f;
            int m = Mathf.CeilToInt(z.Radius / cell) + 1;
            Func<int, int, V2> at = (i, j) =>
            {
                float s = i * 7.3f + j * 13.7f + (top ? 0f : 3f);
                V2 p = new V2((i + 0.5f * (j & 1)) * cell + 9f * Mathf.Sin(t * 0.8f + s), j * cell * 0.87f + 9f * Mathf.Cos(t * 0.7f + s * 1.7f));
                if (Game.FmSwell)  // carried a little out and back by each roller
                    p = p * (1f + 0.03f * Mathf.Sin((t * 52f - p.Length) / 74f * MathX.Tau));
                float d = p.Length;
                return turn > 0f ? V2.FromAngle(p.Angle + turn * 60f / (20f + d)) * d : p;
            };
            if (top)
                CbBegin(CbV(z.Pos, 10f), true);
            for (int i = -m; i <= m; i++)
                for (int j = -m; j <= m; j++)
                    for (int e = 0; e < 3; e++)
                    {
                        V2 p = at(i, j), q = e == 0 ? at(i + 1, j) : e == 1 ? at(i + (j & 1), j + 1) : at(i - 1 + (j & 1), j + 1), mid = (p + q) * 0.5f;
                        float far = mid.Length;
                        if (far > reach * 0.93f)
                            continue;
                        float n = BwNoise(20f + mid.X * 0.02f + t * 0.1f, 20f + mid.Y * 0.02f), ink = VbS(n, 0.28f, 0.75f) * (1f - VbS(far, reach * 0.78f, reach * 0.93f)) * fill, wide = 0.9f + 2.1f * n;
                        if (ink < 0.05f)
                            continue;
                        V2 o = (q - p).Orthogonal() * (0.16f * Mathf.Sin(i * 3f + j * 5f + e + t));
                        V2 was = p;
                        for (int k = 1; k <= 3; k++)
                        {
                            float u = k / 3f;
                            V2 now = V2.Lerp(p, q, u) + o * (4f * u * (1f - u));
                            if (!top)
                                Line(z.Pos + was, z.Pos + now, wide * 2f, VbHot.WithAlpha(0.16f * ink));
                            else
                            {
                                V2 side = (now - was).Normalized().Orthogonal() * (wide * 0.5f);
                                float h0 = FmHigh(fmOn, was, was.Length, reach, t, out float c0) + 1.6f, h1 = FmHigh(fmOn, now, now.Length, reach, t, out float c1) + 1.6f;
                                Color a0 = EfInk(FmFoam.WithAlpha((0.34f + 0.4f * c0) * ink)), a1 = EfInk(FmFoam.WithAlpha((0.34f + 0.4f * c1) * ink));
                                CbPut(CbV(z.Pos + was - side, h0), CbV(z.Pos + was + side, h0), CbV(z.Pos + now + side, h1), CbV(z.Pos + now - side, h1), a0, a0, a1, a1);
                            }
                            was = now;
                        }
                    }
            if (top)
                CbEnd();
        }

        /// Everyone standing in it: a collar of foam where it meets them, rings going out, and water kicked up as they wade.
        void FmWaders(FmSea sea, float reach, float t)
        {
            var z = sea.Z;
            float fill = FmFill(z);
            Action<V2, float, int> wade = (p, r, id) =>
            {
                V2 o = p - z.Pos;
                float d = o.Length;
                if (d > reach - 8f || fill < 0.2f)
                    return;
                float h = FmHigh(sea, o, d, reach, t, out _) + 2f;
                EfBegin(p, h);
                for (int q = 0; q < 2; q++)
                {
                    float u = Mathf.Repeat(t * 0.8f + id * 0.29f + q * 0.5f, 1f);
                    EfHoop(p, h, r * 0.9f + 26f * u, 2.2f * (1f - u) + 0.4f, FmFoam.WithAlpha(0.55f * (1f - u) * fill), 26);
                }
                EfEnd();
                for (int i = 0; i < 10; i++)
                {
                    float g = MathX.Tau * i / 10f + 0.3f * Mathf.Sin(t * 3f + i);
                    VbBall(CbV(p + V2.FromAngle(g) * (r * 0.98f + 1.5f * Mathf.Sin(t * 6f + i * 2f)), h), (1.15f + 0.75f * Mathf.Sin(t * 5f + i * 1.7f + id)) * fill, FmFoam.Mix(VbHot, 0.35f * VbRand(i + id)));
                }
            };
            foreach (var e in game.Enemies.Values)
                if (e.SpawnT <= 0f && e.Hp > 0f && e.AirT <= 0f)
                    wade(e.Disp, e.Radius, e.Id);
            foreach (var p in game.Players.Values)
                if (!p.Downed)
                    wade(p.Disp, p.Def.BodyR * 0.9f, p.Id);
        }

        // --- Groundswell's wave -------------------------------------------------------------------------------------------------------

        /// It rolls out curling over, a white lip on it, and breaks up at the edge. `a`: s since the slam.
        void FmSurge(Vector3 c, float R, float a, bool glow)
        {
            float u = a / (Game.FmRoll + 0.12f);
            if (u <= 0f || u >= 1f)
                return;
            float r = R * (0.16f + 0.84f * Game.FmOut(a)), high = 76f * VbS(u, 0f, 0.14f) * (1f - 0.35f * VbS(u, 0.35f, 0.8f)), curl = 0.45f + 0.95f * u, torn = VbS(u, 0.62f, 1f), t = vbT;
            if (glow)
            {
                for (int i = 0; i < 18; i++)
                    VbPuff(c + CbV(V2.FromAngle(i * MathX.Tau / 18f) * r, high * 0.7f), 28f, VbGlowC.WithAlpha(0.07f * (1f - u)));
                return;
            }
            const int n = CbSg;
            float skirt = Mathf.Min(0.55f * r, 30f + 0.3f * R * u), wild = 0.25f + 0.75f * VbS(r, 50f, 150f);  // (an even ring while it is small, or it looks like petals)
            for (int i = 0; i <= n; i++)
            {
                float g = MathX.Tau * (i % n) / n, x = Mathf.Cos(g), y = Mathf.Sin(g), jag = BwNoise((i % n) * 64f / n + 7f, 3f + t * 6f), whole = BwNoise(20f + 5f * x, 50f + 5f * y);
                float tongue = Mathf.Sqrt(Mathf.Clamp01((0.5f + whole - 1.5f * torn) / 0.5f)), h = high * tongue * (0.95f + wild * (0.45f * (BwNoise(20f + 4f * x, 20f + 4f * y + t * 1.5f) - 0.5f) + 0.2f * (BwNoise(20f + 13f * x, 20f + 13f * y) - 0.5f))), off = r + 16f * (BwNoise(20f + 6f * x, 40f + 6f * y) - 0.5f);
                cbSh[i] = h;
                for (int j = 0; j <= CbSv; j++)
                {
                    float v = j / (float)CbSv, o, zz;
                    if (v <= 0.5f)
                    {
                        float q = 2f * v;
                        o = -skirt * tongue * (1f - q);
                        zz = h * q * q * (1.5f - 0.5f * q);
                    }
                    else
                    {
                        float lip = 2f * v - 1f, q = lip * (1.1f + 1.3f * curl), top = h * (1f + 0.5f * wild * (jag - 0.42f) * lip);
                        o = 0.5f * top * Mathf.Sin(q);
                        zz = top * (1f - 0.45f * (1f - Mathf.Cos(q)));
                    }
                    o += off + 11f * (jag - 0.5f) * v * v * tongue;
                    cbSp[i, j] = c + new Vector3(x * o, y * o, zz);
                }
            }
            CbBegin(c + VbV(0f, 0f, 10f), true);
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= CbSv; j++)
                {
                    Vector3 p = cbSp[i, j], d = Vector3.Cross(cbSp[(i + 1) % n, j] - cbSp[(i + n - 1) % n, j], cbSp[i, Math.Min(CbSv, j + 1)] - cbSp[i, Math.Max(0, j - 1)]);
                    d = d.sqrMagnitude < 1e-4f ? Vector3.forward : d.normalized;
                    if (Vector3.Dot(d, p - pvCam) > 0f)
                        d = -d;
                    float v = j / (float)CbSv, s = 0.5f * BwNoise(i * 0.333f, v * 2.2f - t * 5f) + 0.5f * BwNoise(i * 0.667f, v * 3f - t * 8f), lip = VbS(v + 0.5f * (s - 0.5f), 0.55f, 0.8f);
                    Rgba col = VbDeep.Mix(FmMid, Mathf.Clamp01(0.25f + 1.5f * s * v + 0.3f * v)).Mix(VbHot, 0.75f * VbS(v, 0.3f, 0.75f) * (0.4f + 0.6f * s) + 0.5f * VbS(s, 0.62f, 0.8f)).Mix(FmFoam, lip);
                    Color ink = CbInk((d + new Vector3(0.7f * (s - 0.5f), 0.7f * (s - 0.5f), 0f)).normalized, VbDeep.Mix(FmMid, 0.35f).Mix(new Rgba(0.62f, 0.9f, 0.97f), lip), col, 0.25f * v, 0.5f);
                    ink.a *= Mathf.Lerp(0.15f, 0.94f, VbS(v, 0f, 0.3f));
                    cbSc[i, j] = ink;
                }
            for (int i = 0; i < n; i++)
                if (cbSh[i] > 1.5f || cbSh[i + 1] > 1.5f)
                    for (int j = 0; j < CbSv; j++)
                        CbPut(cbSp[i, j], cbSp[i + 1, j], cbSp[i + 1, j + 1], cbSp[i, j + 1], cbSc[i, j], cbSc[i + 1, j], cbSc[i + 1, j + 1], cbSc[i, j + 1]);
            CbEnd();
            for (int i = 0; i < n; i++)  // froth on its lip
                if (cbSh[i] > 6f)
                    VbBall(cbSp[i, CbSv] + new Vector3(4f * Mathf.Sin(t * 21f + i), 4f * Mathf.Cos(t * 17f + i * 2f), 4f * VbRand(i + 33)), (2f + 4.6f * VbRand(i + 31)) * (1f - 0.4f * u), FmFoam.Mix(VbHot, 0.5f * VbRand(i + 34)));
        }

        // --- Wellspring's floor and jets ----------------------------------------------------------------------------------------------

        /// The cracks that run out from under your fists: lit from below, then under the water; they shut as the last of it goes down them.
        void FmCracks(Zone z, float a)
        {
            float over = Game.FloodAge(z) - Game.FloodLife(z), k = Game.FmOut(a * 1.15f) * (1f - VbS(over, 0.7f, Game.FloodDrain)), hot = Mathf.Max(1f - VbS(a, 0.3f, 1.1f), 0.35f);
            if (a <= 0f || k <= 0.01f)
                return;
            float R = z.Radius * 0.93f;
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < 9; i++)
                {
                    float g0 = MathX.Tau * (i + 0.5f * VbRand(i + z.Id)) / 9f;
                    V2 was = z.Pos;
                    for (int j = 1; j <= 11; j++)
                    {
                        float u = j / 11f;
                        if (u > k)
                            break;
                        V2 now = z.Pos + V2.FromAngle(g0 + 0.34f * (VbRand(i * 17 + j) - 0.5f) * (0.4f + 0.6f * u)) * (R * u);
                        FmCrack(was, now, (9f - 6.5f * u) * Mathf.Min(1f, 4f * (k - u) + 0.3f), pass, hot);
                        if (j % 3 == i % 3 && j < 10)  // a branch
                        {
                            V2 tip = now + (now - was).Normalized().Rotated((VbRand(i * 5 + j) < 0.5f ? -1f : 1f) * 0.9f) * (30f * Mathf.Min(1f, 5f * (k - u)));
                            FmCrack(now, tip, (4.5f - 2f * u) * Mathf.Min(1f, 4f * (k - u) + 0.2f), pass, hot);
                        }
                        was = now;
                    }
                }
        }

        void FmCrack(V2 a, V2 b, float w, int pass, float hot) =>
            Line(a, b, pass == 0 ? w + 3.5f : pass == 1 ? w : w * 0.45f, pass == 0 ? VbBlack.WithAlpha(0.75f) : pass == 1 ? FmMid.WithAlpha(0.95f * Mathf.Max(0.5f, hot)) : FmFoam.WithAlpha(0.9f * hot));

        /// Pieces of the floor it throws up.
        void FmChunks(V2 c, float R, float a)
        {
            CbBegin(CbV(c, 20f), true);
            for (int i = 0; i < 24; i++)
            {
                float far = Mathf.Sqrt((i + 0.5f) / 24f), x = a - 0.05f - 0.42f * far * 0.85f, v = 210f + 130f * VbRand(i + 60), up = v * x - 390f * x * x;
                if (x <= 0f || up < 0f)
                    continue;
                V2 d = V2.FromAngle(i * 2.4f);
                FmStoneAt(CbV(c + d * (R * 0.85f * far + 46f * x), up + 3f), 2.5f + 4f * VbRand(i + 61), x * (5f + 7f * VbRand(i + 62)) + i, i * 1.3f);
            }
            CbEnd();
        }

        void FmStoneAt(Vector3 p, float r, float g, float h)
        {
            Vector3 x = new Vector3(Mathf.Cos(h), Mathf.Sin(h), 0f), y = new Vector3(-Mathf.Sin(h) * Mathf.Cos(g), Mathf.Cos(h) * Mathf.Cos(g), Mathf.Sin(g)), n = Vector3.Cross(x, y);
            x *= 1.3f * r; y *= r; n *= 0.55f * r;
            for (int f = 0; f < 6; f++)
            {
                Vector3 o = f < 2 ? n : f < 4 ? x : y, s = f < 2 ? x : f < 4 ? y : n, q = f < 2 ? y : f < 4 ? n : x;
                if (f % 2 == 1) o = -o;
                if (Vector3.Dot(o, p + o - pvCam) > 0f)
                    continue;
                Color k = EfInk(FmStone.Mix(VbBlack, 0.55f - 0.6f * Mathf.Max(0f, Vector3.Dot(o.normalized, EfToLight.normalized))));
                CbPut(p + o - s - q, p + o + s - q, p + o + s + q, p + o - s + q, k, k, k, k);
            }
        }

        /// One of the jets it opens with, `u` 0 to 1 through it.
        void FmBurst(V2 at, float high, float w, float u, int seed, bool glow)
        {
            if (u <= 0f || u >= 1f)
                return;
            float h = high * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.45f)), thin = 1f - 0.45f * VbS(u, 0.35f, 1f);
            FmJet(at, h, w * thin * VbS(h, 0f, 20f), VbS(u, 0.08f, 0.35f), seed, glow);
        }

        /// A standing jet `h` tall, `w` px thick, its head falling open by `open`.
        void FmJet(V2 at, float h, float w, float open, int seed, bool glow)
        {
            if (h < 3f || w < 0.6f)
                return;
            float t = vbT;
            Vector3 foot = CbV(at, 1f), lean = new Vector3(5f * Mathf.Sin(seed * 2.1f + t * 3f), 5f * Mathf.Cos(seed * 1.3f + t * 2.6f), 0f);
            if (glow)
            {
                VbPuff(foot + VbV(0f, 0f, h * 0.5f), 0.45f * h + 10f, VbGlowC.WithAlpha(0.06f));
                return;
            }
            Func<float, Vector3> line = v => foot + lean * (v * v) + VbV(1.6f * Mathf.Sin(v * 9f - t * 16f + seed), 1.6f * Mathf.Cos(v * 8f - t * 14f + seed), h * v);
            CbBegin(CbV(at, 20f), true);
            fmSeed = seed;
            FmTube(line, v => w * (1.1f * Mathf.Pow(1f - v, 5f) + 0.62f + 0.55f * v * v + 0.1f * Mathf.Sin(v * 15f - t * 26f + seed)), 16, 10, v => 0.2f + 0.65f * v);
            for (int i = 0; i < 4; i++)  // thinner spouts that leave it, each its own height
            {
                float g = i * 1.7f + seed, l = 0.55f + 0.5f * (0.5f + 0.5f * Mathf.Sin(t * 7f + i * 2.3f + seed));
                var d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f);
                FmTube(v => line(Mathf.Min(1f, v * l)) + d * (w * (0.5f + 1.5f * v * v)) + VbV(0f, 0f, Mathf.Max(0f, l - 1f) * h * v + 0.08f * h * v), v => w * 0.34f * Mathf.Pow(1f - v, 0.5f) + 0.2f, 10, 6, v => 0.35f + 0.6f * v);
            }
            CbEnd();
            Vector3 top = line(1f);
            for (int i = 0; i < 9; i++)  // white water boiling at its head
            {
                float g = i * 2.4f + t * 5f, q = w * (i == 0 ? 0f : 0.95f);
                VbBall(top + new Vector3(q * Mathf.Cos(g), q * Mathf.Sin(g), 2.5f * Mathf.Sin(t * 13f + i * 2f) + (i == 0 ? 0.5f * w : 0f)), w * (0.42f + 0.22f * VbRand(i + seed)), FmFoam.Mix(VbHot, 0.25f * VbRand(i + 2)));
            }
            int drops = h > 50f ? 34 : 16;
            for (int i = 0; i < drops; i++)  // it comes down all round as threads of water
            {
                float cyc = t * (1.35f + 0.5f * VbRand(i + seed)) + VbRand(i * 3 + seed), ph = cyc - Mathf.Floor(cyc), g = i * 2.4f + Mathf.Floor(cyc) * 1.9f, far = (0.14f + 0.34f * VbRand(i + 11)) * h * open + w, up = (0.25f + 0.3f * VbRand(i + 17)) * h;
                var d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f);
                Func<float, Vector3> fall = x => top + d * (far * x) + VbV(0f, 0f, up * 4f * x * (1f - x) - h * x * x);
                float fat = (1f + 1.6f * VbRand(i + 5)) * (h > 50f ? 1.25f : 0.9f);
                if (fall(ph).z > FmDeep)
                    VbBar(fall(ph), fall(Mathf.Max(0f, ph - 0.09f)), fat * 1.7f, fat * 0.3f, FmFoam.Mix(VbHot, 0.45f * VbRand(i + 9)), VbHot.WithAlpha(0.5f));
            }
            for (int i = 0; i < 10; i++)  // froth at its foot
            {
                float cyc = t * 1.6f + VbRand(i * 3 + seed), ph = cyc - Mathf.Floor(cyc), g = i * 2.4f + Mathf.Floor(cyc) * 1.9f;
                VbBall(foot + new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f) * (w * (1.5f + 1.5f * ph)) + VbV(0f, 0f, FmDeep * 0.9f + 9f * ph * (1f - ph)), (1.8f + 2f * VbRand(i + 6)) * (1f - 0.6f * ph), FmFoam.Mix(VbHot, 0.3f * VbRand(i)));
            }
        }

        int fmSeed;

        /// CbTube with white water in it: `foam` 0 to 1 along it.
        void FmTube(Func<float, Vector3> at, Func<float, float> rad, int n, int sides, Func<float, float> foam)
        {
            for (int i = 0; i <= n; i++)
            {
                cbTp[i] = at(i / (float)n);
                cbTr[i] = Mathf.Max(0.05f, rad(i / (float)n));
            }
            Vector3 was = Vector3.zero;
            var unit = UnitCircle(sides);
            for (int i = 0; i <= n; i++)
            {
                int a = Mathf.Max(0, i - 1), b = Mathf.Min(n, i + 1);
                Vector3 d = cbTp[b] - cbTp[a];
                d = d.magnitude < 1e-3f ? Vector3.forward : d.normalized;
                Vector3 q = i == 0 ? Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward) : was - d * Vector3.Dot(was, d);
                if (q.sqrMagnitude < 1e-6f)
                    q = Vector3.Cross(d, new Vector3(0f, 1f, 0.1f));
                was = q.normalized;
                Vector3 up = Vector3.Cross(d, was);
                float k = foam(i / (float)n);
                for (int j = 0; j <= sides; j++)
                {
                    Vector3 o = was * unit[j].X + up * unit[j].Y;
                    float f = Mathf.Clamp01(k + 1.1f * (BwNoise(20f + fmSeed * 5 + j % sides * 1.7f, 40f + i * 0.45f - vbT * 9f) - 0.5f));
                    cbTv[i, j] = cbTp[i] + o * cbTr[i];
                    cbTd[i, j] = o;
                    cbTc[i, j] = CbInk(o, VbDeep.Mix(FmMid, 0.45f).Mix(VbHot, 0.7f * f), FmMid.Mix(VbHot, 0.35f).Mix(FmFoam, f), 0.35f, 0.7f);
                }
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 see = (cbTp[i] + cbTp[i + 1]) * 0.5f - pvCam;
                for (int j = 0; j < sides; j++)
                    if (Vector3.Dot(cbTd[i, j] + cbTd[i, j + 1] + cbTd[i + 1, j] + cbTd[i + 1, j + 1], see) < 0f)
                        CbPut(cbTv[i, j], cbTv[i, j + 1], cbTv[i + 1, j + 1], cbTv[i + 1, j], cbTc[i, j], cbTc[i, j + 1], cbTc[i + 1, j + 1], cbTc[i + 1, j]);
            }
        }
    }
}
