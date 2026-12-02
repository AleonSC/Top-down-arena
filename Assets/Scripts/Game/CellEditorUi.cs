using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor (F1 > LABS > CELL EDITOR): pick any of the grid cell layouts (`CellLayouts.All`), see it at full size and
    /// drag out walls, click to put sleeper, trap and loot spots, right click (or the ERASE tool) to remove. SAVE puts every edit
    /// into the game for the rooms built from then on and writes CellLayoutEdits.txt (`CellLayoutEdits`; fold.py writes it into
    /// the code). Numbers are cell-local, 0..600, snapped to 10. SPIKES / SLOW drag out a plate on whole floor squares and TURRET
    /// clicks one in (shown in the wall it goes into): a layout with set traps (`CellLayout.SetTraps`) gets exactly those, no roll.
    public partial class ArenaApp
    {
        enum CellTool { Wall, Sleeper, Trap, WallTrap, Loot, Erase, Spikes, Slow, Turret, Laser, Pit, RoundPit, Chest, Enemy }

        static readonly string[] CellToolNames = { "WALL", "SLEEPER", "TRAP SLOT", "WALL SLOT", "LOOT", "ERASE" };
        static readonly string[] CellSetToolNames = { "SPIKES", "SLOW", "TURRET", "LASER", "PIT", "ROUND", "CHEST", "ENEMY" };  // (the set things: CellTool.Spikes on)

        /// The LASER tool's motions (`CellLayout.LaserStill` / `LaserSweep` / `LaserSpin`, amount): for a new laser and the one last clicked.
        static readonly int[][] CedLaserMoves = { new[] { 0, 0 }, new[] { 1, 100 }, new[] { 1, 200 }, new[] { 1, -100 }, new[] { 1, -200 }, new[] { 2, 1 }, new[] { 2, -1 } };
        static readonly string[] CedLaserMoveNames = { "STILL", "SWEEP +100", "SWEEP +200", "SWEEP -100", "SWEEP -200", "SPIN CW", "SPIN CCW" };

        /// The ENEMY tool's spawn at (x, y): Basic (`cedEnemy` 0) or one kind.
        SetSpawn CedSpawnOf(int x, int y) => cedEnemy == 0 ? SetSpawn.BasicAt(x, y, cedEnemyCount) : new SetSpawn(CedEnemies[cedEnemy - 1], x, y, cedEnemyCount);

        /// The ENEMY tool's index for a spawn (0: Basic).
        static int CedEnemyIndexOf(SetSpawn s) => s.Basic ? 0 : Mathf.Max(0, Array.IndexOf(CedEnemies, s.Type)) + 1;

        /// A set spawn's name and colour on the canvas and picker: Basic in gold (its kind is the faction's, picked as the room is built).
        static string CedSpawnName(SetSpawn s) => s.Basic ? "BASIC" : Defs.Get(s.Type).Name;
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
        int cedEnemy, cedEnemyCount = 3;            // the ENEMY tool's kind (0: Basic, the faction's basic enemy; k: CedEnemies[k - 1]) and how many
        int cedPick = -1, cedPickKind;              // the thing last placed or clicked (index): 1 a laser in SetTraps, 2 a chest, 3 an enemy spot; the pickers change it too
        int cedObjMove = -1, cedObjKind;            // a chest (2) or enemy spot (3) being dragged, grabbed at cedSetGrab from cedSetOrig
        bool cedRounding;                           // a round pit being dragged out: its middle cedLaserFrom, its edge at cedLaserTo

        /// The CHEST picker's choices (`CellLayout.Chest`): rolled, never, then each kind a room can hold (Gold is folded into Vector).
        static readonly int[] CedChestChoices = { 0, CellLayout.ChestNever, (int)ChestKind.Generic + 1, (int)ChestKind.Vector + 1, (int)ChestKind.Upgrade + 1,
            (int)ChestKind.Piece + 1, (int)ChestKind.Buildable + 1, (int)ChestKind.Gadget + 1, (int)ChestKind.Relic + 1 };

        static string CedChestName(int c) => c == 0 ? "ROLLED" : c == CellLayout.ChestNever ? "NONE" : c == (int)ChestKind.Buildable + 1 ? "BUILD" : ((ChestKind)(c - 1)).ToString().ToUpperInvariant();
        const int CellSnap = 25, CellWallSnap = 50, CellMinWall = 50;  // the floor grid (RoomTraps.Tile): wall corners on its lines, walls a square thick; spots on lines or square middles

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
        int cedMine = -1;                           // editing your own template (index in CellTemplateRequests.Mine), or -1 for a built-in layout
        int cedSel = -1;                            // the selected wall: its corners can be dragged
        int cedCorner = -1;                         // a corner being dragged (0 top left, 1 top right, 2 bottom left, 3 bottom right)
        Vector2 cedAnchor;                          // ...and the opposite corner, which stays put
        bool cedPlating;                            // a spike plate or slow field being dragged out, from the floor square cedPlateFrom
        Vector2 cedPlateFrom, cedPlateTo;
        int cedSetMove = -1;                        // a set trap being dragged (its index in SetTraps), grabbed at cedSetGrab from cedSetOrig
        Vector2 cedSetGrab;
        Vector2 cedSetOrig;
        bool cedSetMoved;
        int cedPitMove = -1;                        // a pit being dragged (its index in Pits), grabbed at cedSetGrab from cedSetOrig
        bool cedLasering;                           // a laser being dragged out, from cedLaserFrom (cell-local, snapped to 25)
        Vector2 cedLaserFrom, cedLaserTo;

        static string CellReqPath => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", CellTemplateRequests.FileName))
            : Path.Combine(Application.persistentDataPath, CellTemplateRequests.FileName);

        static string CellEditPath => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", CellLayoutEdits.FileName))
            : Path.Combine(Application.persistentDataPath, CellLayoutEdits.FileName);

        /// In the Unity editor, SAVE also writes the saved file into the code (`LayoutFold`, as Tools/CellEdits/fold.py does), so a
        /// build has the edit with no fold step; returns the code file's name, or null when not in the editor or nothing folded.
        static string FoldIntoCode(string codeFile, string editsPath, LayoutFold.Folder fold)
        {
            if (!Application.isEditor || !File.Exists(editsPath))
                return null;
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var folded = LayoutFold.Write(root, codeFile, File.ReadAllText(editsPath), editsPath, fold);
            return folded.Count > 0 ? Path.GetFileName(codeFile) : null;
        }

        /// FOLDER: opens where SAVE writes the layouts (the code's Core folder in the Unity editor, the save folder in a build).
        void LayoutFolderKey(Rect r)
        {
            if (DkKey(r, "FOLDER", Ui.Neutral, false, 11))
                OpenFolder(Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "Core")) : Application.persistentDataPath);
        }

        void LoadCellLayoutEdits()
        {
            LoadHubLayoutEdits();  // (HubEditorUi.cs)
            LoadCoreLayoutEdits();  // (CoreEditorUi.cs)
            try { CellTemplateRequests.Load(CellReqPath); }
            catch (Exception e) { Debug.Log("Couldn't read " + CellReqPath + ": " + e.Message); }
            try { CellLayoutEdits.Load(CellEditPath); }
            catch (Exception e) { Debug.Log("Couldn't read " + CellEditPath + ": " + e.Message); }
        }

        bool cellEditorOpen { get { InitScreens(); return screenCellEd.IsOpen; } set { InitScreens(); SetScreen(screenCellEd, value); } }

        void OpenCellEditor()
        {
            devMenuOpen = false;
            cedWork = new CellLayout[CellLayouts.All.Length];
            cedUndo.Clear();
            cedDragging = false;
            cedMoveSet = -1;
            cedWallIdx = -1;
            cedSel = -1;
            cedCorner = -1;
            cedPlating = false;
            cedSetMove = -1;
            cedPitMove = -1;
            cedLasering = false; cedRounding = false; cedObjMove = -1; cedPick = -1;
            cedMine = -1;
            cedNote = "";
            cellEditorOpen = true;
        }

        CellLayout CedLayout()
        {
            if (cedWork == null)
                cedWork = new CellLayout[CellLayouts.All.Length];
            if (cedMine >= 0 && cedMine < CellTemplateRequests.Mine.Count)
                return CellTemplateRequests.Mine[cedMine];
            cedMine = -1;
            return cedWork[cedIndex] ?? (cedWork[cedIndex] = CellLayoutEdits.Clone(CellLayouts.All[cedIndex]));
        }

        /// Put `l` in place of the layout being edited (UNDO, REVERT).
        void CedReplace(CellLayout l)
        {
            if (cedMine >= 0)
            {
                l.Name = CellTemplateRequests.Mine[cedMine].Name;
                CellTemplateRequests.Mine[cedMine] = l;
            }
            else
                cedWork[cedIndex] = l;
        }

        bool CedDirty(int i) => cedWork != null && cedWork[i] != null && CellLayoutEdits.Line(cedWork[i]) != CellLayoutEdits.Line(CellLayouts.All[i]);

        void CedPush()
        {
            cedUndo.Add(CellLayoutEdits.Clone(CedLayout()));
            if (cedUndo.Count > 60)
                cedUndo.RemoveAt(0);
        }

        void CedSave()
        {
            int n = 0;
            for (int i = 0; i < cedWork.Length; i++)
                if (CedDirty(i))
                {
                    CellLayoutEdits.Set(i, cedWork[i]);
                    n++;
                }
            try
            {
                CellLayoutEdits.Save(CellEditPath);
                bool any = n > 0 || cedTested;
                cedTested = false;
                string where = FoldIntoCode(LayoutFold.CellCode, CellEditPath, LayoutFold.Cells) ?? CellLayoutEdits.FileName;
                cedNote = !any ? "Nothing new to save." : "Saved " + n + " layout" + (n == 1 ? "" : "s") + " to " + where + ". New rooms use them.";
            }
            catch (Exception e)
            {
                cedNote = "Couldn't write the file: " + e.Message;
            }
        }

        /// TEST: apply the edits in this game (not saved) and build this layout as a single cell in the run, standing you in it.
        void CedTestCell()
        {
            if (cedMine >= 0)
            {
                cedNote = "Your own templates can't be tested: the code has to add them first.";
                return;
            }
            CedApplyAll();
            string why = game.DevTestCells(PieceShape.Mono, 0, new[] { new CellLayouts.CellPlan { Layout = cedIndex, Rot = cedRot } });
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

        /// Take out the spot or wall under a cell-local point (spots first, the newest wall on top); true if one went.
        bool CedErase(float x, float y)
        {
            var l = CedLayout();
            float best = 18f * 18f;
            int[][][] sets = { l.Sleepers, l.Traps, l.Loot };
            for (int s = 0; s < 3; s++)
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
            int ch = CedChestAt(l, x, y), sp = CedSpawnAt(l, x, y);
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
                cedPick = -1;
                return true;
            }
            int st = CedSetAt(l, x, y);
            if (st >= 0)
            {
                CedPush();
                l.SetTraps = CedRemove(l.SetTraps, st);
                cedPick = -1;
                return true;
            }
            int pt = CedPitAt(l, x, y);
            if (pt >= 0)
            {
                CedPush();
                l.Pits = CedRemove(l.Pits, pt);
                return true;
            }
            for (int i = l.Walls.Length - 1; i >= 0; i--)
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

        /// A round pit dragged from its middle `a` out to `b`: x, y, r (r to 25s, at least 25, inside the cell).
        static int[] CedRoundPitOf(Vector2 a, Vector2 b)
        {
            int r = Mathf.Max(CellSnap, Mathf.RoundToInt((b - a).magnitude / CellSnap) * CellSnap);
            r = Mathf.Min(r, Mathf.Min(Mathf.Min((int)a.x, (int)a.y), Mathf.Min(CellLayouts.Cell - (int)a.x, CellLayouts.Cell - (int)a.y)));
            return new[] { (int)a.x, (int)a.y, Mathf.Max(CellSnap, r) };
        }

        static Vector2 CedSquareOf(float x, float y) => new Vector2(  // (a floor square's column and row)
            Mathf.Clamp(Mathf.FloorToInt(x / RoomTraps.Tile), 0, CellLayouts.Cell / (int)RoomTraps.Tile - 1),
            Mathf.Clamp(Mathf.FloorToInt(y / RoomTraps.Tile), 0, CellLayouts.Cell / (int)RoomTraps.Tile - 1));

        /// The plate a drag over floor squares makes (kind, x, y, w, h, phase): every square from `a` to `b`.
        static int[] CedPlateOf(CellTool tool, Vector2 a, Vector2 b)
        {
            int t = (int)RoomTraps.Tile;
            int x0 = (int)Mathf.Min(a.x, b.x), y0 = (int)Mathf.Min(a.y, b.y), w = (int)Mathf.Abs(a.x - b.x) + 1, h = (int)Mathf.Abs(a.y - b.y) + 1;
            return new[] { (int)(tool == CellTool.Slow ? TrapKind.Slow : TrapKind.Spike), x0 * t, y0 * t, w * t, h * t, 0 };
        }

        /// The newest wall under a cell-local point, or -1.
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

        static int CedSnapTo(float v) => Mathf.Clamp(Mathf.RoundToInt(v / CellSnap) * CellSnap, 0, CellLayouts.Cell);
        static int CedWallSnapTo(float v) => Mathf.Clamp(Mathf.RoundToInt(v / CellWallSnap) * CellWallSnap, 0, CellLayouts.Cell);

        /// The wall a drag from `a` to `b` makes: at least 20 each way, inside the cell.
        static int[] CedWallOf(Vector2 a, Vector2 b)
        {
            int x0 = (int)Mathf.Min(a.x, b.x), y0 = (int)Mathf.Min(a.y, b.y);
            int w = Mathf.Max(CellMinWall, (int)Mathf.Abs(a.x - b.x)), h = Mathf.Max(CellMinWall, (int)Mathf.Abs(a.y - b.y));
            x0 = Mathf.Min(x0, CellLayouts.Cell - w);
            y0 = Mathf.Min(y0, CellLayouts.Cell - h);
            return new[] { x0, y0, w, h };
        }

        int cedTab;  // 0 cells, 1 room view (RoomViewUi.cs), 2 hub (HubEditorUi.cs)
        static readonly string[] CedTabNames = { "CELLS", "ROOM VIEW", "HUB", "CORE" };
        bool cedTested;  // layouts were applied by a test without SAVE

        void DrawCellEditor()
        {
            var panel = DevPanel;
            string sub = cedTab == 0 ? "Drag out walls, plates, pits and lasers, click spots, turrets, chests and enemies in, drag to move, right click to remove. SAVE keeps the edits."
                : cedTab == 1 ? "A piece as the game builds it: every cell's layout together. Click a cell to edit its layout. Esc to close."
                : cedTab == 2 ? "The hub's floor plans (1600 x 900): drag walls and crates, right click to remove. SAVE keeps the edits. Esc to close."
                : "The core's ten floor plans: edit the bright part, the dim copies are its mirrors. Drag walls, click pillars and crates in, right click to remove. Esc to close.";
            var body = DkWindow(panel, "CELL EDITOR", sub, () => cellEditorOpen = false, CrtStyle.Gold);
            var tabs = DkStack.Cells(new Rect(body.x, body.y - 6f, 4 * 150f + 24f, 28f), 4, 8f);
            for (int i = 0; i < 4; i++)
                if (DkChoice(tabs[i], CedTabNames[i], cedTab == i, CrtStyle.Gold) && cedTab != i)
                {
                    cedTab = i;
                    if (i == 1)
                        CedApplyAll();  // (the room view shows what the game would build: your edits too)
                    cedDragging = false;
                    cedMoveSet = -1;
                    cedWallIdx = -1;
                    cedPlating = false;
                    cedSetMove = -1;
                    cedPitMove = -1;
                    cedLasering = false; cedRounding = false; cedObjMove = -1; cedPick = -1;
                    coreDragging = false;
                    coreMoveIdx = -1;
                    hubDragging = false;
                    hubMoveKind = -1;
                }
            if (DkKey(new Rect(tabs[3].xMax + 16f, body.y - 6f, 150f, 28f), "THIS ROOM", CrtStyle.Head, false, 11))
                CedLoadHere();
            body = new Rect(body.x, body.y + 30f, body.width, body.height - 30f);
            if (cedTab == 1)
                DrawCedRooms(body);
            else if (cedTab == 2)
                DrawCedHub(body);
            else if (cedTab == 3)
                DrawCedCore(body);
            else
                DrawCedCells(body);
        }

        int cedRot;  // the quarter turns TEST LAYOUT builds the cell with

        /// THIS ROOM: open what you stand in. A grid cell opens its layout and turn (and the room view shows its piece), the core its floor plan, the hub its floor plan.
        void CedLoadHere()
        {
            var at = game.DevRoomHere();
            string why = at.Why;
            cedDragging = false; cedMoveSet = -1; cedWallIdx = -1; cedPlating = false; cedSetMove = -1; cedPitMove = -1;
            cedLasering = false; cedRounding = false; cedObjMove = -1; cedPick = -1;
            coreDragging = false; coreMoveIdx = -1; hubDragging = false; hubMoveKind = -1;
            if (at.Kind == Game.DevRoomKind.Cell)
            {
                if (at.HasPiece)
                {
                    cedShape = (int)at.Shape;
                    cedOrient = at.Orient;
                    cedPosX = at.X;
                    cedPosY = at.Y;
                    cedHereName = at.Surprise.Length > 0 ? at.Surprise + " (surprise room)" : "";
                    cedHereKey = 0;
                }
                if (cedTab == 1 && at.HasPiece)
                    return;  // (the room view already shows the piece: stay on it)
                cedIndex = at.Plan.Layout;
                cedRot = at.Plan.Rot;
                cedMine = -1;
                cedSel = -1;
                cedUndo.Clear();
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

        void DrawCedCells(Rect body)
        {
            var l = CedLayout();

            // The layouts, one column
            var listArea = new Rect(body.x, body.y, 210f, body.height);
            var col = DkStack.Column(listArea, 2f);
            for (int i = 0; i < CellLayouts.All.Length; i++)
            {
                bool edited = CedDirty(i) || CellLayoutEdits.IsEdited(i);
                if (DkChoice(col.Next(24f), (edited ? "* " : "") + (CellTemplateRequests.Deletes.Contains(CellLayouts.All[i].Name) ? "x " : "") + CellLayouts.All[i].Name, cedMine < 0 && i == cedIndex, edited ? CrtStyle.Gold : Ui.Primary) && i != cedIndex)
                {
                    cedIndex = i;
                    cedMine = -1;
                    cedSel = -1;
                    cedUndo.Clear();
                    cedDragging = false;
                    cedMoveSet = -1;
                    cedWallIdx = -1;
                    cedPlating = false;
                    cedSetMove = -1;
                    cedPitMove = -1;
                    cedLasering = false; cedRounding = false; cedObjMove = -1; cedPick = -1;
                    l = CedLayout();
                }
            }

            for (int i = 0; i < CellTemplateRequests.Mine.Count; i++)
                if (DkChoice(col.Next(24f), "+ " + CellTemplateRequests.Mine[i].Name, cedMine == i, CrtStyle.Head) && cedMine != i)
                {
                    cedMine = i;
                    cedSel = -1;
                    cedUndo.Clear();
                    cedDragging = false;
                    cedMoveSet = -1;
                    cedWallIdx = -1;
                    cedPlating = false;
                    cedSetMove = -1;
                    cedPitMove = -1;
                    cedLasering = false; cedRounding = false; cedObjMove = -1; cedPick = -1;
                    l = CedLayout();
                }

            // The cell
            const float size = 480f;
            var cell = new Rect(body.x + 226f, body.y + 4f, size, size);
            DrawCedCanvas(cell, l);

            // Tools
            var tools = new Rect(cell.xMax + 16f, body.y, body.xMax - cell.xMax - 16f, body.height);
            var tc = DkStack.Column(tools, 4f);
            Ui.Heading(tools.x, tc.Next(20f).y, tools.width, "Tool");
            for (int i = 0; i < CellToolNames.Length; i += 2)  // (two to a row)
            {
                var tp = DkStack.Cells(tc.Next(26f), 2, 4f);
                for (int j = 0; j < 2; j++)
                    if (DkChoice(tp[j], CellToolNames[i + j], (int)cedTool == i + j, CrtStyle.Gold))
                        cedTool = (CellTool)(i + j);
            }
            tc.Space(2f);
            var setRows = new[] { DkStack.Cells(tc.Next(24f), 3, 4f), DkStack.Cells(tc.Next(24f), 3, 4f), DkStack.Cells(tc.Next(24f), 2, 4f) };
            for (int i = 0; i < CellSetToolNames.Length; i++)
            {
                var ink = i == 1 ? CrtStyle.TrapViolet : i == 4 || i == 5 ? Ui.Neutral : i == 6 ? CrtStyle.Gold : i == 7 ? CrtStyle.Head : CrtStyle.TrapRed;
                if (DkChoice(setRows[i / 3][i % 3], CellSetToolNames[i], (int)cedTool == (int)CellTool.Spikes + i, ink))
                    cedTool = CellTool.Spikes + i;
            }
            DrawCedPicker(tc.Next(24f), l);
            var chestRow = DkStack.Cells(tc.Next(24f), 4, 4f);
            int ci = Mathf.Max(0, Array.IndexOf(CedChestChoices, l.Chest));
            Ui.Label(chestRow[0], "MIDDLE", 10, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            if (DkKey(chestRow[1], "<", Ui.Neutral, false, 11))
            {
                CedPush();
                l.Chest = CedChestChoices[(ci + CedChestChoices.Length - 1) % CedChestChoices.Length];
            }
            Ui.Label(chestRow[2], CedChestName(l.Chest), 10, l.Chest > 0 ? ChestInkOf((ChestKind)(l.Chest - 1)).ToColor() : Ui.Muted, TextAnchor.MiddleCenter, true);
            if (DkKey(chestRow[3], ">", Ui.Neutral, false, 11))
            {
                CedPush();
                l.Chest = CedChestChoices[(ci + 1) % CedChestChoices.Length];
            }
            tc.Space(6f);
            var ur = DkStack.Cells(tc.Next(26f), 2, 4f);
            bool canUndo = cedUndo.Count > 0;
            bool was = GUI.enabled;
            GUI.enabled = was && canUndo;
            if (DkKey(ur[0], "UNDO", Ui.Neutral, false, 11))
            {
                CedReplace(cedUndo[cedUndo.Count - 1]);
                cedUndo.RemoveAt(cedUndo.Count - 1);
                l = CedLayout();
            }
            GUI.enabled = was;
            if (DkKey(ur[1], "CLEAR", CrtStyle.Danger, false, 11))
            {
                CedPush();
                l.Walls = new int[0][];
                l.Sleepers = new int[0][];
                l.Traps = new int[0][];
                l.Loot = new int[0][];
                l.SetTraps = new int[0][];
                l.Pits = new int[0][];
                l.Chest = 0;
                l.Chests = new int[0][];
                l.Spawns = new SetSpawn[0];
                cedPick = -1;
            }
            var rv = DkStack.Cells(tc.Next(26f), 2, 4f);
            if (DkKey(rv[0], "REVERT", Ui.Neutral, false, 11))
            {
                CedPush();
                CedReplace(cedMine >= 0 ? new CellLayout { Name = "", Walls = new int[0][], Sleepers = new int[0][], Traps = new int[0][], Loot = new int[0][], Pits = new int[0][] } : CellLayoutEdits.Clone(CellLayouts.All[cedIndex]));
                cedNote = "Back to the last save.";
            }
            if (DkKey(rv[1], "TO CODE", Ui.Neutral, false, 11))
            {
                CedPush();
                CedReplace(CellLayoutEdits.Original(cedIndex));
                cedNote = "The code's layout (SAVE to keep it).";
            }
            var nb = DkStack.Cells(tc.Next(26f), 2, 4f);
            if (DkKey(nb[0], "NEW BLANK", CrtStyle.Head, false, 10))
            {
                CellTemplateRequests.Blank();
                cedMine = CellTemplateRequests.Mine.Count - 1;
                cedSel = -1;
                cedUndo.Clear();
                l = CedLayout();
                cedNote = "A blank template. SAVE MINE keeps it for me to add.";
            }
            if (DkKey(nb[1], "COPY TO MINE", CrtStyle.Head, false, 10))
            {
                var c = CellLayoutEdits.Clone(l);
                var blank = CellTemplateRequests.Blank();
                c.Name = blank.Name;
                CellTemplateRequests.Mine[CellTemplateRequests.Mine.Count - 1] = c;
                cedMine = CellTemplateRequests.Mine.Count - 1;
                cedSel = -1;
                cedUndo.Clear();
                l = CedLayout();
                cedNote = "Copied into " + c.Name + ".";
            }
            var mb = DkStack.Cells(tc.Next(26f), 2, 4f);
            if (cedMine >= 0)
            {
                if (DkKey(mb[0], "DROP MINE", CrtStyle.Danger, false, 10))
                {
                    CellTemplateRequests.Mine.RemoveAt(cedMine);
                    cedMine = -1;
                    cedSel = -1;
                    l = CedLayout();
                }
            }
            else
            {
                string nm = CellLayouts.All[cedIndex].Name;
                bool marked = CellTemplateRequests.Deletes.Contains(nm);
                if (DkKey(mb[0], marked ? "UNMARK DELETE" : "MARK DELETE", CrtStyle.Danger, marked, 10))
                {
                    if (marked) CellTemplateRequests.Deletes.Remove(nm); else CellTemplateRequests.Deletes.Add(nm);
                }
            }
            if (DkKey(mb[1], "SAVE MINE", CrtStyle.Gold, false, 10))
            {
                try
                {
                    CellTemplateRequests.Save(CellReqPath);
                    cedNote = "Saved " + CellTemplateRequests.Mine.Count + " of your templates and " + CellTemplateRequests.Deletes.Count + " deletions to " + CellTemplateRequests.FileName + ".";
                }
                catch (Exception ex)
                {
                    cedNote = "Couldn't write the file: " + ex.Message;
                }
            }
            bool anyDirty = false;
            for (int i = 0; i < cedWork.Length; i++)
                anyDirty |= CedDirty(i);
            anyDirty |= cedTested;
            var sv = DkStack.Cells(tc.Next(30f), 2, 4f);
            if (DkKey(sv[0], anyDirty ? "SAVE *" : "SAVE", CrtStyle.Gold, anyDirty, 14))
                CedSave();
            LayoutFolderKey(sv[1]);
            var tr = DkStack.Cells(tc.Next(30f), 2, 4f);
            if (DkKey(tr[0], "TURN " + cedRot * 90, Ui.Neutral, false, 10))
                cedRot = (cedRot + 1) & 3;
            if (DkKey(tr[1], "TEST", CrtStyle.Head, false, 12))
                CedTestCell();

            tc.Space(4f);
            var info = tc.Rest();
            var problems = CellLayoutEdits.Problems(l);
            string text = l.Walls.Length + " walls, " + l.Sleepers.Length + " sleepers, " + l.Traps.Length + " trap slots, " + l.Loot.Length + " loot"
                + (l.SetTraps.Length > 0 ? ", " + l.SetTraps.Length + " set traps" : "") + (l.Pits.Length > 0 ? ", " + l.Pits.Length + " pits" : "")
                + (l.Chests.Length > 0 ? ", " + l.Chests.Length + " chests" : "") + (l.Spawns.Length > 0 ? ", " + l.Spawns.Length + " enemy spots" : "");
            Ui.Label(new Rect(info.x, info.y, info.width, 36f), text, 9, Ui.Muted, TextAnchor.UpperLeft, false, true);
            float y = info.y + 36f;
            for (int pi = 0; pi < problems.Count; pi++)  // (as many as fit, then how many more)
            {
                if (y + 26f > info.yMax + 30f && pi < problems.Count - 1)
                {
                    Ui.Label(new Rect(info.x, y, info.width, 14f), "! and " + (problems.Count - pi) + " more", 9, CrtStyle.Danger, TextAnchor.UpperLeft);
                    y += 14f;
                    break;
                }
                Ui.Label(new Rect(info.x, y, info.width, 26f), "! " + problems[pi], 9, CrtStyle.Danger, TextAnchor.UpperLeft, false, true);
                y += 26f;
            }
            if (cedNote.Length > 0)
                Ui.Label(new Rect(info.x, Mathf.Max(y, info.yMax - 70f), info.width, 70f), cedNote, 10, CrtStyle.Head, TextAnchor.LowerLeft, false, true);
        }

        /// The picker row for the LASER (motion), CHEST (kind) and ENEMY (kind, how many) tools: it sets what the tool places next and changes the
        /// thing last placed or clicked of that kind (`cedPick`).
        void DrawCedPicker(Rect row, CellLayout l)
        {
            if (cedTool != CellTool.Laser && cedTool != CellTool.Chest && cedTool != CellTool.Enemy)
            {
                Ui.Label(row, cedTool == CellTool.RoundPit ? "Drag from the pit's middle out to its edge" : "Click a spike plate or laser to switch its beat", 9, Ui.Muted, TextAnchor.MiddleLeft);
                return;
            }
            float w = row.width, h = row.height, kw = 24f;
            var prev = new Rect(row.x, row.y, kw, h);
            int step = 0;
            if (cedTool == CellTool.Enemy)
            {
                var next = new Rect(row.x + w * 0.62f - kw, row.y, kw, h);
                if (DkKey(prev, "<", Ui.Neutral, false, 11)) step = -1;
                if (DkKey(next, ">", Ui.Neutral, false, 11)) step = 1;
                int n = CedEnemies.Length + 1;  // (0: Basic)
                cedEnemy = ((cedEnemy + step) % n + n) % n;
                var nameR = new Rect(prev.xMax + 2f, row.y, next.x - prev.xMax - 4f, h);
                if (nameR.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel)
                {
                    cedEnemy = ((cedEnemy + (Event.current.delta.y > 0f ? 1 : -1)) % n + n) % n;
                    step = 1;
                    Event.current.Use();
                }
                var shown = CedSpawnOf(0, 0);
                Ui.Label(nameR, CedSpawnName(shown), 10, CedSpawnColor(shown), TextAnchor.MiddleCenter, true);
                var minus = new Rect(next.xMax + 6f, row.y, kw, h);
                var plus = new Rect(row.xMax - kw, row.y, kw, h);
                int dc = 0;
                if (DkKey(minus, "-", Ui.Neutral, false, 11)) dc = -1;
                if (DkKey(plus, "+", Ui.Neutral, false, 11)) dc = 1;
                cedEnemyCount = Mathf.Clamp(cedEnemyCount + dc, 1, 8);
                Ui.Label(new Rect(minus.xMax, row.y, plus.x - minus.xMax, h), "x" + cedEnemyCount, 11, CrtStyle.Ink, TextAnchor.MiddleCenter, true);
                if ((step != 0 || dc != 0) && cedPickKind == 3 && cedPick >= 0 && cedPick < l.Spawns.Length)
                {
                    CedPush();
                    l.Spawns[cedPick] = CedSpawnOf(l.Spawns[cedPick].X, l.Spawns[cedPick].Y);
                }
                return;
            }
            var nx = new Rect(row.xMax - kw, row.y, kw, h);
            if (DkKey(prev, "<", Ui.Neutral, false, 11)) step = -1;
            if (DkKey(nx, ">", Ui.Neutral, false, 11)) step = 1;
            var mid = new Rect(prev.xMax + 2f, row.y, nx.x - prev.xMax - 4f, h);
            if (cedTool == CellTool.Laser)
            {
                int n = CedLaserMoves.Length;
                cedLaserMove = ((cedLaserMove + step) % n + n) % n;
                Ui.Label(mid, "MOVE: " + CedLaserMoveNames[cedLaserMove], 10, CrtStyle.TrapRed, TextAnchor.MiddleCenter, true);
                if (step != 0 && cedPickKind == 1 && cedPick >= 0 && cedPick < l.SetTraps.Length && l.SetTraps[cedPick][0] == (int)TrapKind.Laser)
                {
                    CedPush();
                    l.SetTraps[cedPick] = CedLaserOf(l.SetTraps[cedPick][1], l.SetTraps[cedPick][2], l.SetTraps[cedPick][3], l.SetTraps[cedPick][4], l.SetTraps[cedPick][5]);
                }
            }
            else
            {
                int n = CedChestKinds.Length;
                cedChestKind = ((cedChestKind + step) % n + n) % n;
                var k = CedChestKinds[cedChestKind];
                Ui.Label(mid, CedChestName((int)k + 1) + " CHEST", 10, ChestInkOf(k).ToColor(), TextAnchor.MiddleCenter, true);
                if (step != 0 && cedPickKind == 2 && cedPick >= 0 && cedPick < l.Chests.Length)
                {
                    CedPush();
                    l.Chests[cedPick][0] = (int)k + 1;
                }
            }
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

        void DrawCedCanvas(Rect cell, CellLayout l)
        {
            float k = cell.width / CellLayouts.Cell;
            Func<float, float, float, float, Rect> At = (x, y, w, h) => new Rect(cell.x + x * k, cell.y + y * k, w * k, h * k);
            Func<float, float, float, Rect> Spot = (x, y, r) => At(x - r, y - r, r * 2f, r * 2f);

            Ui.Fill(cell, new Color(0.02f, 0.04f, 0.09f, 1f));
            for (int g = 50; g < CellLayouts.Cell; g += 50)
            {
                float a = g == 300 ? 0.14f : 0.05f;
                Ui.Fill(At(g, 0, 1f / k, CellLayouts.Cell), CrtStyle.Ink.WithAlpha(a));
                Ui.Fill(At(0, g, CellLayouts.Cell, 1f / k), CrtStyle.Ink.WithAlpha(a));
            }
            // keep-clear: the chest in the middle and the four door lanes
            Ui.Fill(At(260, 260, 80, 80), CrtStyle.Gold.WithAlpha(0.10f));
            Ui.Fill(At(250, 0, 100, 50), CrtStyle.Head.WithAlpha(0.10f));
            Ui.Fill(At(250, 550, 100, 50), CrtStyle.Head.WithAlpha(0.10f));
            Ui.Fill(At(0, 250, 50, 100), CrtStyle.Head.WithAlpha(0.10f));
            Ui.Fill(At(550, 250, 50, 100), CrtStyle.Head.WithAlpha(0.10f));
            if (l.Chest == 0)
                Ui.Label(At(260, 285, 80, 30), "CHEST", 9, CrtStyle.Gold.WithAlpha(0.5f), TextAnchor.MiddleCenter);

            foreach (var p in l.Pits)
                CedDrawPit(At, p, 1f);
            foreach (var w in l.Walls)
            {
                var r = At(w[0], w[1], w[2], w[3]);
                Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.55f));
                CrtKit.Frame(r, 1f, CrtStyle.Ink);
            }
            if (l.Chest != 0)  // (a set chest: its kind's colour in the middle, or crossed out for never)
            {
                var cr = At(270, 280, 60, 40);
                var cc = l.Chest > 0 ? ChestInkOf((ChestKind)(l.Chest - 1)).ToColor() : CrtStyle.Danger;
                Ui.Fill(cr, cc.WithAlpha(l.Chest > 0 ? 0.35f : 0.12f));
                CrtKit.Frame(cr, 2f, cc);
                if (l.Chest > 0)
                    Ui.Fill(At(270, 296, 60, 3), cc);
                Ui.Label(At(240, 322, 120, 16), CedChestName(l.Chest) + " CHEST", 9, cc, TextAnchor.MiddleCenter, true);
            }
            foreach (var s in l.Sleepers)
                Ui.Dot(Spot(s[0], s[1], 11f), CrtStyle.Head);
            float slotA = l.SetTraps.Length > 0 ? 0.3f : 1f;  // (set traps replace the slots: dimmed)
            foreach (var t in l.Traps)
            {
                Ui.Dot(Spot(t[0], t[1], 9f), CrtStyle.Danger.WithAlpha(slotA));
                if (t[2] == 1)
                    Ui.Dot(Spot(t[0], t[1], 14f), CrtStyle.Danger.WithAlpha(slotA), true);
            }
            for (int i = 0; i < l.SetTraps.Length; i++)
                CedDrawSetTrap(At, Spot, l, l.SetTraps[i], i == cedSetMove ? 0.75f : 1f);
            foreach (var p in l.Loot)
                Ui.Dot(Spot(p[0], p[1], 9f), CrtStyle.Gold);
            for (int i = 0; i < l.Chests.Length; i++)
                CedDrawChest(At, l.Chests[i], cedPickKind == 2 && cedPick == i, 1f);
            for (int i = 0; i < l.Spawns.Length; i++)
                CedDrawSpawn(Spot, l.Spawns[i], cedPickKind == 3 && cedPick == i, 1f);
            if (cedSel >= l.Walls.Length)
                cedSel = -1;
            if (cedSel >= 0)
            {
                var sw = l.Walls[cedSel];
                CrtKit.Frame(At(sw[0], sw[1], sw[2], sw[3]), 2f, CrtStyle.Gold);
                foreach (var cp in CedCorners(sw))
                {
                    var hr = Spot(cp.x, cp.y, 6f);
                    Ui.Fill(hr, CrtStyle.Gold);
                    CrtKit.Frame(hr, 1f, CrtStyle.Ink);
                }
            }
            CrtKit.Frame(cell, 2f, CrtStyle.Ink.WithAlpha(0.8f));

            // Mouse
            var e = Event.current;
            var m = e.mousePosition;
            bool over = cell.Contains(m);
            float lx = (m.x - cell.x) / k, ly = (m.y - cell.y) / k;
            int sx = CedSnapTo(lx), sy = CedSnapTo(ly), wx = CedWallSnapTo(lx), wy = CedWallSnapTo(ly);  // (spots, walls)

            if (e.type == EventType.MouseDown && over && GUI.enabled)
            {
                int corner = e.button == 0 && cedTool != CellTool.Erase && cedSel >= 0 ? CedCornerAt(l.Walls[cedSel], lx, ly) : -1;
                if (corner >= 0)
                {
                    CedPush();  // a corner of the selected wall: dragging it resizes the wall, the opposite corner stays
                    var cs = CedCorners(l.Walls[cedSel]);
                    cedCorner = corner;
                    cedAnchor = cs[3 - corner];
                }
                else if (e.button == 1 || (e.button == 0 && cedTool == CellTool.Erase))
                    CedErase(lx, ly);
                else if (e.button == 0 && CedSpotAt(l, lx, ly, out int ms, out int mi))
                {
                    CedPush();  // grab a spot: it follows the mouse until let go
                    cedMoveSet = ms;
                    cedMoveIdx = mi;
                }
                else if (e.button == 0 && cedTool != CellTool.Wall && (CedChestAt(l, lx, ly) >= 0 || CedSpawnAt(l, lx, ly) >= 0))
                {
                    CedPush();  // grab a chest or enemy spot: it follows the mouse; the pickers now change it
                    int ch = CedChestAt(l, lx, ly);
                    cedObjKind = cedPickKind = ch >= 0 ? 2 : 3;
                    cedObjMove = cedPick = ch >= 0 ? ch : CedSpawnAt(l, lx, ly);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = ch >= 0 ? new Vector2(l.Chests[ch][1], l.Chests[ch][2]) : new Vector2(l.Spawns[cedObjMove].X, l.Spawns[cedObjMove].Y);
                    if (ch >= 0)
                        cedChestKind = Mathf.Max(0, Array.IndexOf(CedChestKinds, (ChestKind)(l.Chests[ch][0] - 1)));
                    else
                    {
                        cedEnemy = CedEnemyIndexOf(l.Spawns[cedObjMove]);
                        cedEnemyCount = l.Spawns[cedObjMove].Count;
                    }
                }
                else if (e.button == 0 && cedTool != CellTool.Wall && CedSetAt(l, lx, ly) >= 0)
                {
                    CedPush();  // grab a set trap: it follows the mouse (a plate square by square); a click on a spike plate flips its phase
                    cedSetMove = CedSetAt(l, lx, ly);
                    if (l.SetTraps[cedSetMove][0] == (int)TrapKind.Laser)
                    {
                        cedPickKind = 1;
                        cedPick = cedSetMove;
                    }
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.SetTraps[cedSetMove][1], l.SetTraps[cedSetMove][2]);
                    cedSetMoved = false;
                }
                else if (e.button == 0 && cedTool != CellTool.Wall && CedPitAt(l, lx, ly) >= 0)
                {
                    CedPush();  // grab a pit: it follows the mouse square by square (a round one by 25s)
                    cedPitMove = CedPitAt(l, lx, ly);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.Pits[cedPitMove][0], l.Pits[cedPitMove][1]);
                }
                else if (e.button == 0 && cedTool == CellTool.RoundPit)
                {
                    cedSel = -1;
                    cedRounding = true;
                    cedLaserFrom = cedLaserTo = new Vector2(sx, sy);
                }
                else if (e.button == 0 && cedTool == CellTool.Chest)
                {
                    cedSel = -1;
                    CedPush();
                    l.Chests = CedAdd(l.Chests, new[] { (int)CedChestKinds[cedChestKind] + 1, sx, sy });
                    cedPickKind = 2;
                    cedPick = l.Chests.Length - 1;
                }
                else if (e.button == 0 && cedTool == CellTool.Enemy)
                {
                    cedSel = -1;
                    CedPush();
                    var sl = new List<SetSpawn>(l.Spawns) { CedSpawnOf(sx, sy) };
                    l.Spawns = sl.ToArray();
                    cedPickKind = 3;
                    cedPick = l.Spawns.Length - 1;
                }
                else if (e.button == 0 && cedTool == CellTool.Laser)
                {
                    cedSel = -1;
                    cedLasering = true;
                    cedLaserFrom = cedLaserTo = new Vector2(sx, sy);
                }
                else if (e.button == 0 && (cedTool == CellTool.Spikes || cedTool == CellTool.Slow || cedTool == CellTool.Pit))
                {
                    cedSel = -1;
                    cedPlating = true;
                    cedPlateFrom = cedPlateTo = CedSquareOf(lx, ly);
                }
                else if (e.button == 0 && cedTool == CellTool.Turret)
                {
                    cedSel = -1;
                    CedPush();
                    l.SetTraps = CedAdd(l.SetTraps, new[] { (int)TrapKind.Turret, sx, sy, 0, 0, 0 });
                }
                else if (e.button == 0 && cedTool == CellTool.Wall && !e.shift && CedWallAt(l, lx, ly) >= 0)
                {
                    CedPush();  // grab a wall (hold Shift to draw a new one over it)
                    cedWallIdx = CedWallAt(l, lx, ly);
                    cedSel = cedWallIdx;
                    cedWallGrab = new Vector2(wx, wy);
                    cedWallOrig = new Vector2(l.Walls[cedWallIdx][0], l.Walls[cedWallIdx][1]);
                }
                else if (e.button == 0)
                {
                    cedSel = -1;
                    if (cedTool == CellTool.Wall)
                    {
                        cedDragging = true;
                        cedFrom = cedTo = new Vector2(wx, wy);
                    }
                    else
                    {
                        CedPush();
                        var spot = new[] { sx, sy };
                        if (cedTool == CellTool.Sleeper) l.Sleepers = CedAdd(l.Sleepers, spot);
                        else if (cedTool == CellTool.Loot) l.Loot = CedAdd(l.Loot, spot);
                        else l.Traps = CedAdd(l.Traps, new[] { sx, sy, cedTool == CellTool.WallTrap ? 1 : 0 });
                    }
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
                    nx = Mathf.Clamp((int)cedSetOrig.x + ddx, Mathf.Max(0, -len), CellLayouts.Cell - Mathf.Max(0, len));
                    ny = Mathf.Clamp((int)cedSetOrig.y + ddy, Mathf.Max(0, -lenY), CellLayouts.Cell - Mathf.Max(0, lenY));
                    if (cedSetMoved || Mathf.Abs(lx - cedSetGrab.x) > 6f || Mathf.Abs(ly - cedSetGrab.y) > 6f)
                    {
                        t[3] = nx + len;
                        t[4] = ny + lenY;
                    }
                }
                else
                {
                    nx = Mathf.Clamp((int)cedSetOrig.x + Mathf.RoundToInt((lx - cedSetGrab.x) / tile) * tile, 0, CellLayouts.Cell - t[3]);
                    ny = Mathf.Clamp((int)cedSetOrig.y + Mathf.RoundToInt((ly - cedSetGrab.y) / tile) * tile, 0, CellLayouts.Cell - t[4]);
                }
                cedSetMoved |= Mathf.Abs(lx - cedSetGrab.x) > 6f || Mathf.Abs(ly - cedSetGrab.y) > 6f;
                if (cedSetMoved)
                {
                    t[1] = nx;
                    t[2] = ny;
                }
                if (e.type == EventType.MouseUp)
                {
                    if (!cedSetMoved && (t[0] == (int)TrapKind.Spike || t[0] == (int)TrapKind.Laser))
                    {
                        t[5] ^= 1;
                        cedNote = (t[0] == (int)TrapKind.Spike ? "Spike plate" : "Laser") + " on beat " + (t[5] == 0 ? "A" : "B") + ": the other beat runs half a cycle later.";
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
                pb[0] = pb.Length == 3 ? Mathf.Clamp(px, pb[2], CellLayouts.Cell - pb[2]) : Mathf.Clamp(px, 0, CellLayouts.Cell - pb[2]);
                pb[1] = pb.Length == 3 ? Mathf.Clamp(py, pb[2], CellLayouts.Cell - pb[2]) : Mathf.Clamp(py, 0, CellLayouts.Cell - pb[3]);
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
                {
                    var sp = l.Spawns[cedObjMove];
                    l.Spawns[cedObjMove] = sp.At(sx, sy);
                }
                if (e.type == EventType.MouseUp)
                    cedObjMove = -1;
                e.Use();
            }
            else if (cedRounding && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                cedLaserTo = new Vector2(lx, ly);
                if (e.type == EventType.MouseUp)
                {
                    cedRounding = false;
                    CedPush();
                    l.Pits = CedAdd(l.Pits, CedRoundPitOf(cedLaserFrom, cedLaserTo));
                }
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
                        l.SetTraps = CedAdd(l.SetTraps, CedLaserOf((int)cedLaserFrom.x, (int)cedLaserFrom.y, (int)cedLaserTo.x, (int)cedLaserTo.y, 0));
                        cedPickKind = 1;
                        cedPick = l.SetTraps.Length - 1;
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
                    if (cedTool == CellTool.Pit)
                        l.Pits = CedAdd(l.Pits, new[] { pl[1], pl[2], pl[3], pl[4] });
                    else
                        l.SetTraps = CedAdd(l.SetTraps, pl);
                }
                e.Use();
            }
            else if (cedCorner >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                l.Walls[cedSel] = CedWallOf(cedAnchor, new Vector2(wx, wy));
                if (e.type == EventType.MouseUp)
                    cedCorner = -1;
                e.Use();
            }
            else if (cedWallIdx >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                var wl = l.Walls[cedWallIdx];
                wl[0] = Mathf.Clamp((int)(cedWallOrig.x + wx - cedWallGrab.x), 0, CellLayouts.Cell - wl[2]);
                wl[1] = Mathf.Clamp((int)(cedWallOrig.y + wy - cedWallGrab.y), 0, CellLayouts.Cell - wl[3]);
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
                    l.Walls = CedAdd(l.Walls, CedWallOf(cedFrom, cedTo));
                }
                e.Use();
            }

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
                Ui.Label(new Rect(r.x, r.y - 16f, 120f, 14f), pl[3] + " x " + pl[4], 10, cedTool == CellTool.Pit ? CrtStyle.Ink : pl[0] == (int)TrapKind.Slow ? CrtStyle.TrapViolet : CrtStyle.TrapRed, TextAnchor.LowerLeft, true);
            }
            else if (cedRounding)
            {
                var rp = CedRoundPitOf(cedLaserFrom, cedLaserTo);
                CedDrawPit(At, rp, 0.6f);
                Ui.Label(new Rect(Spot(rp[0], rp[1], 0f).x - 40f, Spot(rp[0], rp[1], 0f).y - 7f, 80f, 14f), "r " + rp[2], 10, CrtStyle.Ink, TextAnchor.MiddleCenter, true);
            }
            else if (over && cedObjMove < 0 && cedTool == CellTool.RoundPit)
                CedDrawPit(At, new[] { sx, sy, 25 }, 0.35f);
            else if (over && cedObjMove < 0 && cedTool == CellTool.Chest)
                CedDrawChest(At, new[] { (int)CedChestKinds[cedChestKind] + 1, sx, sy }, false, 0.4f);
            else if (over && cedObjMove < 0 && cedTool == CellTool.Enemy)
                CedDrawSpawn(Spot, CedSpawnOf(sx, sy), false, 0.4f);
            else if (cedLasering)
            {
                CedDrawSetTrap(At, Spot, l, CedLaserOf((int)cedLaserFrom.x, (int)cedLaserFrom.y, (int)cedLaserTo.x, (int)cedLaserTo.y, 0), 0.6f);
                var lr = Spot(cedLaserTo.x, cedLaserTo.y, 0f);
                Ui.Label(new Rect(lr.x + 8f, lr.y - 18f, 80f, 14f), Mathf.RoundToInt((cedLaserTo - cedLaserFrom).magnitude) + " px", 10, CrtStyle.TrapRed, TextAnchor.LowerLeft, true);
            }
            else if (over && cedSetMove < 0 && cedPitMove < 0 && cedTool == CellTool.Pit)
            {
                var sq = CedSquareOf(lx, ly);
                var pl = CedPlateOf(cedTool, sq, sq);
                CedDrawPit(At, new[] { pl[1], pl[2], pl[3], pl[4] }, 0.35f);
            }
            else if (over && cedSetMove < 0 && cedTool == CellTool.Laser)
                Ui.Dot(Spot(sx, sy, 6f), CrtStyle.TrapRed.WithAlpha(0.5f));
            else if (over && cedSetMove < 0 && (cedTool == CellTool.Spikes || cedTool == CellTool.Slow))
            {
                var sq = CedSquareOf(lx, ly);
                CedDrawSetTrap(At, Spot, l, CedPlateOf(cedTool, sq, sq), 0.35f);
            }
            else if (over && cedSetMove < 0 && cedTool == CellTool.Turret)
                CedDrawSetTrap(At, Spot, l, new[] { (int)TrapKind.Turret, sx, sy, 0, 0, 0 }, 0.45f);
            else if (over && cedTool != CellTool.Wall && cedTool != CellTool.Erase)
                Ui.Dot(Spot(sx, sy, 9f), (cedTool == CellTool.Sleeper ? CrtStyle.Head : cedTool == CellTool.Loot ? CrtStyle.Gold : CrtStyle.Danger).WithAlpha(0.5f));
            if (over)
                Ui.Label(new Rect(cell.x + 6f, cell.yMax - 20f, 140f, 16f), sx + ", " + sy, 10, Ui.Muted);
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
