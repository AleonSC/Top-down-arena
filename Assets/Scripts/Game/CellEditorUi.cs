using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor (F1 > LABS > CELL EDITOR): pick any of the grid cell layouts (`CellLayouts.All`), see it at full size and
    /// drag out walls and place traps, pits, chests and enemies, right click to remove. SAVE puts every edit
    /// into the game for the rooms built from then on and writes CellLayoutEdits.txt (`CellLayoutEdits`; in the Unity editor `LayoutFold` writes it into
    /// the code). Numbers are cell-local, 0..600, snapped to 10. SPIKES / SLOW drag out a plate on whole floor squares and TURRET
    /// clicks one in (shown in the wall it goes into): a room built over the cell gets exactly its set traps (`CellLayout.SetTraps`).
    public partial class ArenaApp
    {
        enum CellTool { Wall, Select, Spikes, Slow, Turret, Laser, Pit, Chest, Enemy, Stamp, Odds, Trapdoor, Camera, Plate, Door, Wire, Lever, Node, LowWall }  // (Camera..Lever: CellEditorWiring.cs)  // (the tiles: CellEditorPanels.cs)

        /// The LASER tool's motions (`CellLayout.LaserStill` / `LaserSweep` / `LaserSpin`, amount): for a new laser and the one last clicked.
        static readonly int[][] CedLaserMoves = { new[] { 0, 0 }, new[] { 1, 100 }, new[] { 1, 200 }, new[] { 1, -100 }, new[] { 1, -200 }, new[] { 2, 1 }, new[] { 2, -1 } };
        static readonly string[] CedLaserMoveNames = { "STILL", "SWEEP +100", "SWEEP +200", "SWEEP -100", "SWEEP -200", "SPIN CW", "SPIN CCW" };

        /// The ENEMY tool's spawn at (x, y): a faction role (`cedEnemy` below FactionRoles.Count, FactionRoles.cs), RANDOM (a random role
        /// for each enemy, `CedRandomEnemy`) or one kind; its ASLEEP radius and NOTHING chance.
        SetSpawn CedSpawnOf(int x, int y) => (cedEnemy < FactionRoles.Count ? SetSpawn.RoleAt((FactionRole)cedEnemy, x, y, cedEnemyCount)
            : cedEnemy == CedRandomEnemy ? SetSpawn.RandomAt(x, y, cedEnemyCount)
            : new SetSpawn(CedEnemies[cedEnemy - CedKind0], x, y, cedEnemyCount)).WithWake(cedEnemyWake).WithNothing(cedNothing);

        /// The ENEMY tool's RANDOM (after the faction roles) and its first single kind.
        const int CedRandomEnemy = FactionRoles.Count, CedKind0 = FactionRoles.Count + 1;

        /// NOTHING's steps (owner Dec 4): the % chance each enemy or a chest is left out as the room is built.
        const int CedNothingStep = 5, CedNothingMax = 95;
        static string CedNothingName(int n) => n <= 0 ? "NEVER" : n + "% NONE";

        /// ASLEEP's steps: off (wakes with its room) or a wake radius in design px (`SetSpawn.Wake`).
        const int CedWakeStep = 50, CedWakeMax = 600;
        static string CedWakeName(int wake) => wake <= 0 ? "OFF (WAKES WITH ROOM)" : "RADIUS " + wake;

        /// The ENEMY tool's index for a spawn (the faction roles first, then every kind).
        static int CedEnemyIndexOf(SetSpawn s) => s.Random ? CedRandomEnemy : s.Basic ? (int)s.Role : Mathf.Max(0, Array.IndexOf(CedEnemies, s.Type)) + CedKind0;

        /// How many kinds the ENEMY tool steps through.
        static int CedEnemyKinds => CedEnemies.Length + CedKind0;

        /// A set spawn's name and colour on the canvas and picker: a faction role in gold (its kind is the faction's, picked as the room is built).
        static string CedSpawnName(SetSpawn s) => !s.Basic ? Defs.Get(s.Type).Name : s.Random ? "RANDOM" : s.Role == FactionRole.Basic ? "BASIC" : "F: " + FactionRoles.Name(s.Role).ToUpperInvariant();

        /// The picker's name for a spawn: a faction role spelled out.
        static string CedSpawnKind(SetSpawn s) => s.Random ? "FACTION RANDOM" : s.Basic ? "FACTION " + FactionRoles.Name(s.Role).ToUpperInvariant() : CedSpawnName(s);
        static Color CedSpawnColor(SetSpawn s) => s.Basic ? CrtStyle.Gold : Defs.Get(s.Type).Color.ToColor();

        /// The kinds the CHEST tool places (`CellLayout.Chests`).
        static readonly ChestKind[] CedChestKinds = { ChestKind.Generic, ChestKind.Vector, ChestKind.Upgrade, ChestKind.Piece, ChestKind.Buildable, ChestKind.Gadget, ChestKind.Relic };

        /// The Cell Editor's CHEST tool's codes (a chest row's first number): the kinds above, then RANDOM (`CellLayout.ChestRandom`, owner Dec 4).
        static readonly int[] CedChestCodes = { (int)ChestKind.Generic + 1, (int)ChestKind.Vector + 1, (int)ChestKind.Upgrade + 1, (int)ChestKind.Piece + 1, (int)ChestKind.Buildable + 1, (int)ChestKind.Gadget + 1, (int)ChestKind.Relic + 1, CellLayout.ChestRandom };

        /// A chest code's ink: its kind's, RANDOM gold.
        static Color CedChestInk(int code) => code == CellLayout.ChestRandom ? CrtStyle.Gold : ChestInkOf((ChestKind)(code - 1)).ToColor();

        /// The CHEST tool's chest at (x, y): its code and NOTHING chance.
        int[] CedChestOf(int x, int y) => CellLayouts.Chest(CedChestCodes[cedChestKind], x, y, cedNothing);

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
        int cedChestKind;                           // the CHEST tool's kind (index in CedChestCodes)
        int cedNothing;                             // the CHEST and ENEMY tools' NOTHING chance (%: each chest or enemy left out)
        int cedEnemyWake;                            // the ENEMY tool's ASLEEP radius (design px; 0: wakes with its room)
        int cedEnemy, cedEnemyCount = 3;            // the ENEMY tool's kind (below FactionRoles.Count: a faction role, 0 Basic; k: CedEnemies[k - FactionRoles.Count]) and how many
        int cedObjMove = -1, cedObjKind;            // a chest (2) or enemy spot (3) being dragged, grabbed at cedSetGrab from cedSetOrig

        /// A chest kind's short name (kind + 1, as a chest spot holds it).
        static string CedChestName(int c) => c == CellLayout.ChestRandom ? "RANDOM" : c == (int)ChestKind.Buildable + 1 ? "BUILD" : ((ChestKind)(c - 1)).ToString().ToUpperInvariant();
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
        Vector2 cedFrom, cedTo;                     // a wall being dragged, cell-local
        string cedNote = "";
        int cedCorner = -1;                         // a corner being dragged (0 top left, 1 top right, 2 bottom left, 3 bottom right)
        Vector2 cedAnchor;                          // ...and the opposite corner, which stays put
        readonly int[] cedOdds = { 40, 30, 20 };   // the ODDS tool's chances (spike, slow, pit %; the rest is empty)
        bool cedPlating;                            // a spike plate or slow field being dragged out, from the floor square cedPlateFrom
        Vector2 cedPlateFrom, cedPlateTo;
        int cedSetMove = -1;                        // a set trap being dragged (its index in SetTraps), grabbed at cedSetGrab from cedSetOrig
        Vector2 cedSetGrab;
        Vector2 cedSetOrig;
        bool cedSetMoved;
        int cedPitMove = -1;                        // a pit being dragged (its index in Pits), grabbed at cedSetGrab from cedSetOrig
        bool cedLasering;                           // a laser being dragged out, from cedLaserFrom (cell-local, snapped to 25)
        Vector2 cedLaserFrom, cedLaserTo;
        bool cedLowing;                             // a low wall being dragged out, from cedLowFrom (on the 25 grid)
        Vector2 cedLowFrom, cedLowTo;
        int cedLowMove = -1;                        // a low wall being dragged (its index in LowWalls), grabbed at cedSetGrab from cedSetOrig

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
                OpenLayoutFolder();
        }

        void OpenLayoutFolder() => OpenFolder(Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts", "Core")) : Application.persistentDataPath);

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
            CedLoadPrefs();  // (the tab, cell, tool and switches as they were left: CellEditorPrefs.cs)
            CedResetDrag();
            cedNote = "";
            cedLines.Clear();
            cedUnsavedGen = -1;
            // Unsaved cells stay as you left them (X or Esc drops nothing: the other tabs' plans were kept already), with their UNDO.
            // In the Cell Editor mode every edit is in everyone's game already, and another player's may have come in since: start afresh.
            bool keep = !game.CellEdOn && cedWork != null && cedWork.Length == CellLayouts.All.Length;
            if (!keep)
            {
                cedWork = new CellLayout[CellLayouts.All.Length];
                cedUndo.Clear();
                cedRedo.Clear();
                cedHistory.Clear();
                cedWholeOn = false;
            }
            else
            {
                if (!CedWholeDirty)
                    cedWholeOn = false;
                int n = 0;
                for (int i = 0; i < cedWork.Length; i++)
                    if (CedDirtyNow(i)) n++;
                if (cedWholeOn)
                    cedNote = "Your room drawing is as you left it: SAVE TO ROOM keeps it.";
                else if (n > 0)
                    cedNote = n + " unsaved cell" + (n == 1 ? " is" : "s are") + " as you left " + (n == 1 ? "it" : "them") + " (EDITED in the list): SAVE keeps " + (n == 1 ? "it" : "them") + ", MORE > REVERT drops one.";
            }
            cellEditorOpen = true;
        }

        int cedUnsavedGen = -1;
        bool cedUnsaved;

        /// Anything not saved on any tab (asked once per cache generation, `CedGen`): the UNSAVED tag by the X.
        bool CedAnyUnsaved()
        {
            int gen = CedGen();
            if (gen == cedUnsavedGen)
                return cedUnsaved;
            cedUnsavedGen = gen;
            bool any = cedTested || CedWholeDirty || RdDirty || rdCellsTouched || HubAnyDirty || CoreAnyDirty || ArenaAnyDirty;
            for (int i = 0; !any && cedWork != null && i < cedWork.Length && i < CellLayouts.All.Length; i++)
                any = CedDirty(i) || CellLayoutEdits.IsNew(i);
            return cedUnsaved = any;
        }

        CellLayout CedLayout()
        {
            if (cedWholeOn && cedWhole != null)
                return cedWhole;  // (a whole room being drawn: RoomWholeUi.cs)
            if (CellLayouts.All.Length == 0)  // (the clean slate, Docs/CleanSlate.md, or your last new cell deleted: a blank one to start from)
            {
                int i = CellLayoutEdits.AddNew(CellGen.Empty("Cell"), "Cell");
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
            cedWireRow = null;  // (WIRE's pick was the old layout's)
            cedWireFrom = -1;
            CedEditBump();
        }

        /// Whether cell `i` has unsaved changes, exactly (SAVE, TEST: a layout's line written out twice).
        bool CedDirtyNow(int i) => cedWork != null && i < cedWork.Length && cedWork[i] != null && CellLayoutEdits.Line(cedWork[i]) != CellLayoutEdits.Line(CellLayouts.All[i]);

        /// The same for drawing (the list's EDITED tags, SAVE lit), asked for every cell on every GUI event: each layout's line is kept
        /// (`cedLines`, by object) until a click or key may have changed one (`CedGen`); the open cell's is written once an event.
        bool CedDirty(int i)
        {
            if (cedWork == null || i >= cedWork.Length || cedWork[i] == null)
                return false;
            int gen = CedGen();
            if (gen != cedLinesGen)
            {
                cedLines.Clear();
                cedLinesGen = gen;
            }
            string w;
            if (i == cedIndex && !cedWholeOn)
            {
                if (cedOpenLine == null || cedOpenLineOf != cedWork[i])
                {
                    cedOpenLine = CellLayoutEdits.Line(cedWork[i]);
                    cedOpenLineOf = cedWork[i];
                }
                w = cedOpenLine;
            }
            else
                w = CedLineOf(cedWork[i]);
            return w != CedLineOf(CellLayouts.All[i]);
        }

        readonly Dictionary<CellLayout, string> cedLines = new Dictionary<CellLayout, string>();
        int cedLinesGen = -1;
        string cedOpenLine;         // the open cell's working copy as a line, for this GUI event
        CellLayout cedOpenLineOf;

        string CedLineOf(CellLayout l)
        {
            if (!cedLines.TryGetValue(l, out string line) || !line.StartsWith(l.Name + "\t", StringComparison.Ordinal))  // (a rename changes the line)
                cedLines[l] = line = CellLayoutEdits.Line(l);
            return line;
        }

        int cedGen, cedGenStamp = -1;
        bool cedGenBump;
        float cedGenT;

        /// The editor's cache generation: a new one after a click or a key (anything may have changed), and twice a second whatever
        /// happens (an edit from another machine). Drags, repaints and the wheel keep it: only the open cell changes under those.
        int CedGen()
        {
            var e = Event.current;
            int stamp = Time.frameCount * 64 + (e != null ? (int)e.rawType : 63);
            if (stamp != cedGenStamp)
            {
                if (cedGenBump || Time.unscaledTime >= cedGenT)
                {
                    cedGen++;
                    cedGenT = Time.unscaledTime + 0.5f;
                }
                cedGenStamp = stamp;
                cedGenBump = false;
                cedOpenLine = null;
            }
            if (e != null && (e.rawType == EventType.MouseDown || e.rawType == EventType.MouseUp || e.rawType == EventType.KeyDown))
                cedGenBump = true;
            return cedGen;
        }

        int cedEditGen;

        /// The open layout changed outside a click or key (an edit from another machine, an UNDO step): the cached checks below
        /// (problems, the whole room's UNSAVED) are worked out again. CedPush and CedCommitGrab call it; so may a remote edit.
        public void CedEditBump() => cedEditGen++;

        /// The key the editor's cached checks are kept under: a new one after a click or key (`CedGen`) or an edit (`CedEditBump`);
        /// -1 while a drag is on (the layout changes under the mouse: worked out every event).
        long CedCheckKey() => CedDragOn ? -1L : ((long)CedGen() << 32) | (uint)cedEditGen;

        List<CellProblem> cedProbs;
        CellLayout cedProbsOf;
        bool cedProbsWhole;
        long cedProbsKey = -1L;

        /// The open layout's problems (the canvas's red rings, the strip, the chip), worked out once per `CedCheckKey`.
        List<CellProblem> CedProblems(CellLayout l)
        {
            long key = CedCheckKey();
            if (key < 0 || key != cedProbsKey || cedProbsOf != l || cedProbsWhole != cedWholeOn || cedProbs == null)
            {
                cedProbs = cedWholeOn ? RoomWhole.Problems(cedWholeShape, l) : CellLayoutEdits.ProblemsAt(l);
                cedProbsOf = l;
                cedProbsWhole = cedWholeOn;
                cedProbsKey = key;
            }
            return cedProbs;
        }

        readonly Dictionary<CellLayout, bool> cedHasProbs = new Dictionary<CellLayout, bool>();
        long cedHasProbsKey = -1L;

        /// Whether a cell in the list has problems (its "!" tag), kept per `CedCheckKey`.
        bool CedHasProblems(CellLayout l)
        {
            long key = CedCheckKey();
            if (key < 0 || key != cedHasProbsKey)
            {
                cedHasProbs.Clear();
                cedHasProbsKey = key;
            }
            if (!cedHasProbs.TryGetValue(l, out bool has))
                cedHasProbs[l] = has = CellLayoutEdits.ProblemsAt(l).Count > 0;
            return has;
        }

        void CedPush()
        {
            CedCommitGrab();
            cedDeleted = null;  // (an edit since: UNDO undoes it, not the delete)
            CedEditBump();
            cedUndo.Add(CellLayoutEdits.Clone(CedLayout()));
            cedRedo.Clear();
            if (cedUndo.Count > 60)
                cedUndo.RemoveAt(0);
        }

        CellLayout cedPending;  // the layout as a grab began: an UNDO step once the grab changed something (a click that moves nothing adds none)

        /// A grab starts (a thing picked up, a corner, a handle, a pick): UNDO gets a step only if it changes the layout.
        void CedPushGrab()
        {
            CedCommitGrab();
            cedPending = CellLayoutEdits.Clone(CedLayout());
        }

        /// The grab is over (mouse up) or another edit begins: its snapshot becomes an UNDO step if the layout changed.
        void CedCommitGrab()
        {
            if (cedPending == null)
                return;
            var was = cedPending;
            cedPending = null;
            if (CellLayoutEdits.Line(was) == CellLayoutEdits.Line(CedLayout()))
                return;
            CedEditBump();
            cedDeleted = null;
            cedUndo.Add(was);
            cedRedo.Clear();
            if (cedUndo.Count > 60)
                cedUndo.RemoveAt(0);
        }

        /// A drag in progress on the canvas (drawing, moving, resizing, boxing).
        bool CedDragOn => cedDragging || cedWallIdx >= 0 || cedCorner >= 0 || cedPlating || cedSetMove >= 0 || cedPitMove >= 0 || cedLowMove >= 0 || cedLowing || cedLasering
            || cedObjMove >= 0 || cedShiftMove >= 0 || cedBoxing || cedGroupMove || cedPanning;

        /// Escape mid-drag: the drag is dropped and a thing being moved goes back where it was; the selection stays.
        void CedCancelDrag()
        {
            if (cedPending != null)
            {
                CedReplace(cedPending);
                cedPending = null;
            }
            if (cedGroupMove && cedGroupBoxes != null)
            {
                cedBoxes.Clear();
                cedBoxes.AddRange(cedGroupBoxes);
            }
            cedDragging = false; cedWallIdx = -1; cedCorner = -1; cedPlating = false; cedSetMove = -1; cedPitMove = -1;
            cedLasering = false; cedObjMove = -1; cedShiftMove = -1; cedShiftHandle = false; cedShiftFloor = false;
            cedBoxing = false; cedGroupMove = false; cedPanning = false;
            if (cedSelKind != CedThing.None && cedSelIdx >= CedCount(CedLayout(), cedSelKind))
                CedSelect(CedThing.None, -1);
            cedNote = "Drag cancelled.";
        }

        void CedSave()
        {
            if (game.CellEdOn && !session.IsHost)
            {
                cedNote = "Only the host saves in the Cell Editor mode: your edits are already in everyone's game.";
                return;
            }
            if (cedWholeOn)
                CedWholeSave();  // (SAVE TO ROOM: RoomWholeUi.cs)
            else
                CedSaveCells();
        }

        /// SAVE's work: every changed or new cell (and the rooms) to the files, folded into the code in the Unity editor. A cell with a
        /// problem (a walled door, a chest in a wall: the celllayouts suite would fail the next PR) is skipped, the rest saved.
        void CedSaveCells()
        {
            CedLayout();  // (cedWork sized to the pile)
            var skip = new List<string>();
            string firstWhy = "";
            for (int i = 0; i < cedWork.Length; i++)
            {
                var w = CedDirtyNow(i) ? cedWork[i] : CellLayoutEdits.IsEdited(i) ? CellLayouts.All[i] : null;
                if (w != null && CellLayoutEdits.ProblemsAt(w).Count > 0)
                {
                    skip.Add(CellLayouts.All[i].Name);
                    if (firstWhy.Length == 0) firstWhy = CellLayouts.All[i].Name + " has " + CellLayoutEdits.Problems(w)[0];
                }
            }
            if (RdDirty)
                RdSave();  // (the rooms go with the cells: a room's tier variants live on its cells)
            int n = 0;
            for (int i = 0; i < cedWork.Length; i++)
                if ((CedDirtyNow(i) || CellLayoutEdits.IsNew(i)) && !skip.Contains(CellLayouts.All[i].Name))
                {
                    if (CedDirtyNow(i)) CellLayoutEdits.Set(i, cedWork[i]);
                    n++;
                }
            try
            {
                CellLayoutEdits.Save(CellEditPath, skip);
                bool any = n > 0 || cedTested;
                cedTested = false;
                string where = FoldIntoCode(LayoutFold.CellCode, CellEditPath, LayoutFold.Cells, CellLayoutEdits.Folded) ?? CellLayoutEdits.FileName;
                string skipped = skip.Count == 0 ? "" : " Skipped " + string.Join(", ", skip.ToArray()) + " (" + firstWhy + "): fix it and SAVE again.";
                cedNote = skip.Count > 0 && n == 0 ? "Not saved: " + firstWhy + ". Fix it first (or REVERT / DELETE it)."
                    : !any ? "Nothing new to save." + skipped
                    : "Saved " + n + " layout" + (n == 1 ? "" : "s") + " to " + where + "." + (skip.Count > 0 ? skipped : " New rooms use them; your cells are in every room's picker.");
            }
            catch (Exception e)
            {
                cedNote = "Couldn't write the file: " + e.Message;
            }
        }

        /// TEST: apply the edits in this game (not saved) and build this layout as a single cell in the run, standing you in it.
        void CedTestCell()
        {
            if (game.CellEdOn && !cedWholeOn)
            {
                CedApplyAll();  // (the Cell Editor mode: edits are live already, on every room using the cell, for everyone)
                game.CellEdRebuild();
                cedNote = "Live: every room using this cell already shows it, for everyone.";
                return;
            }
            if (cedWholeOn)
            {
                CedWholeTest();
                return;
            }
            CedApplyAll();
            var l = CedLayout();
            int set = l.ActiveSet >= 0 && l.ActiveSet < l.Sets.Length ? l.ActiveSet + 1 : 0;  // (the set on the canvas: Docs/CellContentSets.md)
            string why = game.DevTestCells(PieceShape.Mono, 0, new[] { new CellLayouts.CellPlan { Layout = cedIndex, Rot = cedRot, Set = set } });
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
                if (CedDirtyNow(i))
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
            var was = cedMirrorX || cedMirrorY ? CellLayoutEdits.Clone(CedLayout()) : null;
            if (!CedEraseOne(x, y))
                return false;
            if (was != null)
                CedEraseTwins(was, CedLayout());  // (MIRROR on: its mirror twins go too, CellEditorMirror.cs)
            return true;
        }

        bool CedEraseOne(float x, float y)
        {
            var l = CedLayout();
            CedSelect(CedThing.None, -1);
            if (l.Node != null && CedShow(CedLayer.Chests) && !CedShapeLocked && Mathf.Abs(l.Node[0] - x) <= 26f && Mathf.Abs(l.Node[1] - y) <= 26f)
            {
                CedPush();
                l.Node = null;  // (the NODE spot: Docs/NodeRooms.md)
                return true;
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
                if (st == cedWireFrom) CedWirePickAt(l, -1);  // (WIRE's plate or lever goes)
                l.SetTraps = CedRemove(l.SetTraps, st);
                return true;
            }
            if (CedShapeLocked)
                return false;  // (a tier variant: walls and pits are BASE's)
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
            int lw = CedShow(CedLayer.Walls) ? CedLowAt(l, x, y) : -1;
            if (lw >= 0)
            {
                CedPush();
                l.LowWalls = CedRemove(l.LowWalls, lw);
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

        /// The newest set trap under a cell-local point (a plate's box, a turret's spot or where it sits in the wall), or -1.
        static int CedSetAt(CellLayout l, float x, float y)
        {
            for (int i = l.SetTraps.Length - 1; i >= 0; i--)
            {
                var t = l.SetTraps[i];
                if (Wiring.IsPoint(t[0]))
                {
                    float dx = t[1] - x, dy = t[2] - y;
                    if (dx * dx + dy * dy <= 16f * 16f)
                        return i;
                    if (RoomTraps.SnapInCell(l.Walls, t[1], t[2], out V2 at, out _) && (at.X - x) * (at.X - x) + (at.Y - y) * (at.Y - y) <= 16f * 16f)
                        return i;
                }
                else if (Wiring.TwoPoint(t[0]))
                {
                    if (new V2(x, y).DistanceToSegment(new V2(t[1], t[2]), new V2(t[3], t[4])) <= (t[0] == (int)TrapKind.Door ? 14f : 10f))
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
            if (tool == CellTool.Plate)  // (a pressure plate, no wire yet: Wiring.cs)
                return Wiring.Plate(x0 * t, y0 * t, w * t, h * t);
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

        /// The newest low wall under a cell-local point (a little slack: they're thin), or -1.
        static int CedLowAt(CellLayout l, float x, float y)
        {
            var a = l.LowWalls ?? new int[0][];
            for (int i = a.Length - 1; i >= 0; i--)
                if (x >= a[i][0] - 4 && x <= a[i][0] + a[i][2] + 4 && y >= a[i][1] - 4 && y <= a[i][1] + a[i][3] + 4)
                    return i;
            return -1;
        }

        /// The low wall a drag from `a` to `b` makes (LowWalls.cs): half a square thick on the side the drag leans to, 1 to 4 squares long, inside the cell.
        int[] CedLowOf(Vector2 a, Vector2 b)
        {
            int t = Game.LowWallThick, dx = (int)(b.x - a.x), dy = (int)(b.y - a.y);
            bool tall = Math.Abs(dy) > Math.Abs(dx);
            int len = Mathf.Clamp(Math.Abs(tall ? dy : dx), CellWallSnap, Game.LowWallLongest), w = tall ? t : len, h = tall ? len : t;
            return new[] { Mathf.Clamp((int)a.x - (dx < 0 ? w : 0), 0, CedFW - w), Mathf.Clamp((int)a.y - (dy < 0 ? h : 0), 0, CedFH - h), w, h };
        }

        /// The same low wall turned a quarter about its middle, on the 25 grid and inside the cell.
        int[] CedLowTurn(int[] r)
        {
            int x = r[0] + (r[2] - r[3]) / 2, y = r[1] + (r[3] - r[2]) / 2;
            return new[] { Mathf.Clamp(Mathf.FloorToInt(x / (float)CellSnap) * CellSnap, 0, CedFW - r[3]), Mathf.Clamp(Mathf.FloorToInt(y / (float)CellSnap) * CellSnap, 0, CedFH - r[2]), r[3], r[2] };
        }

        /// A low wall on the canvas: thinner and dimmer than a wall, a dashed rail down its middle.
        static void CedDrawLow(Func<float, float, float, float, Rect> At, int[] w, float a)
        {
            var r = At(w[0], w[1], w[2], w[3]);
            Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.22f * a));
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.8f * a));
            bool tall = r.height > r.width;
            float len = Mathf.Max(r.width, r.height) - 8f;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 14f));
            for (int i = 0; i < n; i++)
            {
                float at = 4f + len * (i + 0.2f) / n, on = len * 0.6f / n;
                Ui.Fill(tall ? new Rect(r.center.x - 0.75f, r.y + at, 1.5f, on) : new Rect(r.x + at, r.center.y - 0.75f, on, 1.5f), CrtStyle.Head.WithAlpha(0.9f * a));
            }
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

        /// The walls a drag makes: the one wall, or with HOLLOW the four round it (as thick as THICK / THIN).
        int[][] CedWallsOf(Vector2 a, Vector2 b)
        {
            var w = CedWallOf(a, b);
            return cedHollow ? CellLayoutEdits.HollowBox(w[0], w[1], w[2], w[3], cedThin ? CellThinWall : CellMinWall) : new[] { w };
        }

        int cedTab;  // 0 cells, 1 rooms (RoomDesignerUi.cs), 2 arenas (CellEditorArenas.cs: hunt hub, grid core, boss arenas; 3 and 4 open its core and boss kinds)
        static readonly string[] CedTabNames = { "CELLS", "ROOMS", "ARENAS" };
        bool cedTested;  // layouts were applied by a test without SAVE

        void DrawCellEditor()
        {
            if (cedTab > 2)  // (the old tab numbers: GRID CORE and BOSS ARENAS are kinds of ARENAS now)
            {
                arKind = cedTab - 2;
                cedTab = 2;
            }
            CedKeepPrefs();  // (CellEditorPrefs.cs)
            var panel = DevPanel;
            CedPopCapture();
            var body = DkWindow(panel, "CELL EDITOR", "", () => cellEditorOpen = false, CrtStyle.Gold);
            var help = new Rect(panel.xMax - 92f, panel.y + 16f, 32f, 30f);
            if (DkTintKey(help, "?", CrtStyle.Head, cedPop == CedPop.Help, 14))
                cedPop = cedPop == CedPop.Help ? CedPop.None : CedPop.Help;
            if (CedAnyUnsaved() && !(game.CellEdOn && !session.IsHost))  // (closing keeps the edits; quitting the game doesn't)
                DkTag(DkTagAt(help.x - 8f, help.y + 8f, "UNSAVED", 9, 14f), "UNSAVED", CrtStyle.Gold, 9);
            var tabs = DkStack.Cells(new Rect(body.x, body.y - 6f, 3 * 150f + 16f, 28f), 3, 8f);
            int litTab = cedWholeOn && cedTab == 0 ? 1 : cedTab;  // (a whole room is drawn for the ROOMS tab: RoomWholeUi.cs)
            for (int i = 0; i < 3; i++)
                if (DkChoice(tabs[i], CedTabNames[i], litTab == i, CrtStyle.Gold) && litTab != i)
                {
                    if (cedWholeOn && cedTab == 0)
                    {
                        if (CedWholeDirty) { cedNote = "Unsaved changes: SAVE TO ROOM or BACK first."; continue; }
                        CedCloseWhole();
                    }
                    cedTab = i;
                    if (i == 1)
                        CedApplyAll();  // (TEST on the ROOMS tab builds what the game would: your cell edits too)
                    CedResetDrag();
                    ArResetDrag();
                    cedPop = CedPop.None;
                }
            if (DkTintKey(new Rect(body.xMax - 150f, body.y - 6f, 150f, 28f), "THIS ROOM", CrtStyle.Head, false, 11))
                CedLoadHere();
            body = new Rect(body.x, body.y + 30f, body.width, body.height - 30f);
            if (cedTab == 1)
                DrawCedRooms(body);
            else if (cedTab == 2)
                DrawCedArenaTab(body);
            else
                DrawCedCells(body);
            CedPopRelease();
            switch (cedPop)  // (the open popover, on top of everything)
            {
                case CedPop.Help: DrawCedHelp(); break;
                case CedPop.Roll: if (cedTab == 0) DrawCedRollPop(CedLayout()); break;
                case CedPop.Shape: if (cedTab == 0) DrawCedShapePop(); break;
                case CedPop.Pick: if (cedTab == 2) DrawArPicker(); break;
                case CedPop.None: break;
                default: DrawCedMenu(); break;
            }
        }

        int cedRot;  // the quarter turns TEST LAYOUT builds the cell with

        /// THIS ROOM: open what you stand in. A grid cell opens its layout and turn (and the ROOMS tab its piece's shape), the core its floor plan, the hub its floor plan.
        void CedLoadHere()
        {
            var at = game.DevRoomHere();
            string why = at.Why;
            CedResetDrag();
            ArResetDrag();
            if (game.ArenaIndexUp >= 0)  // (in a boss's arena: that arena)
            {
                arenaIndex = game.ArenaIndexUp;
                arenaUndo.Clear();
                arenaRedo.Clear();
                cedTab = 2;
                arKind = 2;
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
                CedStashHistory();
                cedIndex = at.Plan.Layout;
                cedRot = at.Plan.Rot;
                CedLoadHistory();
                cedTab = 0;
                cedNote = (at.Surprise.Length > 0 ? at.Surprise + " surprise room. " : "") + "This cell: " + CellLayouts.All[cedIndex].Name + (cedRot > 0 ? ", turned " + cedRot * 90 + "°" : "") + ".";
                return;
            }
            if (at.Kind == Game.DevRoomKind.Core)
            {
                if (CoreLayouts.Get(at.Core) == null)
                    why = "The core has no floor plan yet: ARENAS, MORE, NEW CORE PLAN makes one.";
                else
                {
                    coreIndex = (int)at.Core;
                    coreUndo.Clear();
                    coreRedo.Clear();
                    cedTab = 2;
                    arKind = 1;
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
                    hubRedo.Clear();
                    cedTab = 2;
                    arKind = 0;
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
            CedKeepBaseShape();  // (a tier variant: walls and pits stay BASE's: RoomWholeUi.cs)
            var l = CedLayout();
            CedKeys(l);
            l = CedLayout();

            const float listW = 176f;
            float canvasSize = body.height - 28f - 22f;  // (one bar over the canvas and the problem strip under it: the canvas takes the rest)
            var listArea = new Rect(body.x, body.y, listW, body.height);
            float mx = listArea.xMax + 10f;
            var bar = new Rect(mx, body.y, canvasSize, 24f);
            var cell = new Rect(mx, body.yMax - canvasSize, canvasSize, canvasSize);
            var right = new Rect(cell.xMax + 14f, body.y, body.xMax - cell.xMax - 14f, body.height);
            var acts = new Rect(right.x, right.yMax - 58f, right.width, 58f);
            if (cedWholeOn)  // (a whole room: the canvas takes the list's place too, sized to the room's shape)
            {
                bar = new Rect(body.x, body.y, cell.xMax - body.x, 24f);
                cell = CedWholeCanvasRect(new Rect(body.x, bar.yMax + 6f, bar.width, body.yMax - bar.yMax - 6f - 22f));
            }
            else
                DrawCedList(listArea);
            l = CedLayout();
            var problems = CedProblems(l);
            DrawCedCanvasBar(bar, l, problems);
            DrawCedCanvas(cell, l, problems);
            DrawCedProblemStrip(new Rect(cell.x, cell.yMax + 4f, cell.width, 18f), problems);

            DrawCedRightColumn(right, acts, l);
        }

        /// The CELLS tab's right column: tools, inspector, THIS LAYOUT, the note, the action bar (also docked beside the world in the
        /// Cell Editor mode's build view, CellEditorBuildUi.cs).
        void DrawCedRightColumn(Rect right, Rect acts, CellLayout l)
        {
            float y = DrawCedTools(right) + 6f;
            bool shiftSel = cedSelKind == CedThing.Shifter || cedSelKind == CedThing.Floor;  // (a shifting wall's or moving floor's motion panel takes THIS LAYOUT's box too)
            bool enemyRows = cedSelKind == CedThing.Spawn || (cedSelKind == CedThing.None && cedTool == CellTool.Enemy);  // (KIND, COUNT, ASLEEP, NOTHING, then SPOT or a hint)
            var insp = new Rect(right.x, y, right.width, shiftSel ? 229f : enemyRows ? 135f : 112f);
            DrawCedInspector(insp, l);
            var lay = new Rect(right.x, insp.yMax + 6f, right.width, 137f);  // (NAME, SET, the shown set's TAGS on two rows, its WEIGHT)
            if (shiftSel)
                lay.height = -6f;
            else if (cedWholeOn)
            {
                lay.height = cedWholeTier > 0 ? 96f : 46f;  // (THIS ROOM: its name; on a tier variant its tiers and variants)
                DrawCedWholeBox(lay, l);  // (THIS ROOM: RoomWholeUi.cs)
            }
            else
                DrawCedLayoutBox(lay, l);
            var note = new Rect(right.x, lay.yMax + 4f, right.width, acts.y - lay.yMax - 8f);
            if (cedNote.Length > 0)
                Ui.Label(note, cedNote, 9, CrtStyle.Head, TextAnchor.UpperLeft, false, true);
            if (cedWholeOn)
                DrawCedWholeActions(acts, l);
            else
                DrawCedActions(acts, l);
        }

        /// The strip under the canvas: the problem the bar's ! key points at (its ring pulses), "(1/3)" when there are more; a click shows the
        /// next. No problems: a quiet OK.
        void DrawCedProblemStrip(Rect r, List<CellProblem> problems)
        {
            if (problems.Count == 0)
            {
                Ui.Label(r, "NO PROBLEMS", 8, CrtStyle.Head.WithAlpha(0.45f), TextAnchor.MiddleLeft, true);
                return;
            }
            int at = cedProbFocus % problems.Count;
            Ui.Fill(r, CrtStyle.Danger.WithAlpha(0.12f));
            CrtKit.Frame(r, 1f, CrtStyle.Danger.WithAlpha(0.5f));
            Ui.Label(new Rect(r.x + 6f, r.y, r.width - 12f, r.height), "! " + (problems.Count > 1 ? "(" + (at + 1) + "/" + problems.Count + ") " : "") + problems[at].Text
                + (problems.Count > 1 ? "   ·   click for the next" : ""), 9, CrtStyle.Danger, TextAnchor.MiddleLeft, true);
            var e = Event.current;
            if (problems.Count > 1 && e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                cedProbFocus = (at + 1) % problems.Count;
                e.Use();
            }
        }

        /// A laser with the LASER tool's motion.
        int[] CedLaserOf(int x0, int y0, int x1, int y1, int phase)
        {
            var m = CedLaserMoves[cedLaserMove];
            return m[0] == 0 ? new[] { (int)TrapKind.Laser, x0, y0, x1, y1, phase } : new[] { (int)TrapKind.Laser, x0, y0, x1, y1, phase, m[0], m[1] };
        }

        /// A set enemy spot on the canvas: a disc in the enemy's colour with how many, its name under it.
        static void CedDrawSpawn(Func<float, float, float, Rect> Spot, SetSpawn s, bool picked, float a, Rect frame, float ringDot = 1f)
        {
            var c = CedSpawnColor(s);
            if (s.Wake > 0)  // (asleep: its wake radius, a dotted gold ring, kept inside the frame)
                for (float ang = 0f; ang < Mathf.PI * 2f; ang += 9f * ringDot / s.Wake)
                {
                    float x = s.X + Mathf.Cos(ang) * s.Wake, y = s.Y + Mathf.Sin(ang) * s.Wake;
                    if (frame.Contains(new Vector2(x, y)))
                        Ui.Dot(Spot(x, y, (picked ? 2.2f : 1.7f) * ringDot), CrtStyle.Gold.WithAlpha((picked ? 0.8f : 0.45f) * a));
                }
            Ui.Dot(Spot(s.X, s.Y, 15f), new Color(0.05f, 0.06f, 0.1f, 0.9f * a));
            Ui.Dot(Spot(s.X, s.Y, 15f), c.WithAlpha(a), true);
            Ui.Dot(Spot(s.X, s.Y, 11f), c.WithAlpha(0.3f * a));
            if (picked)
                Ui.Dot(Spot(s.X, s.Y, 19f), CrtStyle.Gold.WithAlpha(a), true);
            var r = Spot(s.X, s.Y, 15f);
            Ui.Label(r, s.Count.ToString(), 11, Color.white.WithAlpha(a), TextAnchor.MiddleCenter, true);
            CedThingLabel(new Vector2(r.center.x, r.yMax), CedSpawnName(s) + (s.Wake > 0 ? " zZ" : "") + CedNothingTag(s.Nothing), c.WithAlpha(a), picked, a);
        }

        /// The canvas's tag for a NOTHING chance (" (30% NONE)": left out that often).
        static string CedNothingTag(int nothing) => nothing > 0 ? " (" + nothing + "% NONE)" : "";

        /// A set chest on the canvas: a box in its kind's colour, a lid line, its kind under it.
        /// The NODE spot (Docs/NodeRooms.md): where a node room's shrine or relic stands, a green ring with a plus and the clear floor it needs.
        static void CedDrawNode(Func<float, float, float, float, Rect> At, int x, int y, float a)
        {
            var c = CrtStyle.Good;
            var clear = At(x - 40, y - 40, 80, 80);
            CrtKit.Dashed(clear, 1f, c.WithAlpha(0.45f * a));
            var r = At(x - 18, y - 18, 36, 36);
            Ui.Dot(r, c.WithAlpha(0.25f * a));
            Ui.Dot(r, c.WithAlpha(a), true);
            float u = r.width * 0.22f;
            Ui.Fill(new Rect(r.center.x - u, r.center.y - 1.5f, 2f * u, 3f), c.WithAlpha(a));
            Ui.Fill(new Rect(r.center.x - 1.5f, r.center.y - u, 3f, 2f * u), c.WithAlpha(a));
            CedThingLabel(new Vector2(r.center.x, clear.yMax), "NODE", c.WithAlpha(a), false, a);
        }

        static void CedDrawChest(Func<float, float, float, float, Rect> At, int[] ch, bool picked, float a)
        {
            var c = CedChestInk(ch[0]);
            var r = At(ch[1] - 20, ch[2] - 14, 40, 28);
            Ui.Fill(r, c.WithAlpha(0.3f * a));
            CrtKit.Frame(r, picked ? 2.5f : 1.5f, (picked ? CrtStyle.Gold : c).WithAlpha(a));
            Ui.Fill(new Rect(r.x, r.y + r.height * 0.38f, r.width, 2f), c.WithAlpha(a));
            if (ch[0] == CellLayout.ChestRandom)  // (RANDOM: a kind rolled by rarity)
                Ui.Label(r, "?", 13, Color.white.WithAlpha(a), TextAnchor.MiddleCenter, true);
            CedThingLabel(new Vector2(r.center.x, r.yMax), CedChestName(ch[0]) + CedNothingTag(CellLayouts.ChestNothing(ch)), c.WithAlpha(a), picked, a);
        }

        /// The names under chests and enemy spots this frame (a name that would overlap one already drawn is left out, unless picked).
        static readonly List<Rect> cedLabelsTaken = new List<Rect>();

        /// A thing's name under it, centred at `at`: left out where it would overlap another's (the picked one always shows), and on a
        /// faint ghost (SHOW BASE, a stamp preview).
        static void CedThingLabel(Vector2 at, string text, Color c, bool picked, float a)
        {
            if (a < 0.5f) return;
            float w = Mathf.Min(140f, text.Length * 5.2f + 6f);
            var r = new Rect(at.x - w / 2f, at.y, w, 12f);
            if (!picked && cedLabelsTaken.Exists(o => o.x < r.xMax && r.x < o.xMax && o.y < r.yMax && r.y < o.yMax)) return;
            cedLabelsTaken.Add(r);
            Ui.Label(new Rect(at.x - 70f, at.y, 140f, 12f), text, 8, c, TextAnchor.UpperCenter, true);
        }

        /// The cell canvas, turned as TURN shows it (the layout's own frame stays put: the mouse is turned back), with the hidden layers
        /// left out, the selected thing outlined in gold and each problem ringed in red.
        void DrawCedCanvas(Rect cell, CellLayout l, List<CellProblem> problems)
        {
            const int C = CellLayouts.Cell;
            int W = CedFW, H = CedFH;  // (the frame: one cell, or a whole room's cells: RoomWholeUi.cs)
            int rot = cedWholeOn ? 0 : cedRot & 3;
            // The view: the wheel zooms about the mouse, the middle button (or Space and a drag) pans, Home shows it all again. Zoomed, the
            // canvas is its own clipped group (the mouse and every rect then count from its corner). In the build view the camera zooms.
            float zoom = CedInPlace ? 1f : Mathf.Clamp(cedZoom, 1f, CedZoomMax);
            float k1 = cell.width / W;
            {
                var ev = Event.current;
                if (!CedInPlace && ev.type == EventType.ScrollWheel && cell.Contains(ev.mousePosition) && cedPop == CedPop.None)
                {
                    float nz = Mathf.Clamp(zoom * (ev.delta.y < 0f ? 1.25f : 0.8f), 1f, CedZoomMax);
                    if (nz < 1.02f) nz = 1f;
                    var under = cedPan + (ev.mousePosition - cell.position) / (k1 * zoom);  // (the spot under the mouse stays under it)
                    cedPan = under - (ev.mousePosition - cell.position) / (k1 * nz);
                    cedZoom = zoom = nz;
                    ev.Use();
                }
            }
            cedPan = zoom <= 1f ? Vector2.zero : new Vector2(Mathf.Clamp(cedPan.x, 0f, W - W / zoom), Mathf.Clamp(cedPan.y, 0f, H - H / zoom));
            var pan = cedPan;
            float k = k1 * zoom;
            var onScreen = cell;  // (where the canvas is on the screen)
            cedCanvasOn = cell;
            bool grouped = zoom > 1f;
            if (grouped)
            {
                GUI.BeginGroup(cell);
                cell = new Rect(0f, 0f, cell.width, cell.height);
            }
            Func<float, float, Vector2> Turn = (x, y) =>
            {
                for (int i = 0; i < rot; i++) { float nx = C - y, ny = x; x = nx; y = ny; }
                return new Vector2(x - pan.x, y - pan.y);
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
            bool showWalls = CedShow(CedLayer.Walls), showTraps = CedShow(CedLayer.Traps), showPits = CedShow(CedLayer.Pits),
                showChests = CedShow(CedLayer.Chests), showEnemies = CedShow(CedLayer.Enemies), showLanes = CedShow(CedLayer.Lanes);

            cedLabelsTaken.Clear();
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
                    if ((seams & 1) == 0) Ui.Fill(At(ox + 250, oy, 100, 50), CrtStyle.Head.WithAlpha(0.10f));
                    if ((seams & 2) == 0) Ui.Fill(At(ox + 250, oy + 550, 100, 50), CrtStyle.Head.WithAlpha(0.10f));
                    if ((seams & 4) == 0) Ui.Fill(At(ox, oy + 250, 50, 100), CrtStyle.Head.WithAlpha(0.10f));
                    if ((seams & 8) == 0) Ui.Fill(At(ox + 550, oy + 250, 50, 100), CrtStyle.Head.WithAlpha(0.10f));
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
            if (showWalls)
                foreach (var w in l.LowWalls ?? new int[0][])
                    CedDrawLow(At, w, 1f);
            Func<float, float, Vector2> Screen = (x, y) => { var p = Turn(x, y); return new Vector2(cell.x + p.x * k, cell.y + p.y * k); };
            if (showWalls)  // (shifting walls, playing their motion: ShiftWallPanel.cs)
                for (int i = 0; i < l.Shifters.Length; i++)
                    DrawShiftOnCanvas(Screen, l.Shifters[i], cedSelKind == CedThing.Shifter && cedSelIdx == i, 1f);
            if (showPits)  // (moving floors over the pits, playing their motion: a hologram tint and its kind's edge)
                for (int i = 0; i < (l.Floors ?? new int[0][]).Length; i++)
                    if (FloorRows.RowOk(l.Floors[i]))
                        DrawShiftOnCanvas(Screen, FloorRows.Motion(l.Floors[i]), cedSelKind == CedThing.Floor && cedSelIdx == i, 1f, FloorRows.KindOf(l.Floors[i]));
            if (CedShapeLocked && cedWholeGhost && cedWholeBase != null)  // (SHOW BASE: BASE's contents faint under the variant's)
            {
                var g = cedWholeBase;
                if (showTraps) foreach (var t in g.SetTraps) CedDrawSetTrap(At, Spot, g, t, 0.28f);
                if (showChests) foreach (var c in g.Chests) CedDrawChest(At, c, false, 0.28f);
                if (showEnemies) foreach (var sp in g.Spawns) CedDrawSpawn(Spot, sp, false, 0.28f, new Rect(0f, 0f, W, H));
            }
            if (showTraps)
            {
                for (int i = 0; i < l.SetTraps.Length; i++)
                    CedDrawSetTrap(At, Spot, l, l.SetTraps[i], i == cedSetMove ? 0.75f : 1f);
                CedDrawWires(Spot, l);  // (plates to their doors: CellEditorWiring.cs)
            }
            if (showChests)
                for (int i = 0; i < l.Chests.Length; i++)
                    CedDrawChest(At, l.Chests[i], cedSelKind == CedThing.Chest && cedSelIdx == i, 1f);
            if (showChests && l.Node != null)
                CedDrawNode(At, l.Node[0], l.Node[1], 1f);
            if (showEnemies)
                for (int i = 0; i < l.Spawns.Length; i++)
                    CedDrawSpawn(Spot, l.Spawns[i], cedSelKind == CedThing.Spawn && cedSelIdx == i, 1f, new Rect(0f, 0f, W, H));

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
            else if (cedSelKind == CedThing.LowWall)
            {
                var w = l.LowWalls[cedSelIdx];
                CrtKit.Frame(At(w[0] - 3, w[1] - 3, w[2] + 6, w[3] + 6), 2f, CrtStyle.Gold);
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
            bool mouseUp = e.type == EventType.MouseUp, groupHeld = cedGroupMove;
            bool over = cell.Contains(m) && !(cedPop != CedPop.None && cedPopRect.Contains(m + onScreen.position - cell.position));  // (ROLL's settings open over the canvas)
            var back = new Vector2((m.x - cell.x) / k + pan.x, (m.y - cell.y) / k + pan.y);
            for (int i = 0; i < (4 - rot) % 4; i++) back = new Vector2(C - back.y, back.x);
            float lx = back.x, ly = back.y;
            int sx = CedSnapTo(lx, W), sy = CedSnapTo(ly, H), wx = CedWallSnapTo(lx, W), wy = CedWallSnapTo(ly, H);  // (spots, walls)
            bool select = cedTool == CellTool.Select;
            bool hitWalls = showWalls && !CedShapeLocked, hitPits = showPits && !CedShapeLocked;  // (a tier variant: walls and pits are BASE's, left alone)

            if (e.type == EventType.MouseDown && over && grouped && (e.button == 2 || (e.button == 0 && Input.GetKey(KeyCode.Space))))
            {
                cedPanning = true;  // the view follows the mouse
                cedPanGrab = m;
                cedPanFrom = cedPan;
                e.Use();
            }
            else if (cedPanning && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                cedPan = cedPanFrom - (m - cedPanGrab) / k;
                if (e.type == EventType.MouseUp)
                    cedPanning = false;
                e.Use();
            }
            else if (CedSpeedMouse(l, lx, ly, over))  // (box picks, group moves, stamps: CellEditorSpeed.cs)
            {
                GUIUtility.keyboardControl = 0;
                e.Use();
            }
            else if (e.type == EventType.MouseDown && over && GUI.enabled)
            {
                GUIUtility.keyboardControl = 0;  // (out of any number field: the keys work on the canvas again)
                int corner = e.button == 0 && CedSelWall >= 0 && hitWalls ? CedCornerAt(l.Walls[CedSelWall], lx, ly) : -1;
                int chAt = showChests ? CedChestAt(l, lx, ly) : -1, spAt = showEnemies ? CedSpawnAt(l, lx, ly) : -1;
                int setAt = showTraps ? CedSetAt(l, lx, ly) : -1, pitAt = hitPits ? CedPitAt(l, lx, ly) : -1, wallAt = hitWalls ? CedWallAt(l, lx, ly) : -1;
                int shAt = hitWalls ? CedShiftAt(l, lx, ly) : -1, flAt = hitPits ? CedFloorAt(l, lx, ly) : -1, lowAt = hitWalls ? CedLowAt(l, lx, ly) : -1;
                bool onHandle = e.button == 0 && hitWalls && cedSelKind == CedThing.Shifter && cedSelIdx < l.Shifters.Length && l.Shifters[cedSelIdx][ShiftingWalls.SlideDir] != 0
                    && new Vector2(ShiftHandle(l.Shifters[cedSelIdx]).X - lx, ShiftHandle(l.Shifters[cedSelIdx]).Y - ly).magnitude < 12f;
                int[] selFloor = cedSelKind == CedThing.Floor && cedSelIdx < (l.Floors ?? new int[0][]).Length ? FloorRows.Motion(l.Floors[cedSelIdx]) : null;
                bool onFloorHandle = e.button == 0 && hitPits && selFloor != null && selFloor[ShiftingWalls.SlideDir] != 0
                    && new Vector2(ShiftHandle(selFloor).X - lx, ShiftHandle(selFloor).Y - ly).magnitude < 12f;
                if (onHandle || onFloorHandle)
                {
                    CedPushGrab();  // the slide's end handle: dragging it sets the track's reach
                    cedShiftMove = cedSelIdx;
                    cedShiftHandle = true;
                    cedShiftFloor = onFloorHandle;
                }
                else if (e.button == 0 && (cedTool == CellTool.Pit || select) && flAt >= 0 && corner < 0)
                {
                    CedPushGrab();  // grab a moving floor: it follows the mouse by 25s
                    cedShiftMove = flAt;
                    cedShiftHandle = false;
                    cedShiftFloor = true;
                    CedSelect(CedThing.Floor, flAt);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.Floors[flAt][FloorRows.At], l.Floors[flAt][FloorRows.At + 1]);
                }
                else if (e.button == 0 && ((cedTool == CellTool.Wall && !e.shift) || select) && shAt >= 0 && corner < 0)
                {
                    CedPushGrab();  // grab a shifting wall: it follows the mouse by 25s
                    cedShiftMove = shAt;
                    cedShiftHandle = false;
                    cedShiftFloor = false;
                    CedSelect(CedThing.Shifter, shAt);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.Shifters[shAt][0], l.Shifters[shAt][1]);
                }
                else if (e.button == 0 && ((cedTool == CellTool.LowWall && !e.shift) || select) && lowAt >= 0 && corner < 0)
                {
                    CedPushGrab();  // grab a low wall: it follows the mouse by 25s
                    cedLowMove = lowAt;
                    CedSelect(CedThing.LowWall, lowAt);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.LowWalls[lowAt][0], l.LowWalls[lowAt][1]);
                }
                else if (e.button == 0 && cedTool == CellTool.Wire)
                    CedWireClick(l, CedSetAt(l, lx, ly));  // (WIRE: plates and doors only, nothing moves: CellEditorWiring.cs)
                else if (corner >= 0)
                {
                    CedPushGrab();  // a corner of the selected wall: dragging it resizes the wall, the opposite corner stays
                    var cs = CedCorners(l.Walls[CedSelWall]);
                    cedCorner = corner;
                    cedAnchor = cs[3 - corner];
                }
                else if (e.button == 1)
                    CedErase(lx, ly);
                else if (e.button == 0 && (cedTool != CellTool.Wall || select) && (chAt >= 0 || spAt >= 0))
                {
                    CedPushGrab();  // grab a chest or enemy spot: it follows the mouse; the inspector now changes it
                    cedObjKind = chAt >= 0 ? 2 : 3;
                    cedObjMove = chAt >= 0 ? chAt : spAt;
                    CedSelect(chAt >= 0 ? CedThing.Chest : CedThing.Spawn, cedObjMove);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = chAt >= 0 ? new Vector2(l.Chests[chAt][1], l.Chests[chAt][2]) : new Vector2(l.Spawns[cedObjMove].X, l.Spawns[cedObjMove].Y);
                    if (chAt >= 0)
                    {
                        cedChestKind = Mathf.Max(0, Array.IndexOf(CedChestCodes, l.Chests[chAt][0]));
                        cedNothing = CellLayouts.ChestNothing(l.Chests[chAt]);
                    }
                    else
                    {
                        cedEnemy = CedEnemyIndexOf(l.Spawns[cedObjMove]);
                        cedEnemyCount = l.Spawns[cedObjMove].Count;
                        cedEnemyWake = l.Spawns[cedObjMove].Wake;
                        cedNothing = l.Spawns[cedObjMove].Nothing;
                    }
                }
                else if (e.button == 0 && (cedTool != CellTool.Wall || select) && setAt >= 0)
                {
                    CedPushGrab();  // grab a set trap: it follows the mouse (a plate square by square); a click on a spike plate or laser flips its beat
                    cedSetMove = setAt;
                    CedSelect(CedThing.SetTrap, setAt);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.SetTraps[cedSetMove][1], l.SetTraps[cedSetMove][2]);
                    cedSetMoved = false;
                }
                else if (e.button == 0 && (cedTool != CellTool.Wall || select) && pitAt >= 0 && !(cedTool == CellTool.Pit && (cedFloorDraw || e.shift)))
                {  // (DRAW MOVING FLOOR, or Shift, draws over a pit instead)
                    CedPushGrab();  // grab a pit: it follows the mouse square by square (a round one by 25s)
                    cedPitMove = pitAt;
                    CedSelect(CedThing.Pit, pitAt);
                    cedSetGrab = new Vector2(lx, ly);
                    cedSetOrig = new Vector2(l.Pits[cedPitMove][0], l.Pits[cedPitMove][1]);
                }
                else if (e.button == 0 && ((cedTool == CellTool.Wall && !e.shift) || select) && wallAt >= 0)
                {
                    CedPushGrab();  // grab a wall (hold Shift to draw a new one over it)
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
                else if (e.button == 0 && cedTool == CellTool.Node)
                {
                    if (!CedShapeLocked)
                    {
                        CedPush();
                        l.Node = new[] { sx, sy };  // (one per cell: a click moves it)
                    }
                }
                else if (e.button == 0 && cedTool == CellTool.Chest)
                {
                    CedPush();
                    CedAddThing(l, CedThing.Chest, CedChestOf(sx, sy));
                }
                else if (e.button == 0 && cedTool == CellTool.Enemy)
                {
                    CedPush();
                    CedAddSpawn(l, CedSpawnOf(sx, sy));
                }
                else if (e.button == 0 && (cedTool == CellTool.Laser || cedTool == CellTool.Door))
                {
                    cedLasering = true;  // (a door is dragged out the same way: hinge to tip)
                    cedLaserFrom = cedLaserTo = new Vector2(sx, sy);
                }
                else if (e.button == 0 && (cedTool == CellTool.Spikes || cedTool == CellTool.Slow || cedTool == CellTool.Trapdoor || cedTool == CellTool.Odds || cedTool == CellTool.Pit || cedTool == CellTool.Plate))
                {
                    cedPlating = true;
                    cedPlateFrom = cedPlateTo = CedSquareOf(lx, ly);
                }
                else if (e.button == 0 && cedTool == CellTool.Turret)
                {
                    CedPush();
                    CedAddThing(l, CedThing.SetTrap, new[] { (int)TrapKind.Turret, sx, sy, 0, 0, 0 });
                }
                else if (e.button == 0 && cedTool == CellTool.Lever)
                {
                    CedPush();
                    CedWirePickAt(l, CedAddThing(l, CedThing.SetTrap, Wiring.Lever(sx, sy)));  // (ready to WIRE: the next door clicked with WIRE joins it; the lever placed, not a MIRROR copy)
                }
                else if (e.button == 0 && cedTool == CellTool.Camera)
                {
                    CedPush();
                    CedAddThing(l, CedThing.SetTrap, Wiring.Camera(sx, sy, Wiring.CameraSweeps[cedCamSweep]));
                }
                else if (e.button == 0 && cedTool == CellTool.LowWall && !CedShapeLocked)
                {
                    CedSelect(CedThing.None, -1);
                    cedLowing = true;
                    cedLowFrom = cedLowTo = new Vector2(sx, sy);
                }
                else if (e.button == 0 && cedTool == CellTool.Wall && !CedShapeLocked)
                {
                    CedSelect(CedThing.None, -1);
                    cedDragging = true;
                    cedFrom = cedTo = new Vector2(wx, wy);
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
                        sw[o + ShiftingWalls.SlideDist] = ShiftDragDist(cedShiftFloor ? FloorRows.Motion(sw) : sw, lx, ly, CellSnap, Mathf.Max(W, H));
                    else
                    {
                        sw[o] = Mathf.Clamp((int)cedSetOrig.x + Mathf.RoundToInt((lx - cedSetGrab.x) / CellSnap) * CellSnap, 0, W - sw[o + 2]);  // (the frame: a whole room's cells too, not just the first)
                        sw[o + 1] = Mathf.Clamp((int)cedSetOrig.y + Mathf.RoundToInt((ly - cedSetGrab.y) / CellSnap) * CellSnap, 0, H - sw[o + 3]);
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
            else if (cedSetMove >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                var t = l.SetTraps[cedSetMove];
                int nx, ny, tile = (int)RoomTraps.Tile;
                if (Wiring.IsPoint(t[0]))
                {
                    nx = sx;
                    ny = sy;
                }
                else if (Wiring.TwoPoint(t[0]))  // (a laser's or door's: both ends move together, by 25s, inside the cell)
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
                    if (!cedSetMoved && !select && t[0] == (int)TrapKind.Door && t.Length > 6 && cedTool == CellTool.Door)
                    {
                        t[6] = Wiring.SwingOf(t) > 0 ? -1 : 1;
                        cedDoorSwing = t[6];
                        cedNote = "The door swings " + (t[6] > 0 ? "clockwise" : "anticlockwise") + " now.";
                    }
                    else if (!cedSetMoved && !select && t[0] == (int)TrapKind.Camera && cedTool == CellTool.Camera)
                    {
                        int n = Wiring.CameraSweeps.Length, si = Mathf.Max(0, Array.IndexOf(Wiring.CameraSweeps, t.Length > 5 ? t[5] : 0));
                        cedCamSweep = (si + 1) % n;
                        t[5] = Wiring.CameraSweeps[cedCamSweep];
                        cedNote = "Camera sweep " + CamSweepName(t[5]) + ".";
                    }
                    else if (!cedSetMoved && !select && (t[0] == (int)TrapKind.Spike || t[0] == (int)TrapKind.Laser || t[0] == CellLayout.TrapOdds))
                    {
                        t[5] ^= 1;
                        cedNote = (t[0] == (int)TrapKind.Spike ? "Spike plate" : t[0] == CellLayout.TrapOdds ? "Trap square (if it rolls spikes)" : "Laser") + " on beat " + (t[5] == 0 ? "A" : "B") + ": the other beat runs half a cycle later.";
                    }
                    cedSetMove = -1;
                }
                e.Use();
            }
            else if (cedLowMove >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                if (cedLowMove < (l.LowWalls ?? new int[0][]).Length)
                {
                    var lb = l.LowWalls[cedLowMove];
                    lb[0] = Mathf.Clamp((int)cedSetOrig.x + Mathf.RoundToInt((lx - cedSetGrab.x) / CellSnap) * CellSnap, 0, W - lb[2]);
                    lb[1] = Mathf.Clamp((int)cedSetOrig.y + Mathf.RoundToInt((ly - cedSetGrab.y) / CellSnap) * CellSnap, 0, H - lb[3]);
                }
                if (e.type == EventType.MouseUp)
                    cedLowMove = -1;
                e.Use();
            }
            else if (cedLowing && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                cedLowTo = new Vector2(sx, sy);
                if (e.type == EventType.MouseUp)
                {
                    cedLowing = false;
                    CedPush();
                    CedAddThing(l, CedThing.LowWall, CedLowOf(cedLowFrom, cedLowTo));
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
                    if (cedTool == CellTool.Door)
                    {
                        if ((cedLaserTo - cedLaserFrom).magnitude >= Wiring.DoorMinLen)
                        {
                            CedPush();
                            CedAddThing(l, CedThing.SetTrap, Wiring.Door((int)cedLaserFrom.x, (int)cedLaserFrom.y, (int)cedLaserTo.x, (int)cedLaserTo.y, 0, cedDoorSwing));
                            cedNote = "A door: now WIRE a pressure plate to it.";
                        }
                        else
                            cedNote = "Drag a door from its hinge to its tip (at least " + Wiring.DoorMinLen + ").";
                    }
                    else if (Mathf.Abs(cedLaserTo.x - cedLaserFrom.x) + Mathf.Abs(cedLaserTo.y - cedLaserFrom.y) >= 50f)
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
                    foreach (var nw in CedWallsOf(cedFrom, cedTo))
                    {
                        if (cedShiftDraw)
                            CedAddThing(l, CedThing.Shifter, ShiftingWalls.Row(nw[0], nw[1], nw[2], nw[3]));  // (a shifting wall: still until a switch goes on)
                        else
                            CedAddThing(l, CedThing.Wall, nw);
                    }
                }
                e.Use();
            }

            if (cedPending != null && !cedGroupMove && !groupHeld && (e.rawType == EventType.MouseDrag || mouseUp))
                CedMirrorDrag(CedLayout());  // (MIRROR on: the held thing's twins follow it, CellEditorMirror.cs)
            if (mouseUp)
                CedCommitGrab();  // (a grab that changed something is an UNDO step now)

            // what a click would pick up, ringed (it is grabbed instead of the tool placing one)
            CedThing hotKind = CedThing.None;
            int hot = over && !CedDragOn && GUI.enabled && cedPop == CedPop.None ? CedGrabAt(l, lx, ly, e.shift, out hotKind) : -1;
            if (hot >= 0)
                CedDrawHot(At, Spot, l, hotKind, hot);

            // what the tool would place, under the mouse (and the drag in progress)
            if (cedDragging)
            {
                var w = CedWallOf(cedFrom, cedTo);
                var r = At(w[0], w[1], w[2], w[3]);
                foreach (var p in CedWallsOf(cedFrom, cedTo))
                    Ui.Fill(At(p[0], p[1], p[2], p[3]), CrtStyle.Gold.WithAlpha(0.35f));
                CrtKit.Frame(r, 1f, CrtStyle.Gold);
                Ui.Label(new Rect(r.x, r.y - 16f, 120f, 14f), w[2] + " x " + w[3], 10, CrtStyle.Gold, TextAnchor.LowerLeft, true);
            }
            else if (cedLowing)
            {
                var w = CedLowOf(cedLowFrom, cedLowTo);
                var r = At(w[0], w[1], w[2], w[3]);
                Ui.Fill(r, CrtStyle.Gold.WithAlpha(0.3f));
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
                bool door = cedTool == CellTool.Door;
                CedDrawSetTrap(At, Spot, l, door ? Wiring.Door((int)cedLaserFrom.x, (int)cedLaserFrom.y, (int)cedLaserTo.x, (int)cedLaserTo.y, 0, cedDoorSwing)
                    : CedLaserOf((int)cedLaserFrom.x, (int)cedLaserFrom.y, (int)cedLaserTo.x, (int)cedLaserTo.y, 0), 0.6f);
                var lr = Spot(cedLaserTo.x, cedLaserTo.y, 0f);
                Ui.Label(new Rect(lr.x + 8f, lr.y - 18f, 80f, 14f), Mathf.RoundToInt((cedLaserTo - cedLaserFrom).magnitude) + " px", 10, door ? CrtStyle.Ink : CrtStyle.TrapRed, TextAnchor.LowerLeft, true);
            }
            else if (over && hot < 0 && !cedPanning && cedObjMove < 0 && cedSetMove < 0 && cedPitMove < 0 && cedLowMove < 0 && cedWallIdx < 0 && cedCorner < 0)
            {
                if (cedTool == CellTool.Node)
                    CedDrawNode(At, sx, sy, 0.4f);
                else if (cedTool == CellTool.Chest)
                    CedDrawChest(At, CedChestOf(sx, sy), false, 0.4f);
                else if (cedTool == CellTool.Enemy)
                    CedDrawSpawn(Spot, CedSpawnOf(sx, sy), false, 0.4f, new Rect(0f, 0f, CedFW, CedFH));
                else if (cedTool == CellTool.Pit)
                {
                    var sq = CedSquareOf(lx, ly);
                    var pl = CedPlateOf(cedTool, sq, sq);
                    CedDrawPit(At, new[] { pl[1], pl[2], pl[3], pl[4] }, 0.35f);
                }
                else if (cedTool == CellTool.LowWall && !CedShapeLocked)
                    CedDrawLow(At, CedLowOf(new Vector2(sx, sy), new Vector2(sx, sy)), 0.4f);
                else if (cedTool == CellTool.Laser)
                    Ui.Dot(Spot(sx, sy, 6f), CrtStyle.TrapRed.WithAlpha(0.5f));
                else if (cedTool == CellTool.Spikes || cedTool == CellTool.Slow || cedTool == CellTool.Trapdoor || cedTool == CellTool.Odds)
                {
                    var sq = CedSquareOf(lx, ly);
                    CedDrawSetTrap(At, Spot, l, CedPlateOf(cedTool, sq, sq), 0.35f);
                }
                else if (cedTool == CellTool.Turret)
                    CedDrawSetTrap(At, Spot, l, new[] { (int)TrapKind.Turret, sx, sy, 0, 0, 0 }, 0.45f);
                else if (cedTool == CellTool.Lever)
                    CedDrawSetTrap(At, Spot, l, Wiring.Lever(sx, sy), 0.45f);
                else if (cedTool == CellTool.Camera)
                    CedDrawSetTrap(At, Spot, l, Wiring.Camera(sx, sy, Wiring.CameraSweeps[cedCamSweep]), 0.45f);
                else if (cedTool == CellTool.Door)
                    Ui.Dot(Spot(sx, sy, 6f), CrtStyle.Ink.WithAlpha(0.5f));
                else if (cedTool == CellTool.Plate)
                {
                    var sq = CedSquareOf(lx, ly);
                    CedDrawSetTrap(At, Spot, l, CedPlateOf(cedTool, sq, sq), 0.35f);
                }
                else if (cedTool == CellTool.Wire && CedWirePick(l) >= 0)  // (the wire to the mouse)
                    CedDottedLine(Spot, CedRowMid(l.SetTraps[cedWireFrom]), new Vector2(lx, ly), CrtStyle.Head, 0.5f);
                else if (cedTool == CellTool.Wall)
                {
                    int t = cedThin ? CellThinWall : CellMinWall;  // (the corner the drag would start from)
                    Ui.Fill(Spot(wx, wy, 3f), CrtStyle.Gold.WithAlpha(0.6f));
                    if (cedThin)
                        CrtKit.Frame(At(Mathf.Min(wx, W - t), Mathf.Min(wy, H - t), t, t), 1f, CrtStyle.Gold.WithAlpha(0.4f));
                }
            }
            if (over)
                Ui.Label(new Rect(cell.x + 6f, cell.yMax - 20f, 140f, 16f), sx + ", " + sy, 10, CrtStyle.Muted);
            if (grouped)
            {
                var zr = new Rect(cell.xMax - 216f, cell.yMax - 20f, 210f, 16f);
                Ui.Fill(zr, CrtStyle.PanelShade.WithAlpha(0.8f));
                Ui.Label(zr, "x" + zoom.ToString("0.0") + "  ·  middle-drag pans  ·  HOME: all", 9, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
                GUI.EndGroup();
            }
        }

        Rect cedCanvasOn;           // where the canvas was last drawn (screen)
        const float CedZoomMax = 6f;
        float cedZoom = 1f;         // the canvas zoom (1: the whole cell or room)
        Vector2 cedPan;             // ...and the view's top left corner, in the frame as shown (turned)
        bool cedPanning;            // the view being dragged, from cedPanGrab with the pan cedPanFrom
        Vector2 cedPanGrab, cedPanFrom;

        /// What a left click at a cell-local point picks up with the current tool (the canvas's mouse-down order), or -1: the tool
        /// places or draws instead. The hover ring shows it before the click.
        int CedGrabAt(CellLayout l, float lx, float ly, bool shift, out CedThing kind)
        {
            kind = CedThing.None;
            if (cedTool == CellTool.Stamp)
                return -1;
            bool select = cedTool == CellTool.Select, wallTool = cedTool == CellTool.Wall;
            bool hitWalls = CedShow(CedLayer.Walls) && !CedShapeLocked, hitPits = CedShow(CedLayer.Pits) && !CedShapeLocked;
            if (select && cedBoxes.Exists(b => lx >= b[0] && lx <= b[2] && ly >= b[1] && ly <= b[3]))
                return -1;  // (the pick moves as one)
            int i;
            if ((cedTool == CellTool.Pit || select) && hitPits && (i = CedFloorAt(l, lx, ly)) >= 0) { kind = CedThing.Floor; return i; }
            if (((wallTool && !shift) || select) && hitWalls && (i = CedShiftAt(l, lx, ly)) >= 0) { kind = CedThing.Shifter; return i; }
            if (((cedTool == CellTool.LowWall && !shift) || select) && hitWalls && (i = CedLowAt(l, lx, ly)) >= 0) { kind = CedThing.LowWall; return i; }
            if (cedTool == CellTool.Wire)
            {
                i = CedShow(CedLayer.Traps) ? CedSetAt(l, lx, ly) : -1;
                kind = i >= 0 ? CedThing.SetTrap : CedThing.None;
                return i;
            }
            if (!wallTool || select)
            {
                if (CedShow(CedLayer.Chests) && (i = CedChestAt(l, lx, ly)) >= 0) { kind = CedThing.Chest; return i; }
                if (CedShow(CedLayer.Enemies) && (i = CedSpawnAt(l, lx, ly)) >= 0) { kind = CedThing.Spawn; return i; }
                if (CedShow(CedLayer.Traps) && (i = CedSetAt(l, lx, ly)) >= 0) { kind = CedThing.SetTrap; return i; }
                if (hitPits && !(cedTool == CellTool.Pit && (cedFloorDraw || shift)) && (i = CedPitAt(l, lx, ly)) >= 0) { kind = CedThing.Pit; return i; }
            }
            if (((wallTool && !shift) || select) && hitWalls && (i = CedWallAt(l, lx, ly)) >= 0) { kind = CedThing.Wall; return i; }
            return -1;
        }

        /// The hover ring round the thing a click would pick up.
        static void CedDrawHot(Func<float, float, float, float, Rect> At, Func<float, float, float, Rect> Spot, CellLayout l, CedThing kind, int i)
        {
            var c = Color.white.WithAlpha(0.85f);
            switch (kind)
            {
                case CedThing.Wall: CrtKit.Frame(At(l.Walls[i][0], l.Walls[i][1], l.Walls[i][2], l.Walls[i][3]), 1f, c); break;
                case CedThing.Shifter: CrtKit.Frame(At(l.Shifters[i][0] - 2, l.Shifters[i][1] - 2, l.Shifters[i][2] + 4, l.Shifters[i][3] + 4), 1f, c); break;
                case CedThing.LowWall: CrtKit.Frame(At(l.LowWalls[i][0] - 2, l.LowWalls[i][1] - 2, l.LowWalls[i][2] + 4, l.LowWalls[i][3] + 4), 1f, c); break;
                case CedThing.Floor:
                {
                    var fr = l.Floors[i];
                    CrtKit.Frame(At(fr[FloorRows.At] - 2, fr[FloorRows.At + 1] - 2, fr[FloorRows.At + 2] + 4, fr[FloorRows.At + 3] + 4), 1f, c);
                    break;
                }
                case CedThing.Pit:
                {
                    var p = l.Pits[i];
                    if (p.Length == 3) Ui.Dot(Spot(p[0], p[1], p[2] + 3f), c, true);
                    else CrtKit.Frame(At(p[0] - 2, p[1] - 2, p[2] + 4, p[3] + 4), 1f, c);
                    break;
                }
                case CedThing.SetTrap:
                {
                    var t = l.SetTraps[i];
                    if (Wiring.TwoPoint(t[0])) { Ui.Dot(Spot(t[1], t[2], 10f), c, true); Ui.Dot(Spot(t[3], t[4], 10f), c, true); }
                    else if (Wiring.IsPoint(t[0])) Ui.Dot(Spot(t[1], t[2], 18f), c, true);
                    else CrtKit.Frame(At(t[1] - 2, t[2] - 2, t[3] + 4, t[4] + 4), 1f, c);
                    break;
                }
                case CedThing.Chest: Ui.Dot(Spot(l.Chests[i][1], l.Chests[i][2], 20f), c, true); break;
                case CedThing.Spawn: Ui.Dot(Spot(l.Spawns[i].X, l.Spawns[i].Y, 20f), c, true); break;
            }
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
            if (CedDrawWired(At, Spot, l, t, a))
                return;  // (a camera, pressure plate or door: CellEditorWiring.cs)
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
                    float clock = t[6] == CellLayout.LaserSpin ? Lasers.SpinPeriod / 8f : Lasers.SweepPeriod * 0.5f * k / steps;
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
                Ui.Fill(new Rect(bx, o.yMax - 6f, bw, 3f), CrtStyle.Ink.WithAlpha(0.25f * a));  // (the odds as a bar: spike, slow, pit, empty)
                float run = 0f;
                foreach (var part in new[] { new KeyValuePair<int, Color>(sp, CrtStyle.TrapRed), new KeyValuePair<int, Color>(sl, CrtStyle.TrapViolet), new KeyValuePair<int, Color>(tu, CrtStyle.Gold) })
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
