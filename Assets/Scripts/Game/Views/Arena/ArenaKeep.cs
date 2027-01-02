using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// A themed arena laid again as its walls change (a breach opens, a door's cut, a room is built): only near the change. Each stretch of wall, each top
    /// and each pillar (ArUnit) knows what it laid; one that's still there, with nothing changed within `ArKeepNear` of it, keeps its pieces, their light and their place on the card.
    /// So do the floor's slabs. What a changed wall's or lamp's light reaches is lit anew. What a theme lays must go only by its own place and by what's that
    /// near (`Tools/Preview/relay.sh` holds it against all of it laid anew); what goes by more than that is laid in DressFloor, every time.
    public partial class ArenaApp
    {
        const float ArKeepNear = 160f;
        const int ArKeepWaste = 30000;  // corners of pieces that are gone the card may still hold, over as many as are there

        enum ArUnitKind : byte { Run, Top, Round }
        struct ArUnit { public int Piece, Pieces, Paint, Paints, Lamp, Lamps; }  // where what it laid begins in the lists, and how many

        Dictionary<(ArUnitKind, float, float, float, float), ArUnit> arUnits = new Dictionary<(ArUnitKind, float, float, float, float), ArUnit>(), arUnitsWere = new Dictionary<(ArUnitKind, float, float, float, float), ArUnit>();
        readonly List<ArPiece> arPiecesWere = new List<ArPiece>(), arPaintWere = new List<ArPiece>();
        readonly List<PvRect> arPits = new List<PvRect>(), arPitsNow = new List<PvRect>(), arRoundsWere = new List<PvRect>(), arRoundsNow = new List<PvRect>();
        readonly HashSet<(float, float, float, float)> arSameBoxes = new HashSet<(float, float, float, float)>();
        readonly ArNear arChanged = new ArNear(), arStale = new ArNear();  // where a wall, pit or floor came or went; how far that reaches the light
        readonly List<long> arGone = new List<long>();
        bool arKeep;  // this laying keeps what it can

        // A laying on its way: a few stretches a frame, into lists of its own (the themes lay into arPieces and the rest, so they change places with these while it's at
        // it: ArLaySwap). Till it's done the arena is drawn as it was, then all of the new one at once, so no wall is ever half there.
        const int ArLayPieces = 400;  // new pieces a frame
        bool arLaying;
        int arLayAt;  // how far: the runs, then the tops, then the pillars
        List<PvRect> nextBoxes = new List<PvRect>(), nextFloors = new List<PvRect>();
        List<Solid> nextRounds = new List<Solid>();
        List<ArPiece> nextPieces = new List<ArPiece>(), nextPaint = new List<ArPiece>(), nextOutside = new List<ArPiece>();
        List<ArLamp> nextLamps = new List<ArLamp>();
        Dictionary<long, List<PvRect>> nextWallsNear = new Dictionary<long, List<PvRect>>();
        SolidUnion nextUnion;

        static void ArSwap<T>(ref T a, ref T b)
        {
            T t = a;
            a = b;
            b = t;
        }

        void ArLaySwap()
        {
            ArSwap(ref arBoxes, ref nextBoxes); ArSwap(ref arFloors, ref nextFloors); ArSwap(ref arRounds, ref nextRounds);
            ArSwap(ref arPieces, ref nextPieces); ArSwap(ref arPaint, ref nextPaint); ArSwap(ref arOutside, ref nextOutside); ArSwap(ref arLamps, ref nextLamps);
            ArSwap(ref arWallsNear, ref nextWallsNear); ArSwap(ref arUnion, ref nextUnion);
        }

        /// A laying for what stands there now: what changed, and its walls joined up. None of it laid yet.
        void ArLayBegin()
        {
            if (arLaid != arNow)
            {
                arLit.Clear();
                arLitIn = null;
            }
            var middle = new V2((arFloorsNow[0].X0 + arFloorsNow[0].X1) * 0.5f, (arFloorsNow[0].Y0 + arFloorsNow[0].Y1) * 0.5f);
            float wide = (arFloorsNow[0].X1 - arFloorsNow[0].X0) * 0.5f;
            arLampsWere.Clear(); arLampsWere.AddRange(arLamps);
            ArKeepFrom(arLaid == arNow && arLaidGpu == pvGpu && !ArPlain && arNow.Middle.X == middle.X && arNow.Middle.Y == middle.Y && arNow.Wide == wide);  // (what's not near a change stays)
            arNow.Middle = middle;
            arNow.Wide = wide;
            arLaying = true;
            arLayAt = 0;
            ArLaySwap();
            arBoxes.Clear(); arBoxes.AddRange(pvBoxes);
            arFloors.Clear(); arFloors.AddRange(arFloorsNow);
            arRounds.Clear(); arRounds.AddRange(arRoundsAre);
            arPieces.Clear(); arPaint.Clear(); arOutside.Clear(); arLamps.Clear();
            var solids = new List<Solid>(pvBoxes.Count);
            foreach (var r in pvBoxes)
                solids.Add(new Solid { Pos = new V2((r.X0 + r.X1) * 0.5f, (r.Y0 + r.Y1) * 0.5f), HW = (r.X1 - r.X0) * 0.5f, HH = (r.Y1 - r.Y0) * 0.5f });
            arUnion = SolidUnion.Build(solids);
            ArWallsBySquare();
            ArLaySwap();
        }

        /// Lays on, till about so many new pieces; the last of them, and it takes the old arena's place.
        void ArLayOn(int most)
        {
            ArLaySwap();
            if (ArPlain)
                ArLayPlain();  // (ArenaCrash.cs)
            else
            {
                float[] g = arUnion.Edges, f = arUnion.Fills;
                int runs = g.Length / 4, tops = runs + f.Length / 4, all = tops + arRounds.Count;
                for (; arLayAt < all && most > 0; arLayAt++)
                {
                    int i = arLayAt < runs ? arLayAt * 4 : (arLayAt - runs) * 4;
                    if (arLayAt < runs)
                        most -= ArLayUnit(ArUnitKind.Run, g[i], g[i + 1], g[i + 2], g[i + 3]);
                    else if (arLayAt < tops)
                        most -= ArLayUnit(ArUnitKind.Top, f[i], f[i + 1], f[i] + f[i + 2], f[i + 1] + f[i + 3]);
                    else
                        most -= ArLayUnit(ArUnitKind.Round, arRounds[arLayAt - tops].Pos.X, arRounds[arLayAt - tops].Pos.Y, arRounds[arLayAt - tops].R, 0f);
                }
                if (arLayAt < all)
                {
                    ArLaySwap();
                    return;
                }
                arNow.DressFloor(this);
            }
            arLaying = false;
            arLaid = arNow;
            arLaidGpu = pvGpu;
            arLays++;
            arCrates.Clear();
            if (!arKeep)
                arLightLeft = int.MaxValue;  // (all of it is new: one long frame anyway)
            ArKeepSlabs();
            if (!ArPlain)
                ArStaleLight();
            ArKeepLight();
        }

        /// A laying nobody needs any more: what's drawn stays what the next one goes by.
        void ArLayDrop()
        {
            if (!arLaying)
                return;
            arLaying = false;
            ArSwap(ref arUnits, ref arUnitsWere);
        }

        /// Boxes filed by square, ArLampCell wide, to ask whether one of them is somewhere.
        sealed class ArNear
        {
            readonly Dictionary<long, List<PvRect>> by = new Dictionary<long, List<PvRect>>();
            public readonly List<PvRect> All = new List<PvRect>();

            public void Clear() { by.Clear(); All.Clear(); }

            public void Add(PvRect r)
            {
                All.Add(r);
                for (int y = Mathf.FloorToInt(r.Y0 / ArLampCell); y <= Mathf.FloorToInt(r.Y1 / ArLampCell); y++)
                    for (int x = Mathf.FloorToInt(r.X0 / ArLampCell); x <= Mathf.FloorToInt(r.X1 / ArLampCell); x++)
                    {
                        long cell = ArCellOf(x, y);
                        if (!by.TryGetValue(cell, out var near))
                            by[cell] = near = new List<PvRect>();
                        near.Add(r);
                    }
            }

            public bool In(float x0, float y0, float x1, float y1)
            {
                if (All.Count == 0)
                    return false;
                for (int y = Mathf.FloorToInt(y0 / ArLampCell); y <= Mathf.FloorToInt(y1 / ArLampCell); y++)
                    for (int x = Mathf.FloorToInt(x0 / ArLampCell); x <= Mathf.FloorToInt(x1 / ArLampCell); x++)
                        if (by.TryGetValue(ArCellOf(x, y), out var near))
                            foreach (var r in near)
                                if (r.X0 <= x1 && r.X1 >= x0 && r.Y0 <= y1 && r.Y1 >= y0)
                                    return true;
                return false;
            }

            /// The squares any of them is in.
            public IEnumerable<KeyValuePair<long, List<PvRect>>> Squares => by;
        }

        /// Before it's laid: what changed, and the last laying's pieces put by (`same`: the theme, its middle and the card are as they were).
        void ArKeepFrom(bool same)
        {
            arKeep = same;
            arChanged.Clear(); arStale.Clear();
            arPitsNow.Clear(); arRoundsNow.Clear();
            if (game.ActivePits != null)
                foreach (var s in game.ActivePits)
                    arPitsNow.Add(new PvRect(s.Pos.X - s.HW, s.Pos.Y - s.HH, s.Pos.X + s.HW, s.Pos.Y + s.HH));
            foreach (var s in arRoundsAre)
                arRoundsNow.Add(new PvRect(s.Pos.X - s.R, s.Pos.Y - s.R, s.Pos.X + s.R, s.Pos.Y + s.R));
            ArChanges(arBoxes, pvBoxes, true);
            ArChanges(arRoundsWere, arRoundsNow, true);
            ArChanges(arFloors, arFloorsNow, false);
            ArChanges(arPits, arPitsNow, false);
            ArSwap(ref arUnits, ref arUnitsWere);  // (not by tuple: Mono's mcs, the preview tools' compiler, gets one of fields wrong)
            arUnits.Clear();
            arPiecesWere.Clear(); arPaintWere.Clear();
            if (!same)
                return;
            arPiecesWere.AddRange(arPieces); arPaintWere.AddRange(arPaint);
        }

        /// Once it's laid: the slabs near a change forgotten (also those laid while it was on its way, by the walls before it).
        void ArKeepSlabs()
        {
            arPits.Clear(); arPits.AddRange(arPitsNow);
            arRoundsWere.Clear(); arRoundsWere.AddRange(arRoundsNow);
            if (!arKeep)
            {
                arSlabs.Clear();
                return;
            }
            arGone.Clear();
            foreach (var kv in arSlabs)
            {
                float x = (kv.Key >> 32) * 0.5f, y = (int)(uint)kv.Key * 0.5f;
                if (arChanged.In(x - 1f, y - 1f, x + ArSlabMost, y + ArSlabMost))
                    arGone.Add(kv.Key);
            }
            foreach (long key in arGone)
                arSlabs.Remove(key);
        }

        const float ArSlabMost = 120f;  // no slab is wider

        /// The boxes in only one of two lists; `wall`: it stands in lamps' light.
        void ArChanges(List<PvRect> a, List<PvRect> b, bool wall)
        {
            ArChangesIn(a, b, wall);
            ArChangesIn(b, a, wall);
        }

        void ArChangesIn(List<PvRect> of, List<PvRect> not, bool wall)
        {
            arSameBoxes.Clear();
            foreach (var r in not)
                arSameBoxes.Add((r.X0, r.Y0, r.X1, r.Y1));
            float o = arNow.LampReach;
            foreach (var r in of)
                if (!arSameBoxes.Contains((r.X0, r.Y0, r.X1, r.Y1)))
                {
                    arChanged.Add(r);
                    if (wall)
                        arStale.Add(new PvRect(r.X0 - o, r.Y0 - o, r.X1 + o, r.Y1 + o));
                }
        }

        /// Lays a stretch of wall (its two ends), a top (its box) or a pillar (its middle and radius), or keeps what it laid last time. How many pieces are new.
        int ArLayUnit(ArUnitKind kind, float a, float b, float c, float d)
        {
            var key = (kind, a, b, c, d);
            var unit = new ArUnit { Piece = arPieces.Count, Paint = arPaint.Count, Lamp = arLamps.Count };
            bool keep = arKeep & arUnitsWere.TryGetValue(key, out var was) && !ArUnitTouched(kind, a, b, c, d);
            if (keep)
            {
                for (int i = 0; i < was.Pieces; i++) arPieces.Add(arPiecesWere[was.Piece + i]);
                for (int i = 0; i < was.Paints; i++) arPaint.Add(arPaintWere[was.Paint + i]);
                for (int i = 0; i < was.Lamps; i++) arLamps.Add(arLampsWere[was.Lamp + i]);
            }
            else if (kind == ArUnitKind.Run)
                ArLayRun(new V2(a, b), new V2(c, d));
            else if (kind == ArUnitKind.Top)
                ArLayTop(a, b, c, d);
            else
                ArLayRound(new V2(a, b), c);
            unit.Pieces = arPieces.Count - unit.Piece; unit.Paints = arPaint.Count - unit.Paint; unit.Lamps = arLamps.Count - unit.Lamp;
            arUnits[key] = unit;
            return keep ? 0 : unit.Pieces;
        }

        bool ArUnitTouched(ArUnitKind kind, float a, float b, float c, float d)
        {
            const float o = ArKeepNear;
            return kind == ArUnitKind.Round ? arChanged.In(a - c - o, b - c - o, a + c + o, b + c + o)
                : arChanged.In(Mathf.Min(a, c) - o, Mathf.Min(b, d) - o, Mathf.Max(a, c) + o, Mathf.Max(b, d) + o);
        }

        /// Once it's laid and the stale light is forgotten: the pieces kept that it fell on are lit again, and the card starts over when nothing was kept or too much of it is gone.
        void ArKeepLight()
        {
            int live = 0;
            if (arKeep)
            {
                foreach (var p in arPieces) live += ArKeepLit(p, p.Mid.x - p.R, p.Mid.y - p.R, p.Mid.x + p.R, p.Mid.y + p.R);
                foreach (var p in arPaint) live += ArKeepLit(p, p.Mid.x - p.R, p.Mid.y - p.R, p.Mid.x + p.R, p.Mid.y + p.R);
                foreach (var kv in arSlabs)
                {
                    float x = (kv.Key >> 32) * 0.5f, y = (int)(uint)kv.Key * 0.5f;
                    if (kv.Value != null)
                        live += ArKeepLit(kv.Value, x, y, x + ArSlabMost, y + ArSlabMost);
                }
            }
            if (arKeep && arStillV <= live * 2 + ArKeepWaste)
                return;
            ArStillFresh();
            if (!arKeep)
                return;
            foreach (var p in arPieces) p.Still = 0;
            foreach (var p in arPaint) p.Still = 0;
            foreach (var kv in arSlabs)
                if (kv.Value != null)
                    kv.Value.Still = 0;
        }

        /// The corners a piece has on the card, once it's been sent off to be lit again if the light round it changed.
        int ArKeepLit(ArPiece p, float x0, float y0, float x1, float y1)
        {
            if (!p.Lit)
                return 0;
            if (arStale.In(x0, y0, x1, y1))
            {
                p.Lit = false;
                p.Draft = true;  // (the light it had does for the few frames it waits: ArLitNow)
                p.Still = 0;
            }
            return p.Still == 0 ? 0 : p.StillSent - p.StillFrom;
        }
    }
}
