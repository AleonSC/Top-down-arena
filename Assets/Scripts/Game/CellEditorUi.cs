using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor (F1 > LABS > CELL EDITOR): pick any of the grid cell layouts (`CellLayouts.All`), see it at full size and
    /// drag out walls, click to put sleeper, trap and loot spots, right click to remove. SAVE puts every edit
    /// into the game for the rooms built from then on and writes CellLayoutEdits.txt (`CellLayoutEdits`; in the Unity editor `LayoutFold` writes it into
    /// the code). Numbers are cell-local, 0..600, snapped to 10. SPIKES / SLOW drag out a plate on whole floor squares and TURRET
    /// clicks one in (shown in the wall it goes into): a layout with set traps (`CellLayout.SetTraps`) gets exactly those, no roll.
    public partial class ArenaApp
    {
        enum CellTool { Wall, Sleeper, Trap, WallTrap, Loot, Select, Spikes, Slow, Turret, Laser, Pit, Chest, Enemy, Stamp, Odds, Trapdoor }  // (the tiles: CellEditorPanels.cs)

        /// The LASER tool's motions (`CellLayout.LaserStill` / `LaserSweep` / `LaserSpin`, amount): for a new laser and the one last clicked.
        static readonly int[][] CedLaserMoves = { new[] { 0, 0 }, new[] { 1, 100 }, new[] { 1, 200 }, new[] { 1, -100 }, new[] { 1, -200 }, new[] { 2, 1 }, new[] { 2, -1 } };
        static readonly string[] CedLaserMoveNames = { "STILL", "SWEEP +100", "SWEEP +200", "SWEEP -100", "SWEEP -200", "SPIN CW", "SPIN CCW" };

        /// The ENEMY tool's spawn at (x, y): a faction role (`cedEnemy` below FactionRoles.Count, FactionRoles.cs) or one kind.
        SetSpawn CedSpawnOf(int x, int y) => cedEnemy < FactionRoles.Count ? SetSpawn.RoleAt((FactionRole)cedEnemy, x, y, cedEnemyCount)
            : new SetSpawn(CedEnemies[cedEnemy - FactionRoles.Count], x, y, cedEnemyCount);

        /// The ENEMY tool's index for a spawn (the faction roles first, then every kind).
        static int CedEnemyIndexOf(SetSpawn s) => s.Basic ? (int)s.Role : Mathf.Max(0, Array.IndexOf(CedEnemies, s.Type)) + FactionRoles.Count;

        /// How many kinds the ENEMY tool steps through.
        static int CedEnemyKinds => CedEnemies.Length + FactionRoles.Count;

        /// A set spawn's name and colour on the canvas and picker: a faction role in gold (its kind is the faction's, picked as the room is built).
        static string CedSpawnName(SetSpawn s) => !s.Basic ? Defs.Get(s.Type).Name : s.Role == FactionRole.Basic ? "BASIC" : "F: " + FactionRoles.Name(s.Role).ToUpperInvariant();

        /// The picker's name for a spawn: a faction role spelled out.
        static string CedSpawnKind(SetSpawn s) => s.Basic ? "FACTION " + FactionRoles.Name(s.Role).ToUpperInvariant() : CedSpawnName(s);
        static Color CedSpawnColor(SetSpawn s) => s.Basic ? CrtStyle.Gold : Defs.Get(s.Type).Color.ToColor();

        /// The kinds the CHEST tool places (`CellLayout.Chests`).
        static readonly ChestKind[] CedChestKinds = { ChestKind.Generic, ChestKind.Vector, ChestKind.Upgrade, ChestKind.Piece, ChestKind.Buildable, ChestKind.Gadget, ChestKind.Relic };

        /// The enemies the ENEMY tool places (`CellLayout.Spawns`): every kind but the bosses, in name order.
        static EnemyType[] cedEnemies;
        static EnemyType[] CedEnemies
        {
            get
            {
                if (cedEnemies == null)
                {
                    var list = new List<EnemyType>();
                    foreach (EnemyType t in Enum.GetValues(typeof(EnemyType)))
                        if (!Defs.Get(t).IsBoss)
                            list.Add(t);
                    cedEnemies = list.ToArray();
                }
                return cedEnemies;
            }
        }

        int cedLaserMove;                           // the LASER tool's motion (index in CedLaserMoves)
        int cedChestKind;                           // the CHEST tool's kind (index in CedChestKinds)
        int cedEnemy, cedEnemyCount = 3;            // the ENEMY tool's kind (below FactionRoles.Count: a faction role, 0 Basic; k: CedEnemies[k - FactionRoles.Count]) and how many
        int cedObjMove = -1, cedObjKind;            // a chest (2) or enemy spot (3) being dragged, grabbed at cedSetGrab from cedSetOrig

        /// The CHEST picker's choices (`CellLayout.Chest`): rolled, never, then each kind a room can hold (Gold is folded into Vector).
        static readonly int[] CedChestChoices = { 0, CellLayout.ChestNever, (int)ChestKind.Generic + 1, (int)ChestKind.Vector + 1, (int)ChestKind.Upgrade + 1,
            (int)ChestKind.Piece + 1, (int)ChestKind.Buildable + 1, (int)ChestKind.Gadget + 1, (int)ChestKind.Relic + 1 };

        static string CedChestName(int c) => c == 0 ? "ROLLED" : c == CellLayout.ChestNever ? "NONE" : c == (int)ChestKind.Buildable + 1 ? "BUILD" : ((ChestKind)(c - 1)).ToString().ToUpperInvariant();
        const int CellSnap = 25, CellWallSnap = 50, CellMinWall = 50;  // the floor grid (RoomTraps.Tile): wall corners on its lines, walls a square thick; spots on lines or square middles
        const int CellThinWall = 25;                // a THIN wall (cedThin): the cell's outer wall thickness (Rooms.WallT, half a square), on the 25 grid

        UiScreen screenCellEd;
        int cedIndex;
        CellTool cedTool = CellTool.Wall;
        CellLayout[] cedWork;                       // a working copy per layout, kept while the editor is open
        readonly List<CellLayout> cedUndo = new List<CellLayout>();
        bool cedDragging;
        int cedWallIdx = -1;                        // a wall being dragged (its index) from cedWallGrab, which started at cedWallOrig
        Vector2 cedWallGrab, cedWallOrig;
        int cedMoveSet = -1, cedMoveIdx;            // a spot being dragged: which list (0 sleepers, 1 traps, 2 loot) and where in it
        Vector2 cedFrom, cedTo;                     // a wall being dragged, cell-local
        string cedNote = "";
        int cedCorner = -1;                         // a corner being dragged (0 top left, 1 top right, 2 bottom left, 3 bottom right)
        Vector2 cedAnchor;                          // ...and the opposite corner, which stays put
        readonly int[] cedOdds = { 40, 30, 20 };   // the ODDS tool's chances (spike, slow, turret %; the rest is empty)
        bool cedPlating;                            // a spike plate or slow field being dragged out, from the floor square cedPlateFrom
        Vector2 cedPlateFrom, cedPlateTo;
        int cedSetMove = -1;                        // a set trap being dragged (its index in SetTraps), grabbed at cedSetGrab from cedSetOrig
        Vector2 cedSetGrab;
        Vector2 cedSetOrig;
        bool cedSetMoved;
        int cedPitMove = -1;                        // a pit being dragged (its index in Pits), grabbed at cedSetGrab from cedSetOrig
        bool cedLasering;                           // a laser being dragged out, from cedLaserFrom (cell-local, snapped to 25)
        Vector2 cedLaserFrom, cedLaserTo;

        static string CellEditPath => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", CellLayoutEdits.FileName))
            : Path.Combine(Application.persistentDataPath, CellLayoutEdits.FileName);

        /// In the Unity editor, SAVE also writes the saved file into the code (`LayoutFold`), so a
        /// build has the edit with no fold step; returns the code file's name, or null when not in the editor or nothing folded.
        static string FoldIntoCode(string codeFile, string editsPath, LayoutFold.Folder fold, Action<List<string>> onFolded)
        {
            if (!Application.isEditor || !File.Exists(editsPath))
                return null;
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var folded = LayoutFold.Write(root, codeFile, File.ReadAllText(editsPath), editsPath, fold);
            onFolded(folded);  // (what's in the code now is the new "as the code has it": a revert after this is a change to save)
            return folded.Count > 0 ? Path.GetFileName(codeFile) : null;
        }

        /// FOLDER: opens where SAVE writes the layouts (the code's Core folder in the Unity editor, the save folder in a build).
        void LayoutFolderKey(Rect r)
        {
            if (DkKey(r, "FOLDER", false, 11))
                OpenFolder(Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "Core")) : Application.persistentDataPath);
        }

        /// The layout editors (cell, hub, core) and their edits files: only in the Unity editor or a development build. A shipped
        /// game never loads a layout edit, as a guest with one would build different walls from its host (nothing in Hello says).
        static bool LayoutEditorsOn => Application.isEditor || Debug.isDebugBuild;

        void LoadCellLayoutEdits()
        {
            if (!LayoutEditorsOn)
                return;
            LoadHubLayoutEdits();  // (HubEditorUi.cs)
            LoadRoomDesigns();     // (RoomDesignerUi.cs)
            LoadCoreLayoutEdits();  // (CoreEditorUi.cs)
            LoadBossArenaEdits();   // (BossArenaEditorUi.cs)
            try { CellLayoutEdits.Load(CellEditPath); }
            catch (Exception e) { Debug.Log("Couldn't read " + CellEditPath + ": " + e.Message); }
        }

        bool cellEditorOpen { get { InitScreens(); return screenCellEd.IsOpen; } set { InitScreens(); SetScreen(screenCellEd, value); } }

        void OpenCellEditor()
        {
            devMenuOpen = false;
            cedWork = new CellLayout[CellLayouts.All.Length];
            cedUndo.Clear();
            cedRedo.Clear();
            CedResetDrag();
            cedNote = "";
            cedWholeOn = false;
            cellEditorOpen = true;
        }

        CellLayout CedLayout()
        {
            if (cedWholeOn && cedWhole != null)
                return cedWhole;  // (a whole room being drawn: RoomWholeUi.cs)
            if (CellLayouts.All.Length == 0)  // (the clean slate, Docs/CleanSlate.md, or your last new cell deleted: a blank one to start from)
            {
                int i = CellLayoutEdits.AddNew(CellGen.Empty("Cell"), "Cell");
                RoomDesigns.NoRoll.Add(CellLayouts.All[i].Name);
                cedIndex = i;
                cedNote = "No cells yet: " + CellLayouts.All[i].Name + " is a blank one to start from. SAVE keeps it.";
            }
            if (cedWork == null)
                cedWork = new CellLayout[CellLayouts.All.Length];
            if (cedWork.Length != CellLayouts.All.Length)
                Array.Resize(ref cedWork, CellLayouts.All.Length);  // (a cell added to or taken off the pile)
            cedIndex = Mathf.Clamp(cedIndex, 0, CellLayouts.All.Length - 1);
            return cedWork[cedIndex] ?? (cedWork[cedIndex] = CellLayoutEdits.Clone(CellLayouts.All[cedIndex]));
        }

        /// Put `l` in place of the layout being edited (UNDO, REVERT).
        void CedReplace(CellLayout l)
        {
            if (cedWholeOn) cedWhole = l;
            else cedWork[cedIndex] = l;
        }

        bool CedDirty(int i) => cedWork != null && i < cedWork.Length && cedWork[i] != null && CellLayoutEdits.Line(cedWork[i]) != CellLayoutEdits.Line(CellLayouts.All[i]);

        void CedPush()
        {
            cedUndo.Add(CellLayoutEdits.Clone(CedLayout()));
            cedRedo.Clear();
            if (cedUndo.Count > 60)
                cedUndo.RemoveAt(0);
        }

        void CedSave()
        {
            if (cedWholeOn)
                CedWholeSave();  // (SAVE TO ROOM: RoomWholeUi.cs)
            else
                CedSaveCells();
        }

        /// SAVE's work: every changed or new cell (and the rooms) to the files, folded into the code in the Unity editor.
        void CedSaveCells()
        {
            CedLayout();  // (cedWork sized to the pile)
            for (int i = 0; i < cedWork.Length; i++)
            {
                var w = CedDirty(i) ? cedWork[i] : CellLayoutEdits.IsNew(i) ? CellLayouts.All[i] : null;
                if (w != null && CellLayoutEdits.ProblemsAt(w).Count > 0)
                {
                    // (a walled door or a chest in a wall would go into the code, and the celllayouts suite would fail the next PR)
                    cedNote = "Not saved: " + CellLayouts.All[i].Name + " has " + CellLayoutEdits.Problems(w)[0] + ". Fix it first (or REVERT / DELETE it).";
                    return;
                }
            }
            if (RdDirty)
                RdSave();  // (a cell's ROLL switch lives with the hand-made rooms: RoomDesigns.NoRoll)
            int n = 0;
            for (int i = 0; i < cedWork.Length; i++)
                if (CedDirty(i) || CellLayoutEdits.IsNew(i))
                {
                    if (!CedDirty(i)) { n++; continue; }
                    CellLayoutEdits.Set(i, cedWork[i]);
                    n++;
                }
            try
            {
                CellLayoutEdits.Save(CellEditPath);
                bool any = n > 0 || cedTested;
                cedTested = false;
                string where = FoldIntoCode(LayoutFold.CellCode, CellEditPath, LayoutFold.Cells, CellLayoutEdits.Folded) ?? CellLayoutEdits.FileName;
                cedNote = !any ? "Nothing new to save." : "Saved " + n + " layout" + (n == 1 ? "" : "s") + " to " + where + ". New rooms use them; your cells are in every room's picker.";
            }
            catch (Exception e)
            {
                cedNote = "Couldn't write the file: " + e.Message;
            }
        }

        /// TEST: apply the edits in this game (not saved) and build this layout as a single cell in the run, standing you in it.
        void CedTestCell()
        {
            if (cedWholeOn)
            {
                CedWholeTest();
                return;
            }
            CedApplyAll();
            var l = CedLayout();
            int set = l.ActiveSet >= 0 && l.ActiveSet < l.Sets.Length ? l.ActiveSet + 1 : 0;  // (the set on the canvas: Docs/CellContentSets.md)
            bool combat = set > 0 && (l.Sets[set - 1].Tag & (SetTag.Combat | CellSets.TierTags)) != 0;
            string why = game.DevTestCells(PieceShape.Mono, 0, new[] { new CellLayouts.CellPlan { Layout = cedIndex, Rot = cedRot, Set = set } }, combat);
            if (why.Length > 0)
            {
                cedNote = why;
                return;
            }
            cellEditorOpen = false;
        }

        /// Put every working copy into the game (not the file): what a test builds from.
        void CedApplyAll()
        {
            for (int i = 0; i < cedWork.Length; i++)
                if (CedDirty(i))
                {
                    CellLayoutEdits.Set(i, cedWork[i]);
                    cedTested = true;
                }
        }

        static int[][] CedAdd(int[][] a, int[] item)
        {
            Array.Resize(ref a, a.Length + 1);
            a[a.Length - 1] = item;
            return a;
        }

        static int[][] CedRemove(int[][] a, int i)
        {
            var r = new List<int[]>(a);
            r.RemoveAt(i);
            return r.ToArray();
        }

        /// Take out the spot or wall under a cell-local point (spots first, the newest wall on top; hidden layers are skipped); true if one went.
        bool CedErase(float x, float y)
        {
            var l = CedLayout();
            float best = 18f * 18f;
            int[][][] sets = { l.Sleepers, l.Traps, l.Loot };
            CedSelect(CedThing.None, -1);
            for (int s = 0; s < (CedShow(CedLayer.Slots) ? 3 : 0); s++)
                for (int i = sets[s].Length - 1; i >= 0; i--)
                {
                    float dx = sets[s][i][0] - x, dy = sets[s][i][1] - y;
                    if (dx * dx + dy * dy <= best)
                    {
                        CedPush();
                        if (s == 0) l.Sleepers = CedRemove(l.Sleepers, i);
                        else if (s == 1) l.Traps = CedRemove(l.Traps, i);
                        else l.Loot = CedRemove(l.Loot, i);
                        return true;
                    }
                }
            int ch = CedShow(CedLayer.Chests) ? CedChestAt(l, x, y) : -1, sp = CedShow(CedLayer.Enemies) ? CedSpawnAt(l, x, y) : -1;
            if (ch >= 0 || sp >= 0)
            {
                CedPush();
                if (ch >= 0)
                    l.Chests = CedRemove(l.Chests, ch);
                else
                {
                    var list = new List<SetSpawn>(l.Spawns);
                    list.RemoveAt(sp);
                    l.Spawns = list.ToArray();
                }
                return true;
            }
            int st = CedShow(CedLayer.Traps) ? CedSetAt(l, x, y) : -1;
            if (st >= 0)
            {
                CedPush();
                l.SetTraps = CedRemove(l.SetTraps, st);
                return true;
            }
            int fl = CedShow(CedLayer.Pits) ? CedFloorAt(l, x, y) : -1;
            if (fl >= 0)
            {
                CedPush();
                l.Floors = CedRemove(l.Floors, fl);
                return true;
            }
            int pt = CedShow(CedLayer.Pits) ? CedPitAt(l, x, y) : -1;
            if (pt >= 0)
            {
                CedPush();
                l.Pits = CedRemove(l.Pits, pt);
                return true;
            }
            int sh = CedShow(CedLayer.Walls) ? CedShiftAt(l, x, y) : -1;
            if (sh >= 0)
            {
                CedPush();
                l.Shifters = CedRemove(l.Shifters, sh);
                return true;
            }
            for (int i = CedShow(CedLayer.Walls) ? l.Walls.Length - 1 : -1; i >= 0; i--)
            {
                var w = l.Walls[i];
                if (x >= w[0] - 4 && x <= w[0] + w[2] + 4 && y >= w[1] - 4 && y <= w[1] + w[3] + 4)
                {
                    CedPush();
                    l.Walls = CedRemove(l.Walls, i);
                    return true;
                }
            }
            return false;
        }

        /// The newest set chest under a cell-local point, or -1.
        static int CedChestAt(CellLayout l, float x, float y)
        {
            for (int i = l.Chests.Length - 1; i >= 0; i--)
                if (Mathf.Abs(l.Chests[i][1] - x) <= 22f && Mathf.Abs(l.Chests[i][2] - y) <= 16f)
                    return i;
            return -1;
        }

        /// The newest set enemy spot under a cell-local point, or -1.
        static int CedSpawnAt(CellLayout l, float x, float y)
        {
            for (int i = l.Spawns.Length - 1; i >= 0; i--)
                if ((l.Spawns[i].X - x) * (l.Spawns[i].X - x) + (l.Spawns[i].Y - y) * (l.Spawns[i].Y - y) <= 18f * 18f)
                    return i;
            return -1;
        }

        /// The spot under a cell-local point: its list (0 sleepers, 1 traps, 2 loot) and index, or false.
        bool CedSpotAt(CellLayout l, float x, float y, out int set, out int idx)
        {
            int[][][] sets = { l.Sleepers, l.Traps, l.Loot };
            for (set = 0; set < 3; set++)
                for (idx = sets[set].Length - 1; idx >= 0; idx--)
                {
                    float dx = sets[set][idx][0] - x, dy = sets[set][idx][1] - y;
                    if (dx * dx + dy * dy <= 14f * 14f)
                        return true;
                }
            set = idx = -1;
            return false;
        }

        /// The newest set trap under a cell-local point (a plate's box, a turret's spot or where it sits in the wall), or -1.
        static int CedSetAt(CellLayout l, float x, float y)
        {
            for (int i = l.SetTraps.Length - 1; i >= 0; i--)
            {
                var t = l.SetTraps[i];
                if (t[0] == (int)TrapKind.Turret)
                {
                    float dx = t[1] - x, dy = t[2] - y;
                    if (dx * dx + dy * dy <= 16f * 16f)
                        return i;
                    if (RoomTraps.SnapInCell(l.Walls, t[1], t[2], out V2 at, out _) && (at.X - x) * (at.X - x) + (at.Y - y) * (at.Y - y) <= 16f * 16f)
                        return i;
                }
                else if (t[0] == (int)TrapKind.Laser)
                {
                    if (new V2(x, y).DistanceToSegment(new V2(t[1], t[2]), new V2(t[3], t[4])) <= 10f)
                        return i;
                }
                else if (x >= t[1] && x <= t[1] + t[3] && y >= t[2] && y <= t[2] + t[4])
                    return i;
            }
            return -1;
        }

        /// The newest box pit under a cell-local point, or -1 (a round pit, from the code, can only be erased).
        static int CedPitAt(CellLayout l, float x, float y)
        {
            for (int i = l.Pits.Length - 1; i >= 0; i--)
                if (CellLayouts.InPit(l.Pits[i], x, y, 0f))
                    return i;
            return -1;
        }

        Vector2 CedSquareOf(float x, float y) => new Vector2(  // (a floor square's column and row)
            Mathf.Clamp(Mathf.FloorToInt(x / RoomTraps.Tile), 0, CedFW / (int)RoomTraps.Tile - 1),
            Mathf.Clamp(Mathf.FloorToInt(y / RoomTraps.Tile), 0, CedFH / (int)RoomTraps.Tile - 1));

        /// The plate a drag over floor squares makes (kind, x, y, w, h, phase): every square from `a` to `b`.
        int[] CedPlateOf(CellTool tool, Vector2 a, Vector2 b)
        {
            int t = (int)RoomTraps.Tile;
            int x0 = (int)Mathf.Min(a.x, b.x), y0 = (int)Mathf.Min(a.y, b.y), w = (int)Mathf.Abs(a.x - b.x) + 1, h = (int)Mathf.Abs(a.y - b.y) + 1;
            if (tool == CellTool.Odds)  // (a trap square that rolls: CellLayout.TrapOdds)
                return new[] { CellLayout.TrapOdds, x0 * t, y0 * t, w * t, h * t, 0, cedOdds[0], cedOdds[1], cedOdds[2] };
            return new[] { (int)(tool == CellTool.Slow ? TrapKind.Slow : tool == CellTool.Trapdoor ? TrapKind.Trapdoor : TrapKind.Spike), x0 * t, y0 * t, w * t, h * t, 0 };
        }

        /// The newest wall under a cell-local point, or -1.
        /// The newest shifting wall under a cell-local point (its pose now or its base box), or -1.
        static int CedShiftAt(CellLayout l, float x, float y)
        {
            for (int i = (l.Shifters ?? new int[0][]).Length - 1; i >= 0; i--)
                if (ShiftHit(l.Shifters[i], x, y))
                    return i;
            return -1;
        }

        /// The newest moving floor under a cell-local point (its pose now or its base box), or -1.
        static int CedFloorAt(CellLayout l, float x, float y)
        {
            for (int i = (l.Floors ?? new int[0][]).Length - 1; i >= 0; i--)
                if (FloorRows.RowOk(l.Floors[i]) && ShiftHit(FloorRows.Motion(l.Floors[i]), x, y))
                    return i;
            return -1;
        }

        static int CedWallAt(CellLayout l, float x, float y)
        {
            for (int i = l.Walls.Length - 1; i >= 0; i--)
            {
                var w = l.Walls[i];
                if (x >= w[0] && x <= w[0] + w[2] && y >= w[1] && y <= w[1] + w[3])
                    return i;
            }
            return -1;
        }

        /// A wall's corners: top left, top right, bottom left, bottom right (so corner i faces corner 3 - i).
        static Vector2[] CedCorners(int[] w) => new[]
        {
            new Vector2(w[0], w[1]), new Vector2(w[0] + w[2], w[1]), new Vector2(w[0], w[1] + w[3]), new Vector2(w[0] + w[2], w[1] + w[3]),
        };

        static int CedCornerAt(int[] w, float x, float y)
        {
            var cs = CedCorners(w);
            for (int i = 0; i < 4; i++)
                if ((cs[i].x - x) * (cs[i].x - x) + (cs[i].y - y) * (cs[i].y - y) <= 12f * 12f)
                    return i;
            return -1;
        }

        int CedSnapTo(float v, int max) => Mathf.Clamp(Mathf.RoundToInt(v / CellSnap) * CellSnap, 0, max);
        int CedWallSnapTo(float v, int max) { int g = cedThin ? CellThinWall : CellWallSnap; return Mathf.Clamp(Mathf.RoundToInt(v / g) * g, 0, max); }

        /// The wall a drag from `a` to `b` makes: at least a square each way (half a square, THIN), inside the cell.
        int[] CedWallOf(Vector2 a, Vector2 b)
        {
            int min = cedThin ? CellThinWall : CellMinWall;
            int x0 = (int)Mathf.Min(a.x, b.x), y0 = (int)Mathf.Min(a.y, b.y);
            int w = Mathf.Max(min, (int)Mathf.Abs(a.x - b.x)), h = Mathf.Max(min, (int)Mathf.Abs(a.y - b.y));
            x0 = Mathf.Min(x0, CedFW - w);
            y0 = Mathf.Min(y0, CedFH - h);
            return new[] { x0, y0, w, h };
        }

        int cedTab;  // 0 cells, 1 rooms (RoomDesignerUi.cs), 2 hunt hub (HubEditorUi.cs), 3 grid core (CoreEditorUi.cs), 4 boss arenas (BossArenaEditorUi.cs)
        static readonly string[] CedTabNames = { "CELLS", "ROOMS", "HUNT HUB", "GRID CORE", "BOSS ARENAS" };
        bool cedTested;  // layouts were applied by a test without SAVE

        void DrawCellEditor()
        {
            var panel = DevPanel;
            string sub = cedTab == 0 ? "Left: place or drag  ·  Right: remove  ·  Ctrl+Z / Y undo, redo  ·  Del, arrows, Ctrl+D the selected  ·  Ctrl+C / V copy, paste  ·  Ctrl+S save"
                : cedTab == 1 ? "Hand-made rooms per shape: click a slot to pick its cells. Each shape's YOURS share phases out the old roll.  ESC  CLOSE"
                : cedTab == 2 ? "Boss Hunts and runs off the grid: the hub's floor plans (1600 x 900). Drag walls and crates, right click to remove. SAVE keeps the edits.  ESC  CLOSE"
                : cedTab == 3 ? "Grid runs: the core's ten floor plans, each the whole room. Drag out walls, pits, plates and lasers, click the rest in, right click to remove.  ESC  CLOSE"
                : "Each boss's own arena, every mode: grow or shrink each side, draw it with the Grid Core's tools. A plain one is the hub as ever.  ESC  CLOSE";
            var body = DkWindow(panel, "CELL EDITOR", sub, () => cellEditorOpen = false, CrtStyle.Gold);
            var tabs = DkStack.Cells(new Rect(body.x, body.y - 6f, 5 * 136f + 32f, 28f), 5, 8f);
            for (int i = 0; i < 5; i++)
                if (DkChoice(tabs[i], CedTabNames[i], cedTab == i, CrtStyle.Gold) && cedTab != i)
                {
                    cedTab = i;
                    if (i == 1)
                        CedApplyAll();  // (TEST on the ROOMS tab builds what the game would: your cell edits too)
                    CedResetDrag();
                    coreDragging = false;
                    coreMoveIdx = -1;
                    hubDragging = false;
                    hubMoveKind = -1;
                    arenaDragSide = -1;
                }
            if (DkTintKey(new Rect(tabs[4].xMax + 16f, body.y - 6f, 150f, 28f), "THIS ROOM", CrtStyle.Head, false, 11))
                CedLoadHere();
            body = new Rect(body.x, body.y + 30f, body.width, body.height - 30f);
            if (cedTab == 1)
                DrawCedRooms(body);
            else if (cedTab == 2)
                DrawCedHub(body);
            else if (cedTab == 3)
                DrawCedCore(body);
            else if (cedTab == 4)
                DrawCedArenas(body);
            else
                DrawCedCells(body);
        }

        int cedRot;  // the quarter turns TEST LAYOUT builds the cell with

        /// THIS ROOM: open what you stand in. A grid cell opens its layout and turn (and the ROOMS tab its piece's shape), the core its floor plan, the hub its floor plan.
        void CedLoadHere()
        {
            var at = game.DevRoomHere();
            string why = at.Why;
            CedResetDrag();
            coreDragging = false; coreMoveIdx = -1; hubDragging = false; hubMoveKind = -1; arenaDragSide = -1;
            if (game.ArenaIndexUp >= 0)  // (in a boss's arena: that arena)
            {
                arenaIndex = game.ArenaIndexUp;
                arenaUndo.Clear();
                cedTab = 4;
                return;
            }
            if (at.Kind == Game.DevRoomKind.Cell)
            {
                cedWholeOn = false;
                if (at.HasPiece && rdShape != (int)at.Shape)
                {
                    rdShape = (int)at.Shape;  // (the ROOMS tab shows this piece's shape and its rooms)
                    rdRoom = -1;
                    rdSlot = 0;
                    rdSet = 0;
                }
                if (cedTab == 1 && at.HasPiece)
                {
                    rdNote = "You stand in a " + Expansion.PieceShapeName(at.Shape) + (at.Surprise.Length > 0 ? " (the " + at.Surprise + " surprise room)" : "") + ".";
                    return;  // (stay on the ROOMS tab)
                }
                cedIndex = at.Plan.Layout;
                cedRot = at.Plan.Rot;
                cedUndo.Clear();
                cedRedo.Clear();
                cedTab = 0;
                cedNote = (at.Surprise.Length > 0 ? at.Surprise + " surprise room. " : "") + "This cell: " + CellLayouts.All[cedIndex].Name + (cedRot > 0 ? ", turned " + cedRot * 90 + "°" : "") + (at.Plan.Variant > 0 ? " (variant " + at.Plan.Variant + ")" : "") + ".";
                return;
            }
            if (at.Kind == Game.DevRoomKind.Core)
            {
                if (at.Core == CoreLayoutId.None)
                    why = "The core has no floor plan yet.";
                else
                {
                    coreIndex = (int)at.Core;
                    coreUndo.Clear();
                    cedTab = 3;
                    return;
                }
            }
            if (at.Kind == Game.DevRoomKind.Hub)
            {
                if (!new List<LayoutId>(HubLayoutEdits.Ids()).Contains(at.Hub))
                    why = "The hub is open this wave: no floor plan to load.";
                else
                {
                    hubId = at.Hub;
                    hubUndo.Clear();
                    cedTab = 2;
                    return;
                }
            }
            cedNote = why;
            coreNote = why;
            hubNote = why;
        }

        /// The CELLS tab: the layout list, the canvas with its bar and layer chips, and the right column (tools, inspector, THIS LAYOUT,
        /// note, actions). The panels are in CellEditorPanels.cs.
        void DrawCedCells(Rect body)
        {
            var l = CedLayout();
            CedKeys(l);
            l = CedLayout();

            const float listW = 186f, canvasSize = 450f;
            var listArea = new Rect(body.x, body.y, listW, body.height);
            float mx = listArea.xMax + 10f;
            var bar = new Rect(mx, body.y, canvasSize, 24f);
            var layers = new Rect(mx, bar.yMax + 4f, canvasSize, 18f);
            var cell = new Rect(mx, body.yMax - canvasSize, canvasSize, canvasSize);
            var right = new Rect(cell.xMax + 14f, body.y, body.xMax - cell.xMax - 14f, body.height);
            var act2 = new Rect(right.x, right.yMax - 30f, right.width, 30f);
            var act1 = new Rect(right.x, act2.y - 28f, right.width, 24f);
            if (cedWholeOn)  // (a whole room: the canvas takes the list's place too, sized to the room's shape)
            {
                bar = new Rect(body.x, body.y, cell.xMax - body.x, 24f);
                layers = new Rect(body.x, bar.yMax + 4f, bar.width, 18f);
                cell = CedWholeCanvasRect(new Rect(body.x, layers.yMax + 8f, bar.width, body.yMax - layers.yMax - 8f));
            }
            else
                DrawCedList(listArea);
            l = CedLayout();
            var problems = cedWholeOn ? RoomWhole.Problems(cedWholeShape, l, cedWholeMid) : CellLayoutEdits.ProblemsAt(l);
            DrawCedCanvasBar(bar, layers, l, problems);
            DrawCedCanvas(cell, l, problems);

            float y = DrawCedTools(right) + 6f;
            bool shiftSel = cedSelKind == CedThing.Shifter || cedSelKind == CedThing.Floor;  // (a shifting wall's or moving floor's motion panel takes THIS LAYOUT's box too)
            var insp = new Rect(right.x, y, right.width, shiftSel ? 229f : cedWholeOn ? 90f : 112f);  // (a whole room: shorter, for THIS ROOM's middle chests)
            DrawCedInspector(insp, l);
            var lay = new Rect(right.x, insp.yMax + 6f, right.width, 111f);  // (a built-in cell: its ROLL row, RoomDesigns.NoRoll)
            if (shiftSel)
                lay.height = -6f;
            else if (cedWholeOn)
            {
                lay.height = 16f + 23f + 15f + (Expansion.PieceShapeCells(cedWholeShape) + 1) / 2 * 23f + 6f;
                DrawCedWholeBox(lay, l);  // (THIS ROOM: RoomWholeUi.cs)
            }
            else
                DrawCedLayoutBox(lay, l);
            var note = new Rect(right.x, lay.yMax + 4f, right.width, act1.y - lay.yMax - 8f);
            string text = problems.Count > 0 ? "! " + problems[cedProbFocus % problems.Count].Text : "";
            if (text.Length > 0)
                Ui.Label(new Rect(note.x, note.y, note.width, 24f), text, 9, CrtStyle.Danger, TextAnchor.UpperLeft, false, true);
            if (cedNote.Length > 0)
                Ui.Label(new Rect(note.x, note.y + (text.Length > 0 ? 24f : 0f), note.width, note.height - (text.Length > 0 ? 24f : 0f)), cedNote, 9, CrtStyle.Head, TextAnchor.UpperLeft, false, true);
            if (cedWholeOn)
                DrawCedWholeActions(act1, act2, l);
            else
                DrawCedActions(act1, act2, l);
            if (!cedWholeOn)
                DrawCedRollPop(l);
            DrawCedShapePop();
        }

        /// A laser with the LASER tool's motion.
        int[] CedLaserOf(int x0, int y0, int x1, int y1, int phase)
        {
            var m = CedLaserMoves[cedLaserMove];
            return m[0] == 0 ? new[] { (int)TrapKind.Laser, x0, y0, x1, y1, phase } : new[] { (int)TrapKind.Laser, x0, y0, x1, y1, phase, m[0], m[1] };
        }

        /// A set enemy spot on the canvas: a disc in the enemy's colour with how many, its name under it.
        static void CedDrawSpawn(Func<float, float, float, Rect> Spot, SetSpawn s, bool picked, float a)
        {
            var c = CedSpawnColor(s);
            Ui.Dot(Spot(s.X, s.Y, 15f), new Color(0.05f, 0.06f, 0.1f, 0.9f * a));
            Ui.Dot(Spot(s.X, s.Y, 15f), c.WithAlpha(a), true);
            Ui.Dot(Spot(s.X, s.Y, 11f), c.WithAlpha(0.3f * a));
            if (picked)
                Ui.Dot(Spot(s.X, s.Y, 19f), CrtStyle.Gold.WithAlpha(a), true);
            var r = Spot(s.X, s.Y, 15f);
            Ui.Label(r, s.Count.ToString(), 11, Color.white.WithAlpha(a), TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(r.center.x - 50f, r.yMax, 100f, 12f), CedSpawnName(s), 8, c.WithAlpha(a), TextAnchor.UpperCenter, true);
        }

        /// A set chest on the canvas: a box in its kind's colour, a lid line, its kind under it.
        static void CedDrawChest(Func<float, float, float, float, Rect> At, int[] ch, bool picked, float a)
        {
            var k = (ChestKind)(ch[0] - 1);
            var c = ChestInkOf(k).ToColor();
            var r = At(ch[1] - 20, ch[2] - 14, 40, 28);
            Ui.Fill(r, c.WithAlpha(0.3f * a));
            CrtKit.Frame(r, picked ? 2.5f : 1.5f, (picked ? CrtStyle.Gold : c).WithAlpha(a));
            Ui.Fill(new Rect(r.x, r.y + r.height * 0.38f, r.width, 2f), c.WithAlpha(a));
            Ui.Label(new Rect(r.center.x - 50f, r.yMax, 100f, 12f), CedChestName(ch[0]), 8, c.WithAlpha(a), TextAnchor.UpperCenter, true);
        }

        /// The cell canvas, turned as TURN shows it (the layout's own frame stays put: the mouse is turned back), with the hidden layers
        /// left out, the selected thing outlined in gold and each problem ringed in red.
        void DrawCedCanvas(Rect cell, CellLayout l, List<CellProblem> problems)
        {
            const int C = CellLayouts.Cell;
            int W = CedFW, H = CedFH;  // (the frame: one cell, or a whole room's cells: RoomWholeUi.cs)
            float k = cell.width / W;
            int rot = cedWholeOn ? 0 : cedRot & 3;
            Func<float, float, Vector2> Turn = (x, y) =>
            {
                for (int i = 0; i < rot; i++) { float nx = C - y, ny = x; x = nx; y = ny; }
                return new Vector2(x, y);
            };
            Func<float, float, float, float, Rect> At = (x, y, w, h) =>
            {
                var p0 = Turn(x, y);
                var p1 = Turn(x + w, y + h);
                return new Rect(cell.x + Mathf.Min(p0.x, p1.x) * k, cell.y + Mathf.Min(p0.y, p1.y) * k, Mathf.Abs(p1.x - p0.x) * k, Mathf.Abs(p1.y - p0.y) * k);
            };
            Func<float, float, float, Rect> Spot = (x, y, r) => At(x - r, y - r, r * 2f, r * 2f);
            if (cedSelKind != CedThing.None && (cedSelIdx < 0 || cedSelIdx >= CedCount(l, cedSelKind)))
                CedSelect(CedThing.None, -1);
            bool showWalls = CedShow(CedLayer.Walls), showSlots = CedShow(CedLayer.Slots), showTraps = CedShow(CedLayer.Traps), showPits = CedShow(CedLayer.Pits),
                showChests = CedShow(CedLayer.Chests), showEnemies = CedShow(CedLayer.Enemies), showLanes = CedShow(CedLayer.Lanes);

            Ui.Fill(cell, CrtStyle.PanelShade.WithAlpha(1f));
            for (int g = 50; g < W; g += 50)
                Ui.Fill(At(g, 0, 1f / k, H), CrtStyle.Ink.WithAlpha(g % C == 300 ? 0.14f : 0.05f));
            for (int g = 50; g < H; g += 50)
                Ui.Fill(At(0, g, W, 1f / k), CrtStyle.Ink.WithAlpha(g % C == 300 ? 0.14f : 0.05f));
            foreach (var cb in CedFrameCells())  // (each cell's keep-clear: the chest in its middle and its door lanes; no lane on a seam)
            {
                int ox = cb[0], oy = cb[1], seams = cb[2];
                if (showLanes)
                {
                    Ui.Fill(At(ox + 260, oy + 260, 80, 80), CrtStyle.Gold.WithAlpha(0.10f));
                    if ((seams & 1) == 0) Ui.Fill(At(ox + 250, oy, 100, 50), CrtStyle.Head.WithAlpha(0.10f));
                    if ((seams & 2) == 0) Ui.Fill(At(ox + 250, oy + 550, 100, 50), CrtStyle.Head.WithAlpha(0.10f));
                    if ((seams & 4) == 0) Ui.Fill(At(ox, oy + 250, 50, 100), CrtStyle.Head.WithAlpha(0.10f));
                    if ((seams & 8) == 0) Ui.Fill(At(ox + 550, oy + 250, 50, 100), CrtStyle.Head.WithAlpha(0.10f));
                    if (CedMiddleOf(l, cb[3]) == 0)
                        Ui.Label(At(ox + 260, oy + 285, 80, 30), "CHEST", 9, CrtStyle.Gold.WithAlpha(0.5f), TextAnchor.MiddleCenter);
                }
                if ((seams & 4) != 0) CedDashed(At(ox - 1, oy, 2, C), CrtStyle.Gold.WithAlpha(0.7f));  // (a seam: open floor onto the room's next cell)
                if ((seams & 1) != 0) CedDashed(At(ox, oy - 1, C, 2), CrtStyle.Gold.WithAlpha(0.7f));
                if (!cedWholeOn && (seams & 8) != 0) CedDashed(At(ox + C - 2, oy, 2, C), CrtStyle.Gold.WithAlpha(0.7f));
                if (!cedWholeOn && (seams & 2) != 0) CedDashed(At(ox, oy + C - 2, C, 2), CrtStyle.Gold.WithAlpha(0.7f));
                if (cedWholeOn)
                    Ui.Label(new Rect(At(ox, oy, 0, 0).x + 4f, At(ox, oy, 0, 0).y + 2f, 30f, 16f), RoomDesigns.SlotName(cb[3]), 11, CrtStyle.Gold.WithAlpha(0.45f), TextAnchor.UpperLeft, true);
            }
            if (cedWholeOn)
                CedDrawOffCells(At);  // (the frame's squares off the room: hatched)
            if (cedMirrorX)  // (the mirror lines)
                Ui.Fill(At(W / 2 - 1, 0, 2, H), CrtStyle.Gold.WithAlpha(0.25f));
            if (cedMirrorY)
                Ui.Fill(At(0, H / 2 - 1, W, 2), CrtStyle.Gold.WithAlpha(0.25f));

            if (showPits)
                for (int i = 0; i < l.Pits.Length; i++)
                    CedDrawPit(At, l.Pits[i], 1f);
            if (showWalls)
                foreach (var w in l.Walls)
                {
                    var r = At(w[0], w[1], w[2], w[3]);
                    Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.55f));
                    CrtKit.Frame(r, 1f, CrtStyle.Ink);
                }
            Func<float, float, Vector2> Screen = (x, y) => { var p = Turn(x, y); return new Vector2(cell.x + p.x * k, cell.y + p.y * k); };
            if (showWalls)  // (shifting walls, playing their motion: ShiftWallPanel.cs)
                for (int i = 0; i < l.Shifters.Length; i++)
                    DrawShiftOnCanvas(Screen, l.Shifters[i], cedSelKind == CedThing.Shifter && cedSelIdx == i, 1f);
            if (showPits)  // (moving floors over the pits, playing their motion: a hologram tint and its kind's edge)
                for (int i = 0; i < (l.Floors ?? new int[0][]).Length; i++)
                    if (FloorRows.RowOk(l.Floors[i]))
                        DrawShiftOnCanvas(Screen, FloorRows.Motion(l.Floors[i]), cedSelKind == CedThing.Floor && cedSelIdx == i, 1f, FloorRows.KindOf(l.Floors[i]));
            foreach (var cb in CedFrameCells())
            {
                int mid = CedMiddleOf(l, cb[3]), ox = cb[0], oy = cb[1];
                if (mid == 0 || !showChests)
                    continue;
                // (a set chest: its kind's colour in the middle, or crossed out for never)
                var cr = At(ox + 270, oy + 280, 60, 40);
                var cc = mid > 0 ? ChestInkOf((ChestKind)(mid - 1)).ToColor() : CrtStyle.Danger;
                Ui.Fill(cr, cc.WithAlpha(mid > 0 ? 0.35f : 0.12f));
                CrtKit.Frame(cr, 2f, cc);
                if (mid > 0)
                    Ui.Fill(At(ox + 270, oy + 296, 60, 3), cc);
                var lc = At(ox + 240, oy + 322, 120, 16);
                Ui.Label(new Rect(lc.center.x - 60f, lc.center.y - 8f, 120f, 16f), CedChestName(mid) + " CHEST", 9, cc, TextAnchor.MiddleCenter, true);
            }
            if (showSlots)
            {
                foreach (var s in l.Sleepers)
                    Ui.Dot(Spot(s[0], s[1], 11f), CrtStyle.Head);
                float slotA = l.SetTraps.Length > 0 ? 0.3f : 1f;  // (set traps replace the slots: dimmed)
                foreach (var t in l.Traps)
                {
                    Ui.Dot(Spot(t[0], t[1], 9f), CrtStyle.Danger.WithAlpha(slotA));
                    if (t[2] == 1)
                        Ui.Dot(Spot(t[0], t[1], 14f), CrtStyle.Danger.WithAlpha(slotA), true);
                }
            }
            if (showTraps)
                for (int i = 0; i < l.SetTraps.Length; i++)
                    CedDrawSetTrap(At, Spot, l, l.SetTraps[i], i == cedSetMove ? 0.75f : 1f);
            if (showSlots)
                foreach (var p in l.Loot)
                    Ui.Dot(Spot(p[0], p[1], 9f), CrtStyle.Gold);
            if (showChests)
                for (int i = 0; i < l.Chests.Length; i++)
                    CedDrawChest(At, l.Chests[i], cedSelKind == CedThing.Chest && cedSelIdx == i, 1f);
            if (showEnemies)
                for (int i = 0; i < l.Spawns.Length; i++)
                    CedDrawSpawn(Spot, l.Spawns[i], cedSelKind == CedThing.Spawn && cedSelIdx == i, 1f);

            // the selection: a wall with its corner handles, anything else outlined in gold
            if (CedSelWall >= 0)
            {
                var sw = l.Walls[CedSelWall];
                CrtKit.Frame(At(sw[0], sw[1], sw[2], sw[3]), 2f, CrtStyle.Gold);
                foreach (var cp in CedCorners(sw))
                {
                    var hr = Spot(cp.x, cp.y, 6f);
                    Ui.Fill(hr, CrtStyle.Gold);
                    CrtKit.Frame(hr, 1f, CrtStyle.Ink);
                }
            }
            else if (cedSelKind == CedThing.Sleeper || cedSelKind == CedThing.Trap || cedSelKind == CedThing.Loot)
            {
                var sp = CedArray(l, cedSelKind)[cedSelIdx];
                Ui.Dot(Spot(sp[0], sp[1], 17f), CrtStyle.Gold, true);
            }
            else if (cedSelKind == CedThing.Pit)
            {
                var p = l.Pits[cedSelIdx];
                if (p.Length == 3) Ui.Dot(Spot(p[0], p[1], p[2] + 4f), CrtStyle.Gold, true);
                else CrtKit.Frame(At(p[0] - 3, p[1] - 3, p[2] + 6, p[3] + 6), 2f, CrtStyle.Gold);
            }
            else if (cedSelKind == CedThing.SetTrap)
            {
                var t = l.SetTraps[cedSelIdx];
                if (t[0] == (int)TrapKind.Laser) { Ui.Dot(Spot(t[1], t[2], 12f), CrtStyle.Gold, true); Ui.Dot(Spot(t[3], t[4], 12f), CrtStyle.Gold, true); }
                else if (t[0] == (int)TrapKind.Turret) Ui.Dot(Spot(t[1], t[2], 16f), CrtStyle.Gold, true);
                else CrtKit.Frame(At(t[1] - 3, t[2] - 3, t[3] + 6, t[4] + 6), 2f, CrtStyle.Gold);
            }

            CedDrawSpeed(At, Spot, l, cell.Contains(Event.current.mousePosition));

            // problems: a red ring round each one with a spot, the one the toolbar chip points at pulsing
            for (int i = 0; i < problems.Count; i++)
            {
                var pb = problems[i];
                if (pb.R <= 0f)
                    continue;
                bool focus = i == cedProbFocus % problems.Count;
                pb.R = Mathf.Max(14f, Mathf.Min(pb.R, Mathf.Min(Mathf.Min(pb.X, pb.Y), Mathf.Min(W - pb.X, H - pb.Y)) - 5f));  // (kept inside the canvas)
                float pulse = focus ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f) : 0.55f;
                Ui.Dot(Spot(pb.X, pb.Y, pb.R), CrtStyle.Danger.WithAlpha(pulse), true);
                if (focus)
                    Ui.Dot(Spot(pb.X, pb.Y, pb.R + 4f), CrtStyle.Danger.WithAlpha(0.35f * pulse), true);
            }
            CrtKit.Frame(cell, 2f, CrtStyle.Ink.WithAlpha(0.8f));

            // Mouse (turned back into the layout's own frame)
            var e = Event.current;
            var m = e.mousePosition;
            bool over = cell.Contains(m) && !(cedRollOpen && cedRollPop.Contains(m)) && !(cedShapePop && !cedWholeOn && cedShapePopRect.Contains(m));  // (ROLL's settings open over the canvas)
            var back = new Vector2((m.x - cell.x) / k, (m.y - cell.y) / k);
            for (int i = 0; i < (4 - rot) % 4; i++) back = new Vector2(C - back.y, back.x);
            float lx = back.x, ly = back.y;
            int sx = CedSnapTo(lx, W), sy = CedSnapTo(ly, H), wx = CedWallSnapTo(lx, W), wy = CedWallSnapTo(ly, H);  // (spots, walls)
            bool select = cedTool == CellTool.Select;

            if (CedSpeedMouse(l, lx, ly, over))  // (box picks, group moves, stamps: CellEditorSpeed.cs)
            {
                GUIUtility.keyboardControl = 0;
                e.Use();
            }
            else if (e.type == EventType.MouseDown && over && GUI.enabled)
            {
                GUIUtility.keyboardControl = 0;  // (out of any number field: the keys work on the canvas again)
                int corner = e.button == 0 && CedSelWall >= 0 && showWalls ? CedCornerAt(l.Walls[CedSelWall], lx, ly) : -1;
                int chAt = showChests ? CedChestAt(l, lx, ly) : -1, spAt = showEnemies ? CedSpawnAt(l, lx, ly) : -1;
                int setAt = showTraps ? CedSetAt(l, lx, ly) : -1, pitAt = showPits ? CedPitAt(l, lx, ly) : -1, wallAt = showWalls ? CedWallAt(l, lx, ly) : -1;
                int shAt = showWalls ? CedShiftAt(l, lx, ly) : -1, flAt = showPits ? CedFloorAt(l, lx, ly) : -1;
                bool onHandle = e.button == 0 && showWalls && cedSelKind == CedThing.Shifter && cedSelIdx < l.Shifters.Length && l.Shifters[cedSelIdx][ShiftingWalls.SlideDir] != 0
                    && new Vector2(ShiftHandle(l.Shifters[cedSelIdx]).X - lx, ShiftHandle(l.Shifters[cedSelIdx]).Y - ly).magnitude < 12f;
                int[] selFloor = cedSelKind == CedThing.Floor && cedSelIdx < (l.Floors ?? new int[0][]).Length ? FloorRows.Motion(l.Floors[cedSelIdx]) : null;
                bool onFloorHandle = e.button == 0 && showPits && selFloor != null && selFloor[ShiftingWalls.SlideDir] != 0
                    && new Vector2(ShiftHandle(selFloor).X - lx, ShiftHandle(selFloor).Y - ly).magnitude < 12f;
                if (onHandle || onFloorHandle)
                {
                    CedPush();  // the slide's end handle: dragging it sets the track's reach
                    cedShiftMove = cedSelIdx;
                    cedShiftHandle = true;
                    cedShiftFloor = onFloorHandle;
                }
                else if (e.button == 0 && (cedTool == CellTool.Pit || select) && flAt >= 0 && corner < 0)
                {
                    CedPush();  // grab a moving floor: it follows the mouse by 25s
                    cedShiftMove = flAt;
                    cedShiftHandle = false;
                    cedShiftFloor = true;
                    CedSelect(CedThing.Floor, flAt);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.Floors[flAt][FloorRows.At], l.Floors[flAt][FloorRows.At + 1]);
                }
                else if (e.button == 0 && ((cedTool == CellTool.Wall && !e.shift) || select) && shAt >= 0 && corner < 0)
                {
                    CedPush();  // grab a shifting wall: it follows the mouse by 25s
                    cedShiftMove = shAt;
                    cedShiftHandle = false;
                    cedShiftFloor = false;
                    CedSelect(CedThing.Shifter, shAt);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.Shifters[shAt][0], l.Shifters[shAt][1]);
                }
                else if (corner >= 0)
                {
                    CedPush();  // a corner of the selected wall: dragging it resizes the wall, the opposite corner stays
                    var cs = CedCorners(l.Walls[CedSelWall]);
                    cedCorner = corner;
                    cedAnchor = cs[3 - corner];
                }
                else if (e.button == 1)
                    CedErase(lx, ly);
                else if (e.button == 0 && showSlots && CedSpotAt(l, lx, ly, out int ms, out int mi))
                {
                    CedPush();  // grab a spot: it follows the mouse until let go
                    cedMoveSet = ms;
                    cedMoveIdx = mi;
                    CedSelect(ms == 0 ? CedThing.Sleeper : ms == 1 ? CedThing.Trap : CedThing.Loot, mi);
                }
                else if (e.button == 0 && (cedTool != CellTool.Wall || select) && (chAt >= 0 || spAt >= 0))
                {
                    CedPush();  // grab a chest or enemy spot: it follows the mouse; the inspector now changes it
                    cedObjKind = chAt >= 0 ? 2 : 3;
                    cedObjMove = chAt >= 0 ? chAt : spAt;
                    CedSelect(chAt >= 0 ? CedThing.Chest : CedThing.Spawn, cedObjMove);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = chAt >= 0 ? new Vector2(l.Chests[chAt][1], l.Chests[chAt][2]) : new Vector2(l.Spawns[cedObjMove].X, l.Spawns[cedObjMove].Y);
                    if (chAt >= 0)
                        cedChestKind = Mathf.Max(0, Array.IndexOf(CedChestKinds, (ChestKind)(l.Chests[chAt][0] - 1)));
                    else
                    {
                        cedEnemy = CedEnemyIndexOf(l.Spawns[cedObjMove]);
                        cedEnemyCount = l.Spawns[cedObjMove].Count;
                    }
                }
                else if (e.button == 0 && (cedTool != CellTool.Wall || select) && setAt >= 0)
                {
                    CedPush();  // grab a set trap: it follows the mouse (a plate square by square); a click on a spike plate or laser flips its beat
                    cedSetMove = setAt;
                    CedSelect(CedThing.SetTrap, setAt);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.SetTraps[cedSetMove][1], l.SetTraps[cedSetMove][2]);
                    cedSetMoved = false;
                }
                else if (e.button == 0 && (cedTool != CellTool.Wall || select) && pitAt >= 0)
                {
                    CedPush();  // grab a pit: it follows the mouse square by square (a round one by 25s)
                    cedPitMove = pitAt;
                    CedSelect(CedThing.Pit, pitAt);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.Pits[cedPitMove][0], l.Pits[cedPitMove][1]);
                }
                else if (e.button == 0 && ((cedTool == CellTool.Wall && !e.shift) || select) && wallAt >= 0)
                {
                    CedPush();  // grab a wall (hold Shift to draw a new one over it)
                    cedWallIdx = wallAt;
                    CedSelect(CedThing.Wall, wallAt);
                    cedWallGrab = new Vector2(wx, wy);
                    cedWallOrig = new Vector2(l.Walls[cedWallIdx][0], l.Walls[cedWallIdx][1]);
                }
                else if (e.button == 0 && select)
                {
                    CedSelect(CedThing.None, -1);  // (empty floor: drag a box to pick many)
                    cedBoxing = true;
                    cedBoxFrom = cedBoxTo = new Vector2(lx, ly);
                }
                else if (e.button == 0 && cedTool == CellTool.Chest)
                {
                    CedPush();
                    CedAddThing(l, CedThing.Chest, new[] { (int)CedChestKinds[cedChestKind] + 1, sx, sy });
                }
                else if (e.button == 0 && cedTool == CellTool.Enemy)
                {
                    CedPush();
                    CedAddSpawn(l, CedSpawnOf(sx, sy));
                }
                else if (e.button == 0 && cedTool == CellTool.Laser)
                {
                    cedLasering = true;
                    cedLaserFrom = cedLaserTo = new Vector2(sx, sy);
                }
                else if (e.button == 0 && (cedTool == CellTool.Spikes || cedTool == CellTool.Slow || cedTool == CellTool.Trapdoor || cedTool == CellTool.Odds || cedTool == CellTool.Pit))
                {
                    cedPlating = true;
                    cedPlateFrom = cedPlateTo = CedSquareOf(lx, ly);
                }
                else if (e.button == 0 && cedTool == CellTool.Turret)
                {
                    CedPush();
                    CedAddThing(l, CedThing.SetTrap, new[] { (int)TrapKind.Turret, sx, sy, 0, 0, 0 });
                }
                else if (e.button == 0)
                {
                    if (cedTool == CellTool.Wall)
                    {
                        CedSelect(CedThing.None, -1);
                        cedDragging = true;
                        cedFrom = cedTo = new Vector2(wx, wy);
                    }
                    else
                    {
                        CedPush();
                        if (cedTool == CellTool.Sleeper) CedAddThing(l, CedThing.Sleeper, new[] { sx, sy });
                        else if (cedTool == CellTool.Loot) CedAddThing(l, CedThing.Loot, new[] { sx, sy });
                        else CedAddThing(l, CedThing.Trap, new[] { sx, sy, cedTool == CellTool.WallTrap ? 1 : 0 });
                    }
                }
                e.Use();
            }
            else if (cedShiftMove >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                var rows = cedShiftFloor ? l.Floors ?? new int[0][] : l.Shifters;
                if (cedShiftMove < rows.Length)
                {
                    int o = cedShiftFloor ? FloorRows.At : 0;  // (a floor's row starts with its kind)
                    var sw = rows[cedShiftMove];
                    if (cedShiftHandle)
                        sw[o + ShiftingWalls.SlideDist] = ShiftDragDist(cedShiftFloor ? FloorRows.Motion(sw) : sw, lx, ly, CellSnap, C);
                    else
                    {
                        sw[o] = Mathf.Clamp((int)cedSetOrig.x + Mathf.RoundToInt((lx - cedSetGrab.x) / CellSnap) * CellSnap, 0, C - sw[o + 2]);
                        sw[o + 1] = Mathf.Clamp((int)cedSetOrig.y + Mathf.RoundToInt((ly - cedSetGrab.y) / CellSnap) * CellSnap, 0, C - sw[o + 3]);
                    }
                }
                if (e.type == EventType.MouseUp)
                {
                    cedShiftMove = -1;
                    cedShiftHandle = false;
                    cedShiftFloor = false;
                }
                e.Use();
            }
            else if (cedMoveSet >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                var sp = (cedMoveSet == 0 ? l.Sleepers : cedMoveSet == 1 ? l.Traps : l.Loot)[cedMoveIdx];
                sp[0] = sx;
                sp[1] = sy;
                if (e.type == EventType.MouseUp)
                    cedMoveSet = -1;
                e.Use();
            }
            else if (cedSetMove >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                var t = l.SetTraps[cedSetMove];
                int nx, ny, tile = (int)RoomTraps.Tile;
                if (t[0] == (int)TrapKind.Turret)
                {
                    nx = sx;
                    ny = sy;
                }
                else if (t[0] == (int)TrapKind.Laser)  // (both ends move together, by 25s, inside the cell)
                {
                    int ddx = Mathf.RoundToInt((lx - cedSetGrab.x) / CellSnap) * CellSnap, ddy = Mathf.RoundToInt((ly - cedSetGrab.y) / CellSnap) * CellSnap;
                    int len = t[3] - t[1], lenY = t[4] - t[2];
                    nx = Mathf.Clamp((int)cedSetOrig.x + ddx, Mathf.Max(0, -len), W - Mathf.Max(0, len));
                    ny = Mathf.Clamp((int)cedSetOrig.y + ddy, Mathf.Max(0, -lenY), H - Mathf.Max(0, lenY));
                    if (cedSetMoved || Mathf.Abs(lx - cedSetGrab.x) > 6f || Mathf.Abs(ly - cedSetGrab.y) > 6f)
                    {
                        t[3] = nx + len;
                        t[4] = ny + lenY;
                    }
                }
                else
                {
                    nx = Mathf.Clamp((int)cedSetOrig.x + Mathf.RoundToInt((lx - cedSetGrab.x) / tile) * tile, 0, W - t[3]);
                    ny = Mathf.Clamp((int)cedSetOrig.y + Mathf.RoundToInt((ly - cedSetGrab.y) / tile) * tile, 0, H - t[4]);
                }
                cedSetMoved |= Mathf.Abs(lx - cedSetGrab.x) > 6f || Mathf.Abs(ly - cedSetGrab.y) > 6f;
                if (cedSetMoved)
                {
                    t[1] = nx;
                    t[2] = ny;
                }
                if (e.type == EventType.MouseUp)
                {
                    if (!cedSetMoved && !select && (t[0] == (int)TrapKind.Spike || t[0] == (int)TrapKind.Laser || t[0] == CellLayout.TrapOdds))
                    {
                        t[5] ^= 1;
                        cedNote = (t[0] == (int)TrapKind.Spike ? "Spike plate" : t[0] == CellLayout.TrapOdds ? "Trap square (if it rolls spikes)" : "Laser") + " on beat " + (t[5] == 0 ? "A" : "B") + ": the other beat runs half a cycle later.";
                    }
                    cedSetMove = -1;
                }
                e.Use();
            }
            else if (cedPitMove >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                var pb = l.Pits[cedPitMove];
                int tile = pb.Length == 3 ? CellSnap : (int)RoomTraps.Tile;
                int px = (int)cedSetOrig.x + Mathf.RoundToInt((lx - cedSetGrab.x) / tile) * tile, py = (int)cedSetOrig.y + Mathf.RoundToInt((ly - cedSetGrab.y) / tile) * tile;
                pb[0] = pb.Length == 3 ? Mathf.Clamp(px, pb[2], W - pb[2]) : Mathf.Clamp(px, 0, W - pb[2]);
                pb[1] = pb.Length == 3 ? Mathf.Clamp(py, pb[2], H - pb[2]) : Mathf.Clamp(py, 0, H - pb[3]);
                if (e.type == EventType.MouseUp)
                    cedPitMove = -1;
                e.Use();
            }
            else if (cedObjMove >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                if (cedObjKind == 2 && cedObjMove < l.Chests.Length)
                {
                    l.Chests[cedObjMove][1] = sx;
                    l.Chests[cedObjMove][2] = sy;
                }
                else if (cedObjKind == 3 && cedObjMove < l.Spawns.Length)
                    l.Spawns[cedObjMove] = l.Spawns[cedObjMove].At(sx, sy);
                if (e.type == EventType.MouseUp)
                    cedObjMove = -1;
                e.Use();
            }
            else if (cedLasering && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                cedLaserTo = new Vector2(sx, sy);
                if (e.type == EventType.MouseUp)
                {
                    cedLasering = false;
                    if (Mathf.Abs(cedLaserTo.x - cedLaserFrom.x) + Mathf.Abs(cedLaserTo.y - cedLaserFrom.y) >= 50f)
                    {
                        CedPush();
                        CedAddThing(l, CedThing.SetTrap, CedLaserOf((int)cedLaserFrom.x, (int)cedLaserFrom.y, (int)cedLaserTo.x, (int)cedLaserTo.y, 0));
                    }
                    else
                        cedNote = "Drag a laser out from one end to the other (at least 50).";
                }
                e.Use();
            }
            else if (cedPlating && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                cedPlateTo = CedSquareOf(lx, ly);
                if (e.type == EventType.MouseUp)
                {
                    cedPlating = false;
                    CedPush();
                    var pl = CedPlateOf(cedTool, cedPlateFrom, cedPlateTo);
                    if (cedTool == CellTool.Pit && cedFloorDraw)
                        CedAddThing(l, CedThing.Floor, FloorRows.Row(pl[1], pl[2], pl[3], pl[4]));  // (a moving floor: a still PLATFORM until a switch goes on)
                    else if (cedTool == CellTool.Pit)
                        CedAddThing(l, CedThing.Pit, new[] { pl[1], pl[2], pl[3], pl[4] });
                    else
                        CedAddThing(l, CedThing.SetTrap, pl);
                }
                e.Use();
            }
            else if (cedCorner >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                if (CedSelWall >= 0)
                    l.Walls[CedSelWall] = CedWallOf(cedAnchor, new Vector2(wx, wy));
                if (e.type == EventType.MouseUp)
                    cedCorner = -1;
                e.Use();
            }
            else if (cedWallIdx >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                var wl = l.Walls[cedWallIdx];
                wl[0] = Mathf.Clamp((int)(cedWallOrig.x + wx - cedWallGrab.x), 0, W - wl[2]);
                wl[1] = Mathf.Clamp((int)(cedWallOrig.y + wy - cedWallGrab.y), 0, H - wl[3]);
                if (e.type == EventType.MouseUp)
                    cedWallIdx = -1;
                e.Use();
            }
            else if (cedDragging && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                cedTo = new Vector2(wx, wy);
                if (e.type == EventType.MouseUp)
                {
                    cedDragging = false;
                    CedPush();
                    var nw = CedWallOf(cedFrom, cedTo);
                    if (cedShiftDraw)
                        CedAddThing(l, CedThing.Shifter, ShiftingWalls.Row(nw[0], nw[1], nw[2], nw[3]));  // (a shifting wall: still until a switch goes on)
                    else
                        CedAddThing(l, CedThing.Wall, nw);
                }
                e.Use();
            }

            // what the tool would place, under the mouse (and the drag in progress)
            if (cedDragging)
            {
                var w = CedWallOf(cedFrom, cedTo);
                var r = At(w[0], w[1], w[2], w[3]);
                Ui.Fill(r, CrtStyle.Gold.WithAlpha(0.35f));
                CrtKit.Frame(r, 1f, CrtStyle.Gold);
                Ui.Label(new Rect(r.x, r.y - 16f, 120f, 14f), w[2] + " x " + w[3], 10, CrtStyle.Gold, TextAnchor.LowerLeft, true);
            }
            else if (cedPlating)
            {
                var pl = CedPlateOf(cedTool, cedPlateFrom, cedPlateTo);
                if (cedTool == CellTool.Pit)
                    CedDrawPit(At, new[] { pl[1], pl[2], pl[3], pl[4] }, 0.6f);
                else
                    CedDrawSetTrap(At, Spot, l, pl, 0.6f);
                var r = At(pl[1], pl[2], pl[3], pl[4]);
                Ui.Label(new Rect(r.x, r.y - 16f, 120f, 14f), pl[3] + " x " + pl[4], 10, cedTool == CellTool.Pit ? CrtStyle.Ink : pl[0] == (int)TrapKind.Slow ? CrtStyle.TrapViolet : pl[0] == (int)TrapKind.Trapdoor ? CrtStyle.Ink : pl[0] == CellLayout.TrapOdds ? CrtStyle.Warn : CrtStyle.TrapRed, TextAnchor.LowerLeft, true);
            }
            else if (cedLasering)
            {
                CedDrawSetTrap(At, Spot, l, CedLaserOf((int)cedLaserFrom.x, (int)cedLaserFrom.y, (int)cedLaserTo.x, (int)cedLaserTo.y, 0), 0.6f);
                var lr = Spot(cedLaserTo.x, cedLaserTo.y, 0f);
                Ui.Label(new Rect(lr.x + 8f, lr.y - 18f, 80f, 14f), Mathf.RoundToInt((cedLaserTo - cedLaserFrom).magnitude) + " px", 10, CrtStyle.TrapRed, TextAnchor.LowerLeft, true);
            }
            else if (over && cedObjMove < 0 && cedSetMove < 0 && cedPitMove < 0 && cedMoveSet < 0 && cedWallIdx < 0 && cedCorner < 0)
            {
                if (cedTool == CellTool.Chest)
                    CedDrawChest(At, new[] { (int)CedChestKinds[cedChestKind] + 1, sx, sy }, false, 0.4f);
                else if (cedTool == CellTool.Enemy)
                    CedDrawSpawn(Spot, CedSpawnOf(sx, sy), false, 0.4f);
                else if (cedTool == CellTool.Pit)
                {
                    var sq = CedSquareOf(lx, ly);
                    var pl = CedPlateOf(cedTool, sq, sq);
                    CedDrawPit(At, new[] { pl[1], pl[2], pl[3], pl[4] }, 0.35f);
                }
                else if (cedTool == CellTool.Laser)
                    Ui.Dot(Spot(sx, sy, 6f), CrtStyle.TrapRed.WithAlpha(0.5f));
                else if (cedTool == CellTool.Spikes || cedTool == CellTool.Slow || cedTool == CellTool.Trapdoor || cedTool == CellTool.Odds)
                {
                    var sq = CedSquareOf(lx, ly);
                    CedDrawSetTrap(At, Spot, l, CedPlateOf(cedTool, sq, sq), 0.35f);
                }
                else if (cedTool == CellTool.Turret)
                    CedDrawSetTrap(At, Spot, l, new[] { (int)TrapKind.Turret, sx, sy, 0, 0, 0 }, 0.45f);
                else if (cedTool == CellTool.Wall)
                {
                    int t = cedThin ? CellThinWall : CellMinWall;  // (the corner the drag would start from)
                    Ui.Fill(Spot(wx, wy, 3f), CrtStyle.Gold.WithAlpha(0.6f));
                    if (cedThin)
                        CrtKit.Frame(At(Mathf.Min(wx, W - t), Mathf.Min(wy, H - t), t, t), 1f, CrtStyle.Gold.WithAlpha(0.4f));
                }
                else if (!select)
                    Ui.Dot(Spot(sx, sy, 9f), (cedTool == CellTool.Sleeper ? CrtStyle.Head : cedTool == CellTool.Loot ? CrtStyle.Gold : CrtStyle.Danger).WithAlpha(0.5f));
            }
            if (over)
                Ui.Label(new Rect(cell.x + 6f, cell.yMax - 20f, 140f, 16f), sx + ", " + sy, 10, CrtStyle.Muted);
        }
        /// A pit on the canvas (x, y, w, h, or x, y, r round): a black void with a dim rim and hatching.
        static void CedDrawPit(Func<float, float, float, float, Rect> At, int[] p, float a)
        {
            if (p.Length == 3)
            {
                var rr = At(p[0] - p[2], p[1] - p[2], p[2] * 2f, p[2] * 2f);
                Ui.Dot(rr, new Color(0f, 0f, 0f, 0.95f * a));
                Ui.Dot(rr, CrtStyle.Ink.WithAlpha(0.45f * a), true);
                return;
            }
            var r = At(p[0], p[1], p[2], p[3]);
            Ui.Fill(r, new Color(0f, 0f, 0f, 0.95f * a));
            for (float d = 12.5f; d < p[2] + p[3]; d += 25f)  // (diagonal hatching, as dashes down each line)
                for (float u = 0f; u < d; u += 6f)
                {
                    float x = p[0] + u, y = p[1] + d - u;
                    if (x < p[0] + p[2] - 2f && y < p[1] + p[3] - 2f && y > p[1] + 1f)
                        Ui.Fill(At(x, y, 2f, 2f), CrtStyle.Ink.WithAlpha(0.12f * a));
                }
            CrtKit.Frame(r, 1.5f, CrtStyle.Ink.WithAlpha(0.5f * a));
        }

        /// A set trap on the canvas, as the room will have it: a spike plate's red squares, studded, with its beat (A/B); a slow field's
        /// violet lattice; a turret in the wall it goes into, its barrel pointing out (no wall in reach: a red ring and a question mark).
        void CedDrawSetTrap(Func<float, float, float, float, Rect> At, Func<float, float, float, Rect> Spot, CellLayout l, int[] t, float a)
        {
            if (t[0] == (int)TrapKind.Turret)
            {
                if (RoomTraps.SnapInCell(l.Walls, t[1], t[2], out V2 at, out V2 face))
                {
                    Ui.Dot(Spot(t[1], t[2], 3f), CrtStyle.TrapRed.WithAlpha(0.5f * a));
                    float bx = face.X != 0f ? (face.X > 0f ? at.X : at.X - 20f) : at.X - 3f, by = face.Y != 0f ? (face.Y > 0f ? at.Y : at.Y - 20f) : at.Y - 3f;
                    Ui.Fill(At(bx, by, face.X != 0f ? 20f : 6f, face.Y != 0f ? 20f : 6f), CrtStyle.TrapRed.WithAlpha(a));
                    Ui.Dot(Spot(at.X, at.Y, 13f), new Color(0.06f, 0.03f, 0.05f, a));
                    Ui.Dot(Spot(at.X, at.Y, 13f), CrtStyle.TrapRed.WithAlpha(a), true);
                    Ui.Dot(Spot(at.X, at.Y, 5f), CrtStyle.TrapRed.WithAlpha(a));
                }
                else
                {
                    Ui.Dot(Spot(t[1], t[2], 13f), CrtStyle.Danger.WithAlpha(a), true);
                    Ui.Label(Spot(t[1], t[2], 13f), "?", 11, CrtStyle.Danger.WithAlpha(a), TextAnchor.MiddleCenter, true);
                }
                return;
            }
            if (t[0] == (int)TrapKind.Laser && t.Length > 7 && t[6] != CellLayout.LaserStill && a > 0.5f)  // (a moving laser: dim copies along its path)
            {
                var tr = RoomTraps.SetTrapsOf(new[] { t }, 0)[0];
                if (t[6] == CellLayout.LaserSpin)  // (the circle its ends run round)
                {
                    float cx = (t[1] + t[3]) * 0.5f, cy = (t[2] + t[4]) * 0.5f, rad = new Vector2(t[3] - t[1], t[4] - t[2]).magnitude * 0.5f;
                    for (float ang = 0f; ang < Mathf.PI * 2f; ang += 6f / Mathf.Max(rad, 1f))
                        Ui.Dot(Spot(cx + Mathf.Cos(ang) * rad, cy + Mathf.Sin(ang) * rad, 1.4f), CrtStyle.TrapRed.WithAlpha(0.3f * a));
                }
                int steps = t[6] == CellLayout.LaserSpin ? 1 : 4;
                for (int k = 1; k <= steps; k++)
                {
                    float clock = t[6] == CellLayout.LaserSpin ? RelicGauntlet.SpinPeriod / 8f : RelicGauntlet.SweepPeriod * 0.5f * k / steps;
                    RoomTraps.LaserEnds(tr, clock, out V2 ga, out V2 gb);
                    var gd = new Vector2(gb.X - ga.X, gb.Y - ga.Y);
                    float gl = gd.magnitude;
                    for (float d = 0f; d <= gl; d += 5f)
                    {
                        var q = new Vector2(ga.X, ga.Y) + gd * (gl > 0f ? d / gl : 0f);
                        Ui.Dot(Spot(q.x, q.y, 1.6f), CrtStyle.TrapRed.WithAlpha((k == steps ? 0.45f : 0.18f) * a));
                    }
                }
                Ui.Label(new Rect(Spot(t[1], t[2], 0f).x + 9f, Spot(t[1], t[2], 0f).y + 4f, 60f, 14f), t[6] == CellLayout.LaserSpin ? (t[7] >= 0 ? "SPIN" : "SPIN <") : "SWEEP", 8, CrtStyle.TrapRed.WithAlpha(a), TextAnchor.UpperLeft, true);
            }
            if (t[0] == (int)TrapKind.Laser)
            {
                var la = new Vector2(t[1], t[2]);
                var lb = new Vector2(t[3], t[4]);
                float len = (lb - la).magnitude;
                for (float d = 0f; d <= len; d += 2.5f)  // (a beam of dots: Ui has no line; glow, then the hot core)
                {
                    var q = la + (lb - la) * (len > 0f ? d / len : 0f);
                    Ui.Dot(Spot(q.x, q.y, 4.5f), CrtStyle.TrapRed.WithAlpha(0.18f * a));
                    Ui.Dot(Spot(q.x, q.y, 1.6f), new Color(1f, 0.92f, 0.94f, 0.9f * a));
                }
                foreach (var end in new[] { la, lb })
                {
                    Ui.Dot(Spot(end.x, end.y, 8f), new Color(0.08f, 0.1f, 0.14f, a));
                    Ui.Dot(Spot(end.x, end.y, 8f), CrtStyle.TrapRed.WithAlpha(a), true);
                    Ui.Dot(Spot(end.x, end.y, 3f), CrtStyle.TrapRed.WithAlpha(a));
                }
                Ui.Label(new Rect(Spot(t[1], t[2], 0f).x + 9f, Spot(t[1], t[2], 0f).y - 18f, 20f, 14f), t[5] == 0 ? "A" : "B", 10, CrtStyle.TrapRed.WithAlpha(a), TextAnchor.UpperLeft, true);
                return;
            }
            if (t[0] == CellLayout.TrapOdds)  // (a trap square that rolls: amber dashed box, its odds inside)
            {
                var o = At(t[1], t[2], t[3], t[4]);
                var w = CrtStyle.Warn;
                Ui.Fill(o, w.WithAlpha(0.12f * a));
                CrtKit.Dashed(o, 1.5f, w.WithAlpha(a));
                int sp = t.Length > 6 ? t[6] : 0, sl = t.Length > 7 ? t[7] : 0, tu = t.Length > 8 ? t[8] : 0;
                float bx = o.x + 4f, by = o.y + 3f, bw = Mathf.Max(o.width - 8f, 4f);
                Ui.Fill(new Rect(bx, o.yMax - 6f, bw, 3f), CrtStyle.Ink.WithAlpha(0.25f * a));  // (the odds as a bar: spike, slow, turret, empty)
                float run = 0f;
                foreach (var part in new[] { new KeyValuePair<int, Color>(sp, CrtStyle.TrapRed), new KeyValuePair<int, Color>(sl, CrtStyle.TrapViolet), new KeyValuePair<int, Color>(tu, CrtStyle.Steel) })
                {
                    float pw = bw * Mathf.Clamp01(part.Key / 100f);
                    Ui.Fill(new Rect(bx + run, o.yMax - 6f, Mathf.Min(pw, bw - run), 3f), part.Value.WithAlpha(a));
                    run += pw;
                }
                if (o.width >= 40f)
                {
                    Ui.Label(new Rect(bx, by, bw, 12f), "? " + (t[5] == 0 ? "A" : "B"), 9, w.WithAlpha(a), TextAnchor.UpperLeft, true);
                    Ui.Label(new Rect(bx, o.yMax - 19f, bw, 12f), sp + "/" + sl + "/" + tu, 9, w.WithAlpha(a), TextAnchor.UpperLeft, true);
                }
                return;
            }
            if (t[0] == (int)TrapKind.Trapdoor)  // a set trapdoor: its outline, the seam between its leaves, a hinge each side (TrapdoorLook.cs)
            {
                var d = At(t[1], t[2], t[3], t[4]);
                var ink = CrtStyle.Ink;
                Ui.Fill(d, new Color(0f, 0f, 0f, 0.35f * a));
                Ui.Fill(At(t[1] + t[3] / 2f - 1f, t[2], 2f, t[4]), ink.WithAlpha(0.55f * a));
                for (int k = 0; k < 2; k++)
                {
                    Ui.Fill(At(t[1], t[2] + t[4] * (0.2f + 0.5f * k), 5f, t[4] * 0.1f), ink.WithAlpha(0.7f * a));
                    Ui.Fill(At(t[1] + t[3] - 5f, t[2] + t[4] * (0.2f + 0.5f * k), 5f, t[4] * 0.1f), ink.WithAlpha(0.7f * a));
                }
                CrtKit.Dashed(d, 1.5f, ink.WithAlpha(0.9f * a));
                if (d.width >= 40f)
                    Ui.Label(new Rect(d.x + 3f, d.y + 1f, d.width - 6f, 14f), "TRAPDOOR", 9, ink.WithAlpha(a), TextAnchor.UpperLeft, true);
                return;
            }
            bool spike = t[0] == (int)TrapKind.Spike;
            var c = spike ? CrtStyle.TrapRed : CrtStyle.TrapViolet;
            var r = At(t[1], t[2], t[3], t[4]);
            Ui.Fill(r, c.WithAlpha(0.2f * a));
            const float step = 25f;
            if (spike)
            {
                for (float y = t[2] + step / 2f; y < t[2] + t[4]; y += step)
                    for (float x = t[1] + step / 2f; x < t[1] + t[3]; x += step)
                        Ui.Dot(Spot(x, y, 3.5f), c.WithAlpha(0.7f * a));
            }
            else
            {
                for (float x = t[1] + step; x < t[1] + t[3] - 1f; x += step)
                    Ui.Fill(At(x, t[2], 1.5f, t[4]), c.WithAlpha(0.6f * a));
                for (float y = t[2] + step; y < t[2] + t[4] - 1f; y += step)
                    Ui.Fill(At(t[1], y, t[3], 1.5f), c.WithAlpha(0.6f * a));
            }
            CrtKit.Frame(r, 1.5f, c.WithAlpha(a));
            if (spike)
                Ui.Label(new Rect(r.x + 3f, r.y + 1f, 20f, 14f), t[5] == 0 ? "A" : "B", 10, c.WithAlpha(a), TextAnchor.UpperLeft, true);
        }
    }
}
