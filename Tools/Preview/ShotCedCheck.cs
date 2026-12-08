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
// Delete, copy / paste, a hidden layer, the tool keys. Prints each failure and exits 1 on any.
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

    Console.WriteLine(cedFails == 0 ? "CEDCHECK ok (" + cedChecks + " checks)" : "CEDCHECK FAILED: " + cedFails + " of " + cedChecks);
    if (cedFails > 0) Environment.Exit(1);
  }
}
