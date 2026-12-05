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

        /// BUILD on or off: on, the camera starts over where you stand, pulled out; off, it follows you again.
        void CedBuildToggle()
        {
            cedBuildOn = !cedBuildOn;
            cedEdEntry = cedEdCell = -1;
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
                bool keys = !CedEditingInPlace;  // (editing a cell, the letters are its tools' keys: only the arrows pan)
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
                cedBuildHooked = true;
            }
            byte state = cellEditorOpen || CedEditingInPlace ? BuildCursors.Editing : CedBuildViewOn ? BuildCursors.Overhead : BuildCursors.Walking;
            string what = "";
            if (CedEditingInPlace)
                what = CellLayouts.All.Length > 0 ? CellLayouts.All[Mathf.Clamp(cedIndex, 0, CellLayouts.All.Length - 1)].Name : "";
            else if (cellEditorOpen)
                what = cedTab == 0 ? (CellLayouts.All.Length > 0 ? CellLayouts.All[Mathf.Clamp(cedIndex, 0, CellLayouts.All.Length - 1)].Name : "") : cedTab == 1 ? "Rooms" : "Arenas";
            game.SetBuildCursor(MouseArena(), state, what);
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
                    if (cedWork == null)
                        break;
                    string open = cedIndex >= 0 && cedIndex < cedWork.Length && cedIndex < CellLayouts.All.Length ? CellLayouts.All[cedIndex].Name : null;
                    if (cedWork.Length != CellLayouts.All.Length)
                    {
                        cedWork = null;  // (a cell came or went: the places moved; find the open one again by name)
                        int at = open == null ? -1 : CellLayouts.IndexOf(open);
                        cedIndex = at >= 0 ? at : 0;
                        break;
                    }
                    int i = CellLayouts.IndexOf(key);
                    if (i >= 0)
                        cedWork[i] = null;
                    break;
                case BuildDomain.Core:
                    for (int k = 0; k < coreWork.Length; k++)
                        coreWork[k] = null;
                    break;
                case BuildDomain.Hub:
                    for (int k = 0; k < hubWork.Length; k++)
                        hubWork[k] = null;
                    break;
                case BuildDomain.Arena:
                    for (int k = 0; k < arenaWork.Length; k++)
                        arenaWork[k] = null;
                    break;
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
            CedResetDrag();
            cedWholeOn = false;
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

        /// The world rect of the cell being edited, on screen.
        Rect CedEditRect()
        {
            var e = game.CellEdEntries[cedEdEntry];
            var q = e.Cells[Mathf.Clamp(cedEdCell, 0, e.Cells.Length - 1)];
            V2 a = ToUi(new V2(e.X0 + q[0] * Expansion.GridCell, e.Y0 + q[1] * Expansion.GridCell));
            V2 b = ToUi(new V2(e.X0 + (q[0] + 1) * Expansion.GridCell, e.Y0 + (q[1] + 1) * Expansion.GridCell));
            return new Rect(Mathf.Min(a.X, b.X), Mathf.Min(a.Y, b.Y), Mathf.Abs(b.X - a.X), Mathf.Abs(b.Y - a.Y));
        }

        /// The BUILD view's HUD (from DrawCellEdHud): the cell being edited, its canvas over the world and the dock; a hint otherwise.
        void DrawCedBuild()
        {
            cedDockR = cedCanvasR = new Rect(0f, 0f, 0f, 0f);
            if (!CedBuildViewOn)
                return;
            if (cedEdEntry >= game.CellEdEntries.Count)
                cedEdEntry = -1;
            var ev = Event.current;
            if (!CedEditingInPlace)
            {
                string tip = cedBuildNote.Length > 0 ? cedBuildNote : "BUILD VIEW  ·  click a room's cell to edit it in place  ·  wheel zooms, WASD pans  ·  O walks again";
                Ui.Label(new Rect(W / 2f - 400f, H - 40f, 800f, 20f), tip, 12, CellEdColor, TextAnchor.MiddleCenter, true);
                return;
            }
            CedPopCapture();
            var l = CedLayout();
            CedKeys(l);
            l = CedLayout();
            var problems = CellLayoutEdits.ProblemsAt(l);
            var cell = cedCanvasR = CedEditRect();
            CrtKit.Frame(new Rect(cell.x - 3f, cell.y - 3f, cell.width + 6f, cell.height + 6f), 2f, CrtStyle.Gold);
            DrawCedCanvas(cell, l, problems);
            DrawCedProblemStrip(new Rect(cell.x, cell.yMax + 6f, cell.width, 18f), problems);
            Ui.Label(new Rect(cell.x, cell.y - 22f, cell.width, 18f), l.Name.ToUpperInvariant() + (cedRot > 0 ? "  ·  turned " + cedRot * 90 + "°" : "")
                + "  ·  every room using this cell changes with it", 11, CrtStyle.Gold, TextAnchor.MiddleLeft, true);

            var dock = cedDockR = new Rect(W - 330f, 80f, 320f, H - 90f);
            Ui.Fill(dock, CrtStyle.PanelShade.WithAlpha(0.97f));  // (opaque: the world's lines don't show through the tools)
            DkHud(dock, CrtStyle.Gold);
            var head = new Rect(dock.x + 10f, dock.y + 8f, dock.width - 20f, 26f);
            Ui.Label(new Rect(head.x, head.y, 160f, head.height), "EDIT IN PLACE", 13, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
            if (DkTintKey(new Rect(head.xMax - 150f, head.y, 96f, head.height), "FULL EDITOR", CrtStyle.Head, false, 10))
            {
                cedEdEntry = -1;
                OpenCellEditor();  // (every tab: ROOMS, ARENAS; edits sync just the same)
                CedPopRelease();
                return;
            }
            if (DkTintKey(new Rect(head.xMax - 48f, head.y, 48f, head.height), "DONE", CrtStyle.Gold, false, 10))
            {
                cedEdEntry = -1;
                CedPopRelease();
                return;
            }
            var right = new Rect(dock.x + 10f, head.yMax + 8f, dock.width - 20f, dock.yMax - head.yMax - 18f);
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
                cedEdEntry = -1;
                ev.Use();
            }
        }

        /// A click in the BUILD view that isn't on a panel or the canvas: a room's cell opens in place; elsewhere stops editing.
        bool CedBuildClick(Event ev)
        {
            if (!CedBuildViewOn || ev.type != EventType.MouseDown || cellEditorOpen)
                return false;
            if (cedDockR.Contains(ev.mousePosition) || cedCanvasR.Contains(ev.mousePosition) || cedPopRect.Contains(ev.mousePosition) && cedPop != CedPop.None)
                return false;
            if (ev.button == 1)
            {
                cedEdEntry = -1;
                ev.Use();
                return true;
            }
            if (ev.button != 0)
                return false;
            if (!CedEditAt(MouseArena()))
                cedEdEntry = -1;
            ev.Use();
            return true;
        }

        static readonly Color[] BuildCursorCols = { new Color(0.45f, 0.85f, 1f), new Color(1f, 0.55f, 0.75f), new Color(0.6f, 1f, 0.55f), new Color(1f, 0.85f, 0.35f) };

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
                Ui.Fill(tr, new Color(0f, 0f, 0f, 0.65f));
                Ui.Fill(new Rect(tr.x, tr.y, 2f, tr.height), col);
                Ui.Label(new Rect(tr.x + 6f, tr.y, tr.width - 6f, tr.height), tag, 10, col, TextAnchor.MiddleLeft, true);
            }
        }
    }
}
