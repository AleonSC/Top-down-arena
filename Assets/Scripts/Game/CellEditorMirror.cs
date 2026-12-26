using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// MIRROR X / Y on the CELLS tab past placing (CellEditorPanels.cs `CedMirrorLast`, step 1 of Docs/CellDesigner.md): a thing's
    /// mirror twins (the things that sit exactly where the switches would put its copies) follow it when it's dragged, resized,
    /// nudged or moved in a pick, and go with it when it's erased or deleted. A thing with no twin moves alone.
    public partial class ArenaApp
    {
        struct CedMirrorMap { public Func<int, int, int[]> F; public bool Flip; }

        static readonly CedThing[] CedRowKinds = { CedThing.Wall, CedThing.SetTrap, CedThing.Pit, CedThing.Chest, CedThing.Shifter, CedThing.Floor, CedThing.LowWall };

        CellLayout cedSymFor, cedSymPrev;  // the grab the drag's twins are followed for (its snapshot), and the layout after its last event

        /// The mirrors the switches ask for (as `CedMirrored`): left-right, top-bottom, and both.
        /// (Made again only when a switch or the frame changes: a drag asks every event. Read it, don't change it.)
        List<CedMirrorMap> CedMirrorMaps()
        {
            int W = CedFW, H = CedFH, key = (cedMirrorX ? 1 : 0) | (cedMirrorY ? 2 : 0);
            if (cedMaps != null && key == cedMapsKey && W == cedMapsW && H == cedMapsH)
                return cedMaps;
            cedMapsKey = key; cedMapsW = W; cedMapsH = H;
            var maps = cedMaps = new List<CedMirrorMap>();
            if (cedMirrorX) maps.Add(new CedMirrorMap { F = (x, y) => new[] { W - x, y }, Flip = true });
            if (cedMirrorY) maps.Add(new CedMirrorMap { F = (x, y) => new[] { x, H - y }, Flip = true });
            if (cedMirrorX && cedMirrorY) maps.Add(new CedMirrorMap { F = (x, y) => new[] { W - x, H - y }, Flip = false });
            return maps;
        }

        List<CedMirrorMap> cedMaps;
        int cedMapsKey, cedMapsW, cedMapsH;
        static readonly CellLayout CedMapPiece = CellGen.Empty();  // (CedMapRow's one-row piece, reused: its other kinds stay empty)
        static readonly int[][] CedMapOne = new int[1][], CedMapNone = new int[0][];

        /// One row of a kind through a mirror (`CellGen.Map` knows each kind's layout).
        static int[] CedMapRow(CedThing k, int[] row, CedMirrorMap m)
        {
            CedMapOne[0] = row;
            CedSetArray(CedMapPiece, k, CedMapOne);
            var img = CedArray(CellGen.Map(CedMapPiece, m.F, m.Flip), k)[0];
            CedSetArray(CedMapPiece, k, CedMapNone);
            CedMapOne[0] = null;
            return img;
        }

        /// The mirror twins of `piece`'s things are taken out of `rest` (a copy of it); returns where they go as the piece becomes
        /// `moved` (the same things in the same order), or nothing for an erase (`moved` null). Null with MIRROR off.
        CellLayout CedTakeTwins(CellLayout piece, CellLayout moved, ref CellLayout rest)
        {
            var maps = CedMirrorMaps();
            if (maps.Count == 0)
                return null;
            rest = CellLayoutEdits.Clone(rest);
            var twins = CellGen.Empty();
            foreach (var m in maps)
            {
                foreach (var k in CedRowKinds)
                {
                    var from = CedArray(piece, k);
                    var to = moved == null ? null : CedArray(moved, k);
                    for (int i = 0; i < from.Length; i++)
                    {
                        var img = CedMapRow(k, from[i], m);
                        if (CedSame(img, from[i]))
                            continue;  // (it is its own mirror image)
                        var a = CedArray(rest, k);
                        int j = Array.FindIndex(a, x => CedSame(x, img));
                        if (j < 0)
                            continue;
                        CedSetArray(rest, k, CedRemove(a, j));
                        if (to != null && i < to.Length)
                            CedSetArray(twins, k, CedAdd(CedArray(twins, k), CedMapRow(k, to[i], m)));
                    }
                }
                for (int i = 0; i < piece.Spawns.Length; i++)
                {
                    var q = m.F(piece.Spawns[i].X, piece.Spawns[i].Y);
                    if (q[0] == piece.Spawns[i].X && q[1] == piece.Spawns[i].Y)
                        continue;
                    var list = new List<SetSpawn>(rest.Spawns);
                    int j = list.FindIndex(s => s.X == q[0] && s.Y == q[1]);
                    if (j < 0)
                        continue;
                    var twin = list[j];
                    list.RemoveAt(j);
                    rest.Spawns = list.ToArray();
                    if (moved != null && i < moved.Spawns.Length)
                    {
                        var to = m.F(moved.Spawns[i].X, moved.Spawns[i].Y);
                        twins.Spawns = new List<SetSpawn>(twins.Spawns) { twin.At(to[0], to[1]) }.ToArray();  // (the twin keeps its own enemy)
                    }
                }
            }
            return twins;
        }

        /// ERASE took one thing out of `was`, leaving `l`: its mirror twins go too. Returns how many went.
        int CedEraseTwins(CellLayout was, CellLayout l)
        {
            var maps = CedMirrorMaps();
            int gone = 0;
            foreach (var k in CedRowKinds)
            {
                int[][] a = CedArray(was, k), b = CedArray(l, k);
                if (a.Length != b.Length + 1)
                    continue;
                int i = 0;
                while (i < b.Length && CedSame(a[i], b[i])) i++;
                foreach (var m in maps)
                {
                    var img = CedMapRow(k, a[i], m);
                    int j = CedSame(img, a[i]) ? -1 : Array.FindIndex(b, x => CedSame(x, img));
                    if (j < 0)
                        continue;
                    b = CedRemove(b, j);
                    gone++;
                }
                CedSetArray(l, k, b);
            }
            if (was.Spawns.Length == l.Spawns.Length + 1)
            {
                int i = 0;
                while (i < l.Spawns.Length && was.Spawns[i].X == l.Spawns[i].X && was.Spawns[i].Y == l.Spawns[i].Y) i++;
                var list = new List<SetSpawn>(l.Spawns);
                foreach (var m in maps)
                {
                    var q = m.F(was.Spawns[i].X, was.Spawns[i].Y);
                    int j = q[0] == was.Spawns[i].X && q[1] == was.Spawns[i].Y ? -1 : list.FindIndex(s => s.X == q[0] && s.Y == q[1]);
                    if (j < 0)
                        continue;
                    list.RemoveAt(j);
                    gone++;
                }
                l.Spawns = list.ToArray();
            }
            return gone;
        }

        /// A drag's event is done (one thing held: moved, a wall's corner, a slide's handle): the twins it had when it was grabbed
        /// take the mirror of what it is now. (A pick's twins move in `CedMoveGroup`.)
        void CedMirrorDrag(CellLayout l)
        {
            var maps = CedMirrorMaps();
            var orig = cedPending;
            if (maps.Count == 0 || orig == null)
            {
                cedSymFor = cedSymPrev = null;
                return;
            }
            if (cedSymFor != orig)
            {
                cedSymFor = orig;
                cedSymPrev = orig;
            }
            var prev = cedSymPrev;
            bool moved = false;  // (nothing moved this event: `prev` still is the layout, no copy needed)
            foreach (var k in CedRowKinds)
            {
                int[][] now = CedArray(l, k), was = CedArray(prev, k), first = CedArray(orig, k);
                if (now.Length != was.Length)
                    moved = true;
                if (now.Length != was.Length || now.Length != first.Length)
                    continue;
                for (int i = 0; i < now.Length; i++)
                {
                    if (CedSame(now[i], was[i]))
                        continue;
                    moved = true;
                    foreach (var m in maps)
                    {
                        var img = CedMapRow(k, first[i], m);
                        if (CedSame(img, first[i]))
                            continue;
                        for (int j = 0; j < now.Length; j++)
                            if (j != i && CedSame(first[j], img) && CedSame(now[j], was[j]))
                            {
                                now[j] = CedMapRow(k, now[i], m);
                                break;
                            }
                    }
                }
            }
            if (l.Spawns.Length != prev.Spawns.Length)
                moved = true;
            if (l.Spawns.Length == prev.Spawns.Length && l.Spawns.Length == orig.Spawns.Length)
                for (int i = 0; i < l.Spawns.Length; i++)
                {
                    if (l.Spawns[i].X == prev.Spawns[i].X && l.Spawns[i].Y == prev.Spawns[i].Y)
                        continue;
                    moved = true;
                    foreach (var m in maps)
                    {
                        var img = m.F(orig.Spawns[i].X, orig.Spawns[i].Y);
                        if (img[0] == orig.Spawns[i].X && img[1] == orig.Spawns[i].Y)
                            continue;
                        for (int j = 0; j < l.Spawns.Length; j++)
                            if (j != i && orig.Spawns[j].X == img[0] && orig.Spawns[j].Y == img[1] && l.Spawns[j].X == prev.Spawns[j].X && l.Spawns[j].Y == prev.Spawns[j].Y)
                            {
                                var q = m.F(l.Spawns[i].X, l.Spawns[i].Y);
                                l.Spawns[j] = l.Spawns[j].At(q[0], q[1]);
                                break;
                            }
                    }
                }
            if (moved || prev == orig)
                cedSymPrev = CellLayoutEdits.Clone(l);
        }
    }
}
