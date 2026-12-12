using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor mode's BUILD view (Docs/BuildMode.md, owner Dec 5): every player's own overhead view (BUILD on the plate, or O).
    /// Your player stands still; the camera pulls up over the canvas (the wheel zooms, WASD or the arrows pan). Click a cell of any room
    /// and the Cell Editor's canvas opens right over it in the world, with its tools, inspector and actions docked at the right
    /// (`DrawCedRightColumn`): everything the CELLS tab does, on the real room. FULL EDITOR opens the whole Cell Editor (CELLS, ROOMS,
    /// ARENAS). What anyone edits reaches everyone within a moment (Core/BuildSync.cs: the working copies are put in every 0.2 s,
    /// `CedBuildApply`), and everyone's pointer shows with their name and what they edit (Core/BuildCursors.cs, `DrawBuildCursors`).
    /// Only the host's SAVE writes the files. Preview: `CELLEDMODE=1 CEDBUILD=1 [CEDEDIT=entry,cell] [CEDCURSOR=x,y,name] shot.sh x hud`.
    public partial class ArenaApp
    {
        bool cedBuildOn;            // your BUILD view
        V2 cedBuildFocus;           // where it looks
        float cedBuildZoom = 0.35f; // how far out (the camera's zoom: 1 is the hub's box on screen)
        int cedEdEntry = -1, cedEdCell = -1;  // the room and cell being edited in place, -1 none
        float cedBuildApplyT;
        bool cedBuildHooked;        // (the live-edit hook is on: `CedBuildEditIn`)
        Rect cedDockR, cedCanvasR;  // (this frame's dock and in-place canvas: the wheel and clicks there aren't the world's)
        const float CedBuildZoomMin = 0.1f, CedBuildZoomMax = 1.6f, CedEditZoom = 0.62f;

        bool CedBuildViewOn => cedBuildOn && game.CellEdOn && game.Running;
        bool CedEditingInPlace => CedBuildViewOn && cedEdEntry >= 0 && cedEdEntry < game.CellEdEntries.Count && !cellEditorOpen;
        bool CedPadInPlace => CedBuildViewOn && cedEdPad && !cellEditorOpen;  // (an arena plan drawn over the START pad)
        bool CedInPlace => CedEditingInPlace || CedPadInPlace;
        bool cedEdPad;

        /// Stop editing in place (a whole room closes first: its cell's own UNDO comes back).
        void CedStopInPlace()
        {
            if (cedWholeOn)
                CedCloseWhole();
            cedEdEntry = cedEdCell = -1;
            cedEdPad = false;
        }

        /// BUILD on or off: on, the camera starts over where you stand, pulled out; off, it follows you again.
        void CedBuildToggle()
        {
            cedBuildOn = !cedBuildOn;
            CedStopInPlace();
            if (cedBuildOn && game.Me != null)
            {
                cedBuildFocus = game.Me.Pos;
                cedBuildZoom = 0.35f;
            }
        }

        /// The camera in the BUILD view (CameraZoom.cs, once a frame): the wheel zooms (not over a panel), the keys pan.
        bool CedBuildCam(float dt)
        {
            if (!CedBuildViewOn)
                return false;
            var mp = GuiMouse();
            bool overUi = cedDockR.Contains(mp) || cedSpawnR.Contains(mp) || cedWarpR.Contains(mp) || cedPlateR.Contains(mp);
            float wheel = Input.mouseScrollDelta.y;
            if (!overUi && !cellEditorOpen && (wheel > 0.01f || wheel < -0.01f))
                cedBuildZoom = Mathf.Clamp(cedBuildZoom * Mathf.Pow(1.12f, Mathf.Clamp(wheel, -3f, 3f)), CedBuildZoomMin, CedBuildZoomMax);
            if (GUIUtility.keyboardControl == 0 && !chatOpen && !cellEditorOpen)
            {
                bool keys = !CedInPlace;  // (editing a cell, the letters are its tools' keys: only the arrows pan)
                float x = (Input.GetKey(KeyCode.RightArrow) || keys && Keybinds.MoveHeld(KeyAction.MoveRight) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) || keys && Keybinds.MoveHeld(KeyAction.MoveLeft) ? 1f : 0f);
                float y = (Input.GetKey(KeyCode.DownArrow) || keys && Keybinds.MoveHeld(KeyAction.MoveDown) ? 1f : 0f) - (Input.GetKey(KeyCode.UpArrow) || keys && Keybinds.MoveHeld(KeyAction.MoveUp) ? 1f : 0f);
                cedBuildFocus += new V2(x, y) * (1100f / Mathf.Max(0.1f, cedBuildZoom) * dt);
            }
            var w = game.ExpansionWorld;
            cedBuildFocus = new V2(Mathf.Clamp(cedBuildFocus.X, w.Min.X, w.Max.X), Mathf.Clamp(cedBuildFocus.Y, w.Min.Y, w.Max.Y));
            camFocus = cedBuildFocus;
            camZoom = cedBuildZoom;
            return true;
        }

        /// The mouse in the HUD's coordinates (the frame's IMGUI ones), outside OnGUI too.
        Vector2 GuiMouse() => new Vector2((Input.mousePosition.x - offX) / scale, (UnityEngine.Screen.height - Input.mousePosition.y - offY) / scale);

        /// Your pointer for everyone, and the working copies put in (every 0.2 s) so your edits reach the others while you make them.
        void CedBuildTick()
        {
            if (!game.CellEdOn || !game.Running)
                return;
            if (!cedBuildHooked)
            {
                game.BuildEditIn += CedBuildEditIn;
                game.BuildEditIn += (d, key) => CedEditBump();  // (another player's edit: the cached problems and UNSAVED checks again)
                cedBuildHooked = true;
            }
            byte state = cellEditorOpen || CedInPlace ? BuildCursors.Editing : CedBuildViewOn ? BuildCursors.Overhead : BuildCursors.Walking;
            string what = "";
            if (CedPadInPlace)
                what = ArNoCore ? "" : ArName(arKind, ArIndex(arKind));
            else if (CedEditingInPlace && cedWholeOn)
                what = cedWholeName;
            else if (CedEditingInPlace)
                what = CellLayouts.All.Length > 0 ? CellLayouts.All[Mathf.Clamp(cedIndex, 0, CellLayouts.All.Length - 1)].Name : "";
            else if (cellEditorOpen)
                what = cedTab == 0 ? (CellLayouts.All.Length > 0 ? CellLayouts.All[Mathf.Clamp(cedIndex, 0, CellLayouts.All.Length - 1)].Name : "") : cedTab == 1 ? "Rooms" : "Arenas";
            game.SetBuildCursor(MouseFloor(), state, what);
            cedBuildApplyT -= Time.unscaledDeltaTime;
            if (cedBuildApplyT > 0f || Input.GetMouseButton(0))  // (not mid-drag: the drag lands as one edit)
                return;
            cedBuildApplyT = 0.2f;
            if (cedWork != null)
                CedApplyAll();
            CoreApplyAll();
            HubApplyAll();
            ArenaApplyAll();
        }

        /// Another player's edit landed: the working copy of that thing is dropped (made again from the new one), so you see it at once.
        void CedBuildEditIn(BuildDomain d, string key)
        {
            switch (d)
            {
                case BuildDomain.Cell:
                {
                    if (cedWork == null)
                        break;
                    var before = game.BuildCellsBefore;  // (the cells as they were: the open one's name, before the edit moved the places)
                    string open = cedIndex >= 0 && cedIndex < before.Length ? before[cedIndex].Name : null;
                    if (cedWork.Length != CellLayouts.All.Length || open == null || CellLayouts.IndexOf(open) != cedIndex)
                    {
                        if (open != null && !cedWholeOn)  // (its UNDO / REDO kept under its name, the new place's brought back)
                            cedHistory[open] = new[] { new List<CellLayout>(cedUndo), new List<CellLayout>(cedRedo) };
                        cedWork = null;  // (a cell came or went: the places moved; find the open one again by name)
                        int at = open == null ? -1 : CellLayouts.IndexOf(open);
                        cedIndex = at >= 0 ? at : 0;
                        if (!cedWholeOn)
                            CedLoadHistory();
                        break;
                    }
                    int i = CellLayouts.IndexOf(key);
                    if (i >= 0)
                        cedWork[i] = null;
                    break;
                }
                case BuildDomain.Core:
                {
                    int i = System.Array.FindIndex(CoreLayouts.All, c => c.Name == key);
                    if (i >= 0 && i < coreWork.Length)
                        coreWork[i] = null;
                    else  // (a plan came or went: the places moved)
                        for (int k = 0; k < coreWork.Length; k++)
                            coreWork[k] = null;
                    break;
                }
                case BuildDomain.Hub:
                    foreach (var id in HubLayoutEdits.Ids())
                        if (Layouts.Get(id).Name == key && (int)id < hubWork.Length)
                            hubWork[(int)id] = null;
                    break;
                case BuildDomain.Arena:
                {
                    int i = System.Array.FindIndex(BossArenas.All, a => a.Name == key);
                    if (i >= 0 && i < arenaWork.Length)
                        arenaWork[i] = null;
                    break;
                }
            }
        }

        /// A click in the BUILD view on a room's cell: edit that cell in place (its layout and turn, as THIS ROOM finds them).
        bool CedEditAt(V2 p)
        {
            int e = CellShowcase.CellAt(game.CellEdEntries, p);
            if (e < 0)
                return false;
            var at = game.DevRoomAt(p);
            if (at.Kind != Game.DevRoomKind.Cell)
            {
                cedBuildNote = at.Why;
                return false;
            }
            CellShowcase.LatticeAt(p, out int cx, out int cy);
            var entry = game.CellEdEntries[e];
            cedEdEntry = e;
            cedEdCell = 0;
            for (int i = 0; i < entry.Cells.Length; i++)
                if (entry.X + entry.Cells[i][0] == cx && entry.Y + entry.Cells[i][1] == cy)
                    cedEdCell = i;
            if (cedWholeOn)
                CedCloseWhole();
            cedEdPad = false;
            CedResetDrag();
            cedTab = 0;
            CedStashHistory();
            cedIndex = at.Plan.Layout;
            cedRot = at.Plan.Rot;
            CedLoadHistory();
            cedNote = "";
            cedBuildNote = "";
            V2 mid = new V2(Expansion.GridX0 + (cx + 0.5f) * Expansion.GridCell, Expansion.GridY0 + (cy + 0.5f) * Expansion.GridCell);
            cedBuildFocus = mid + new V2(Expansion.GridCell * 0.18f, 0f);  // (a little left of the middle: the dock is at the right)
            cedBuildZoom = Mathf.Max(cedBuildZoom, CedEditZoom);
            return true;
        }

        string cedBuildNote = "";

        /// The world rect being edited, on screen: the cell, or (a whole room) the room's cell box.
        Rect CedEditRect()
        {
            var e = game.CellEdEntries[cedEdEntry];
            float x0, y0, x1, y1;
            if (cedWholeOn)
            {
                RoomWhole.Frame(cedWholeShape, out int fw, out int fh);
                x0 = e.X0;
                y0 = e.Y0;
                x1 = e.X0 + fw / CellLayouts.Cell * Expansion.GridCell;
                y1 = e.Y0 + fh / CellLayouts.Cell * Expansion.GridCell;
            }
            else
            {
                var q = e.Cells[Mathf.Clamp(cedEdCell, 0, e.Cells.Length - 1)];
                x0 = e.X0 + q[0] * Expansion.GridCell;
                y0 = e.Y0 + q[1] * Expansion.GridCell;
                x1 = x0 + Expansion.GridCell;
                y1 = y0 + Expansion.GridCell;
            }
            return ScreenBox(x0, y0, x1, y1);
        }

        Rect ScreenBox(float x0, float y0, float x1, float y1)
        {
            V2 a = ToUi(new V2(x0, y0)), b = ToUi(new V2(x1, y1));
            return new Rect(Mathf.Min(a.X, b.X), Mathf.Min(a.Y, b.Y), Mathf.Abs(b.X - a.X), Mathf.Abs(b.Y - a.Y));
        }

        /// WHOLE ROOM: the room's cells drawn as one canvas over the world (a hand-made room's shown set, or the rolled cells of a
        /// shape: SAVE TO ROOM makes those a new room).
        void CedWholeInPlace()
        {
            if (cedEdEntry < 0 || cedEdEntry >= game.CellEdEntries.Count)
                return;
            var e = game.CellEdEntries[cedEdEntry];
            var room = e.Group == CellShowcase.Group.Rooms ? RoomDesigns.All.Find(d => d != null && d.Name == e.Name && d.Shape == e.Shape) : null;
            if (e.Group == CellShowcase.Group.Rooms && room == null)
            {
                cedBuildNote = e.Name + " is gone (someone took it away).";
                return;
            }
            CedOpenWhole(e.Shape, room, Mathf.Max(0, e.Set));
            if (room == null)
            {
                var picks = new List<RoomPick>();
                for (int i = 0; i < e.Cells.Length; i++)
                {
                    var at = game.DevRoomAt(new V2(e.X0 + (e.Cells[i][0] + 0.5f) * Expansion.GridCell, e.Y0 + (e.Cells[i][1] + 0.5f) * Expansion.GridCell));
                    bool cell = at.Kind == Game.DevRoomKind.Cell && at.Plan.Layout >= 0 && at.Plan.Layout < CellLayouts.All.Length;
                    picks.Add(cell ? new RoomPick(CellLayouts.All[at.Plan.Layout].Name, 1, at.Plan.Rot) : new RoomPick(""));
                }
                cedWhole = RoomWhole.Compose(e.Shape, picks);
                cedWhole.Name = cedWholeName;
                cedWholeOpened = CellLayoutEdits.Clone(cedWhole);  // (REVERT comes back to these)
                cedWholeSaved = "";  // (not a room yet: SAVE TO ROOM is lit)
                cedNote = "These rolled cells drawn as one. SAVE TO ROOM makes them a new room (in everyone's game at once).";
            }
            RoomWhole.Frame(e.Shape, out int fw, out int fh);
            float cols = fw / (float)CellLayouts.Cell, rows = fh / (float)CellLayouts.Cell;
            cedBuildFocus = new V2(e.X0 + cols * Expansion.GridCell / 2f + Expansion.GridCell * 0.18f * Mathf.Max(cols, rows), e.Y0 + rows * Expansion.GridCell / 2f);
            cedBuildZoom = Mathf.Clamp(Mathf.Min((W - 380f) / (cols * Expansion.GridCell), (H - 140f) / (rows * Expansion.GridCell)), CedBuildZoomMin, CedBuildZoomMax);
        }

        /// ROOM SETUP: the full editor's ROOMS tab on this room (its slots, sets, tiers, LIVE or DRAFT).
        void CedRoomSetup()
        {
            var e = game.CellEdEntries[cedEdEntry];
            int i = RoomDesigns.All.FindIndex(d => d != null && d.Name == e.Name && d.Shape == e.Shape);
            CedStopInPlace();
            OpenCellEditor();
            cedTab = 1;
            if (i >= 0)
            {
                rdShape = (int)e.Shape;
                rdRoom = i;
                rdSet = Mathf.Max(0, e.Set);
            }
        }

        // --- WHO'S HERE: a ring in a player's colour round what they edit ---------------------------------------------------------

        struct CedNamedCell { public float X0, Y0; public string Cell, Room; }
        readonly List<CedNamedCell> cedCellNames = new List<CedNamedCell>();
        float cedCellNamesT;

        /// Every spawned cell's layout name (what THIS ROOM rolled there), found again twice a second.
        void CedFindCellNames()
        {
            cedCellNamesT -= Time.unscaledDeltaTime;
            if (cedCellNamesT > 0f)
                return;
            cedCellNamesT = 0.5f;
            cedCellNames.Clear();
            foreach (var e in game.CellEdEntries)
                foreach (var q in e.Cells)
                {
                    float x0 = e.X0 + q[0] * Expansion.GridCell, y0 = e.Y0 + q[1] * Expansion.GridCell;
                    var at = game.DevRoomAt(new V2(x0 + Expansion.GridCell / 2f, y0 + Expansion.GridCell / 2f));
                    string cell = at.Kind == Game.DevRoomKind.Cell && at.Plan.Layout >= 0 && at.Plan.Layout < CellLayouts.All.Length ? CellLayouts.All[at.Plan.Layout].Name : "";
                    cedCellNames.Add(new CedNamedCell { X0 = x0, Y0 = y0, Cell = cell, Room = e.Group == CellShowcase.Group.Layouts ? "" : e.Name });
                }
        }

        /// Others editing (their pointer's What): a ring in their colour round each cell of it, and their name on it.
        void DrawWhosHere()
        {
            CedFindCellNames();
            foreach (var kv in game.BuildCursorsNow)
            {
                var c = kv.Value;
                if (kv.Key == game.MyId || c.State != BuildCursors.Editing || c.What.Length == 0 || !game.Players.TryGetValue(kv.Key, out var pl))
                    continue;
                var col = BuildCursorCols[System.Math.Abs(kv.Key) % BuildCursorCols.Length];
                foreach (var n in cedCellNames)
                {
                    if (n.Cell != c.What && n.Room != c.What)
                        continue;
                    var r = ScreenBox(n.X0, n.Y0, n.X0 + Expansion.GridCell, n.Y0 + Expansion.GridCell);
                    if (r.xMax < 0f || r.x > W || r.yMax < 0f || r.y > H)
                        continue;
                    CrtKit.Frame(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), 3f, col.WithAlpha(0.9f));
                    string tag = CedHereTag(pl.Name ?? "Player");
                    var tr = new Rect(r.x + 8f, r.y + 8f, Mathf.Min(r.width - 16f, 12f + tag.Length * 6.6f), 18f);
                    Ui.Fill(tr, col.WithAlpha(0.9f));
                    Ui.Label(new Rect(tr.x + 6f, tr.y, tr.width - 6f, tr.height), tag, 10, CrtStyle.Black, TextAnchor.MiddleLeft, true);
                }
            }
        }

        readonly Dictionary<string, string> cedHereTags = new Dictionary<string, string>();

        /// "NAME IS HERE" for a player's name (made once a name, not every GUI event).
        string CedHereTag(string name)
        {
            if (!cedHereTags.TryGetValue(name, out string tag))
                cedHereTags[name] = tag = name.ToUpperInvariant() + " IS HERE";
            return tag;
        }

        /// The players (not you) whose pointer edits `what` too.
        string CedAlsoHere(string what)
        {
            if (string.IsNullOrEmpty(what))
                return "";
            cedAlsoNames.Clear();
            foreach (var kv in game.BuildCursorsNow)
                if (kv.Key != game.MyId && kv.Value.State == BuildCursors.Editing && kv.Value.What == what && game.Players.TryGetValue(kv.Key, out var pl))
                    cedAlsoNames.Add(pl.Name ?? "Player");
            bool same = cedAlsoNames.Count == cedAlsoWas.Count;
            for (int i = 0; same && i < cedAlsoNames.Count; i++)
                same = cedAlsoNames[i] == cedAlsoWas[i];
            if (!same)  // (joined again only when someone came or went)
            {
                cedAlsoWas.Clear();
                cedAlsoWas.AddRange(cedAlsoNames);
                cedAlso = string.Join(", ", cedAlsoNames.ToArray());
            }
            return cedAlso;
        }

        readonly List<string> cedAlsoNames = new List<string>(), cedAlsoWas = new List<string>();
        string cedAlso = "";

        // --- TEAM UNDO / REDO: one history for everyone's edits (the host keeps it: BuildSync.cs) --------------------------------

        /// Ctrl+Alt+Z takes back the team's last edit (anyone's), Ctrl+Alt+Y (or Ctrl+Alt+Shift+Z) makes it again.
        void CedTeamUndoKeys(Event ev)
        {
            if (ev.type != EventType.KeyDown || !(ev.control || ev.command) || !ev.alt || GUIUtility.keyboardControl != 0)
                return;
            if (ev.keyCode == KeyCode.Z) { CedTeamUndo(ev.shift); ev.Use(); }
            else if (ev.keyCode == KeyCode.Y) { CedTeamUndo(true); ev.Use(); }
        }

        void CedTeamUndo(bool redo)
        {
            if (cedWholeOn && CedWholeDirty)
            {
                cedBuildNote = cedNote = "Your whole-room drawing isn't in the room yet: SAVE TO ROOM it (or BACK) before a TEAM " + (redo ? "REDO." : "UNDO.");
                return;
            }
            game.BuildTeamUndo(redo);
            cedBuildNote = "";
        }

        /// TEAM UNDO · n and TEAM REDO · n, side by side in `r`.
        void DrawCedTeamUndo(Rect r)
        {
            float w = (r.width - 6f) / 2f;
            int u = game.BuildUndoCount, re = game.BuildRedoCount;
            if (DkTintKey(new Rect(r.x, r.y, w, r.height), "TEAM UNDO · " + u, CrtStyle.Head, false, 10) && u > 0)
                CedTeamUndo(false);
            if (DkTintKey(new Rect(r.x + w + 6f, r.y, w, r.height), "TEAM REDO · " + re, CrtStyle.Head, false, 10) && re > 0)
                CedTeamUndo(true);
        }

        // --- ARENAS on the START pad --------------------------------------------------------------------------------------------

        /// The START pad's world box (the grid core's two cells).
        static void PadBox(out float x0, out float y0, out float x1, out float y1)
        {
            x0 = Expansion.GridX0;
            y0 = Expansion.GridY0;
            x1 = x0 + 2 * Expansion.GridCell;
            y1 = y0 + Expansion.GridCell;
        }

        static bool OnPad(V2 p)
        {
            PadBox(out float x0, out float y0, out float x1, out float y1);
            return p.X >= x0 && p.X < x1 && p.Y >= y0 && p.Y < y1;
        }

        void CedPadOpen()
        {
            CedStopInPlace();
            cedEdPad = true;
            cedBuildNote = "";
            if (arKind == 1 && CoreLayouts.All.Length == 0)
                arKind = 0;
            if (arKind == 0 && HubIds().Count == 0)
                arKind = 2;
            ArPick(arKind, ArIndex(arKind));
            PadBox(out float x0, out float y0, out float x1, out float y1);
            cedBuildFocus = new V2((x0 + x1) / 2f + 260f, (y0 + y1) / 2f + 120f);
            cedBuildZoom = Mathf.Clamp(Mathf.Min((W - 400f) / (x1 - x0 + 600f), (H - 160f) / (y1 - y0 + 300f)), CedBuildZoomMin, CedBuildZoomMax);
        }

        /// The plan over the pad at the world's scale: the hub's 1600 x 900 where the hub is, the core's plan on the pad's two cells,
        /// a boss arena round the hub as it is fought.
        void DrawCedPad()
        {
            ArKeys();
            if (arKind == 0)
                coreTool = CoreToolOfHub(hubTool);
            var problems = ArProblems();
            float k = Mathf.Abs(ToUi(new V2(1000f, 0f)).X - ToUi(new V2(0f, 0f)).X) / 1000f;  // (screen px a world unit)
            V2 o = ToUi(new V2(0f, 0f));
            if (arKind == 2)
            {
                coreOnArena = true;
                coreSpotK = CoreLayouts.FrameToWorld / BossArenas.FrameToWorld;
            }
            try
            {
                if (ArNoCore)
                {
                    PadBox(out float x0, out float y0, out float x1, out float y1);
                    DrawArNoCore(cedCanvasR = ScreenBox(x0, y0, x1, y1));
                }
                else if (arKind == 0)
                {
                    var canvas = cedCanvasR = new Rect(o.X, o.Y, Game.Width * k, Game.Height * k);
                    Ui.Fill(canvas, CrtStyle.PanelShade.WithAlpha(0.9f));
                    DrawHubCanvas(canvas, k, HubData());
                }
                else if (arKind == 1)
                {
                    PadBox(out float x0, out float y0, out float x1, out float y1);
                    var cv = cedCanvasR = ScreenBox(x0, y0, x1, y1);
                    float ck = cv.width / CoreLayouts.W;
                    var layout = CoreLayouts.All[coreIndex];
                    Ui.Fill(cv, CrtStyle.PanelShade.WithAlpha(0.9f));
                    DrawCoreCanvas(cv, ck, CoreEditArea(layout), CorePieces(), CoreGridAlpha, (At, Spot) =>
                    {
                        foreach (var dl in CoreLayoutEdits.DoorLanes())
                            Ui.Fill(At(dl[0], dl[1], dl[2] - dl[0], dl[3] - dl[1]), CrtStyle.Head.WithAlpha(0.10f));
                    });
                }
                else
                {
                    var a = ArenaWork();
                    var box = BossArenas.FrameBox(a);
                    float bw = box[2] - box[0], bh = box[3] - box[1], fk = k * BossArenas.FrameToWorld;  // (the frame's units on screen)
                    var region = new Rect(o.X + box[0] * fk - 12f, o.Y + box[1] * fk - 12f, bw * fk + 24f, bh * fk + 40f);  // (so the frame's scale is the world's)
                    var back = new Rect(o.X + box[0] * fk, o.Y + box[1] * fk, bw * fk, bh * fk);
                    Ui.Fill(back, CrtStyle.PanelShade.WithAlpha(0.9f));
                    cedCanvasR = DrawArenaFrame(region, a);
                    cedCanvasR = new Rect(cedCanvasR.x - 14f, cedCanvasR.y - 14f, cedCanvasR.width + 28f, cedCanvasR.height + 28f);  // (the side grips too)
                }
                var c = cedCanvasR;
                CrtKit.Frame(new Rect(c.x - 3f, c.y - 3f, c.width + 6f, c.height + 6f), 2f, CrtStyle.Gold);
                Ui.Label(new Rect(c.x, c.y - 22f, Mathf.Max(c.width, 400f), 18f), ArKindNames[arKind] + (ArNoCore ? "" : "  ·  " + ArName(arKind, ArIndex(arKind))) + "  ·  drawn where it stands",
                    11, CrtStyle.Gold, TextAnchor.MiddleLeft, true);

                var dock = DrawCedDockHead("ARENA IN PLACE", false);
                if (dock.width <= 0f)
                    return;
                var kinds = new Rect(dock.x + 10f, dock.y + 42f, dock.width - 20f, 22f);
                float kw = (kinds.width - 8f) / 3f;
                for (int i = 0; i < 3; i++)
                    if (DkTintKey(new Rect(kinds.x + i * (kw + 4f), kinds.y, kw, kinds.height), ArPadChips[i], CrtStyle.Head, arKind == i, 10) && arKind != i && ArCount(i) > 0)
                        ArPick(i, ArIndex(i));
                var pick = new Rect(kinds.x, kinds.yMax + 6f, kinds.width, 22f);
                if (DkTinyKey(new Rect(pick.x, pick.y, 26f, pick.height), "<", false, 11, CrtStyle.Head)) ArStep(-1);
                if (DkTinyKey(new Rect(pick.xMax - 26f, pick.y, 26f, pick.height), ">", false, 11, CrtStyle.Head)) ArStep(1);
                Ui.Label(new Rect(pick.x + 30f, pick.y, pick.width - 60f, pick.height), ArNoCore ? "NO PLANS YET" : ArName(arKind, ArIndex(arKind)), 11, CrtStyle.White, TextAnchor.MiddleCenter, true);
                float y = pick.yMax + 6f;
                y = DrawCedDockShared(dock, y, ArNoCore ? "" : ArName(arKind, ArIndex(arKind)));
                DrawArRight(new Rect(dock.x + 10f, y, dock.width - 20f, dock.yMax - y - 10f), problems);
            }
            finally { coreOnArena = false; coreSpotK = 1f; }
        }

        static readonly string[] ArPadChips = { "HUB", "CORE", "BOSS ARENA" };

        // --- The dock ------------------------------------------------------------------------------------------------------------

        /// The dock at the right: its fill, its title, FULL EDITOR and DONE. A zero rect if a key closed it.
        Rect DrawCedDockHead(string title, bool roomKeys)
        {
            var dock = cedDockR = new Rect(W - 330f, 80f, 320f, H - 90f);
            Ui.Fill(dock, CrtStyle.PanelShade.WithAlpha(0.97f));  // (opaque: the world's lines don't show through the tools)
            DkHud(dock, CrtStyle.Gold);
            var head = new Rect(dock.x + 10f, dock.y + 8f, dock.width - 20f, 26f);
            Ui.Label(new Rect(head.x, head.y, 160f, head.height), title, 13, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
            if (DkTintKey(new Rect(head.xMax - 150f, head.y, 96f, head.height), "FULL EDITOR", CrtStyle.Head, false, 10))
            {
                CedStopInPlace();
                OpenCellEditor();  // (every tab: ROOMS, ARENAS; edits sync just the same)
                return new Rect(0f, 0f, 0f, 0f);
            }
            if (DkTintKey(new Rect(head.xMax - 48f, head.y, 48f, head.height), "DONE", CrtStyle.Gold, false, 10))
            {
                CedStopInPlace();
                return new Rect(0f, 0f, 0f, 0f);
            }
            return dock;
        }

        /// Under the dock's head: who else edits this (the last edit wins), and TEAM UNDO / REDO. Returns the y under them.
        float DrawCedDockShared(Rect dock, float y, string what)
        {
            string also = CedAlsoHere(what);
            if (also.Length > 0)
            {
                var warn = new Rect(dock.x + 10f, y, dock.width - 20f, 30f);
                Ui.Fill(warn, CrtStyle.Danger.WithAlpha(0.18f));
                Ui.Fill(new Rect(warn.x, warn.y, 3f, warn.height), CrtStyle.Danger);
                Ui.Label(new Rect(warn.x + 8f, warn.y, warn.width - 10f, warn.height), also.ToUpperInvariant() + " EDITS THIS TOO: the last edit wins. Take turns, or TEAM UNDO.", 9, CrtStyle.Danger, TextAnchor.MiddleLeft, true, true);
                y = warn.yMax + 6f;
            }
            DrawCedTeamUndo(new Rect(dock.x + 10f, y, dock.width - 20f, 22f));
            return y + 28f;
        }

        /// The BUILD view's HUD (from DrawCellEdHud): who's where, the cell or room being edited with its canvas over the world and the
        /// dock, or the arena on the START pad; a hint and TEAM UNDO otherwise.
        void DrawCedBuild()
        {
            cedDockR = cedCanvasR = new Rect(0f, 0f, 0f, 0f);
            if (!CedBuildViewOn)
                return;
            if (cedEdEntry >= game.CellEdEntries.Count)
                CedStopInPlace();
            var ev = Event.current;
            CedTeamUndoKeys(ev);
            DrawWhosHere();
            if (CedPadInPlace)
            {
                CedPopCapture();
                DrawCedPad();
                CedPopRelease();
                if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape && GUIUtility.keyboardControl == 0)
                {
                    CedStopInPlace();
                    ev.Use();
                }
                return;
            }
            if (!CedEditingInPlace)
            {
                string tip = cedBuildNote.Length > 0 ? cedBuildNote : "BUILD VIEW  ·  click a room's cell to edit it in place, the START pad for the arenas  ·  wheel zooms, WASD pans  ·  O walks again";
                Ui.Label(new Rect(W / 2f - 400f, H - 40f, 800f, 20f), tip, 12, CellEdColor, TextAnchor.MiddleCenter, true);
                DrawCedTeamUndo(new Rect(W / 2f - 130f, H - 70f, 260f, 22f));
                return;
            }
            CedPopCapture();
            var l = CedLayout();
            CedKeys(l);
            if (!CedEditingInPlace)  // (a key closed it)
            {
                CedPopRelease();
                return;
            }
            l = CedLayout();
            var problems = CedProblems(l);
            var cell = cedCanvasR = CedEditRect();
            CrtKit.Frame(new Rect(cell.x - 3f, cell.y - 3f, cell.width + 6f, cell.height + 6f), 2f, CrtStyle.Gold);
            if (cedWholeOn)
                Ui.Fill(cell, CrtStyle.PanelShade.WithAlpha(0.9f));  // (the frame's corners off the room: not the world under them)
            DrawCedCanvas(cell, l, problems);
            DrawCedProblemStrip(new Rect(cell.x, cell.yMax + 6f, cell.width, 18f), problems);
            Ui.Label(new Rect(cell.x, cell.y - 22f, Mathf.Max(cell.width, 400f), 18f), cedWholeOn
                ? cedWholeName.ToUpperInvariant() + "  ·  the whole room as one  ·  SAVE TO ROOM puts it in everyone's game"
                : l.Name.ToUpperInvariant() + (cedRot > 0 ? "  ·  turned " + cedRot * 90 + "°" : "") + "  ·  every room using this cell changes with it", 11, CrtStyle.Gold, TextAnchor.MiddleLeft, true);

            var entry = game.CellEdEntries[cedEdEntry];
            var dock = DrawCedDockHead(cedWholeOn ? "WHOLE ROOM" : "EDIT IN PLACE", true);
            if (dock.width <= 0f)
            {
                CedPopRelease();
                return;
            }
            float y = dock.y + 42f;
            bool multi = entry.Cells.Length > 1 && entry.Group != CellShowcase.Group.Layouts;
            bool setup = entry.Group == CellShowcase.Group.Rooms;
            if (multi)
            {
                float kw = setup ? (dock.width - 26f) / 2f : dock.width - 20f;
                if (cedWholeOn)
                {
                    if (DkTintKey(new Rect(dock.x + 10f, y, kw, 22f), "ONE CELL", CrtStyle.Head, false, 10))
                    {
                        if (CedWholeDirty)
                            cedNote = "Unsaved: SAVE TO ROOM first, or BACK drops the drawing.";
                        else
                            CedCloseWhole();
                    }
                }
                else if (DkTintKey(new Rect(dock.x + 10f, y, kw, 22f), "WHOLE ROOM", CrtStyle.Gold, false, 10))
                    CedWholeInPlace();
                if (setup && DkTintKey(new Rect(dock.x + 16f + kw, y, kw, 22f), "ROOM SETUP", CrtStyle.Head, false, 10))
                {
                    CedRoomSetup();
                    CedPopRelease();
                    return;
                }
                y += 28f;
            }
            y = DrawCedDockShared(dock, y, cedWholeOn ? cedWholeName : l.Name);
            var right = new Rect(dock.x + 10f, y, dock.width - 20f, dock.yMax - y - 10f);
            DrawCedRightColumn(right, new Rect(right.x, right.yMax - 58f, right.width, 58f), l);
            CedPopRelease();
            switch (cedPop)
            {
                case CedPop.Help: DrawCedHelp(); break;
                case CedPop.Roll: DrawCedRollPop(CedLayout()); break;
                case CedPop.Shape: DrawCedShapePop(); break;
                case CedPop.None: case CedPop.Pick: break;
                default: DrawCedMenu(); break;
            }
            if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape && GUIUtility.keyboardControl == 0)
            {
                if (cedWholeOn && !CedWholeDirty)
                    CedCloseWhole();
                else if (!cedWholeOn)
                    CedStopInPlace();
                ev.Use();
            }
        }

        /// A click in the BUILD view that isn't on a panel or the canvas: a room's cell opens in place, the START pad its arenas;
        /// elsewhere stops editing.
        bool CedBuildClick(Event ev)
        {
            if (!CedBuildViewOn || ev.type != EventType.MouseDown || cellEditorOpen)
                return false;
            if (cedDockR.Contains(ev.mousePosition) || cedCanvasR.Contains(ev.mousePosition) || cedPopRect.Contains(ev.mousePosition) && cedPop != CedPop.None)
                return false;
            if (ev.button == 1)
            {
                if (!(cedWholeOn && CedWholeDirty))
                    CedStopInPlace();
                ev.Use();
                return true;
            }
            if (ev.button != 0)
                return false;
            if (cedWholeOn && CedWholeDirty)
            {
                cedNote = "Unsaved: SAVE TO ROOM first, or BACK drops the drawing.";
                ev.Use();
                return true;
            }
            var at = MouseFloor();
            if (OnPad(at))
                CedPadOpen();
            else if (!CedEditAt(at))
                CedStopInPlace();
            ev.Use();
            return true;
        }

        static readonly Color[] BuildCursorCols = { CrtStyle.BuildCursorBlue, CrtStyle.BuildCursorPink, CrtStyle.BuildCursorGreen, CrtStyle.BuildCursorGold };

        /// Everyone else's pointer: a small arrow in their colour, their name, and what they're editing (BUILD view and the editor alike).
        void DrawBuildCursors()
        {
            foreach (var kv in game.BuildCursorsNow)
            {
                if (kv.Key == game.MyId || kv.Value.State == BuildCursors.Off || !game.Players.TryGetValue(kv.Key, out var pl))
                    continue;
                var c = kv.Value;
                if (c.State == BuildCursors.Walking)
                    continue;  // (walking, your player shows where you are)
                var col = BuildCursorCols[System.Math.Abs(kv.Key) % BuildCursorCols.Length];
                V2 s = ToUi(c.At);
                if (s.X < -20f || s.X > W + 20f || s.Y < -20f || s.Y > H + 20f)
                    continue;
                for (int i = 0; i < 9; i++)  // (an arrow: rows narrowing, pointing up-left like a mouse pointer)
                    Ui.Fill(new Rect(s.X, s.Y + i * 1.6f, 1.5f + i * 1.3f, 1.6f), col);
                Ui.Fill(new Rect(s.X + 2f, s.Y + 14f, 3f, 6f), col);
                string tag = (pl.Name ?? "Player") + (c.What.Length > 0 ? "  ·  " + c.What : "");
                var tr = new Rect(s.X + 14f, s.Y + 12f, Mathf.Min(260f, 9f + tag.Length * 6.6f), 18f);
                Ui.Fill(tr, CrtStyle.Black.WithAlpha(0.65f));
                Ui.Fill(new Rect(tr.x, tr.y, 2f, tr.height), col);
                Ui.Label(new Rect(tr.x + 6f, tr.y, tr.width - 6f, tr.height), tag, 10, col, TextAnchor.MiddleLeft, true);
            }
        }
    }
}
