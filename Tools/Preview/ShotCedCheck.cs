using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Arena;
using UnityEngine;

// The Cell Editor's input check: Tools/Preview/cedcheck.sh (CEDCHECK=1 shot.exe x 1 0 1 celled). Drives the real editor
// (`DrawCellEditor`) with mouse and key events through the Unity stubs and checks what they did: a click that moves nothing adds
// no UNDO step, a drag adds one, Escape cancels a drag, closing keeps unsaved cells, the cached EDITED check agrees with the exact
// one, the wheel zooms and Home resets, the hover ring's pick, Ctrl+A / X / V; on the ARENAS tab SELECT's click, drag, box,
// Delete, copy / paste, a hidden layer, the tool keys, a boss arena's zoom, a hub plan's SELECT; MIRROR moving and erasing a
// wall's twin; the saved settings line; the cell list's scrollbar. Prints each failure and exits 1 on any.
static partial class Shot {
  static int cedFails, cedChecks;
  static object CF(string n) { var f = typeof(ArenaApp).GetField(n, f2 | BindingFlags.Static); return f.GetValue(f.IsStatic ? null : app); }
  static void CS(string n, object v) { var f = typeof(ArenaApp).GetField(n, f2 | BindingFlags.Static); f.SetValue(f.IsStatic ? null : app, v); }
  static object CM(string n, params object[] a) { var m = typeof(ArenaApp).GetMethod(n, f2 | BindingFlags.Static); return m.Invoke(m.IsStatic ? null : app, a); }
  static object CP(string n) { return typeof(ArenaApp).GetProperty(n, f2 | BindingFlags.Static).GetValue(app, null); }
  static void Ok(bool ok, string what) { cedChecks++; if (!ok) { cedFails++; Console.WriteLine("CEDCHECK FAIL: " + what); } }

  static void CedEvent(EventType t, Vector2 at, int button = 0, KeyCode key = KeyCode.None, bool ctrl = false, bool shift = false, float wheel = 0f) {
    Time.frameCount++;
    Event.current = new Event { type = t, mousePosition = at, button = button, keyCode = key, control = ctrl, shift = shift, delta = new Vector2(0f, wheel) };
    typeof(ArenaApp).GetMethod("DrawCellEditor", f2).Invoke(app, null);
  }
  static void CedRepaint() { CedEvent(EventType.Repaint, new Vector2(-100f, -100f)); }
  static void CedKey(KeyCode k, Vector2 at, bool ctrl = false) { CedEvent(EventType.KeyDown, at, 0, k, ctrl); CedRepaint(); }

