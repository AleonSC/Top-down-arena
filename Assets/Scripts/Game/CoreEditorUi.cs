using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's core plans (the ARENAS tab, CellEditorArenas.cs): your floor plans (NEW adds one) of the Grid run's 2 x 1 cell core (`CoreLayouts`), each the whole room
    /// (owner Dec 2: no mirroring). Drag walls, click pillars and crates in, drag to move, right click removes; since Dec 3 also the Cell
    /// Editor's other things (chests, pits, spike plates, slow fields, turrets, lasers: `CoreLayouts.Chest` ...) and COPY CODE;
    /// SAVE writes CoreLayoutEdits.txt (`CoreLayoutEdits`; in the Unity editor `LayoutFold` puts it in the code); TEST puts the plan down in your run.
    public partial class ArenaApp
    {
        enum CoreTool { Wall, Pillar, Crate, Heavy, Chest, Pit, Spikes, Slow, Turret, Laser, Shift, Floor, Enemy, Erase, Select }  // (Select: ArenaSelect.cs)

        /// The LASER tool's motions on the core (as the Cell Editor's `CedLaserMoves`, a sweep's reach in the core's units: 100 a square).
        static readonly int[][] CoreLaserMoves = { new[] { 0, 0 }, new[] { 1, 100 }, new[] { 1, 200 }, new[] { 1, -100 }, new[] { 1, -200 }, new[] { 2, 1 }, new[] { 2, -1 } };
        static readonly string[] CoreLaserMoveNames = { "STILL", "SWEEP +1", "SWEEP +2", "SWEEP -1", "SWEEP -2", "SPIN CW", "SPIN CCW" };

        int coreChestKind, coreLaserMove, corePhase;  // the CHEST tool's kind (CedChestKinds), the LASER's motion, SPIKES / LASER beat (A 0, B 1)
        int[] coreOrigPiece;
        /// The core's units per Cell Editor design px (a square is 100 here, 50 there): an ASLEEP radius set in design px.
        const int CoreWakeK = CoreLayouts.Sq / 50;  // the piece being dragged as it was when grabbed

        /// Tools that place a thing on a square's middle with a click (the rest are dragged out).
        static bool CoreClickTool(CoreTool t) => t == CoreTool.Pillar || t == CoreTool.Crate || t == CoreTool.Heavy
            || t == CoreTool.Chest || t == CoreTool.Turret || t == CoreTool.Enemy;

        /// A big flat piece (a wall, pit, spike plate or slow field): picked after the small things over it, grabbed only by its own tool.
        static bool CoreArea(int[] p) => p[0] == CoreLayouts.Wall || p[0] == CoreLayouts.Pit || p[0] == CoreLayouts.Shifter || p[0] == CoreLayouts.Floor
            || (p[0] == CoreLayouts.Trap && p.Length > 1 && (p[1] == (int)TrapKind.Spike || p[1] == (int)TrapKind.Slow));

        /// The tool that makes this area piece (so it grabs it instead of drawing a new one).
        static CoreTool CoreToolOf(int[] p) => p[0] == CoreLayouts.Wall ? CoreTool.Wall : p[0] == CoreLayouts.Pit ? CoreTool.Pit : p[0] == CoreLayouts.Shifter ? CoreTool.Shift : p[0] == CoreLayouts.Floor ? CoreTool.Floor
            : p[0] == CoreLayouts.Trap && p[1] == (int)TrapKind.Slow ? CoreTool.Slow : CoreTool.Spikes;
        const int CoreSnap = CoreLayouts.Sq, CoreMinWall = CoreLayouts.Sq;  // the core's grid: wall corners on its lines, a wall at least a square thick

        int coreIndex;
        CoreTool coreTool = CoreTool.Wall;
        readonly int[][][] coreWork = new int[CoreLayouts.Most][][];  // (by plan index; NEW adds at the end, DELETE shifts the rest up)
        readonly List<int[][]> coreUndo = new List<int[][]>();
        bool coreDragging, coreTested;
        bool coreThin;  // the WALL tool draws thin (half-square) walls on the half-square grid, like the Cell Editor's THIN 25 (owner Dec 3)
        Vector2 coreFrom, coreTo, coreGrab;
        int coreMoveIdx = -1;
        string coreNote = "";
        int coreShiftSel = -1;   // the shifting wall (or moving floor) the SHIFT WALL (FLOOR) tool's motion panel edits (its index in the plan's pieces)
        FloorKind coreFloorKind;  // the FLOOR tool's kind for the next floor drawn

        /// A tool that draws a piece with a motion panel: SHIFT WALL, FLOOR.
        bool CoreMotionTool => coreTool == CoreTool.Shift || coreTool == CoreTool.Floor;

        /// The piece kind the current motion tool makes.
        int CoreMotionKind => coreTool == CoreTool.Floor ? CoreLayouts.Floor : CoreLayouts.Shifter;

        /// Where a moving piece's shifting wall row starts (a floor's after its floor kind).
        static int CoreMotionAt(int[] p) => p[0] == CoreLayouts.Floor ? 1 + FloorRows.At : 1;

        /// A shifting wall's or moving floor's motion (a `CellLayout.Shifters` row).
        static int[] CoreMotionRow(int[] p) => p[0] == CoreLayouts.Floor ? FloorRows.Motion(CoreLayouts.FloorRow(p)) : CoreLayouts.ShifterRow(p);

        /// The piece with this motion (a floor keeps its kind).
        static int[] CoreWithMotion(int[] p, int[] motion)
        {
            int at = CoreMotionAt(p);
            var q = new int[at + motion.Length];
            Array.Copy(p, q, at);
            Array.Copy(motion, 0, q, at, motion.Length);
            return q;
        }
        bool coreShiftHandle;    // its slide's end handle being dragged

        static string CoreEditPath => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", CoreLayoutEdits.FileName))
            : Path.Combine(Application.persistentDataPath, CoreLayoutEdits.FileName);

        void LoadCoreLayoutEdits()
        {
            try { CoreLayoutEdits.Load(CoreEditPath); }
            catch (Exception e) { Debug.Log("Couldn't read " + CoreEditPath + ": " + e.Message); }
        }

        /// The canvas and tools below work on the BOSS ARENAS tab's arena while it draws (BossArenaEditorUi.cs), else on the core plan.
        bool coreOnArena;
        /// A crate's size on the canvas: the core's, or a boss arena's (its squares are 50 px, not 72: crates look bigger in its units).
        static float coreSpotK = 1f;

        int[][] CorePieces() => coreOnArena ? ArenaWork().Pieces : coreWork[coreIndex] ?? (coreWork[coreIndex] = CoreLayoutEdits.CopyOf(CoreLayouts.All[coreIndex].Pieces));

        void CoreSetPieces(int[][] pieces)
        {
            if (coreOnArena)
                ArenaWork().Pieces = pieces;
            else
                coreWork[coreIndex] = pieces;
        }

        /// UNDO on the core plan (ARENAS tab: CellEditorArenas.cs keeps REDO).
        void CoreUndoStep()
        {
            coreWork[coreIndex] = coreUndo[coreUndo.Count - 1];
            coreUndo.RemoveAt(coreUndo.Count - 1);
        }

        /// An undo step for the core plan (whatever the canvas draws): REDO forgets what was undone.
        void CoreMark()
        {
            coreUndo.Add(CoreLayoutEdits.CopyOf(CorePiecesOfCore()));
            if (coreUndo.Count > 60)
                coreUndo.RemoveAt(0);
            coreRedo.Clear();
        }

        bool CoreDirty(int i) => i < CoreLayouts.All.Length && coreWork[i] != null && CoreLayoutEdits.Line("", coreWork[i]) != CoreLayoutEdits.Line("", CoreLayouts.All[i].Pieces);

        void CorePush()
        {
            if (coreOnArena)
            {
                ArenaPush();
                return;
            }
            CoreMark();
        }

        void CoreApplyAll()
        {
            for (int i = 0; i < CoreLayouts.All.Length; i++)
                if (CoreDirty(i))
                {
                    CoreLayoutEdits.Set(i, coreWork[i]);
                    coreTested = true;
                }
        }

        void CoreSave()
        {
            for (int i = 0; i < CoreLayouts.All.Length; i++)
                if (CoreDirty(i))
                {
                    var problems = CoreLayoutEdits.Problems(CoreLayouts.All[i], coreWork[i]);
                    if (problems.Count > 0)
                    {
                        coreNote = "Not saved: " + CoreLayouts.All[i].Name + ": " + problems[0] + ". Fix it first.";
                        return;
                    }
                }
            CoreApplyAll();
            try
            {
                CoreLayoutEdits.Save(CoreEditPath);
                coreNote = "Saved to " + (FoldIntoCode(LayoutFold.CoreCode, CoreEditPath, LayoutFold.Cores, CoreLayoutEdits.Folded) ?? CoreLayoutEdits.FileName) + ".";
                coreTested = false;
            }
            catch (Exception e)
            {
                coreNote = "Couldn't write the file: " + e.Message;
            }
        }

        /// The area of the core a plan is edited in: the whole room (core frame; owner Dec 2, no mirroring).
        static Rect CoreEditArea(CoreLayout l) => new Rect(0f, 0f, CoreLayouts.W, CoreLayouts.H);

        static float[] CoreBox(int[] p)
        {
            if (p[0] == CoreLayouts.Crate || p[0] == CoreLayouts.Heavy)
            {
                float r = (p[0] == CoreLayouts.Heavy ? 23f : 18f) * coreSpotK;
                return new[] { p[1] - r, p[2] - r, r * 2f, r * 2f };
            }
            var b = CoreLayouts.BoxOf(p);
            return new float[] { b[0], b[1], b[2] - b[0], b[3] - b[1] };
        }

        /// The piece under a core-frame point (the small things, then the newest wall, pit or plate), or -1.
        static int CorePieceAt(int[][] pieces, float x, float y, int hidden = 0)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = pieces.Length - 1; i >= 0; i--)
                {
                    if (CoreArea(pieces[i]) == (pass == 0) || (hidden & (1 << (int)CoreLayerOf(pieces[i]))) != 0)  // (a hidden layer's pieces aren't there to click)
                        continue;
                    if (pieces[i][0] == CoreLayouts.Trap && pieces[i][1] == (int)TrapKind.Laser && !CoreNearLaser(pieces[i], x, y))
                        continue;
                    var b = CoreBox(pieces[i]);
                    if (x >= b[0] - 3 && x <= b[0] + b[2] + 3 && y >= b[1] - 3 && y <= b[1] + b[3] + 3)
                        return i;
                }
            return -1;
        }

        /// Is (x, y) on this laser (within 30 of its beam)?
        static bool CoreNearLaser(int[] p, float x, float y)
        {
            float ax = p[2], ay = p[3], dx = p[4] - ax, dy = p[5] - ay, len2 = dx * dx + dy * dy;
            float t = len2 > 0.01f ? Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / len2) : 0f;
            float ex = ax + dx * t - x, ey = ay + dy * t - y;
            return ex * ex + ey * ey < 30f * 30f;
        }

        /// The piece moved by (dx, dy) from how it was when grabbed (a set trap's place is after its trap kind; a laser moves both ends).
        static void CoreMovePiece(int[] p, int[] orig, int dx, int dy, Rect area)
        {
            int at = p[0] == CoreLayouts.Trap || p[0] == CoreLayouts.Floor ? 2 : 1;
            p[at] = orig[at] + dx;
            p[at + 1] = orig[at + 1] + dy;
            if (p[0] == CoreLayouts.Trap && p[1] == (int)TrapKind.Laser)
            {
                p[4] = orig[4] + dx;
                p[5] = orig[5] + dy;
            }
            else if (CoreArea(p))  // (a box stays inside the core)
            {
                p[at] = (int)Mathf.Clamp(p[at], area.x, area.xMax - p[at + 2]);
                p[at + 1] = (int)Mathf.Clamp(p[at + 1], area.y, area.yMax - p[at + 3]);
            }
        }

        /// A box dragged from a to b on the `snap` grid, at least one step each way: x, y, w, h.
        static int[] CoreBoxDrag(Vector2 a, Vector2 b, Rect area, int min)
        {
            int w = Mathf.Max(min, (int)Mathf.Abs(a.x - b.x)), h = Mathf.Max(min, (int)Mathf.Abs(a.y - b.y));
            int x = (int)Mathf.Min(Mathf.Min(a.x, b.x), area.xMax - w), y = (int)Mathf.Min(Mathf.Min(a.y, b.y), area.yMax - h);
            return new[] { x, y, w, h };
        }

        /// What the drag from coreFrom to coreTo makes with the current tool (null: nothing, a laser with no length).
        int[] CoreDragged(Rect area)
        {
            switch (coreTool)
            {
                case CoreTool.Wall:
                    return CoreWallOf(coreFrom, coreTo, area, coreThin);
                case CoreTool.Floor:
                {
                    var b = CoreBoxDrag(coreFrom, coreTo, area, CoreSnap / 2);  // (a moving floor: a still box over a pit until its motion is set)
                    var row = FloorRows.Row(b[0], b[1], b[2], b[3], coreFloorKind);
                    var piece = new int[row.Length + 1];
                    piece[0] = CoreLayouts.Floor;
                    Array.Copy(row, 0, piece, 1, row.Length);
                    return piece;
                }
                case CoreTool.Shift:
                {
                    var w = CoreWallOf(coreFrom, coreTo, area, true);  // (a shifting wall: a still box until its motion is set)
                    var row = ShiftingWalls.Row(w[1], w[2], w[3], w[4]);
                    var piece = new int[row.Length + 1];
                    piece[0] = CoreLayouts.Shifter;
                    Array.Copy(row, 0, piece, 1, row.Length);
                    return piece;
                }
                case CoreTool.Pit:
                {
                    var b = CoreBoxDrag(coreFrom, coreTo, area, CoreSnap / 2);
                    return new[] { CoreLayouts.Pit, b[0], b[1], b[2], b[3] };
                }
                case CoreTool.Spikes:
                case CoreTool.Slow:
                {
                    var b = CoreBoxDrag(coreFrom, coreTo, area, CoreSnap / 2);
                    bool spike = coreTool == CoreTool.Spikes;
                    return new[] { CoreLayouts.Trap, (int)(spike ? TrapKind.Spike : TrapKind.Slow), b[0], b[1], b[2], b[3], spike ? corePhase : 0 };
                }
                case CoreTool.Laser:
                {
                    if ((coreTo - coreFrom).magnitude < 1f)
                        return null;
                    var mv = CoreLaserMoves[coreLaserMove];
                    return new[] { CoreLayouts.Trap, (int)TrapKind.Laser, (int)coreFrom.x, (int)coreFrom.y, (int)coreTo.x, (int)coreTo.y, corePhase, mv[0], mv[1] };
                }
            }
            return null;
        }

        /// The piece a click puts down with the current tool, at a square's middle (sx, sy).
        int[] CoreClicked(int sx, int sy)
        {
            switch (coreTool)
            {
                case CoreTool.Pillar: return new[] { CoreLayouts.Pillar, sx, sy, CoreSnap / 2 };
                case CoreTool.Crate: return new[] { CoreLayouts.Crate, sx, sy };
                case CoreTool.Heavy: return new[] { CoreLayouts.Heavy, sx, sy };
                case CoreTool.Chest: return new[] { CoreLayouts.Chest, sx, sy, (int)CedChestKinds[coreChestKind] + 1 };
                case CoreTool.Turret: return new[] { CoreLayouts.Trap, (int)TrapKind.Turret, sx, sy, 0, 0, 0 };
                case CoreTool.Enemy: return CoreLayouts.EnemyPiece(CedSpawnOf(sx, sy).WithWake(cedEnemyWake * CoreWakeK));  // (the Cell Editor's ENEMY settings)
            }
            return null;
        }

        /// A wall dragged from a to b: at least a square thick, or half a square with THIN.
        static int[] CoreWallOf(Vector2 a, Vector2 b, Rect area, bool thin = false)
        {
            int min = thin ? CoreMinWall / 2 : CoreMinWall;
            int w = Mathf.Max(min, (int)Mathf.Abs(a.x - b.x)), h = Mathf.Max(min, (int)Mathf.Abs(a.y - b.y));
            int x = (int)Mathf.Min(Mathf.Min(a.x, b.x), area.xMax - w), y = (int)Mathf.Min(Mathf.Min(a.y, b.y), area.yMax - h);
            return new[] { 0, x, y, w, h };
        }

        /// NEW CORE PLAN: a blank plan of yours at the end, opened.
        void CoreNewPlan()
        {
            int i = CoreLayoutEdits.AddNew("Core");
            if (i < 0)
            {
                coreNote = "That's the most plans (" + CoreLayouts.Most + "): DELETE one first.";
                return;
            }
            coreWork[i] = null;
            CorePickPlan(i);
            arKind = 1;
            coreTested = true;  // (SAVE keeps it)
            coreNote = CoreLayouts.All[i].Name + ": a blank core plan. Draw it, then SAVE.";
        }

        /// DELETE PLAN: a new plan of yours goes (a plan in the code goes only from the code).
        void CoreDeletePlan()
        {
            if (CoreLayouts.All.Length == 0 || !CoreLayoutEdits.IsNew(coreIndex))
                return;
            string gone = CoreLayouts.All[coreIndex].Name;
            for (int i = coreIndex; i < coreWork.Length - 1; i++)
                coreWork[i] = coreWork[i + 1];
            coreWork[coreWork.Length - 1] = null;
            CoreLayouts.Remove(coreIndex);
            CorePickPlan(Mathf.Max(0, coreIndex - 1));
            coreTested = true;  // (SAVE writes the file without it)
            coreNote = gone + " is gone.";
        }

        /// Opens plan i in the canvas (its page shown).
        void CorePickPlan(int i)
        {
            coreIndex = Mathf.Clamp(i, 0, Math.Max(0, CoreLayouts.All.Length - 1));
            coreUndo.Clear();
            coreDragging = false;
            coreMoveIdx = -1;
            coreEnemySel = -1;
            coreShiftSel = -1;
        }

        bool CoreShiftPicked()
        {
            var pieces = CorePieces();
            return CoreMotionTool && coreShiftSel >= 0 && coreShiftSel < pieces.Length && pieces[coreShiftSel][0] == CoreMotionKind;
        }

        /// The selected shifting wall's motion panel, under the plan in two columns (ShiftWallPanel.cs): its rows written back to the piece.
        /// The GRID CORE and BOSS ARENAS tabs (`coreOnArena`).
        void DrawCoreShiftPanel(Rect area)
        {
            var pieces = CorePieces();
            var p = pieces[coreShiftSel];
            bool floor = p[0] == CoreLayouts.Floor;
            int nth = 1;
            for (int i = 0; i < coreShiftSel; i++)
                if (pieces[i][0] == p[0])
                    nth++;
            string what = floor ? "Moving floor " : "Shifting wall ";
            DkHeading(area.x, area.y, area.width, what + nth);
            if (floor)
            {
                var kind = FloorRows.KindOf(CoreLayouts.FloorRow(p));  // (the next kind: PLATFORM, RETRACTING, CRUMBLING)
                if (DkToolKey(new Rect(area.xMax - 110f, area.y, 110f, 20f), CedFloorKindNames[(int)kind], false, 9, false, CoreFloorInk(kind)))
                {
                    CorePush();
                    p[1 + FloorRows.Kind] = ((int)kind + 1) % 3;
                }
            }
            int half = (ShiftPanelRows + 1) / 2;
            float colW = (area.width - 16f) / 2f;
            Func<int, Rect> Row = i => new Rect(area.x + (i < half ? 0f : colW + 16f), area.y + 24f + (i % half) * 24f, colW, 20f);
            string sep = floor ? ":f" : ":";
            string id = (coreOnArena ? "arena" + arenaIndex : "core" + coreIndex) + sep + coreShiftSel;  // (the BOSS ARENAS tab's arena, or the core plan)
            var row = DrawShiftPanel(Row, 0, CoreMotionRow(p), id, CorePush, CoreLayouts.W, CoreLayouts.W);
            CorePieces()[coreShiftSel] = CoreWithMotion(p, row);
        }

        /// A floor kind's key colour (as the Cell Editor's).
        static Color CoreFloorInk(FloorKind k)
        {
            if (k == FloorKind.Crumbling)
                return CrtStyle.Warn;
            return k == FloorKind.Retracting ? CrtStyle.Danger : CrtStyle.Gold;
        }

        /// The chosen tool's own settings, under the tool keys.
        void DrawCoreToolOptions(ref DkStack tc)
        {
            switch (coreTool)
            {
                case CoreTool.Wall:
                    coreThin = CedPairRow(tc.Next(24f), "WALL", "THICK " + CoreLayouts.Sq, "THIN " + CoreLayouts.Sq / 2, coreThin ? 1 : 0, CrtStyle.Gold) == 1;
                    break;
                case CoreTool.Chest:
                {
                    var k = CedChestKinds[coreChestKind];
                    int st = CedStepRow(tc.Next(22f), "KIND", CedChestName((int)k + 1), ChestInkOf(k).ToColor());
                    if (st != 0)
                        coreChestKind = (coreChestKind + st + CedChestKinds.Length) % CedChestKinds.Length;
                    break;
                }
                case CoreTool.Spikes:
                    corePhase = CedPairRow(tc.Next(24f), "BEAT", "A", "B", corePhase, CrtStyle.TrapRed);
                    break;
                case CoreTool.Floor:
                {
                    int st = CedStepRow(tc.Next(22f), "KIND", CedFloorKindNames[(int)coreFloorKind], CoreFloorInk(coreFloorKind));
                    if (st != 0)
                        coreFloorKind = (FloorKind)(((int)coreFloorKind + st + 3) % 3);
                    Ui.Label(tc.Next(30f), CoreShiftPicked() ? "Its motion panel is under the plan; its kind key is by its name." : "Drag out a floor over a pit; click one to give it SLIDE, SPIN or MORPH.", 9, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
                    break;
                }
                case CoreTool.Enemy:  // (shares the Cell Editor's ENEMY settings; a click on a placed one with ENEMY picks its settings up)
                {
                    int n = CedEnemyKinds;
                    var shown = CedSpawnOf(0, 0);
                    cedEnemy = ((cedEnemy + CedStepRow(tc.Next(22f), "KIND", CedSpawnKind(shown), CedSpawnColor(shown))) % n + n) % n;
                    cedEnemyCount = Mathf.Clamp(cedEnemyCount + CedStepRow(tc.Next(22f), "COUNT", "x" + cedEnemyCount, CrtStyle.Ink), 1, 8);
                    int dw = CedStepRow(tc.Next(22f), "ASLEEP", CedWakeName(cedEnemyWake), cedEnemyWake > 0 ? CrtStyle.Gold : CrtStyle.Ink);
                    cedEnemyWake = Mathf.Clamp(cedEnemyWake + CedWakeStep * dw, 0, CedWakeMax);
                    cedNothing = CedNothingRow(tc.Next(22f), cedNothing);
                    if (dw != 0 || coreEnemySel >= 0)
                        CoreApplyEnemy();
                    Ui.Label(tc.Next(30f), cedEnemyWake > 0 ? "They sleep until a player enters the ring or one is hit." : "Asleep until the core is seen: they wake at once.", 9, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
                    break;
                }
                case CoreTool.Shift:
                    Ui.Label(tc.Next(30f), CoreShiftPicked() ? "Its motion panel is under the plan: SLIDE, SPIN, MORPH and the beat." : "Drag out a shifting wall; click one to give it SLIDE, SPIN or MORPH (its panel shows under the plan).", 9, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
                    break;
                case CoreTool.Laser:
                {
                    corePhase = CedPairRow(tc.Next(24f), "BEAT", "A", "B", corePhase, CrtStyle.TrapRed);
                    int st = CedStepRow(tc.Next(22f), "MOVE", CoreLaserMoveNames[coreLaserMove], CrtStyle.TrapRed);
                    if (st != 0)
                        coreLaserMove = (coreLaserMove + st + CoreLaserMoves.Length) % CoreLaserMoves.Length;
                    break;
                }
                default:
                {
                    string hint = coreTool == CoreTool.Select ? (corePick.Count > 0 ? corePick.Count + " picked: drag to move, arrows nudge, Ctrl+C / X / D, Delete." : "Click a piece or drag a box (Shift adds). Ctrl+A picks all, Ctrl+V pastes.")
                        : coreTool == CoreTool.Turret ? "goes into the nearest wall"
                        : coreTool == CoreTool.Pit ? "a void: enemies shoved in die"
                        : coreTool == CoreTool.Slow ? "slows whoever stands in it" : "";
                    if (hint.Length > 0)
                        Ui.Label(tc.Next(coreTool == CoreTool.Select ? 30f : 18f), hint, 9, CrtStyle.Muted, coreTool == CoreTool.Select ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, false, true);
                    break;
                }
            }
        }

        int coreEnemySel = -1;
        Rect coreDrawArea;  // the canvas's frame (an enemy's ring stays inside it)  // the enemy piece last clicked with ENEMY (its rows edit it), or -1

        /// The ENEMY rows' settings onto the enemy piece last clicked (KIND, COUNT, ASLEEP), its spot kept.
        void CoreApplyEnemy()
        {
            var pieces = CorePieces();
            if (coreEnemySel < 0 || coreEnemySel >= pieces.Length || !CoreLayouts.EnemyOf(pieces[coreEnemySel], out var s))
            {
                coreEnemySel = -1;
                return;
            }
            var np = CoreLayouts.EnemyPiece(CedSpawnOf(s.X, s.Y).WithWake(cedEnemyWake * CoreWakeK));
            if (string.Join(",", np) == string.Join(",", pieces[coreEnemySel]))
                return;
            CorePush();
            var l = (int[][])pieces.Clone();
            l[coreEnemySel] = np;
            CoreSetPieces(l);
        }

        /// "12 walls · 4 crates · 3 traps ...": what the plan holds.
        static string CoreCounts(int[][] pieces)
        {
            int[] n = new int[13];
            foreach (var p in pieces)
                if (p[0] >= 0 && p[0] < n.Length)
                    n[p[0]]++;
            var parts = new List<string>();
            Action<int, string> add = (c, w) => { if (c > 0) parts.Add(c + " " + w); };
            add(n[CoreLayouts.Wall], "walls"); add(n[CoreLayouts.Pillar], "pillars"); add(n[CoreLayouts.Crate] + n[CoreLayouts.Heavy], "crates");
            add(n[CoreLayouts.Trap], "traps"); add(n[CoreLayouts.Pit] + n[CoreLayouts.RoundPit], "pits");
            add(n[CoreLayouts.Chest], "chests"); add(n[CoreLayouts.Shifter], "shifting walls"); add(n[CoreLayouts.Floor], "moving floors"); add(n[CoreLayouts.Enemy], "enemy spots");
            return parts.Count == 0 ? "empty" : string.Join(" · ", parts.ToArray());
        }

        /// The core's grid lines: faint, the line between its two cells a little brighter (at, vertical).
        static float CoreGridAlpha(int at, bool vertical) => at == (vertical ? CoreLayouts.W / 2 : CoreLayouts.H / 2) ? 0.16f : 0.05f;

        /// The plan's canvas: `area` (frame units) drawn into cv at k px a unit, a grid line a square (`gridAlpha`), `under` drawn under
        /// the pieces (keep-clear marks), then the pieces; the mouse places, drags and removes with the current tool.
        void DrawCoreCanvas(Rect cv, float k, Rect area, int[][] pieces, Func<int, bool, float> gridAlpha,
            Action<Func<float, float, float, float, Rect>, Func<float, float, float, Rect>> under)
        {
            // The view: the wheel zooms about the mouse, the middle button (or Space and a drag) pans, Home shows it all. Zoomed, the
            // canvas is its own clipped group (ArenaSelect.cs), and a boss arena's side handles wait (BossArenaEditorUi.cs).
            coreCanvasOn = cv;
            coreCanvasK = k;
            float zoom = CedInPlace || arenaDragSide >= 0 ? 1f : Mathf.Clamp(coreZoom, 1f, CedZoomMax);
            {
                var ev = Event.current;
                if (!CedInPlace && arenaDragSide < 0 && ev.type == EventType.ScrollWheel && cv.Contains(ev.mousePosition) && cedPop == CedPop.None)
                {
                    float nz = Mathf.Clamp(zoom * (ev.delta.y < 0f ? 1.25f : 0.8f), 1f, CedZoomMax);
                    if (nz < 1.02f) nz = 1f;
                    var spot = corePan + (ev.mousePosition - cv.position) / (k * zoom);  // (the spot under the mouse stays under it)
                    corePan = spot - (ev.mousePosition - cv.position) / (k * nz);
                    coreZoom = zoom = nz;
                    ev.Use();
                }
            }
            corePan = zoom <= 1f ? Vector2.zero : new Vector2(Mathf.Clamp(corePan.x, 0f, area.width - area.width / zoom), Mathf.Clamp(corePan.y, 0f, area.height - area.height / zoom));
            var pan = zoom <= 1f ? Vector2.zero : corePan;
            bool grouped = zoom > 1f;
            if (grouped)
            {
                GUI.BeginGroup(cv);
                cv = new Rect(0f, 0f, cv.width, cv.height);
            }
            k *= zoom;
            Func<float, float, float, float, Rect> At = (x, y, w, h) => new Rect(cv.x + (x - area.x - pan.x) * k, cv.y + (y - area.y - pan.y) * k, w * k, h * k);
            coreDrawArea = area;
            Ui.Fill(cv, CrtStyle.PanelShade.WithAlpha(1f));
            for (int g = (int)area.x + CoreLayouts.Sq; g < area.xMax; g += CoreLayouts.Sq)
                Ui.Fill(At(g, area.y, 1f / k, area.height), CrtStyle.Ink.WithAlpha(gridAlpha(g, true)));
            for (int g = (int)area.y + CoreLayouts.Sq; g < area.yMax; g += CoreLayouts.Sq)
                Ui.Fill(At(area.x, g, area.width, 1f / k), CrtStyle.Ink.WithAlpha(gridAlpha(g, false)));
            Func<float, float, float, Rect> Spot = (x, y, r) => new Rect(cv.x + (x - area.x - pan.x) * k - r, cv.y + (y - area.y - pan.y) * k - r, r * 2f, r * 2f);
            under?.Invoke(At, Spot);

            foreach (var p in pieces)  // (pits under everything, then plates, then the rest; a hidden layer's aren't drawn: VIEW)
                if ((p[0] == CoreLayouts.Pit || p[0] == CoreLayouts.RoundPit) && CoreShown(p))
                    CoreDrawPiece(At, Spot, p, 1f);
            foreach (var p in pieces)
                if (p[0] == CoreLayouts.Trap && CoreArea(p) && CoreShown(p))
                    CoreDrawPiece(At, Spot, p, 1f);
            foreach (var p in pieces)
                if (p[0] != CoreLayouts.Pit && p[0] != CoreLayouts.RoundPit && !(p[0] == CoreLayouts.Trap && CoreArea(p)) && CoreShown(p))
                    CoreDrawPiece(At, Spot, p, 1f);

            var e = Event.current;
            var m = e.mousePosition;
            bool mouseUp = e.type == EventType.MouseUp;
            float lx = area.x + pan.x + (m.x - cv.x) / k, ly = area.y + pan.y + (m.y - cv.y) / k;
            bool over = cv.Contains(m) && area.Contains(new Vector2(lx, ly));
            if (over)
                coreMouse = new Vector2(lx, ly);
            if (coreTool != CoreTool.Select && !coreGroupMove && corePick.Count > 0)
                CoreClearPick();  // (the pick is SELECT's)
            CoreDrawPick(At, pieces, lx, ly, over, e.shift);
            CrtKit.Frame(cv, 2f, CrtStyle.Ink.WithAlpha(0.8f));
            bool middle = CoreClickTool(coreTool);  // (crates, pillars and the other spot things sit on a square's middle; walls' corners on lines)
            int snap = coreTool == CoreTool.Wall && !coreThin ? CoreSnap : CoreSnap / 2;  // (and SHIFT WALL's boxes)  // (THIN walls, pits, plates and lasers: the half-square grid)
            float sx = middle ? Mathf.Floor(lx / CoreSnap) * CoreSnap + CoreSnap / 2 : Mathf.Round(lx / snap) * snap;
            float sy = middle ? Mathf.Floor(ly / CoreSnap) * CoreSnap + CoreSnap / 2 : Mathf.Round(ly / snap) * snap;
            sx = Mathf.Clamp(sx, area.x, area.xMax); sy = Mathf.Clamp(sy, area.y, area.yMax);

            bool shiftSel = coreShiftSel >= 0 && coreShiftSel < pieces.Length && (pieces[coreShiftSel][0] == CoreLayouts.Shifter || pieces[coreShiftSel][0] == CoreLayouts.Floor);
            if (!shiftSel)
                coreShiftSel = -1;
            if (e.type == EventType.MouseDown && over && grouped && (e.button == 2 || (e.button == 0 && Input.GetKey(KeyCode.Space))))
            {
                corePanning = true;  // the view follows the mouse
                corePanGrab = m;
                corePanFrom = corePan;
                e.Use();
            }
            else if (corePanning && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                corePan = corePanFrom - (m - corePanGrab) / k;
                if (e.type == EventType.MouseUp)
                    corePanning = false;
                e.Use();
            }
            else if ((coreTool == CoreTool.Select || coreBoxing || coreGroupMove) && CoreSelMouse(pieces, lx, ly, over, area))
                e.Use();
            else if (e.type == EventType.MouseDown && over && GUI.enabled && e.button == 0 && shiftSel && CoreShiftPicked() && pieces[coreShiftSel][CoreMotionAt(pieces[coreShiftSel]) + ShiftingWalls.SlideDir] != 0
                && new Vector2(ShiftHandle(CoreMotionRow(pieces[coreShiftSel])).X - lx, ShiftHandle(CoreMotionRow(pieces[coreShiftSel])).Y - ly).magnitude < 40f)
            {
                CoreGrab(pieces);  // the selected shifting wall's slide handle: dragging it sets the track's reach
                coreShiftHandle = true;
                e.Use();
            }
            else if (coreShiftHandle && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                if (shiftSel)
                    pieces[coreShiftSel][CoreMotionAt(pieces[coreShiftSel]) + ShiftingWalls.SlideDist] = ShiftDragDist(CoreMotionRow(pieces[coreShiftSel]), lx, ly, CoreSnap / 2, CoreLayouts.W);
                if (e.type == EventType.MouseUp)
                    coreShiftHandle = false;
                e.Use();
            }
            else if (e.type == EventType.MouseDown && over && GUI.enabled)
            {
                int hit = CorePieceAt(pieces, lx, ly, coreHidden);
                if (e.button == 1 || (e.button == 0 && coreTool == CoreTool.Erase))
                {
                    if (hit >= 0)
                    {
                        CorePush();
                        CoreClearPick();  // (the pieces after it move up one)
                        coreEnemySel = -1;
                        var l = new List<int[]>(pieces);
                        l.RemoveAt(hit);
                        CoreSetPieces(l.ToArray());
                    }
                }
                else if (e.button == 0)
                {
                    if (hit >= 0 && (!CoreArea(pieces[hit]) || (CoreToolOf(pieces[hit]) == coreTool && !e.shift)))
                    {
                        CoreGrab(pieces);  // grab it (a wall, pit or plate with its own tool; Shift draws a new one over it)
                        coreMoveIdx = hit;
                        if (pieces[hit][0] == CoreLayouts.Shifter || pieces[hit][0] == CoreLayouts.Floor)
                            coreShiftSel = hit;  // (the SHIFT WALL or FLOOR tool's panel edits it)
                        coreEnemySel = -1;
                        if (coreTool == CoreTool.Enemy && CoreLayouts.EnemyOf(pieces[hit], out var es))
                        {
                            coreEnemySel = hit;  // (the ENEMY tool's rows show and edit it)
                            cedEnemy = CedEnemyIndexOf(es);
                            cedEnemyCount = es.Count;
                            cedEnemyWake = es.Wake / CoreWakeK;
                            cedNothing = es.Nothing;
                        }
                        coreGrab = new Vector2(sx, sy);
                        coreOrigPiece = (int[])pieces[hit].Clone();
                    }
                    else if (coreTool == CoreTool.Select || coreTool == CoreTool.Erase)
                    {
                    }
                    else if (!CoreClickTool(coreTool))
                    {
                        coreDragging = true;
                        coreFrom = coreTo = new Vector2(sx, sy);
                    }
                    else
                    {
                        CorePush();
                        coreEnemySel = -1;
                        var l = new List<int[]>(pieces) { CoreClicked((int)sx, (int)sy) };
                        CoreSetPieces(l.ToArray());
                    }
                }
                e.Use();
            }
            else if (coreMoveIdx >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                CoreMovePiece(pieces[coreMoveIdx], coreOrigPiece, (int)(sx - coreGrab.x), (int)(sy - coreGrab.y), area);
                if (e.type == EventType.MouseUp)
                    coreMoveIdx = -1;
                e.Use();
            }
            else if (coreDragging && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                coreTo = new Vector2(sx, sy);
                if (e.type == EventType.MouseUp)
                {
                    coreDragging = false;
                    var np = CoreDragged(area);
                    if (np != null)
                    {
                        CorePush();
                        var l = new List<int[]>(pieces) { np };
                        CoreSetPieces(l.ToArray());
                        if (np[0] == CoreLayouts.Shifter || np[0] == CoreLayouts.Floor)
                            coreShiftSel = l.Count - 1;
                    }
                }
                e.Use();
            }

            if (mouseUp)
                CoreCommitGrab();  // (a grab that changed something is an UNDO step now)

            if (coreDragging)
            {
                var w = CoreDragged(area);
                if (w != null)
                {
                    var b = CoreBox(w);
                    var r = At(b[0], b[1], b[2], b[3]);
                    if (coreTool == CoreTool.Wall)
                    {
                        Ui.Fill(r, CrtStyle.Gold.WithAlpha(0.35f));
                        CrtKit.Frame(r, 1f, CrtStyle.Gold);
                    }
                    else
                        CoreDrawPiece(At, Spot, w, 0.7f);
                    string size = w[0] == CoreLayouts.Trap && w[1] == (int)TrapKind.Laser ? (int)(coreTo - coreFrom).magnitude + " long"
                        : (int)b[2] + " x " + (int)b[3];
                    Ui.Label(new Rect(r.x, r.y - 16f, 120f, 14f), size, 10, CrtStyle.Gold, TextAnchor.LowerLeft, true);
                }
            }
            else if (over && CoreClickTool(coreTool))
            {
                float rad = (coreTool == CoreTool.Pillar ? 32f : coreTool == CoreTool.Heavy ? 23f : 18f) * coreSpotK;
                Ui.Fill(At(sx - rad, sy - rad, rad * 2f, rad * 2f), CrtStyle.Gold.WithAlpha(0.3f));
            }
            if (over)
                Ui.Label(new Rect(cv.x + 6f, cv.yMax - 20f, 140f, 16f), sx + ", " + sy, 10, CrtStyle.Muted);
            if (grouped)
            {
                var zr = new Rect(cv.xMax - 216f, cv.yMax - 20f, 210f, 16f);
                Ui.Fill(zr, CrtStyle.PanelShade.WithAlpha(0.8f));
                Ui.Label(zr, "x" + zoom.ToString("0.0") + "  ·  middle-drag pans  ·  HOME: all", 9, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
                GUI.EndGroup();
            }
        }

        void CoreDrawPiece(Func<float, float, float, float, Rect> at, Func<float, float, float, Rect> spot, int[] p, float strength)
        {
            switch (p[0])
            {
                case CoreLayouts.Shifter:
                {
                    var o = at(0f, 0f, 0f, 0f);
                    float k = at(0f, 0f, 1000f, 1000f).width / 1000f;
                    DrawShiftOnCanvas((x, y) => new Vector2(o.x + x * k, o.y + y * k), CoreLayouts.ShifterRow(p), coreTool == CoreTool.Shift && coreShiftSel >= 0 && coreShiftSel < CorePieces().Length && CorePieces()[coreShiftSel] == p, strength);
                    return;
                }
                case CoreLayouts.Floor:
                {
                    if (p.Length < 6)
                        return;
                    var o = at(0f, 0f, 0f, 0f);
                    float k = at(0f, 0f, 1000f, 1000f).width / 1000f;
                    var row = CoreLayouts.FloorRow(p);
                    DrawShiftOnCanvas((x, y) => new Vector2(o.x + x * k, o.y + y * k), FloorRows.Motion(row), coreTool == CoreTool.Floor && coreShiftSel >= 0 && coreShiftSel < CorePieces().Length && CorePieces()[coreShiftSel] == p, strength, FloorRows.KindOf(row));
                    return;
                }
                case CoreLayouts.Chest:
                    if (p.Length > 3)  // (a box in its kind's colour, a lid line, its kind under it; twice the Cell Editor's size: the core's squares are 100)
                    {
                        var kind = (ChestKind)(p[3] - 1);
                        var c = ChestInkOf(kind).ToColor();
                        var cr = at(p[1] - 36, p[2] - 26, 72, 52);
                        Ui.Fill(cr, c.WithAlpha(0.3f * strength));
                        CrtKit.Frame(cr, 1.5f, c.WithAlpha(strength));
                        Ui.Fill(new Rect(cr.x, cr.y + cr.height * 0.38f, cr.width, 2f), c.WithAlpha(strength));
                        Ui.Label(new Rect(cr.center.x - 50f, cr.yMax, 100f, 12f), CedChestName(p[3]), 8, c.WithAlpha(strength), TextAnchor.UpperCenter, true);
                    }
                    return;
                case CoreLayouts.Enemy:
                    if (CoreLayouts.EnemyOf(p, out var es))  // (as the Cell Editor draws a spot, in design px: the core's squares are twice theirs)
                        CedDrawSpawn((sx, sy, sr) => at((sx - sr) * CoreWakeK, (sy - sr) * CoreWakeK, sr * 2f * CoreWakeK, sr * 2f * CoreWakeK), es.At(es.X / CoreWakeK, es.Y / CoreWakeK).WithWake(es.Wake / CoreWakeK),
                            coreTool == CoreTool.Enemy && coreEnemySel >= 0 && coreEnemySel < CorePieces().Length && CorePieces()[coreEnemySel] == p, strength,
                            new Rect(coreDrawArea.x / CoreWakeK, coreDrawArea.y / CoreWakeK, coreDrawArea.width / CoreWakeK, coreDrawArea.height / CoreWakeK), 2.5f);  // (bigger ring dots: the core is drawn small)
                    return;
                case CoreLayouts.Pit:
                    CedDrawPit(at, new[] { p[1], p[2], p[3], p[4] }, strength);
                    return;
                case CoreLayouts.RoundPit:  // (retired: an old one shows as the square it's built as)
                    CedDrawPit(at, CellLayouts.SquarePit(new[] { p[1], p[2], p[3] }), strength);
                    return;
                case CoreLayouts.Trap:
                    if (p.Length < 7)
                        return;
                    if (p[1] == (int)TrapKind.Turret)  // (it goes into the nearest wall in the game: a post with its ring here)
                    {
                        Ui.Dot(spot(p[2], p[3], 9f), new Color(0.06f, 0.03f, 0.05f, strength));
                        Ui.Dot(spot(p[2], p[3], 9f), CrtStyle.TrapRed.WithAlpha(strength), true);
                        Ui.Dot(spot(p[2], p[3], 3.5f), CrtStyle.TrapRed.WithAlpha(strength));
                        return;
                    }
                    CedDrawSetTrap(at, spot, null, CoreLayouts.TrapRow(p), strength);
                    return;
            }
            var b = CoreBox(p);
            var r = at(b[0], b[1], b[2], b[3]);
            if (p[0] <= 1)
            {
                if (p[0] == 1)
                    Ui.Dot(r, CrtStyle.Ink.WithAlpha(0.7f * strength));
                else
                {
                    Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.6f * strength));
                    if (strength >= 1f)
                        CrtKit.Frame(r, 1f, CrtStyle.Ink);
                }
            }
            else
            {
                Ui.Fill(r, CrtStyle.Gold.WithAlpha((p[0] == 3 ? 0.55f : 0.25f) * strength));
                if (strength >= 1f)
                    CrtKit.Frame(r, 1f, CrtStyle.Gold);
            }
        }
    }
}
