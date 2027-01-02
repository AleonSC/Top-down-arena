using System;
using System.Collections.Generic;

namespace Arena
{
    /// Crates that seal a gap (owner Dec 2: enemies stuck at a stack of crates packed between two walls). The wall router
    /// (LayoutRules.cs SteerDir) knows only walls, so it sent walkers straight at a gap a crate stack fills, and the local
    /// crate search (PropRoute.cs) couldn't see far enough to go round the walls' ends: they pressed into the crates.
    /// A group of crates, heavy crates and barrels each within `SealGap` of the next that bridges two walls the same way
    /// (wall, crates, wall) leaves no slot a body fits through, so steering counts it as wall: its lines (`SteerBlocked`) and the corner
    /// graph's links through it (`SealCuts`) are blocked. Crates out in the open stay the local search's job. Refreshed
    /// every `SealEvery` s; the graph's cuts and the routes only when the sealing set changes (moved a few px or broken).
    /// Slim walkers (owner Dec 13: Rioters and Guards stuck at a door with 2 x 4 crates one to a square in front of it) get their own
    /// set (`sealSlim`): a slot of `SlimSealGap` (the 28 px between crates one to a square) fits them, so it stays open and
    /// the crate search threads it (PropRoute.cs `SnapOpen`).
    public partial class Game
    {
        const float SealGap = 32f;    // a slot narrower than this between a crate and a wall (or crate) is closed
        const float SealEvery = 0.5f;  // seconds between looks at the crates
        const float SlimSealGap = 27f; // a slim walker's: a slot this wide or more fits its body (0.8 x radius 14, plus a little)
        const float SlimSealR = 14.25f; // a slim walker: steering radius (0.8 x radius + 3) up to this (enemy radius 14 and under)

        Solid[] sealBoxes = new Solid[0];  // the sealing crates as boxes
        Solid[] sealSlim = new Solid[0];   // the ones that seal a gap for a slim walker too (SlimSealGap)
        int sealVersion;                    // bumped when sealBoxes changes
        long sealHash;
        float sealAt = -1f;
        LayoutDef sealDef;
        readonly List<Prop> sealCand = new List<Prop>();
        readonly List<Solid> sealList = new List<Solid>();
        bool[] sealOn = new bool[0];
        int[] sealRoot = new int[0], sealWallA = new int[0], sealWallB = new int[0];

        int SealFind(int i)
        {
            while (sealRoot[i] != i)
                i = sealRoot[i] = sealRoot[sealRoot[i]];
            return i;
        }

        /// Looks again at which crates seal a gap in floor plan d (at most every SealEvery s, or when d changes).
        void UpdateSeals(LayoutDef d)
        {
            if (d == sealDef && LayoutAge >= sealAt && LayoutAge - sealAt < SealEvery)
                return;
            sealDef = d;
            sealAt = LayoutAge;
            sealCand.Clear();
            foreach (var p in Props.Values)
                if (Pushable(p))
                    sealCand.Add(p);
            int n = sealCand.Count;
            if (sealOn.Length < n)
            {
                sealOn = new bool[n * 2];
                sealRoot = new int[n * 2];
                sealWallA = new int[n * 2];
                sealWallB = new int[n * 2];
            }
            long hash = 17;
            var fat = SealsFor(d, n, SealGap, ref hash);
            var slim = SealsFor(d, n, SlimSealGap, ref hash);
            if (hash == sealHash)
                return;
            sealHash = hash;
            sealBoxes = fat;
            sealSlim = slim;
            sealVersion++;
        }

        /// The crates that seal a gap narrower than `gap` (a group within gap of each other bridging two walls), as boxes; folds them into hash.
        Solid[] SealsFor(LayoutDef d, int n, float gap, ref long hash)
        {
            // Crates within gap of each other are one group (union-find).
            for (int i = 0; i < n; i++)
            {
                sealRoot[i] = i;
                sealWallA[i] = sealWallB[i] = -1;
            }
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (BoxGap(sealCand[i].Pos, HalfW(sealCand[i]), HalfH(sealCand[i]), sealCand[j].Pos, HalfW(sealCand[j]), HalfH(sealCand[j])) < gap)
                        sealRoot[SealFind(i)] = SealFind(j);
            // The walls each group stands within gap of (two different ones are enough).
            for (int i = 0; i < n; i++)
            {
                var p = sealCand[i];
                float hw = HalfW(p), hh = HalfH(p);
                int g = SealFind(i);
                for (int k = 0; k < d.Solids.Length && sealWallB[g] < 0; k++)
                {
                    var s = d.Solids[k];
                    if (BoxGap(p.Pos, hw, hh, s.Pos, s.Round ? s.R : s.HW, s.Round ? s.R : s.HH) >= gap)
                        continue;
                    if (sealWallA[g] < 0)
                        sealWallA[g] = k;
                    else if (sealWallA[g] != k)
                        sealWallB[g] = k;
                }
            }
            for (int i = 0; i < n; i++)
                sealOn[i] = sealWallB[SealFind(i)] >= 0;
            for (int i = 0; i < n; i++)
                if (sealOn[i])
                    hash = hash * 31 + (sealCand[i].Id * 7919L ^ ((long)(int)(sealCand[i].Pos.X / 6f) << 20) ^ (long)(int)(sealCand[i].Pos.Y / 6f));
            sealList.Clear();
            for (int i = 0; i < n; i++)
                if (sealOn[i])
                    sealList.Add(new Solid { Pos = sealCand[i].Pos, HW = HalfW(sealCand[i]), HH = HalfH(sealCand[i]) });
            hash = hash * 131 + sealList.Count;
            return sealList.ToArray();
        }

