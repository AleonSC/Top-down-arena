using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor mode's screens (CellEditorMode.cs; dev builds only): its Game Mode page (the whole map drawn small, what's on it,
    /// the rules), and in the run the names over every room, a heading over each group and the plate at the top: where you stand,
    /// WARP (J: find a room by name and go there, `DrawCedWarp`) and EDIT THIS ROOM (the Cell Editor opened on it, `CedLoadHere`). The map is built again from the layouts as the editor closes.
    /// Preview: `CELLEDLOBBY=1 shot.sh x lobby` (the page), `CELLEDMODE=1 [CELLEDAT=x,y] [ZOOM=z] shot.sh x hud` (the map).
    public partial class ArenaApp
    {
        const int CellEdTab = 14;  // lobbyTab: the Cell Editor mode's page (ModeScreenUi.cs)
        static readonly Color CellEdColor = new Color(1f, 0.72f, 0.3f);
        static readonly Color[] CellEdGroupCols = { new Color(0.45f, 0.85f, 1f), new Color(1f, 0.72f, 0.3f), new Color(0.6f, 1f, 0.55f) };
        static readonly string[] CellEdRules = { "EVERY LAYOUT, VARIANT AND SET", "EVERY PIECE SHAPE", "EVERY HAND-MADE ROOM", "NO ENEMIES OR WAVES", "NO DAMAGE", "NO SAVING OR RECORDS" };

        List<CellShowcase.Entry> cedPagePlan;
        int cedPageKey = -1;
        bool cedModeEdOpen;  // the Cell Editor was open last frame (in the mode: its close rebuilds the map)

        /// The map as the page draws it (made again when the layout or room lists change size).
        List<CellShowcase.Entry> CellEdPagePlan()
        {
            int key = CellLayouts.All.Length * 1000 + RoomDesigns.All.Count;
            if (cedPagePlan == null || key != cedPageKey)
            {
                cedPagePlan = CellShowcase.Plan();
                cedPageKey = key;
            }
            return cedPagePlan;
        }

        /// The Game Mode page: the map on the left, what's on it and the rules on the right.
        void DrawCellEdTab(Rect r, float t)
        {
            LobbyKit.Panel(r);
            var plan = CellEdPagePlan();
            const float pad = 22f, sideW = 330f;
            var map = new Rect(r.x + pad, r.y + pad + 30f, r.width - sideW - 3f * pad, r.height - 2f * pad - 30f);
            LobbyKit.Heading(map.x, r.y + pad - 6f, map.width, "THE MAP", "walk it: every room stands apart on one floor", fxReduced, 14);
            int hover = DrawCellEdMap(map, plan);

            float sx = map.xMax + pad, sy = r.y + pad - 6f;
            LobbyKit.Fit(new Rect(sx, sy, sideW, 30f), "CELL EDITOR", 24, 14, CellEdColor, TextAnchor.MiddleLeft, fxReduced);
            sy += 32f;
            Ui.Label(new Rect(sx, sy, sideW, 34f), "Every room shape and layout on one floor, an empty cell between each. A dev build's tool.", 11, CrtStyle.Desc, TextAnchor.UpperLeft, false, true);
            sy += 44f;
            var counts = new int[3];
            int variants = 0, sets = 0;
            foreach (var e in plan)
            {
                counts[(int)e.Group]++;
                if (e.Group == CellShowcase.Group.Layouts && e.Note.EndsWith(" variant")) variants++;
                else if (e.Group == CellShowcase.Group.Layouts && e.Note.EndsWith(" set")) sets++;
            }
            LobbyKit.Heading(sx, sy, sideW, "ON THE MAP", plan.Count + " rooms", fxReduced, 14);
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
                : "In the run: F1 > LABS > CELL EDITOR, then THIS ROOM (or EDIT THIS ROOM at the top) opens the room you stand in.";
            Ui.Label(new Rect(sx, r.yMax - pad - 44f, sideW, 44f), foot, 11, hover >= 0 ? CrtStyle.Gold : CrtStyle.Desc, TextAnchor.UpperLeft, hover >= 0, true);
        }

        /// The whole map fitted into `box`: the core in white, every room's cells in its group's colour; returns the room under the mouse, or -1.
        int DrawCellEdMap(Rect box, List<CellShowcase.Entry> plan)
        {
            float x0 = Expansion.GridX0, y0 = Expansion.GridY0, x1 = x0 + 2f * Expansion.GridCell, y1 = y0 + Expansion.GridCell;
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
            var core = R(Expansion.GridX0, Expansion.GridY0, Expansion.GridX0 + 2f * cell, Expansion.GridY0 + cell);
            Ui.Fill(core, CrtStyle.Ink.WithAlpha(0.35f));
            Ui.Label(core, "CORE", 9, Color.black, TextAnchor.MiddleCenter, true);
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

        /// In the run (Hud.cs): each room's name over its top wall, each group's heading over its first shelf, the plate at the top; and
        /// the map built again once the Cell Editor closes.
        void DrawCellEdHud()
        {
            if (!game.CellEdOn || !game.Running)
            {
                cedModeEdOpen = false;
                return;
            }
            bool edOpen = cellEditorOpen;
            if (cedModeEdOpen && !edOpen)
                game.CellEdRebuild();  // (your edits, new cells and rooms show on the map)
            cedModeEdOpen = edOpen;
            var list = game.CellEdEntries;
            var me = game.Me;
            int here = me != null ? CellShowcase.At(list, me.Pos) : -1;
            int lastGroup = -1;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                var c = CellEdGroupCols[(int)e.Group];
                V2 a = ToUi(new V2(e.X0, e.Y0)), b = ToUi(new V2(e.X1, e.Y1));
                if ((int)e.Group != lastGroup)
                {
                    lastGroup = (int)e.Group;
                    V2 h = ToUi(new V2(Expansion.GridX0 + CellShowcase.Left * Expansion.GridCell, e.Y0 - Expansion.GridCell * 0.85f));
                    if (h.Y > -60f && h.Y < H + 60f)
                        LobbyKit.Spaced(new Rect(h.X, h.Y - 20f, 900f, 40f), CellShowcase.GroupNames[(int)e.Group], 30, c.WithAlpha(0.85f), TextAnchor.MiddleLeft, 8f);
                }
                if (b.X < -40f || a.X > W + 40f || b.Y < -40f || a.Y - 60f > H)
                    continue;
                float cellPx = (b.X - a.X) / e.W;  // (the labels shrink as the camera pulls out, so neighbours' don't run together)
                int size = Mathf.Clamp(Mathf.RoundToInt(cellPx / 10f), 9, 16);
                float w = Mathf.Max(cellPx * 1.6f, b.X - a.X);
                var tag = new Rect((a.X + b.X) / 2f - w / 2f, a.Y - size * 3.2f, w, size + 6f);
                Ui.Label(tag, e.Name.ToUpperInvariant(), size, i == here ? CrtStyle.Gold : c, TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(tag.x, tag.yMax, tag.width, size), e.Note, Mathf.Max(8, size - 5), (i == here ? CrtStyle.Gold : c).WithAlpha(0.7f), TextAnchor.MiddleCenter, true);
            }

            // The plate: CELL EDITOR, the room you stand in, and the key that opens it in the editor.
            var plate = new Rect(W / 2f - 260f, 14f, 520f, 54f);
            DkHud(plate, CellEdColor);
            Ui.Label(new Rect(plate.x + 14f, plate.y + 6f, 200f, 16f), "CELL EDITOR", 13, CellEdColor, TextAnchor.MiddleLeft, true);
            string where = here >= 0 ? list[here].Name + "  ·  " + list[here].Note : CellEdOnCore(me) ? "The core" : "Between rooms";
            Ui.Label(new Rect(plate.x + 14f, plate.y + 24f, 300f, 22f), where, 15, Color.white, TextAnchor.MiddleLeft, true);
            if (LayoutEditorsOn && DkKey(new Rect(plate.xMax - 254f, plate.y + 11f, 76f, 32f), "WARP", cedWarpOpen, FxCalm, size: 12, minSize: 9, accent: CellEdColor, sub: "J", rawSize: true))
                CedWarpToggle();
            if (LayoutEditorsOn && DkKey(new Rect(plate.xMax - 170f, plate.y + 11f, 158f, 32f), "EDIT THIS ROOM", false, FxCalm, size: 12, minSize: 9, accent: CellEdColor, rawSize: true))
            {
                OpenCellEditor();  // CellEditorUi.cs
                CedLoadHere();     // (THIS ROOM)
                cedModeEdOpen = true;
            }
            var ev = Event.current;
            if (LayoutEditorsOn && ev.type == EventType.KeyDown && ev.keyCode == KeyCode.J && GUIUtility.keyboardControl == 0 && !chatOpen && !cellEditorOpen)
            {
                CedWarpToggle();
                ev.Use();
            }
            if (cedWarpOpen)
                DrawCedWarp(new Rect(W / 2f - 260f, plate.yMax + 8f, 520f, 470f), list);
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

        /// The rooms whose name or note holds every word typed (the core first, -1), in the map's order.
        List<int> CedWarpMatches(List<CellShowcase.Entry> list)
        {
            var words = cedWarpFind.ToLowerInvariant().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            var hits = new List<int>();
            for (int i = -1; i < list.Count; i++)
            {
                string text = i < 0 ? "core start" : (list[i].Name + " " + list[i].Note + " " + CellShowcase.GroupNames[(int)list[i].Group]).ToLowerInvariant();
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
            int here = game.Me != null ? CellShowcase.At(list, game.Me.Pos) : -1;
            for (int k = 0; k < CedWarpRows && cedWarpScroll + k < hits.Count; k++)
            {
                int i = hits[cedWarpScroll + k];
                var row = new Rect(box.x, box.y + k * rh, box.width, rh - 2f);
                bool sel = cedWarpScroll + k == cedWarpPick, hov = row.Contains(ev.mousePosition);
                var c = i < 0 ? CrtStyle.Ink : CellEdGroupCols[(int)list[i].Group];
                Ui.Fill(row, c.WithAlpha(sel ? 0.2f : hov ? 0.12f : 0.04f));
                if (sel)
                    Ui.Fill(new Rect(row.x, row.y, 3f, row.height), c);
                Ui.Label(new Rect(row.x + 12f, row.y, row.width * 0.55f, row.height), i < 0 ? "THE CORE" : list[i].Name.ToUpperInvariant(), 13, i == here ? CrtStyle.Gold : c, TextAnchor.MiddleLeft, true);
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

        /// The floor between the rooms (RoomsLook.cs, under the rooms' own): a faint tint over the whole map and lines every half
        /// cell, the lattice's brighter, only where the camera looks.
        void DrawCellEdPlane(V2 lo, V2 hi)
        {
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