  static void CedCheck() {
    // ---- CELLS ----
    CS("cedTab", 0); CS("cedIndex", 0);
    CedRepaint();
    var cv = (Rect)CP("CedCanvasOn");
    float k = cv.width / 600f;
    Func<float, float, Vector2> P = (x, y) => new Vector2(cv.x + x * k, cv.y + y * k);
    Func<CellLayout> L = () => (CellLayout)CM("CedLayout");
    Func<int> Undo = () => ((IList)CF("cedUndo")).Count;
    Func<int> Redo = () => ((IList)CF("cedRedo")).Count;
    Func<bool> Same = () => (bool)CM("CedDirty", 0) == (bool)CM("CedDirtyNow", 0);
    var wallTool = Enum.Parse(typeof(ArenaApp).GetNestedType("CellTool", f2), "Wall");
    var enemyTool = Enum.Parse(typeof(ArenaApp).GetNestedType("CellTool", f2), "Enemy");
    CS("cedTool", wallTool);
    Ok(L().Walls.Length == 16 && L().Walls[2][1] == 175, "the demo cell is the Cell layout (16 walls)");

    CedEvent(EventType.MouseDown, P(75, 187)); CedEvent(EventType.MouseUp, P(75, 187)); CedRepaint();
    Ok(Undo() == 0, "a click on a wall that moves nothing adds no UNDO step (has " + Undo() + ")");
    Ok(!(bool)CM("CedDirty", 0) && Same(), "the cell isn't EDITED after a click");

    CedEvent(EventType.MouseDown, P(75, 187)); CedEvent(EventType.MouseDrag, P(75, 240)); CedEvent(EventType.MouseDrag, P(75, 287));
    Ok(Same() && (bool)CM("CedDirty", 0), "mid-drag the cached EDITED check sees the move");
    CedEvent(EventType.MouseUp, P(75, 287)); CedRepaint();
    Ok(L().Walls[2][1] == 275, "a dragged wall moved two squares (y " + L().Walls[2][1] + ")");
    Ok(Undo() == 1, "a drag adds one UNDO step (has " + Undo() + ")");

    CedKey(KeyCode.Z, P(300, 500), true);
    Ok(L().Walls[2][1] == 175 && Undo() == 0 && Redo() == 1, "Ctrl+Z puts the wall back");
    CedEvent(EventType.MouseDown, P(75, 187)); CedEvent(EventType.MouseUp, P(75, 187)); CedRepaint();
    Ok(Redo() == 1, "a click that moves nothing keeps REDO");
    Ok(Same() && !(bool)CM("CedDirty", 0), "after UNDO the cached EDITED check says clean");

    CedEvent(EventType.MouseDown, P(75, 187)); CedEvent(EventType.MouseDrag, P(75, 387));
    Ok(L().Walls[2][1] != 175, "the wall follows the drag");
    CM("CedEsc");
    Ok(L().Walls[2][1] == 175 && !(bool)CP("CedDragOn"), "Escape mid-drag puts the wall back");
    CedEvent(EventType.MouseUp, P(75, 387)); CedRepaint();
    Ok(Undo() == 0 && L().Walls[2][1] == 175, "a cancelled drag adds no UNDO step");

    CM("CedSelect", Enum.Parse(typeof(ArenaApp).GetNestedType("CedThing", f2), "None"), -1);
    CedEvent(EventType.MouseDown, P(250, 50)); CedEvent(EventType.MouseDrag, P(350, 100));
    CM("CedEsc");
    CedEvent(EventType.MouseUp, P(350, 100)); CedRepaint();
    Ok(L().Walls.Length == 16, "Escape drops a wall being drawn");
    CedEvent(EventType.MouseDown, P(250, 50)); CedEvent(EventType.MouseDrag, P(350, 100)); CedEvent(EventType.MouseUp, P(350, 100)); CedRepaint();
    Ok(L().Walls.Length == 17 && Undo() == 1, "a drawn wall is one UNDO step");
    Ok(Same() && (bool)CM("CedDirty", 0), "the cell is EDITED after drawing");

    // closing keeps the unsaved cell
    CM("OpenCellEditor");
    CedRepaint();
    Ok(L().Walls.Length == 17 && Undo() == 1, "reopening the editor keeps the unsaved cell and its UNDO");
    Ok((bool)CM("CedAnyUnsaved"), "UNSAVED shows by the X");

    // the hover ring
    var args = new object[] { L(), 75f, 187f, false, null };
    Ok((int)CM("CedGrabAt", args) == 2 && args[4].ToString() == "Wall", "WALL over a wall: the ring is on that wall");
    CS("cedTool", enemyTool);
    args = new object[] { L(), 175f, 175f, false, null };
    Ok((int)CM("CedGrabAt", args) == 0 && args[4].ToString() == "Spawn", "ENEMY over an enemy spot: the ring is on the spot");
    args = new object[] { L(), 75f, 187f, false, null };
    Ok((int)CM("CedGrabAt", args) < 0, "ENEMY over a wall: no ring (a click places)");
    CS("cedTool", wallTool);

    // zoom
    CedEvent(EventType.ScrollWheel, P(450, 450), 0, KeyCode.None, false, false, -3f); CedRepaint();
    float z = (float)CF("cedZoom"); var pan = (Vector2)CF("cedPan");
    Ok(z > 1.2f && z < 1.3f, "the wheel zooms the canvas (x" + z + ")");
    Ok(Math.Abs(pan.x + (450f * k) / (k * z) - 450f) < 0.5f, "the spot under the mouse stays under it (pan " + pan.x + ")");
    CedKey(KeyCode.Home, P(300, 300));
    Ok((float)CF("cedZoom") == 1f, "Home shows the whole canvas");

    // Ctrl+A, Ctrl+X, Ctrl+V
    int things = CellGen.Count(L());
    CedKey(KeyCode.A, P(300, 300), true);
    Ok((int)CM("CedPickedCount", L()) == things, "Ctrl+A picks everything (" + things + ")");
    CedKey(KeyCode.X, P(300, 300), true);
    Ok(CellGen.Count(L()) == 0, "Ctrl+X cuts the pick");
    CedEvent(EventType.Repaint, P(300, 300));
    CedKey(KeyCode.V, P(300, 300), true);
    Ok(CellGen.Count(L()) == things, "Ctrl+V pastes it back (" + CellGen.Count(L()) + " of " + things + ")");

    // ---- ARENAS: a core plan ----
    if (CoreLayouts.All.Length == 0) CoreLayoutEdits.AddNew("Core");
    CS("cedTab", 2); CS("arKind", 1); CS("coreIndex", 0);
    var work = (int[][][])CF("coreWork");
    work[0] = new[] { new[] { 0, 200, 200, 300, 100 }, new[] { 2, 650, 650 }, new[] { 1, 1250, 450, 50 } };
    var coreToolT = typeof(ArenaApp).GetNestedType("CoreTool", f2);
    CS("coreTool", Enum.Parse(coreToolT, "Select"));
    ((IList)CF("coreUndo")).Clear();
    CedRepaint();
    var cc = (Rect)CP("CoreCanvasOn"); float ck = (float)CP("CoreCanvasK");
    Func<float, float, Vector2> Q = (x, y) => new Vector2(cc.x + x * ck, cc.y + y * ck);
    Func<int[][]> Pc = () => ((int[][][])CF("coreWork"))[0];
    Func<int> Pick = () => ((IList)CF("corePick")).Count;
    Func<int> CUndo = () => ((IList)CF("coreUndo")).Count;

    CedEvent(EventType.MouseDown, Q(650, 650)); CedEvent(EventType.MouseUp, Q(650, 650)); CedRepaint();
    Ok(Pick() == 1 && CUndo() == 0, "SELECT: a click picks the crate and adds no UNDO step (pick " + Pick() + ", undo " + CUndo() + ")");
    CedEvent(EventType.MouseDown, Q(650, 650)); CedEvent(EventType.MouseDrag, Q(850, 650)); CedEvent(EventType.MouseUp, Q(850, 650)); CedRepaint();
    Ok(Pc()[1][1] == 850 && CUndo() == 1, "SELECT: a drag moves the crate two squares, one UNDO step (x " + Pc()[1][1] + ", undo " + CUndo() + ")");
    CedEvent(EventType.MouseDown, Q(850, 650)); CedEvent(EventType.MouseDrag, Q(1050, 850));
    CM("CedEsc");
    CedEvent(EventType.MouseUp, Q(1050, 850)); CedRepaint();
    Ok(Pc()[1][1] == 850 && Pc()[1][2] == 650 && CUndo() == 1, "Escape mid-drag puts the crate back");

    CedEvent(EventType.MouseDown, Q(60, 60)); CedEvent(EventType.MouseDrag, Q(1400, 900)); CedEvent(EventType.MouseUp, Q(1400, 900)); CedRepaint();
    Ok(Pick() == 3, "a box picks all three pieces (" + Pick() + ")");
    CedKey(KeyCode.C, Q(1000, 500), true);
    CedKey(KeyCode.Delete, Q(1000, 500));
    Ok(Pc().Length == 0 && CUndo() == 2, "Delete takes the pick, one UNDO step");
    CedKey(KeyCode.Z, Q(1000, 500), true);
    Ok(Pc().Length == 3, "Ctrl+Z brings the pieces back");
    CedEvent(EventType.Repaint, Q(1000, 500));
    CedKey(KeyCode.V, Q(1000, 500), true);
    Ok(Pc().Length == 6 && Pick() == 3, "Ctrl+V pastes the three copied pieces, picked (" + Pc().Length + ", pick " + Pick() + ")");
    CedKey(KeyCode.A, Q(1000, 500), true);
    Ok(Pick() == 6, "Ctrl+A picks all six");

    CM("CedEsc");
    CS("coreHidden", 1);  // WALLS hidden
    CedEvent(EventType.MouseDown, Q(300, 250)); CedEvent(EventType.MouseUp, Q(300, 250)); CedRepaint();
    Ok(Pick() == 0, "a hidden layer's wall can't be picked");
    CS("coreHidden", 0);

    CedKey(KeyCode.Alpha3, Q(1000, 500));
    Ok(CF("coreTool").ToString() == "Pillar", "3 is PILLAR (" + CF("coreTool") + ")");
    CedKey(KeyCode.V, Q(1000, 500));
    Ok(CF("coreTool").ToString() == "Select", "V is SELECT");
    CedKey(KeyCode.Alpha1, Q(1000, 500));
    int before = Pc().Length, u0 = CUndo();
    CedEvent(EventType.MouseDown, Q(300, 250)); CedEvent(EventType.MouseUp, Q(300, 250)); CedRepaint();
    Ok(Pc().Length == before && CUndo() == u0, "WALL: a click on a wall that moves nothing adds no UNDO step");

    // ---- ARENAS: a boss arena's zoom ----
    CS("arKind", 2); CS("arenaIndex", 0); CS("coreZoom", 1f);
    CedRepaint();
    var ac = (Rect)CP("CoreCanvasOn");
    CedEvent(EventType.ScrollWheel, ac.center, 0, KeyCode.None, false, false, -3f); CedRepaint();
    Ok((float)CF("coreZoom") > 1.2f, "the wheel zooms a boss arena's plan (x" + CF("coreZoom") + ")");
    CedKey(KeyCode.Home, ac.center);
    Ok((float)CF("coreZoom") == 1f, "Home shows the whole arena");

    // ---- ARENAS: a hub plan's SELECT ----
    CS("arKind", 0);
    var hd = (HubLayoutData)CM("HubData");
    hd.Boxes = new[] { new[] { 200f, 200f, 100f, 50f } }; hd.Crates = new[] { new[] { 425f, 425f, 0f } }; hd.Pillars = new float[0][]; hd.Shifters = new int[0][];
    ((IList)CF("hubUndo")).Clear();
    CM("ArSetTool", Enum.Parse(coreToolT, "Select"));
    CedRepaint();
    var hc = (Rect)CP("HubCanvasOn"); float hk = hc.width / Game.Width;
    Func<float, float, Vector2> H = (x, y) => new Vector2(hc.x + x * hk, hc.y + y * hk);
    Func<HubLayoutData> Hd = () => (HubLayoutData)CM("HubData");
    Func<int> HPick = () => ((IList)CF("hubPick")).Count;
    Func<int> HUndo = () => ((IList)CF("hubUndo")).Count;
    CedEvent(EventType.MouseDown, H(425, 425)); CedEvent(EventType.MouseUp, H(425, 425)); CedRepaint();
    Ok(HPick() == 1 && HUndo() == 0, "hub SELECT: a click picks the crate and adds no UNDO step (pick " + HPick() + ", undo " + HUndo() + ")");
    CedEvent(EventType.MouseDown, H(425, 425)); CedEvent(EventType.MouseDrag, H(525, 425)); CedEvent(EventType.MouseUp, H(525, 425)); CedRepaint();
    Ok(Hd().Crates[0][0] == 525f && HUndo() == 1, "hub SELECT: a drag moves the crate two squares, one UNDO step (x " + Hd().Crates[0][0] + ", undo " + HUndo() + ")");
    CedEvent(EventType.MouseDown, H(525, 425)); CedEvent(EventType.MouseDrag, H(725, 625));
    CM("CedEsc");
    CedEvent(EventType.MouseUp, H(725, 625)); CedRepaint();
    Ok(Hd().Crates[0][0] == 525f && Hd().Crates[0][1] == 425f && HUndo() == 1, "hub: Escape mid-drag puts the crate back");
    CM("CedEsc");
    CedEvent(EventType.MouseDown, H(120, 120)); CedEvent(EventType.MouseDrag, H(700, 600)); CedEvent(EventType.MouseUp, H(700, 600)); CedRepaint();
    Ok(HPick() == 2, "hub: a box picks the wall and the crate (" + HPick() + ")");
    CedEvent(EventType.MouseDown, H(250, 225)); CedEvent(EventType.MouseDrag, H(250, 325)); CedEvent(EventType.MouseUp, H(250, 325)); CedRepaint();
    Ok(Hd().Boxes[0][1] == 300f && Hd().Crates[0][1] == 525f && HUndo() == 2, "hub: the pick moves together (wall y " + Hd().Boxes[0][1] + ", crate y " + Hd().Crates[0][1] + ")");
    CedKey(KeyCode.C, H(1000, 300), true);
    CedKey(KeyCode.Delete, H(1000, 300));
    Ok(Hd().Boxes.Length == 0 && Hd().Crates.Length == 0 && HUndo() == 3, "hub: Delete takes the pick, one UNDO step");
    CedKey(KeyCode.Z, H(1000, 300), true);
    Ok(Hd().Boxes.Length == 1 && Hd().Crates.Length == 1, "hub: Ctrl+Z brings the parts back");
    CedEvent(EventType.Repaint, H(1000, 300));
    CedKey(KeyCode.V, H(1000, 300), true);
    Ok(Hd().Boxes.Length == 2 && Hd().Crates.Length == 2 && HPick() == 2, "hub: Ctrl+V pastes the two copied parts, picked (" + Hd().Boxes.Length + " walls, pick " + HPick() + ")");
    CedKey(KeyCode.RightArrow, H(1000, 300));
    CedKey(KeyCode.A, H(1000, 300), true);
    Ok(HPick() == 4, "hub: Ctrl+A picks all four");
    CedKey(KeyCode.Alpha1, H(1000, 300));
    Ok(CF("hubTool").ToString() == "Wall" && HPick() == 0, "hub: 1 is WALL and lets the pick go");
    CedKey(KeyCode.V, H(1000, 300));
    Ok(CF("hubTool").ToString() == "Select", "hub: V is SELECT");

    // ---- CELLS: MIRROR moves and erases the twins ----
    CS("cedTab", 0); CS("cedTool", wallTool); CS("cedMirrorX", true);
    CM("CedSelect", Enum.Parse(typeof(ArenaApp).GetNestedType("CedThing", f2), "None"), -1);
    ((IList)CF("cedBoxes")).Clear();
    L().Walls = new[] { new[] { 100, 100, 50, 50 }, new[] { 450, 100, 50, 50 }, new[] { 250, 400, 100, 50 } };
    CedRepaint();
    cv = (Rect)CP("CedCanvasOn"); k = cv.width / 600f;
    int mu = Undo();
    CedEvent(EventType.MouseDown, P(130, 130)); CedEvent(EventType.MouseDrag, P(130, 180)); CedEvent(EventType.MouseDrag, P(180, 230)); CedEvent(EventType.MouseUp, P(180, 230)); CedRepaint();  // (off the grid lines: a point on one rounds either way)
    Ok(L().Walls[0][0] == 150 && L().Walls[0][1] == 200, "MIRROR X: the dragged wall moved (" + L().Walls[0][0] + ", " + L().Walls[0][1] + ")");
    Ok(L().Walls[1][0] == 400 && L().Walls[1][1] == 200, "MIRROR X: its twin moved the mirrored way (" + L().Walls[1][0] + ", " + L().Walls[1][1] + ")");
    Ok(L().Walls[2][0] == 250 && L().Walls[2][1] == 400 && Undo() == mu + 1, "MIRROR X: a wall with no twin stays, one UNDO step");
    CedKey(KeyCode.DownArrow, P(300, 300));
    var ws = new List<int[]>(L().Walls);
    Ok(ws.Exists(w => w[0] == 150 && w[1] == 250) && ws.Exists(w => w[0] == 400 && w[1] == 250), "MIRROR X: an arrow nudges the wall and its twin");
    CedKey(KeyCode.RightArrow, P(300, 300));
    ws = new List<int[]>(L().Walls);
    Ok(ws.Exists(w => w[0] == 200 && w[1] == 250) && ws.Exists(w => w[0] == 350 && w[1] == 250), "MIRROR X: right for the wall is left for its twin");
    CM("CedErase", 225f, 275f);
    Ok(L().Walls.Length == 1 && L().Walls[0][1] == 400, "MIRROR X: erasing a wall erases its twin (" + L().Walls.Length + " left)");
    CS("cedMirrorX", false);

    // ---- CELLS: WIRE picks the lever placed (not its MIRROR copy), an UNDO or another cell lets it go, a refused wire adds no UNDO step ----
    var toolT = typeof(ArenaApp).GetNestedType("CellTool", f2);
    CS("cedTool", Enum.Parse(toolT, "Lever")); CS("cedMirrorX", true);
    L().SetTraps = new int[0][];
    CedRepaint();
    CedEvent(EventType.MouseDown, P(110, 310)); CedEvent(EventType.MouseUp, P(110, 310)); CedRepaint();
    int wf = (int)CF("cedWireFrom");
    Ok(L().SetTraps.Length == 2 && wf >= 0 && L().SetTraps[wf][1] < 300, "MIRROR X: a new lever is WIRE's pick, not its mirror copy (pick " + wf + " of " + L().SetTraps.Length + ")");
    CS("cedMirrorX", false);
    CedKey(KeyCode.Z, P(300, 500), true);
    Ok(L().SetTraps.Length == 0 && (int)CF("cedWireFrom") == -1, "Ctrl+Z takes the lever and WIRE's pick (" + CF("cedWireFrom") + ")");
    var wrows = new List<int[]>();
    for (int c = 1; c <= Wiring.MaxChannel; c++) wrows.Add(Wiring.Plate(0, 0, 50, 50, c));
    wrows.Add(Wiring.Plate(100, 100, 50, 50)); wrows.Add(Wiring.Door(200, 200, 250, 200));
    L().SetTraps = wrows.ToArray();
    int np = Wiring.MaxChannel;
    CM("CedWireClick", L(), np);
    Ok((int)CF("cedWireFrom") == np, "WIRE: a click on a plate picks it");
    int wu = Undo();
    CM("CedWireClick", L(), np + 1);
    Ok(Undo() == wu && Wiring.ChannelOf(L().SetTraps[np + 1]) == 0, "WIRE with every wire in use: refused, no UNDO step (" + (Undo() - wu) + " added)");
    L().SetTraps = new[] { Wiring.Plate(0, 0, 50, 50, 1), Wiring.Plate(100, 100, 50, 50), Wiring.Door(200, 200, 250, 200) };
    CM("CedWireClick", L(), 1);
    L().SetTraps = new[] { L().SetTraps[1], L().SetTraps[2] };  // (the row before it went: the pick follows its plate)
    CM("CedWireClick", L(), 1);
    Ok(Wiring.ChannelOf(L().SetTraps[1]) > 0 && Wiring.ChannelOf(L().SetTraps[0]) == Wiring.ChannelOf(L().SetTraps[1]), "WIRE: the pick follows its plate when a row before it goes");
    CM("CedWireClick", L(), 0);
    CM("CedPickLayout", 1, true); CM("CedPickLayout", 0, true);
    Ok((int)CF("cedWireFrom") == -1, "another cell lets WIRE's pick go");
    CS("cedTool", wallTool);

    // ---- WHOLE ROOM: REVERT on rolled cells not in a room yet puts them back as opened ----
    // (as CedWholeInPlace opens a run's rolled cells: no Cell Editor mode run here, so its composed drawing is put in by hand)
    CM("CedOpenWhole", PieceShape.Domino, null, 0, 0, 0);
    var wl = (CellLayout)CF("cedWhole");
    wl.Walls = new[] { new[] { 100, 100, 200, 50 }, new[] { 700, 300, 50, 200 } };
    CS("cedWholeOpened", CellLayoutEdits.Clone(wl)); CS("cedWholeSaved", "");
    string opened = CellLayoutEdits.Line(wl), wname = (string)CF("cedWholeName");
    Ok((bool)CF("cedWholeOn") && (bool)CP("CedWholeDirty"), "rolled cells drawn as one are UNSAVED");
    CM("CedPush");
    wl.Walls = new[] { new[] { 0, 0, 50, 50 } };
    CS("cedWholeName", "Renamed");
    int ru = Undo();
    CM("CedWholeRevert");
    Ok(CellLayoutEdits.Line((CellLayout)CF("cedWhole")) == opened && (string)CF("cedWholeName") == wname && Undo() == ru + 1,
      "REVERT on a drawing not in a room yet puts its cells and name back as opened, one UNDO step (" + ((CellLayout)CF("cedWhole")).Walls.Length + " walls)");
    Ok((bool)CP("CedWholeDirty"), "...and it is still UNSAVED (not in a room)");
    CM("CedCloseWhole");

    // ---- settings kept between launches ----
    string line = (string)CM("CedPrefsLine");
    CS("cedThin", !(bool)CF("cedThin")); CS("cedMirrorY", true); CS("cedTool", enemyTool); CS("cedTab", 1); CS("cedHidden", 5);
    CM("CedPrefsRead", line);
    Ok((string)CM("CedPrefsLine") == line && CF("cedTool").ToString() == "Wall" && (int)CF("cedTab") == 0 && !(bool)CF("cedMirrorY"), "the saved settings line puts the tab, tool and switches back");
    CM("CedPrefsRead", "tool=Nope;tab=9;cell=No such cell;junk");
    Ok(CF("cedTool").ToString() == "Wall" && (int)CF("cedTab") == 2, "a settings line with unknown values is taken as far as it goes");
    CM("CedPrefsRead", line);

    // ---- the cell list's scrollbar ----
    for (int i = 0; i < 30; i++) CM("CedNewCell", CellGen.Empty("Cell"), "");
    CS("cedListScroll", 0);
    CedRepaint();
    var tr = (Rect)CP("CedListTrack");
    Ok(tr.height > 50f, "a long cell list has a scrollbar");
    CedEvent(EventType.MouseDown, new Vector2(tr.center.x, tr.yMax - 2f)); CedEvent(EventType.MouseUp, new Vector2(tr.center.x, tr.yMax - 2f)); CedRepaint();
    int bottom = (int)CF("cedListScroll");
    Ok(bottom > 10, "a click at the track's end scrolls to the end (row " + bottom + ")");
    CedEvent(EventType.MouseDown, new Vector2(tr.center.x, tr.yMax - 6f)); CedEvent(EventType.MouseDrag, new Vector2(tr.center.x, tr.y)); CedEvent(EventType.MouseUp, new Vector2(tr.center.x, tr.y)); CedRepaint();
    Ok((int)CF("cedListScroll") == 0, "dragging the thumb to the top scrolls back (row " + CF("cedListScroll") + ")");

    Console.WriteLine(cedFails == 0 ? "CEDCHECK ok (" + cedChecks + " checks)" : "CEDCHECK FAILED: " + cedFails + " of " + cedChecks);
    if (cedFails > 0) Environment.Exit(1);
  }
}
