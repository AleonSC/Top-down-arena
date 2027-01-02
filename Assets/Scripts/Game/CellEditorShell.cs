using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's shared shell (owner Dec 4 audit: one layout for every tab): the popovers (one open at a time, drawn last and
    /// on top; a click inside one reaches only it, a click outside shuts it), the ? key's help card, the menu lists (MORE, + NEW,
    /// VIEW, the ARENAS picker), the action bar every tab ends with (UNDO / REDO / MORE, then TEST / SAVE) and the tool tile.
    public partial class ArenaApp
    {
        /// The open popover (`cedPop`); its rect, set where it opens, is where clicks go to it.
        enum CedPop { None, Help, More, New, View, Roll, Shape, Pick }
        CedPop cedPop;
        Rect cedPopRect;

        /// ROLL's settings and WHOLE ROOM's shapes are popovers too.
        bool cedRollOpen { get => cedPop == CedPop.Roll; set => CedPopSet(CedPop.Roll, value); }
        bool cedShapePop { get => cedPop == CedPop.Shape; set => CedPopSet(CedPop.Shape, value); }

        void CedPopSet(CedPop p, bool on)
        {
            if (on) cedPop = p;
            else if (cedPop == p) cedPop = CedPop.None;
        }

        /// A menu row: its name, a small hint at the right, what it does; Danger red, Off greyed, On lit (a VIEW layer shown), Stay
        /// keeps the menu open (a toggle).
        struct CedItem
        {
            public string Name, Hint;
            public Action Do;
            public bool Danger, Off, On, Stay;
        }

        static CedItem Item(string name, Action act, string hint = "", bool danger = false, bool off = false) =>
            new CedItem { Name = name, Do = act, Hint = hint, Danger = danger, Off = off };

        readonly List<CedItem> cedPopItems = new List<CedItem>();
        string cedPopTitle = "";

        // The event as it arrived, while a click inside the open popover is kept from the rest of the editor.
        bool cedPopHeld, cedPopNoHit;
        EventType cedPopType;

        /// Before the editor draws: Escape or a click outside shuts the open popover; a click (or the hover) inside it is kept
        /// from everything under it until `CedPopRelease`.
        void CedPopCapture()
        {
            var e = Event.current;
            cedPopHeld = false;
            cedPopNoHit = Ui.NoHit;
            if (cedPop == CedPop.None)
                return;
            bool inside = cedPopRect.Contains(e.mousePosition);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && !CedEscTaken(e))
            {
                cedPop = CedPop.None;
                e.Use();
                return;
            }
            if (inside)
            {
                Ui.NoHit = true;
                if (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.MouseDrag || e.type == EventType.ScrollWheel)
                {
                    cedPopType = e.type;
                    cedPopHeld = true;
                    e.type = EventType.Used;
                }
            }
            else if (e.type == EventType.MouseDown)
            {
                cedPop = CedPop.None;  // (a click outside shuts it and does nothing else)
                Ui.ForgetPress();
                e.Use();
            }
        }

        /// After the editor drew: the event back for the popover, which is then drawn on top.
        void CedPopRelease()
        {
            Ui.NoHit = cedPopNoHit;
            if (cedPopHeld)
                Event.current.type = cedPopType;
            cedPopHeld = false;
        }

        /// A key that opens `pop` (a menu of `items` when given), lit while it's open, a small arrow at its right. The menu opens under
        /// the key, or over it when the key is low in the window (`up`).
        bool DrawCedPopKey(Rect key, CedPop pop, string label, Color? ink, List<CedItem> items = null, bool up = false, float menuW = 0f, string title = "")
        {
            bool open = cedPop == pop;
            bool hit = DkTintKey(new Rect(key.x, key.y, key.width, key.height), label + "   ", ink, open, 10);
            CedArrow(new Rect(key.xMax - 14f, key.y, 10f, key.height), open, open ? Color.white : ink ?? CrtStyle.Ink);
            if (hit)
                cedPop = open ? CedPop.None : pop;
            if (cedPop == pop && items != null)
            {
                cedPopItems.Clear();
                cedPopItems.AddRange(items);
                cedPopTitle = title;
                float w = Mathf.Max(menuW, key.width), h = CedMenuHeight(items.Count, title);
                float x = Mathf.Min(key.x, DevPanel.xMax - 16f - w);
                cedPopRect = new Rect(x, up ? key.y - h - 4f : key.yMax + 4f, w, h);
            }
            return hit;
        }

        /// A small arrow (the font has none): down when shut, up when open.
        static void CedArrow(Rect r, bool open, Color c)
        {
            for (int i = 0; i < 4; i++)
            {
                float w = 7f - 2f * i, y = r.center.y + (open ? 1.5f - i : i - 1.5f) * 1.5f;
                Ui.Fill(new Rect(r.center.x - w / 2f, y - 0.75f, w, 1.5f), c);
            }
        }

        const float CedMenuRow = 24f;
        static float CedMenuHeight(int n, string title) => 8f + (title.Length > 0 ? 16f : 0f) + n * CedMenuRow;

        /// The open menu's rows (MORE, + NEW, VIEW).
        void DrawCedMenu()
        {
            var r = cedPopRect;
            Ui.Fill(r, CrtStyle.PanelShade.WithAlpha(1f));
            DkSub(r);
            float y = r.y + 4f;
            if (cedPopTitle.Length > 0)
            {
                Ui.Label(new Rect(r.x + 8f, y, r.width - 16f, 14f), cedPopTitle, 9, CrtStyle.Head, TextAnchor.MiddleLeft, true);
                y += 16f;
            }
            foreach (var it in cedPopItems)
            {
                var row = new Rect(r.x + 4f, y, r.width - 8f, CedMenuRow - 3f);
                y += CedMenuRow;
                bool was = GUI.enabled;
                GUI.enabled = was && !it.Off;
                bool hit = it.Danger ? DkDangerKey(row, "", it.On, 10) : DkTintKey(row, "", it.On ? CrtStyle.Gold : (Color?)null, it.On, 10);
                GUI.enabled = was;
                Color ink = it.Off ? CrtStyle.Muted.WithAlpha(0.6f) : it.Danger ? CrtStyle.Danger : it.On ? Color.white : CrtStyle.Desc;
                Ui.Label(new Rect(row.x + 8f, row.y, row.width - 16f, row.height), it.Name, 10, ink, TextAnchor.MiddleLeft, true);
                if (it.Hint.Length > 0)
                    Ui.Label(new Rect(row.x + 8f, row.y, row.width - 16f, row.height), it.Hint, 8, CrtStyle.Muted, TextAnchor.MiddleRight);
                if (hit)
                {
                    if (!it.Stay)
                        cedPop = CedPop.None;
                    it.Do?.Invoke();
                }
            }
        }

        /// The ? key's card: how the tab works and its keys.
        void DrawCedHelp()
        {
            string[] lines = cedTab == 0 ? new[]
            {
                "CELLS: the pile of cells rooms are built from. Pick one on the left, draw on the canvas, SAVE.",
                "Left click: place or drag (a white ring: the click picks that up)  ·  Right click: remove  ·  Shift: draw over a thing",
                "Tools: 1 WALL  2 PIT  V SELECT  B STAMP  N NODE  ·  Q W G E R U T Y: PLACE  ·  K O L I P: WIRING",
                "Ctrl+Z / Y undo, redo  ·  Ctrl+S save  ·  Del, arrows, Ctrl+D the selected  ·  Ctrl+C / X / V copy, cut, paste  ·  Ctrl+A all",
                "Wheel: zoom  ·  middle-drag (or Space + drag): pan  ·  Home: the whole canvas  ·  Esc: cancel a drag",
                "Closing keeps your unsaved cells (UNSAVED by the X) until you quit the game: SAVE writes them.",
                "TURN shows the cell turned; MIRROR X / Y: a mirrored copy too, and moving or erasing a thing takes its twins; VIEW hides layers.",
                "+ NEW: a blank cell, a copy of this one, a whole room drawn as one, or text drafts.",
                "MORE: revert, clear, copy the code line, the folder, delete a new cell (press twice; UNDO brings it back).",
                "SET: BASE or a set's chip shows it; + adds one. SAVE skips a cell with a problem (the strip under the canvas).",
            }
            : cedTab == 1 ? new[]
            {
                "ROOMS: hand-made rooms per piece shape. Pick a shape, NEW a room, click a slot to pick its cells.",
                "SLOTS: a pool of cells per slot  ·  SETS: whole sets of cells  ·  set it LIVE to roll it.",
                "Every room is one of yours (a shape with none is bare floor).  THIS ROOM: COPY CODE.",
                "TIER I-III: a room's mystery variants, I and II behind any door, III behind a red one (+ NEW from BASE, DUPLICATE the shown one; contents only, walls and pits stay BASE's).",
                "A variant: SPREAD puts it on the room's other cells (fitted to their walls); a red ! means its contents sit in walls or pits.",
                "MORE: revert, the folder.",
            }
            : new[]
            {
                "ARENAS: the big floor plans: the hunt hub's six, the grid core's ten and each boss's arena.",
                "Pick one with < > or the name key over the canvas.  Left click: place or drag (a white ring: the click picks that up)  ·  Right click: remove",
                "Tools: 1 WALL  2 PIT  3 PILLAR  4 CRATE  5 HEAVY  T CHEST  Q SPIKES  W SLOW",
                "       E TURRET  R LASER  S SHIFT WALL  F FLOOR  Y ENEMY  V SELECT  X ERASE",
                "SELECT: click or drag a box (Shift adds), drag to move  ·  Del, arrows  ·  Ctrl+C / X / V / D  ·  Ctrl+A all",
                "VIEW hides layers  ·  Core, arenas: wheel zooms, middle-drag (or Space + drag) pans, Home shows it all  ·  Esc: cancel a drag",
                "Ctrl+Z / Y undo, redo  ·  Ctrl+S save. A boss arena grows or shrinks by its gold handles.",
                "MORE: revert, back to the code's plan, copy its code, the folder, clear.",
            };
            float w = 640f, h = 30f + lines.Length * 18f;
            var r = new Rect(DevPanel.xMax - 20f - w, DevPanel.y + 52f, w, h);
            cedPopRect = r;
            Ui.Fill(r, CrtStyle.PanelShade.WithAlpha(1f));
            DkSub(r);
            Ui.Label(new Rect(r.x + 10f, r.y + 6f, r.width - 20f, 16f), "HOW IT WORKS", 10, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < lines.Length; i++)
                Ui.Label(new Rect(r.x + 10f, r.y + 26f + i * 18f, r.width - 20f, 16f), lines[i], 10, CrtStyle.Desc, TextAnchor.MiddleLeft);
        }

        /// The action bar every tab ends with: UNDO / REDO / MORE (a menu of the rest, opening up), then TEST / SAVE and, when given,
        /// a third key (a whole room's BACK). 58 px tall.
        void DrawCedActionBar(Rect area, bool canUndo, Action undo, bool canRedo, Action redo, string test, bool canTest, Action doTest,
            string save, bool dirty, Action doSave, List<CedItem> more, string third = null, bool thirdOn = false, Action doThird = null)
        {
            var r1 = DkStack.Cells(new Rect(area.x, area.y, area.width, 24f), 3, 4f);
            bool was = GUI.enabled;
            GUI.enabled = was && canUndo;
            if (DkKey(r1[0], "UNDO", false, 10)) undo();
            GUI.enabled = was && canRedo && redo != null;
            if (DkKey(r1[1], "REDO", false, 10)) redo();
            GUI.enabled = was;
            DrawCedPopKey(r1[2], CedPop.More, "MORE", null, more, true, 190f);
            var r2 = new Rect(area.x, area.y + 28f, area.width, 30f);
            float tw = 74f, xw = third != null ? 64f : 0f;
            var tr = new Rect(r2.x, r2.y, tw, r2.height);
            var sr = new Rect(tr.xMax + 4f, r2.y, r2.width - tw - 4f - (xw > 0f ? xw + 4f : 0f), r2.height);
            GUI.enabled = was && canTest;
            if (DkTintKey(tr, test, CrtStyle.Head, false, 12)) doTest();
            GUI.enabled = was;
            if (DkTintKey(sr, dirty ? save + " *" : save, CrtStyle.Gold, dirty, save.Length > 6 ? 11 : 14)) doSave();
            if (third != null && DkKey(new Rect(sr.xMax + 4f, r2.y, xw, r2.height), third, thirdOn, 11)) doThird();
        }

        /// FOLDER as a menu row (opens Core/ in the Unity editor, the save folder in a build).
        CedItem FolderItem() => Item("OPEN FOLDER", OpenLayoutFolder, Application.isEditor ? "Core/Map/" : "saves");

        /// A small key whose text never turns into "..." (a key keeps 8 px of padding a side, too much for a chip): the key drawn bare, its
        /// text as a label over it. For the editors' narrow chips (sets, tags, tiers, variants, < >).
        bool DkTinyKey(Rect r, string text, bool sel, int size, Color ink, bool danger = false)
        {
            bool hit = DkToolKey(r, "", sel, size, danger, danger ? (Color?)null : ink);
            var c = danger ? CrtStyle.Danger : ink;
            Ui.Label(r, text, size, !GUI.enabled ? c.WithAlpha(0.35f) : sel ? Color.white : CrtKit.SoftText(c, false), TextAnchor.MiddleCenter, true);
            return hit && GUI.enabled;
        }

        /// A tool tile: its picture, name and hotkey; true when clicked.
        bool DrawToolTile(Rect r, bool on, Color ink, string name, KeyCode key, Action<Rect> icon)
        {
            bool hit = DkTintKey(r, "", ink.Equals(CrtStyle.Neutral) ? (Color?)null : ink, on, 10);
            icon(new Rect(r.x, r.y + 2f, r.width, r.height * 0.55f));
            Ui.Label(new Rect(r.x, r.y + r.height * 0.55f, r.width, r.height * 0.45f - 2f), name, name.Length * 6f > r.width ? 7 : 8, on ? Color.white : CrtKit.SoftText(ink, false), TextAnchor.MiddleCenter, true);
            if (key != KeyCode.None)
                Ui.Label(new Rect(r.x, r.y + 1f, r.width - 3f, 10f), CedKeyName(key), 7, CrtStyle.Muted, TextAnchor.UpperRight);
            return hit;
        }
    }
}
