using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor mode's screens (CellEditorMode.cs; dev builds only): its Game Mode page (the catalog drawn small, what's in it,
    /// the rules), and in the run the blank canvas: the plate at the top (where you stand, SPAWN, REMOVE, CLEAR, WARP and EDIT THIS
    /// ROOM), the SPAWN panel (K: every catalog room by group or name, `DrawCedSpawn`; a pick follows the mouse as a ghost on the
    /// lattice, `DrawCellEdGhost`, and each click puts one down), the names over the spawned rooms. The rooms are built again from the
    /// layouts as the Cell Editor closes. Preview: `CELLEDLOBBY=1 shot.sh x lobby` (the page), `CELLEDMODE=1 [CELLEDROOMS=pick:x:y,...]
    /// [CEDSPAWN=<search>] [CEDPLACE=<pick>] [CELLEDAT=x,y] [ZOOM=z] shot.sh x hud` (the canvas).
    public partial class ArenaApp
    {
        const int CellEdTab = 14;  // lobbyTab: the Cell Editor mode's page (ModeScreenUi.cs)
        static readonly Color CellEdColor = new Color(1f, 0.72f, 0.3f);
        static readonly Color[] CellEdGroupCols = { new Color(0.45f, 0.85f, 1f), new Color(1f, 0.72f, 0.3f), new Color(0.6f, 1f, 0.55f) };
        static readonly string[] CellEdRules = { "A BLANK CANVAS", "SPAWN ANY ROOM OF THE CATALOG", "REMOVE ONE OR CLEAR THEM ALL", "NO ENEMIES OR WAVES", "NO DAMAGE", "NO SAVING OR RECORDS" };

        List<CellShowcase.Entry> cedPagePlan;
        int cedPageKey = -1;
        bool cedModeEdOpen;  // the Cell Editor was open last frame (in the mode: its close rebuilds the map)

        /// The catalog (made again when the layout or room lists change size, or a layout's sets do).
        List<CellShowcase.Entry> CellEdPagePlan()
        {
            int key = CellLayouts.All.Length * 1000 + RoomDesigns.All.Count;
            foreach (var l in CellLayouts.All)
                key = key * 31 + (l.Sets == null ? 0 : l.Sets.Length);
            foreach (var d in RoomDesigns.All)
                key = key * 31 + (d == null ? 0 : d.Sets ? d.SetList.Count : 1);
            if (cedPagePlan == null || key != cedPageKey)
            {
                cedPagePlan = CellShowcase.Catalog();
                cedPageKey = key;
            }
            return cedPagePlan;
        }

        /// The Game Mode page: the catalog on the left, what's in it and the rules on the right.
        void DrawCellEdTab(Rect r, float t)
        {
            LobbyKit.Panel(r);
            var plan = CellEdPagePlan();
            const float pad = 22f, sideW = 330f;
            var map = new Rect(r.x + pad, r.y + pad + 30f, r.width - sideW - 3f * pad, r.height - 2f * pad - 30f);
            LobbyKit.Heading(map.x, r.y + pad - 6f, map.width, "THE CATALOG", "every room you can spawn on the canvas", fxReduced, 14);
            int hover = DrawCellEdMap(map, plan);

            float sx = map.xMax + pad, sy = r.y + pad - 6f;
            LobbyKit.Fit(new Rect(sx, sy, sideW, 30f), "CELL EDITOR", 24, 14, CellEdColor, TextAnchor.MiddleLeft, fxReduced);
            sy += 32f;
            Ui.Label(new Rect(sx, sy, sideW, 34f), "A blank floor: spawn any room, walk it, edit it. A dev build's tool.", 11, CrtStyle.Desc, TextAnchor.UpperLeft, false, true);
            sy += 44f;
            var counts = new int[3];
            int variants = 0, sets = 0;
            foreach (var e in plan)
            {
                counts[(int)e.Group]++;
                if (e.Group == CellShowcase.Group.Layouts && e.Note.EndsWith(" variant")) variants++;
                else if (e.Group == CellShowcase.Group.Layouts && e.Note.EndsWith(" set")) sets++;
            }
            LobbyKit.Heading(sx, sy, sideW, "IN THE CATALOG", plan.Count + " rooms", fxReduced, 14);
            sy += 38f;
            string[] labels = { "CELL LAYOUTS", "  VARIANTS", "  CONTENT SETS", "ROOM SHAPES", "YOUR ROOMS" };
            int[] vals = { counts[0] - variants - sets, variants, sets, counts[1], counts[2] };
            Color[] cols = { CellEdGroupCols[0], CellEdGroupCols[0], CellEdGroupCols[0], CellEdGroupCols[1], CellEdGroupCols[2] };
            for (int i = 0; i < labels.Length; i++)
            {
                var rr = new Rect(sx, sy, sideW, 24f);
                if (i % 2 == 0)
                    Ui.Fill(rr, CrtStyle.Ink.WithAlpha(0.05f));
                Ui.Fill(new Rect(rr.x + 8f, rr.y + 9f, 6f, 6f), cols[i]);
                Ui.Label(new Rect(rr.x + 22f, rr.y, sideW * 0.7f, rr.height), labels[i], 11, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(rr.x, rr.y, sideW - 10f, rr.height), vals[i].ToString(), 15, cols[i], TextAnchor.MiddleRight, true);
                sy += 25f;
            }
            sy += 14f;
            LobbyKit.Heading(sx, sy, sideW, "RULES", null, fxReduced, 14);
            sy += 38f;
            foreach (var rule in CellEdRules)
            {
                bool takes = rule.StartsWith("NO ");
                Ui.Fill(new Rect(sx + 4f, sy + 7f, 6f, 6f), takes ? CrtStyle.Dim.WithAlpha(0.5f) : CellEdColor);
                Ui.Label(new Rect(sx + 18f, sy, sideW - 18f, 20f), rule, 11, takes ? CrtStyle.Ink.WithAlpha(0.7f) : CellEdColor, TextAnchor.MiddleLeft, true);
                sy += 22f;
            }
            string foot = hover >= 0 ? plan[hover].Name + "  ·  " + plan[hover].Note
                : "In the run: K opens SPAWN; pick a room and click the floor to put it down. EDIT THIS ROOM opens the one you stand in.";
            Ui.Label(new Rect(sx, r.yMax - pad - 44f, sideW, 44f), foot, 11, hover >= 0 ? CrtStyle.Gold : CrtStyle.Desc, TextAnchor.UpperLeft, hover >= 0, true);
        }

        /// The catalog fitted into `box`, every room's cells in its group's colour; returns the room under the mouse, or -1.
        int DrawCellEdMap(Rect box, List<CellShowcase.Entry> plan)
        {
            if (plan.Count == 0)
            {
                Ui.Label(box, "No rooms yet: make cells and rooms in the Cell Editor.", 12, CrtStyle.Desc, TextAnchor.MiddleCenter);
                return -1;
            }
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var e in plan)
            {
                x0 = Mathf.Min(x0, e.X0); y0 = Mathf.Min(y0, e.Y0); x1 = Mathf.Max(x1, e.X1); y1 = Mathf.Max(y1, e.Y1);
            }
            x0 -= Expansion.GridCell * 0.5f; y0 -= Expansion.GridCell * 0.5f; x1 += Expansion.GridCell * 0.5f; y1 += Expansion.GridCell * 0.5f;
            float k = Mathf.Min(box.width / (x1 - x0), box.height / (y1 - y0));
            float ox = box.x + (box.width - (x1 - x0) * k) / 2f, oy = box.y + (box.height - (y1 - y0) * k) / 2f;
            float mx0 = x0, my0 = y0;
            System.Func<float, float, float, float, Rect> R = (ax, ay, bx, by) => new Rect(ox + (ax - mx0) * k, oy + (ay - my0) * k, (bx - ax) * k, (by - ay) * k);
            Ui.Fill(R(x0, y0, x1, y1), CrtStyle.Ink.WithAlpha(0.03f));
            float cell = Expansion.GridCell;
            int hover = -1;
            var mp = Event.current.mousePosition;
            for (int i = 0; i < plan.Count; i++)
            {
                var e = plan[i];
                var c = CellEdGroupCols[(int)e.Group];
                bool lit = R(e.X0, e.Y0, e.X1, e.Y1).Contains(mp);
                foreach (var q in e.Cells)
                {
                    float cx = Expansion.GridX0 + (e.X + q[0]) * cell, cy = Expansion.GridY0 + (e.Y + q[1]) * cell;
                    var cr = R(cx, cy, cx + cell, cy + cell);
                    lit |= cr.Contains(mp);
                    Ui.Fill(cr, c.WithAlpha(0.22f));
                    CrtKit.Frame(cr, 1f, c.WithAlpha(0.7f));
                }
                if (lit)
                {
                    hover = i;
                    foreach (var q in e.Cells)
                    {
                        float cx = Expansion.GridX0 + (e.X + q[0]) * cell, cy = Expansion.GridY0 + (e.Y + q[1]) * cell;
                        Ui.Fill(R(cx, cy, cx + cell, cy + cell), c.WithAlpha(0.55f));
                    }
                }
            }
            return hover;
        }

        Rect cedPlateR, cedSpawnR, cedWarpR;  // (this frame's panels: a click on them isn't a click on the floor)

        /// In the run (Hud.cs): each spawned room's name over its top wall, the plate at the top, the SPAWN and WARP panels, the
        /// clicks that place and remove rooms; and the map built again once the Cell Editor closes.
        void DrawCellEdHud()
        {
            if (!game.CellEdOn || !game.Running)
            {
                cedModeEdOpen = false;
                cedPlacing = -1;
                cedRemoving = cedSpawnOpen = cedBuildOn = false;
                return;
            }
            if (Event.current.type == EventType.Repaint)
                CedBuildTick();  // your pointer, your working copies out to the others (CellEditorBuildUi.cs)
            bool edOpen = cellEditorOpen;
            if (cedModeEdOpen && !edOpen)
                game.CellEdRebuild();  // (your edits, new cells and rooms show on the map)
            cedModeEdOpen = edOpen;
            var list = game.CellEdEntries;
            var me = game.Me;
            int here = me != null ? CellShowcase.CellAt(list, me.Pos) : -1;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                var c = CellEdGroupCols[(int)e.Group];
                V2 a = ToUi(new V2(e.X0, e.Y0)), b = ToUi(new V2(e.X1, e.Y1));
                if (b.X < -40f || a.X > W + 40f || b.Y < -40f || a.Y - 60f > H || (CedEditingInPlace && i == cedEdEntry))
                    continue;  // (off screen; or the room being edited in place, whose canvas carries its name)
                float cellPx = (b.X - a.X) / e.W;  // (the labels shrink as the camera pulls out, so neighbours' don't run together)
                int size = Mathf.Clamp(Mathf.RoundToInt(cellPx / 10f), 9, 16);
                float w = Mathf.Max(cellPx * 1.6f, b.X - a.X);
                var tag = new Rect((a.X + b.X) / 2f - w / 2f, a.Y - size * 3.2f, w, size + 6f);
                Ui.Label(tag, e.Name.ToUpperInvariant(), size, i == here ? CrtStyle.Gold : c, TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(tag.x, tag.yMax, tag.width, size), e.Note, Mathf.Max(8, size - 5), (i == here ? CrtStyle.Gold : c).WithAlpha(0.7f), TextAnchor.MiddleCenter, true);
            }
            V2 pad = ToUi(new V2(Expansion.GridX0 + Expansion.GridCell, Expansion.GridY0 - 40f));  // (the start pad's tag, over its top edge)
            if (pad.Y > -40f && pad.Y < H + 40f)
                LobbyKit.Spaced(new Rect(pad.X - 200f, pad.Y - 16f, 400f, 32f), "START", 18, CrtStyle.Ink.WithAlpha(0.35f), TextAnchor.MiddleCenter, 8f);

            bool host = session.IsHost;
            var ev = Event.current;
            // The plate: CELL EDITOR, the room you stand in, then SPAWN / REMOVE / CLEAR (host) and WARP / EDIT THIS ROOM.
            var plate = cedPlateR = new Rect(W / 2f - 400f, 14f, 740f, 54f);
            DkHud(plate, CellEdColor);
            Ui.Label(new Rect(plate.x + 14f, plate.y + 6f, 200f, 16f), "CELL EDITOR", 13, CellEdColor, TextAnchor.MiddleLeft, true);
            string where = here >= 0 ? list[here].Name + "  ·  " + list[here].Note : CellEdOnCore(me) ? "The start pad" : list.Count == 0 ? "A blank canvas" : "Between rooms";
            LobbyKit.Fit(new Rect(plate.x + 14f, plate.y + 24f, 196f, 22f), where, 15, 10, Color.white, TextAnchor.MiddleLeft, fxReduced);
            float kx = plate.x + 222f, ky = plate.y + 11f;
            if (DkKey(new Rect(kx, ky, 82f, 32f), "SPAWN", cedSpawnOpen || cedPlacing >= 0, FxCalm, size: 12, minSize: 9, accent: CellEdColor, sub: "K", enabled: host, rawSize: true))
                CedSpawnToggle();
            kx += 88f;
            if (DkKey(new Rect(kx, ky, 82f, 32f), cedRemoving ? "REMOVING" : "REMOVE", cedRemoving, FxCalm, size: 12, minSize: 9, danger: true, enabled: host && list.Count > 0, rawSize: true))
            {
                cedRemoving = !cedRemoving;
                cedPlacing = -1;
            }
            kx += 88f;
            bool armed = Time.unscaledTime < cedClearArm;
            if (DkKey(new Rect(kx, ky, 82f, 32f), armed ? "SURE?" : "CLEAR", armed, FxCalm, size: 12, minSize: 9, danger: true, enabled: host && list.Count > 0, rawSize: true))
            {
                if (armed)
                {
                    game.CellEdClear();  // CellEditorMode.cs
                    cedClearArm = 0f;
                    cedRemoving = false;
                }
                else
                    cedClearArm = Time.unscaledTime + 3f;  // (a second press within 3 s clears)
            }
            kx += 94f;
            if (LayoutEditorsOn && DkKey(new Rect(kx, ky, 78f, 32f), "BUILD", cedBuildOn, FxCalm, size: 12, minSize: 9, accent: CrtStyle.Gold, sub: "O", rawSize: true))
                CedBuildToggle();  // (every player: CellEditorBuildUi.cs)
            kx += 84f;
            if (LayoutEditorsOn && DkKey(new Rect(kx, ky, 68f, 32f), "WARP", cedWarpOpen, FxCalm, size: 12, minSize: 9, accent: CellEdColor, sub: "J", enabled: list.Count > 0, rawSize: true))
                CedWarpToggle();
            if (LayoutEditorsOn && DkKey(new Rect(plate.xMax - 92f, ky, 80f, 32f), "EDIT HERE", false, FxCalm, size: 12, minSize: 9, accent: CellEdColor, enabled: here >= 0, rawSize: true))
            {
                OpenCellEditor();  // CellEditorUi.cs
                CedLoadHere();     // (THIS ROOM)
                cedModeEdOpen = true;
            }
            bool free = GUIUtility.keyboardControl == 0 && !chatOpen && !cellEditorOpen;
            if (ev.type == EventType.KeyDown && free)
            {
                if (LayoutEditorsOn && ev.keyCode == KeyCode.J && list.Count > 0) { CedWarpToggle(); ev.Use(); }
                else if (LayoutEditorsOn && ev.keyCode == KeyCode.O && !CedEditingInPlace) { CedBuildToggle(); ev.Use(); }
                else if (host && ev.keyCode == KeyCode.K) { CedSpawnToggle(); ev.Use(); }
                else if (ev.keyCode == KeyCode.Escape && (cedPlacing >= 0 || cedRemoving)) { cedPlacing = -1; cedRemoving = false; ev.Use(); }
            }

            // What a click on the floor does now, under the plate.
            string hint = cedPlacing >= 0 && cedPlacing < CellEdPagePlan().Count
                ? "PLACING " + CellEdPagePlan()[cedPlacing].Name.ToUpperInvariant() + "  ·  click the floor to put it down  ·  right click or Esc stops"
                : cedRemoving ? "REMOVING  ·  click a room to take it away  ·  right click or Esc stops"
                : list.Count == 0 ? (host ? "A blank canvas  ·  K opens SPAWN: pick any room, then click the floor to put it down" : "A blank canvas  ·  the host spawns the rooms")
                : null;
            if (hint != null)
                Ui.Label(new Rect(plate.x, plate.yMax + 4f, plate.width, 18f), hint, 11, cedRemoving ? CrtStyle.Danger : CellEdColor, TextAnchor.MiddleCenter, true);

            DrawCedBuild();      // the BUILD view: a cell edited in place, its tools docked at the right (CellEditorBuildUi.cs)
            DrawBuildCursors();  // everyone else's pointer, name and what they edit
            cedSpawnR = cedWarpR = new Rect(0f, 0f, 0f, 0f);
            if (cedWarpOpen)
                DrawCedWarp(cedWarpR = new Rect(W / 2f - 260f, plate.yMax + 26f, 520f, 470f), list);
            if (cedSpawnOpen && host)
                DrawCedSpawn(cedSpawnR = new Rect(14f, 100f, 400f, Mathf.Max(300f, H - 100f - 140f)));

            // A click on the floor: put the picked room down (again and again), or take the one under the mouse away; in the BUILD view
            // with neither, a room's cell opens in place.
            bool onPanel = cedPlateR.Contains(ev.mousePosition) || cedSpawnR.Contains(ev.mousePosition) || cedWarpR.Contains(ev.mousePosition);
            if (ev.type == EventType.MouseDown && !onPanel && cedPlacing < 0 && !cedRemoving && CedBuildClick(ev))
                return;
            if (ev.type == EventType.MouseDown && host && (cedPlacing >= 0 || cedRemoving) && !cellEditorOpen && !onPanel && !cedDockR.Contains(ev.mousePosition))
            {
                if (ev.button == 1)
                {
                    cedPlacing = -1;
                    cedRemoving = false;
                }
                else if (ev.button == 0 && cedPlacing >= 0)
                {
                    CedGhostAt(out int gx, out int gy);
                    if (game.CellEdSpawn(cedPlacing, gx, gy))
                        game.Sounds.Add(Sfx.Blink);
                }
                else if (ev.button == 0 && cedRemoving)
                {
                    if (game.CellEdRemoveAt(MouseArena()) && game.CellEdEntries.Count == 0)
                        cedRemoving = false;
                }
                ev.Use();
            }
        }

        // --- SPAWN: any catalog room onto the canvas ----------------------------------------------------------------------

        bool cedSpawnOpen, cedSpawnFocus, cedRemoving;
        string cedSpawnFind = "";
        int cedSpawnScroll, cedSpawnSel, cedSpawnGroup = -1;
        int cedPlacing = -1;  // the catalog room following the mouse, -1 none
        float cedClearArm;
        static readonly string[] CedSpawnChips = { "ALL", "LAYOUTS", "SHAPES", "ROOMS" };

        void CedSpawnToggle()
        {
            cedSpawnOpen = !cedSpawnOpen;
            cedSpawnFocus = cedSpawnOpen;
            cedRemoving = false;
            if (!cedSpawnOpen)
            {
                cedPlacing = -1;
                GUIUtility.keyboardControl = 0;
            }
        }

        /// The catalog rooms in the chosen group whose name, note or group holds every word typed.
        List<int> CedSpawnMatches(List<CellShowcase.Entry> cat)
        {
            var words = cedSpawnFind.ToLowerInvariant().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            var hits = new List<int>();
            for (int i = 0; i < cat.Count; i++)
            {
                if (cedSpawnGroup >= 0 && (int)cat[i].Group != cedSpawnGroup)
                    continue;
                string text = (cat[i].Name + " " + cat[i].Note + " " + CellShowcase.GroupNames[(int)cat[i].Group]).ToLowerInvariant();
                bool all = true;
                foreach (var w in words)
                    all &= text.Contains(w);
                if (all)
                    hits.Add(i);
            }
            return hits;
        }

        /// The SPAWN panel: a search, the group chips, the matching rooms with their shapes (wheel scrolls, arrows pick); a click or
        /// Enter picks one to place, Esc closes.
        void DrawCedSpawn(Rect r)
        {
            var ev = Event.current;
            var cat = CellEdPagePlan();
            DkHud(r, CellEdColor);
            Ui.Label(new Rect(r.x + 14f, r.y + 8f, 200f, 18f), "SPAWN A ROOM", 13, CellEdColor, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(r.x, r.y + 8f, r.width - 14f, 18f), "pick, then click the floor  ·  K closes", 10, CrtStyle.Desc, TextAnchor.MiddleRight);
            var field = new Rect(r.x + 14f, r.y + 32f, r.width - 28f, 28f);
            GUI.SetNextControlName("cedSpawnFind");
            string q = DkField(field, cedSpawnFind, 40, 15);
            if (cedSpawnFocus && ev.type == EventType.Repaint)
            {
                GUI.FocusControl("cedSpawnFind");  // (type straight away)
                cedSpawnFocus = false;
            }
            if (q != cedSpawnFind)
            {
                cedSpawnFind = q;
                cedSpawnScroll = cedSpawnSel = 0;
            }
            var chips = new Rect(r.x + 14f, field.yMax + 8f, r.width - 28f, 24f);
            float cw = (chips.width - 3f * 4f) / 4f;
            for (int g = -1; g < 3; g++)
            {
                int n = 0;
                foreach (var e in cat)
                    if (g < 0 || (int)e.Group == g) n++;
                var cr = new Rect(chips.x + (g + 1) * (cw + 4f), chips.y, cw, chips.height);
                if (DkChoice(cr, CedSpawnChips[g + 1] + " " + n, cedSpawnGroup == g, g < 0 ? (Color?)CrtStyle.Ink : CellEdGroupCols[g]))
                {
                    cedSpawnGroup = g;
                    cedSpawnScroll = cedSpawnSel = 0;
                }
            }
            var hits = CedSpawnMatches(cat);
            if (ev.type == EventType.KeyDown && GUIUtility.keyboardControl != 0 || ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape)
            {
                if (ev.keyCode == KeyCode.Escape) { if (cedPlacing >= 0) cedPlacing = -1; else CedSpawnToggle(); ev.Use(); return; }
                if (ev.keyCode == KeyCode.DownArrow) { cedSpawnSel = Mathf.Min(hits.Count - 1, cedSpawnSel + 1); ev.Use(); }
                if (ev.keyCode == KeyCode.UpArrow) { cedSpawnSel = Mathf.Max(0, cedSpawnSel - 1); ev.Use(); }
                if ((ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) && hits.Count > 0)
                {
                    ev.Use();
                    CedPick(hits[Mathf.Clamp(cedSpawnSel, 0, hits.Count - 1)]);
                }
            }
            var box = new Rect(r.x + 14f, chips.yMax + 10f, r.width - 28f, r.yMax - chips.yMax - 36f);
            const float rh = 38f;
            int rows = Mathf.Max(1, Mathf.FloorToInt(box.height / rh));
            if (ev.type == EventType.ScrollWheel && box.Contains(ev.mousePosition))
            {
                cedSpawnScroll += ev.delta.y > 0f ? 2 : -2;
                ev.Use();
            }
            cedSpawnSel = Mathf.Clamp(cedSpawnSel, 0, Mathf.Max(0, hits.Count - 1));
            if (ev.type == EventType.KeyDown)
            {
                if (cedSpawnSel < cedSpawnScroll) cedSpawnScroll = cedSpawnSel;
                if (cedSpawnSel >= cedSpawnScroll + rows) cedSpawnScroll = cedSpawnSel - rows + 1;
            }
            cedSpawnScroll = Mathf.Clamp(cedSpawnScroll, 0, Mathf.Max(0, hits.Count - rows));
            for (int k = 0; k < rows && cedSpawnScroll + k < hits.Count; k++)
            {
                int i = hits[cedSpawnScroll + k];
                var e = cat[i];
                var row = new Rect(box.x, box.y + k * rh, box.width, rh - 3f);
                bool placing = i == cedPlacing, sel = cedSpawnScroll + k == cedSpawnSel && GUIUtility.keyboardControl != 0, hov = row.Contains(ev.mousePosition);
                var c = CellEdGroupCols[(int)e.Group];
                Ui.Fill(row, c.WithAlpha(placing ? 0.24f : sel || hov ? 0.12f : 0.04f));
                if (placing || sel)
                    Ui.Fill(new Rect(row.x, row.y, 3f, row.height), placing ? CrtStyle.Gold : c);
                DrawCedShape(new Rect(row.x + 8f, row.y + 3f, 44f, row.height - 6f), e, c);
                Ui.Label(new Rect(row.x + 60f, row.y + 2f, row.width - 66f, 18f), e.Name.ToUpperInvariant(), 13, placing ? CrtStyle.Gold : c, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(row.x + 60f, row.y + 18f, row.width - 66f, 14f), e.Note + "  ·  " + e.Cells.Length + (e.Cells.Length == 1 ? " cell" : " cells"), 10, c.WithAlpha(0.7f), TextAnchor.MiddleLeft);
                if (Ui.HitArea(row))
                    CedPick(i);
            }
            string count = hits.Count == 0 ? "No room matches." : hits.Count + " of " + cat.Count + (hits.Count > rows ? "  ·  wheel or arrows for more" : "");
            Ui.Label(new Rect(r.x + 14f, r.yMax - 22f, r.width - 28f, 16f), count, 10, CrtStyle.Desc, TextAnchor.MiddleLeft);
        }

        /// A room's shape, its cells as small squares fitted into `r`.
        static void DrawCedShape(Rect r, CellShowcase.Entry e, Color c)
        {
            var size = Expansion.PieceShapeSize(e.Cells);
            float k = Mathf.Min(Mathf.Min(r.width / size[0], r.height / size[1]), 14f);
            float ox = r.x + (r.width - size[0] * k) / 2f, oy = r.y + (r.height - size[1] * k) / 2f;
            foreach (var q in e.Cells)
            {
                var cr = new Rect(ox + q[0] * k + 1f, oy + q[1] * k + 1f, k - 2f, k - 2f);
                Ui.Fill(cr, c.WithAlpha(0.45f));
                CrtKit.Frame(cr, 1f, c);
            }
        }

        /// A catalog room picked: it follows the mouse until right click or Esc (the search lets go of the keys, so you can walk).
        void CedPick(int i)
        {
            cedPlacing = cedPlacing == i ? -1 : i;
            cedRemoving = false;
            GUIUtility.keyboardControl = 0;
        }

        /// Where the room being placed would go: centred on the lattice cell under the mouse.
        void CedGhostAt(out int x, out int y)
        {
            CellShowcase.LatticeAt(MouseArena(), out int cx, out int cy);
            var cat = CellEdPagePlan();
            var e = cedPlacing >= 0 && cedPlacing < cat.Count ? cat[cedPlacing] : null;
            x = cx - (e == null ? 0 : (e.W - 1) / 2);
            y = cy - (e == null ? 0 : (e.H - 1) / 2);
        }

        /// World pass (WorldRenderer.cs): the room being placed as a ghost on the lattice, gold where it fits and red where it doesn't;
        /// with REMOVE, the room under the mouse lit red with a cross through each cell.
        void DrawCellEdGhost(float t)
        {
            if (!game.CellEdOn || !game.Running || !session.IsHost || cellEditorOpen)
                return;
            float cell = Expansion.GridCell, pulse = 0.5f + 0.5f * Mathf.Sin(t * 5f);
            var cat = CellEdPagePlan();
            if (cedPlacing >= 0 && cedPlacing < cat.Count)
            {
                var e = cat[cedPlacing];
                CedGhostAt(out int gx, out int gy);
                bool fits = CellShowcase.Fits(game.CellEdEntries, e.Cells, gx, gy, -1);
                Rgba c = fits ? CrtStyle.Gold.ToRgba(1f) : CrtStyle.HudDanger.ToRgba(1f);
                foreach (var q in e.Cells)
                {
                    float x = Expansion.GridX0 + (gx + q[0]) * cell, y = Expansion.GridY0 + (gy + q[1]) * cell;
                    FillRect(x, y, cell, cell, c.WithAlpha(0.08f + 0.05f * pulse));
                    CedCellEdges(e, q, x, y, c.WithAlpha(0.85f));
                }
            }
            else if (cedRemoving)
            {
                int i = CellShowcase.CellAt(game.CellEdEntries, MouseArena());
                if (i < 0)
                    return;
                var e = game.CellEdEntries[i];
                Rgba red = CrtStyle.HudDanger.ToRgba(1f);
                foreach (var q in e.Cells)
                {
                    float x = e.X0 + q[0] * cell, y = e.Y0 + q[1] * cell;
                    FillRect(x, y, cell, cell, red.WithAlpha(0.10f + 0.06f * pulse));
                    CedCellEdges(e, q, x, y, red.WithAlpha(0.85f));
                    Line(new V2(x, y), new V2(x + cell, y + cell), 4f, red.WithAlpha(0.3f + 0.2f * pulse));
                    Line(new V2(x + cell, y), new V2(x, y + cell), 4f, red.WithAlpha(0.3f + 0.2f * pulse));
                }
            }
        }

        /// A room's outline round one of its cells: only the sides no other cell of the room shares.
        void CedCellEdges(CellShowcase.Entry e, int[] q, float x, float y, Rgba c)
        {
            float cell = Expansion.GridCell;
            if (!CedHas(e, q, 0, -1)) Line(new V2(x, y), new V2(x + cell, y), 12f, c);
            if (!CedHas(e, q, 0, 1)) Line(new V2(x, y + cell), new V2(x + cell, y + cell), 12f, c);
            if (!CedHas(e, q, -1, 0)) Line(new V2(x, y), new V2(x, y + cell), 12f, c);
            if (!CedHas(e, q, 1, 0)) Line(new V2(x + cell, y), new V2(x + cell, y + cell), 12f, c);
        }

        static bool CedHas(CellShowcase.Entry e, int[] q, int dx, int dy)
        {
            foreach (var o in e.Cells)
                if (o[0] == q[0] + dx && o[1] == q[1] + dy)
                    return true;
            return false;
        }

        // --- WARP: a room by name ---------------------------------------------------------------------------------------

        bool cedWarpOpen;
        string cedWarpFind = "";
        int cedWarpScroll, cedWarpPick;
        const int CedWarpRows = 12;

        void CedWarpToggle()
        {
            cedWarpOpen = !cedWarpOpen;
            cedWarpFind = "";
            cedWarpScroll = cedWarpPick = 0;
            if (!cedWarpOpen)
                GUIUtility.keyboardControl = 0;
        }

        /// The rooms whose name or note holds every word typed (the start pad first, -1), in the order they were spawned.
        List<int> CedWarpMatches(List<CellShowcase.Entry> list)
        {
            var words = cedWarpFind.ToLowerInvariant().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            var hits = new List<int>();
            for (int i = -1; i < list.Count; i++)
            {
                string text = i < 0 ? "start pad core" : (list[i].Name + " " + list[i].Note + " " + CellShowcase.GroupNames[(int)list[i].Group]).ToLowerInvariant();
                bool all = true;
                foreach (var w in words)
                    all &= text.Contains(w);
                if (all)
                    hits.Add(i);
            }
            return hits;
        }

        /// The WARP panel: a search field (focused at once), the matching rooms (wheel scrolls, arrows pick), click or Enter warps, Esc closes.
        void DrawCedWarp(Rect r, List<CellShowcase.Entry> list)
        {
            var ev = Event.current;
            DkHud(r, CellEdColor);
            Ui.Label(new Rect(r.x + 14f, r.y + 8f, 300f, 18f), "WARP TO A ROOM", 13, CellEdColor, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(r.x, r.y + 8f, r.width - 14f, 18f), "type to find  ·  ENTER warps  ·  ESC closes", 10, CrtStyle.Desc, TextAnchor.MiddleRight);
            var field = new Rect(r.x + 14f, r.y + 32f, r.width - 28f, 28f);
            GUI.SetNextControlName("cedWarpFind");
            string q = DkField(field, cedWarpFind, 40, 15);
            if (GUIUtility.keyboardControl == 0 && ev.type == EventType.Repaint)
                GUI.FocusControl("cedWarpFind");  // (type straight away)
            if (q != cedWarpFind)
            {
                cedWarpFind = q;
                cedWarpScroll = cedWarpPick = 0;
            }
            var hits = CedWarpMatches(list);
            if (ev.type == EventType.KeyDown)
            {
                if (ev.keyCode == KeyCode.Escape) { CedWarpToggle(); ev.Use(); return; }
                if (ev.keyCode == KeyCode.DownArrow) { cedWarpPick = Mathf.Min(hits.Count - 1, cedWarpPick + 1); ev.Use(); }
                if (ev.keyCode == KeyCode.UpArrow) { cedWarpPick = Mathf.Max(0, cedWarpPick - 1); ev.Use(); }
                if ((ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter) && hits.Count > 0)
                {
                    ev.Use();
                    CedWarpTo(hits[Mathf.Clamp(cedWarpPick, 0, hits.Count - 1)]);
                    return;
                }
            }
            var box = new Rect(r.x + 14f, field.yMax + 10f, r.width - 28f, r.yMax - field.yMax - 34f);
            if (ev.type == EventType.ScrollWheel && box.Contains(ev.mousePosition))
            {
                cedWarpScroll += ev.delta.y > 0f ? 1 : -1;
                ev.Use();
            }
            cedWarpPick = Mathf.Clamp(cedWarpPick, 0, Mathf.Max(0, hits.Count - 1));
            if (cedWarpPick < cedWarpScroll) cedWarpScroll = cedWarpPick;
            if (cedWarpPick >= cedWarpScroll + CedWarpRows) cedWarpScroll = cedWarpPick - CedWarpRows + 1;
            cedWarpScroll = Mathf.Clamp(cedWarpScroll, 0, Mathf.Max(0, hits.Count - CedWarpRows));
            float rh = box.height / CedWarpRows;
            int here = game.Me != null ? CellShowcase.CellAt(list, game.Me.Pos) : -1;
            for (int k = 0; k < CedWarpRows && cedWarpScroll + k < hits.Count; k++)
            {
                int i = hits[cedWarpScroll + k];
                var row = new Rect(box.x, box.y + k * rh, box.width, rh - 2f);
                bool sel = cedWarpScroll + k == cedWarpPick, hov = row.Contains(ev.mousePosition);
                var c = i < 0 ? CrtStyle.Ink : CellEdGroupCols[(int)list[i].Group];
                Ui.Fill(row, c.WithAlpha(sel ? 0.2f : hov ? 0.12f : 0.04f));
                if (sel)
                    Ui.Fill(new Rect(row.x, row.y, 3f, row.height), c);
                Ui.Label(new Rect(row.x + 12f, row.y, row.width * 0.55f, row.height), i < 0 ? "THE START PAD" : list[i].Name.ToUpperInvariant(), 13, i == here ? CrtStyle.Gold : c, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(row.x, row.y, row.width - 12f, row.height), i < 0 ? "where the run starts" : list[i].Note, 11, c.WithAlpha(0.7f), TextAnchor.MiddleRight);
                if (Ui.HitArea(row))
                {
                    CedWarpTo(i);
                    return;
                }
            }
            string count = hits.Count == 0 ? "No room matches." : hits.Count + " of " + (list.Count + 1) + (hits.Count > CedWarpRows ? "  ·  wheel or arrows for more" : "");
            Ui.Label(new Rect(r.x + 14f, r.yMax - 22f, r.width - 28f, 16f), count, 10, CrtStyle.Desc, TextAnchor.MiddleLeft);
        }

        void CedWarpTo(int entry)
        {
            game.CellEdWarp(entry);  // CellEditorMode.cs
            cedWarpOpen = false;
            GUIUtility.keyboardControl = 0;
        }

        static readonly Rgba CellEdPlaneTint = new Rgba(0.45f, 0.6f, 1f, 0.025f), CellEdPlaneLine = new Rgba(0.6f, 0.75f, 1f, 0.05f), CellEdPlaneCell = new Rgba(0.6f, 0.75f, 1f, 0.1f);

        /// The blank canvas's floor (RoomsLook.cs, under the rooms' own): a faint tint over the whole canvas and lines every half
        /// cell, the lattice's brighter, only where the camera looks; the start pad (the core's two cells) a dashed outline.
        void DrawCellEdPlane(V2 lo, V2 hi)
        {
            float pc = Expansion.GridCell, px0 = Expansion.GridX0, py0 = Expansion.GridY0;
            Rgba padC = CellEdPlaneCell.WithAlpha(0.35f);
            for (float d = 0f; d < 2f * pc; d += 60f)
            {
                FillRect(px0 + d, py0 - 3f, 30f, 6f, padC);
                FillRect(px0 + d, py0 + pc - 3f, 30f, 6f, padC);
            }
            for (float d = 0f; d < pc; d += 60f)
            {
                FillRect(px0 - 3f, py0 + d, 6f, 30f, padC);
                FillRect(px0 + 2f * pc - 3f, py0 + d, 6f, 30f, padC);
            }
            float x0 = Mathf.Max(lo.X, wvX0), y0 = Mathf.Max(lo.Y, wvY0), x1 = Mathf.Min(hi.X, wvX1), y1 = Mathf.Min(hi.Y, wvY1);
            if (x1 <= x0 || y1 <= y0)
                return;
            FillRect(x0, y0, x1 - x0, y1 - y0, CellEdPlaneTint);
            const float step = Expansion.GridCell / 2f;
            for (float gx = Expansion.GridX0 + Mathf.Ceil((x0 - Expansion.GridX0) / step) * step; gx <= x1; gx += step)
            {
                bool lattice = Mathf.Abs(Mathf.Repeat(gx - Expansion.GridX0, Expansion.GridCell)) < 1f;
                FillRect(gx - (lattice ? 2f : 1f), y0, lattice ? 4f : 2f, y1 - y0, lattice ? CellEdPlaneCell : CellEdPlaneLine);
            }
            for (float gy = Expansion.GridY0 + Mathf.Ceil((y0 - Expansion.GridY0) / step) * step; gy <= y1; gy += step)
            {
                bool lattice = Mathf.Abs(Mathf.Repeat(gy - Expansion.GridY0, Expansion.GridCell)) < 1f;
                FillRect(x0, gy - (lattice ? 2f : 1f), x1 - x0, lattice ? 4f : 2f, lattice ? CellEdPlaneCell : CellEdPlaneLine);
            }
        }

        static bool CellEdOnCore(Player me) =>
            me != null && me.Pos.X >= Expansion.GridX0 && me.Pos.X <= Expansion.GridX0 + 2 * Expansion.GridCell && me.Pos.Y >= Expansion.GridY0 && me.Pos.Y <= Expansion.GridY0 + Expansion.GridCell;
    }
}