        /// The gap between two boxes (centre, half sizes); negative when they overlap.
        static float BoxGap(V2 a, float ahw, float ahh, V2 b, float bhw, float bhh)
        {
            float gx = Math.Abs(a.X - b.X) - ahw - bhw, gy = Math.Abs(a.Y - b.Y) - ahh - bhh;
            return gx > 0f && gy > 0f ? (float)Math.Sqrt(gx * gx + gy * gy) : Math.Max(gx, gy);
        }

        /// How far p is from a box (0 inside it).
        static float BoxDist(Solid s, V2 p)
        {
            float dx = Math.Max(0f, Math.Abs(p.X - s.Pos.X) - s.HW), dy = Math.Max(0f, Math.Abs(p.Y - s.Pos.Y) - s.HH);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// Does the line a→b, for a body of radius r, run into a sealing crate? An end already closer to one than r (a body
        /// pressed against it) is tested with that much less padding, so it can still move along or away from it.
        static bool SealBlocks(Solid[] seals, V2 a, V2 b, float r)
        {
            float lx = Math.Min(a.X, b.X), hx = Math.Max(a.X, b.X), ly = Math.Min(a.Y, b.Y), hy = Math.Max(a.Y, b.Y);
            foreach (var s in seals)
            {
                if (hx < s.Pos.X - s.HW - r || lx > s.Pos.X + s.HW + r || hy < s.Pos.Y - s.HH - r || ly > s.Pos.Y + s.HH + r)
                    continue;
                float rr = r, da = BoxDist(s, a), db = BoxDist(s, b);
                if (da < rr) rr = Math.Max(0f, da - 0.5f);
                if (db < rr) rr = Math.Max(0f, db - 0.5f);
                if (SolidBlocks(s, a, b, rr))
                    return true;
            }
            return false;
        }

        /// The crates that seal a gap for a walker of steering radius r (a slim one fits slots the rest don't).
        Solid[] SealsFor(float r) => r <= SlimSealR ? sealSlim : sealBoxes;

        /// SegBlocked for steering: the walls, and the crates that seal a gap (for a body of radius r).
        bool SteerBlocked(LayoutDef d, V2 a, V2 b, float r)
        {
            if (SegBlocked(d, a, b, r))
                return true;
            var seals = SealsFor(r);
            return seals.Length > 0 && SealBlocks(seals, a, b, r);
        }

        /// The corner graph's links that run through a sealing crate (worked out again when the sealing set changes): for
        /// every walker (`OutCut`/`InCut`, a GraphR body) and for slim ones (`OutCutSlim`/`InCutSlim`, a NarrowR body, their own set).
        void SealCuts(WayGraph g, V2[] w)
        {
            if (g.SealVer == sealVersion)
                return;
            g.SealVer = sealVersion;
            Cuts(g, w, sealBoxes, GraphR, out g.OutCut, out g.InCut);
            Cuts(g, w, sealSlim, NarrowR, out g.OutCutSlim, out g.InCutSlim);
        }

        static void Cuts(WayGraph g, V2[] w, Solid[] seals, float r, out bool[][] outCut, out bool[][] inCut)
        {
            outCut = inCut = null;
            if (seals.Length == 0)
                return;
            int n = g.Out.Length;
            outCut = new bool[n][];
            inCut = new bool[n][];
            for (int i = 0; i < n; i++)
            {
                outCut[i] = new bool[g.Out[i].Length];
                for (int j = 0; j < g.Out[i].Length; j++)
                    outCut[i][j] = SealBlocks(seals, w[i], w[g.Out[i][j]], r);
                inCut[i] = new bool[g.In[i].Length];
                for (int j = 0; j < g.In[i].Length; j++)
                    inCut[i][j] = SealBlocks(seals, w[g.In[i][j]], w[i], r);
            }
        }
    }
}
