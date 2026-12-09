using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's ARENAS tab (owner Dec 4 audit: the HUNT HUB, GRID CORE and BOSS ARENAS tabs in one): the big floor plans,
    /// picked over the canvas (< > or the name key's list: the hub's six, the core's ten, the bosses' eleven), drawn with one set of
    /// tool tiles (icons and hotkeys, as the CELLS tab's; the hub has its five), UNDO / REDO and Ctrl+Z / Y / S, and the shared action
    /// bar (CellEditorShell.cs). The canvases stay their own: HubEditorUi.cs, CoreEditorUi.cs, BossArenaEditorUi.cs.
    public partial class ArenaApp
    {
        int arKind;  // the plan the tab shows: 0 a hunt hub plan (hubId), 1 a grid core plan (coreIndex), 2 a boss arena (arenaIndex)
        static readonly string[] ArKindNames = { "HUNT HUB", "GRID CORE", "BOSS ARENA" };
        readonly List<HubLayoutData> hubRedo = new List<HubLayoutData>();
        readonly List<int[][]> coreRedo = new List<int[][]>();
        readonly List<BossArena> arenaRedo = new List<BossArena>();

        /// The ARENAS tools as tiles (the core's and boss arenas' fourteen; the hub has WALL, CRATE, HEAVY, SHIFT WALL, ERASE).
        struct ArTile { public CoreTool Tool; public string Name; public KeyCode Key; public Color Ink; }
        static ArTile AT(CoreTool t, string n, KeyCode k, Color c) => new ArTile { Tool = t, Name = n, Key = k, Ink = c };
        static readonly ArTile[] ArTiles =
        {
            // (the keys are the CELLS tab's where a tool is on both; no letter means two things: 3 / 4 / 5 were P / C / H, WIRE's and HOLLOW's there)
            AT(CoreTool.Wall, "WALL", KeyCode.Alpha1, CrtStyle.Gold), AT(CoreTool.Pillar, "PILLAR", KeyCode.Alpha3, CrtStyle.Neutral),
            AT(CoreTool.Crate, "CRATE", KeyCode.Alpha4, CrtStyle.Gold), AT(CoreTool.Heavy, "HEAVY", KeyCode.Alpha5, CrtStyle.Gold),
            AT(CoreTool.Shift, "SHIFT WALL", KeyCode.S, CrtStyle.Gold), AT(CoreTool.Pit, "PIT", KeyCode.Alpha2, CrtStyle.Neutral),
            AT(CoreTool.Floor, "FLOOR", KeyCode.F, CrtStyle.Gold), AT(CoreTool.Chest, "CHEST", KeyCode.T, CrtStyle.Gold),
            AT(CoreTool.Spikes, "SPIKES", KeyCode.Q, CrtStyle.TrapRed), AT(CoreTool.Slow, "SLOW", KeyCode.W, CrtStyle.TrapViolet),
            AT(CoreTool.Turret, "TURRET", KeyCode.E, CrtStyle.TrapRed), AT(CoreTool.Laser, "LASER", KeyCode.R, CrtStyle.TrapRed),
            AT(CoreTool.Enemy, "ENEMY", KeyCode.Y, CrtStyle.Head), AT(CoreTool.Select, "SELECT", KeyCode.V, CrtStyle.Neutral),
            AT(CoreTool.Erase, "ERASE", KeyCode.X, CrtStyle.Danger),
        };

        static bool HubHas(CoreTool t) => t == CoreTool.Wall || t == CoreTool.Crate || t == CoreTool.Heavy || t == CoreTool.Shift || t == CoreTool.Erase || t == CoreTool.Select;
        static HubTool HubToolOf(CoreTool t) => t == CoreTool.Crate ? HubTool.Crate : t == CoreTool.Heavy ? HubTool.Heavy : t == CoreTool.Shift ? HubTool.Shift : t == CoreTool.Erase ? HubTool.Erase : t == CoreTool.Select ? HubTool.Select : HubTool.Wall;
        static CoreTool CoreToolOfHub(HubTool t) => t == HubTool.Crate ? CoreTool.Crate : t == HubTool.Heavy ? CoreTool.Heavy : t == HubTool.Shift ? CoreTool.Shift : t == HubTool.Erase ? CoreTool.Erase : t == HubTool.Select ? CoreTool.Select : CoreTool.Wall;

        /// Every drag on the ARENAS canvases let go.
        void ArResetDrag()
        {
            coreDragging = false;
            coreMoveIdx = -1;
            coreShiftHandle = false;
            hubDragging = false;
            hubMoveKind = -1;
            hubShiftHandle = false;
            arenaDragSide = -1;
            CoreClearPick();  // (ArenaSelect.cs)
            corePending = null;
            HubClearPick();   // (HubSelect.cs)
            hubPending = null;
            corePanning = false;
        }

        string ArNote
        {
            get => arKind == 0 ? hubNote : arKind == 1 ? coreNote : arenaNote;
            set { if (arKind == 0) hubNote = value; else if (arKind == 1) coreNote = value; else arenaNote = value; }
        }

        // --- The plans: how many, their names, which one is shown ------------------------------------------------------------

        int ArCount(int kind) => kind == 0 ? HubIds().Count : kind == 1 ? CoreLayouts.All.Length : BossArenas.All.Length;
        static List<LayoutId> HubIds() => new List<LayoutId>(HubLayoutEdits.Ids());
        int ArIndex(int kind) => kind == 0 ? Mathf.Max(0, HubIds().IndexOf(hubId)) : kind == 1 ? Mathf.Clamp(coreIndex, 0, Mathf.Max(0, CoreLayouts.All.Length - 1)) : arenaIndex;

        /// The ARENAS tab shows the core with no plans (NEW CORE PLAN makes one).
        bool ArNoCore => arKind == 1 && CoreLayouts.All.Length == 0;

        string ArName(int kind, int i) => kind == 0 ? Layouts.Get(HubIds()[i]).Name : kind == 1 ? CoreLayouts.All[i].Name
            : BossArenas.All[i].Name.ToUpperInvariant();

        bool ArEdited(int kind, int i) => kind == 0 ? HubDirty(HubIds()[i]) || HubLayoutEdits.IsEdited(HubIds()[i])
            : kind == 1 ? CoreDirty(i) || CoreLayoutEdits.IsEdited(i) : ArenaDirty(i) || BossArenaEdits.IsEdited(i);

        void ArPick(int kind, int i)
        {
            arKind = kind;
            if (kind == 0) { hubId = HubIds()[i]; hubUndo.Clear(); hubRedo.Clear(); hubShiftSel = -1; }
            else if (kind == 1) { CorePickPlan(i); coreRedo.Clear(); }
            else { arenaIndex = i; arenaUndo.Clear(); arenaRedo.Clear(); }
            coreZoom = 1f;  // (another plan: the whole of it)
            corePan = Vector2.zero;
            if (kind == 0 && !HubHas(coreTool))
                coreTool = CoreTool.Wall;
            hubTool = HubToolOf(coreTool);
            coreShiftSel = -1;
            coreEnemySel = -1;
            ArResetDrag();
        }

        /// < > : the next plan, through the hub's, the core's and the bosses' in turn.
        void ArStep(int d)
        {
            int kind = arKind, i = ArIndex(kind) + d;
            for (int guard = 0; guard < 4 && (i < 0 || i >= ArCount(kind)); guard++)  // (into the next kind, past one with no plans)
            {
                if (i < 0) { kind = (kind + 2) % 3; i = ArCount(kind) - 1; }
                else { kind = (kind + 1) % 3; i = 0; }
            }
            if (i >= 0 && i < ArCount(kind))
                ArPick(kind, i);
        }

        // --- Undo / redo / save / test ------------------------------------------------------------------------------------------

        bool ArCanUndo => arKind == 0 ? hubUndo.Count > 0 : arKind == 1 ? coreUndo.Count > 0 : arenaUndo.Count > 0;
        bool ArCanRedo => arKind == 0 ? hubRedo.Count > 0 : arKind == 1 ? coreRedo.Count > 0 : arenaRedo.Count > 0;

        void ArUndo()
        {
            ArResetDrag();
            if (ArNoCore) return;
            if (arKind == 0 && hubUndo.Count > 0)
            {
                hubRedo.Add(HubLayoutEdits.Clone(HubData()));
                hubWork[(int)hubId] = hubUndo[hubUndo.Count - 1];
                hubUndo.RemoveAt(hubUndo.Count - 1);
            }
            else if (arKind == 1 && coreUndo.Count > 0)
            {
                coreRedo.Add(CoreLayoutEdits.CopyOf(coreWork[coreIndex] ?? CoreLayouts.All[coreIndex].Pieces));
                CoreUndoStep();
            }
            else if (arKind == 2 && arenaUndo.Count > 0)
            {
                arenaRedo.Add(BossArenaEdits.CopyOf(ArenaWork()));
                ArenaUndo();
            }
        }

        void ArRedo()
        {
            ArResetDrag();
            if (ArNoCore) return;
            if (arKind == 0 && hubRedo.Count > 0)
            {
                hubUndo.Add(HubLayoutEdits.Clone(HubData()));
                hubWork[(int)hubId] = hubRedo[hubRedo.Count - 1];
                hubRedo.RemoveAt(hubRedo.Count - 1);
            }
            else if (arKind == 1 && coreRedo.Count > 0)
            {
                coreUndo.Add(CoreLayoutEdits.CopyOf(CorePiecesOfCore()));
                coreWork[coreIndex] = coreRedo[coreRedo.Count - 1];
                coreRedo.RemoveAt(coreRedo.Count - 1);
            }
            else if (arKind == 2 && arenaRedo.Count > 0)
            {
                arenaUndo.Add(BossArenaEdits.CopyOf(ArenaWork()));
                arenaWork[arenaIndex] = arenaRedo[arenaRedo.Count - 1];
                arenaRedo.RemoveAt(arenaRedo.Count - 1);
            }
        }

        int[][] CorePiecesOfCore() => coreWork[coreIndex] ?? (coreWork[coreIndex] = CoreLayoutEdits.CopyOf(CoreLayouts.All[coreIndex].Pieces));

        bool HubAnyDirty { get { bool d = hubTested; foreach (var id in HubLayoutEdits.Ids()) d |= HubDirty(id); return d; } }
        bool CoreAnyDirty { get { bool d = coreTested; for (int i = 0; i < coreWork.Length; i++) d |= CoreDirty(i); return d; } }
        bool ArenaAnyDirty { get { bool d = arenaTested; for (int i = 0; i < arenaWork.Length; i++) d |= ArenaDirty(i); return d; } }

        /// SAVE: every edited hub plan, core plan and boss arena (a group with a problem stays unsaved and says why).
        void ArSave()
        {
            if (game.CellEdOn && !session.IsHost)
            {
                hubNote = coreNote = arenaNote = "Only the host saves in the Cell Editor mode: your edits are already in everyone's game.";
                return;
            }
            var notes = new List<string>();
            if (HubAnyDirty) { HubSave(); notes.Add(hubNote); }
            if (CoreAnyDirty) { CoreSave(); notes.Add(coreNote); }
            if (ArenaAnyDirty) { ArenaSave(); notes.Add(arenaNote); }
            string all = notes.Count == 0 ? "Nothing to save." : string.Join(" ", notes.ToArray());
            hubNote = coreNote = arenaNote = all;
        }

        void ArTest()
        {
            if (ArNoCore) return;
            string why;
            if (arKind == 0) { HubApplyAll(); why = game.DevTestHub(hubId); }
            else if (arKind == 1) { CoreApplyAll(); why = game.DevTestCore((CoreLayoutId)coreIndex); }
            else { ArenaApplyAll(); why = game.DevTestBossArena(arenaIndex); }
            if (why.Length > 0)
                ArNote = why;
            else
                cellEditorOpen = false;
        }

        void ArRevert(bool toCode)
        {
            if (ArNoCore) return;
            if (arKind == 0)
            {
                HubPush();
                hubWork[(int)hubId] = toCode ? HubLayoutEdits.Original(hubId) : HubLayoutEdits.Current(hubId);
            }
            else if (arKind == 1)
            {
                CoreMark();
                coreWork[coreIndex] = toCode ? CoreLayoutEdits.Original(coreIndex) : CoreLayoutEdits.CopyOf(CoreLayouts.All[coreIndex].Pieces);
            }
            else
            {
                ArenaPush();
                arenaWork[arenaIndex] = toCode ? BossArenaEdits.Original(arenaIndex) : BossArenaEdits.CopyOf(BossArenas.All[arenaIndex]);
            }
            ArNote = toCode ? "The code's plan (SAVE to keep it)." : "Back to the last save.";
        }

        void ArCopyCode()
        {
            if (ArNoCore) return;
            // (the plan as you have it now, as its exact code entry: paste it to Claude to put in the game verbatim)
            if (arKind == 0)
            {
                GUIUtility.systemCopyBuffer = HubLayoutEdits.Line(HubData());
                hubNote = "Copied " + Layouts.Get(hubId).Name + "'s code line to the clipboard: paste it to Claude to put in the game as is.";
            }
            else if (arKind == 1)
            {
                var pieces = CorePiecesOfCore();
                GUIUtility.systemCopyBuffer = LayoutFold.CoreCopyText(CoreLayouts.All[coreIndex], pieces);
                coreNote = "Copied " + CoreLayouts.All[coreIndex].Name + "'s code (" + pieces.Length + " pieces) to the clipboard: paste it to Claude to put in the game as is.";
            }
            else
            {
                var a = ArenaWork();
                GUIUtility.systemCopyBuffer = LayoutFold.ArenaCopyText(a);
                arenaNote = "Copied the " + a.Name + " arena's code (" + a.Pieces.Length + " pieces) to the clipboard: paste it to Claude to put in the game as is.";
            }
        }

        void ArClear()
        {
            if (ArNoCore) return;
            if (arKind == 0)
            {
                HubPush();
                var d = HubData();
                d.Boxes = new float[0][];
                d.Pillars = new float[0][];
                d.Crates = new float[0][];
                d.Shifters = new int[0][];
            }
            else if (arKind == 1)
            {
                CoreMark();
                coreWork[coreIndex] = new int[0][];
            }
            else
            {
                ArenaPush();
                ArenaWork().Pieces = new int[0][];
            }
        }

        /// The keys: the tool hotkeys, Ctrl+Z / Shift+Ctrl+Z / Ctrl+Y undo and redo, Ctrl+S save.
        void ArKeys()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || GUIUtility.keyboardControl != 0)
                return;
            bool ctrl = e.control || e.command;
            var k = e.keyCode;
            if (CedEscTaken(e)) { e.Use(); return; }  // (Escape went through the screen: ArenaSelect.cs)
            if (ctrl && k == KeyCode.Z) { if (e.shift) ArRedo(); else ArUndo(); e.Use(); return; }
            if (ctrl && k == KeyCode.Y) { ArRedo(); e.Use(); return; }
            if (ctrl && k == KeyCode.S) { ArSave(); e.Use(); return; }
            if (arKind != 0 && !ArNoCore)  // (the pick's keys, Escape, Home: ArenaSelect.cs)
            {
                bool was = coreOnArena, took;
                coreOnArena = arKind == 2;
                try { took = CoreSelKeys(e); }
                finally { coreOnArena = was; }
                if (took) { e.Use(); return; }
            }
            if (arKind == 0 && HubSelKeys(e)) { e.Use(); return; }  // (HubSelect.cs)
            if (ctrl)
                return;
            foreach (var t in ArTiles)
                if (t.Key == k && (arKind != 0 || HubHas(t.Tool)))
                {
                    ArSetTool(t.Tool);
                    e.Use();
                    return;
                }
        }

        void ArSetTool(CoreTool t)
        {
            coreTool = t;
            hubTool = HubToolOf(t);
            coreDragging = false;
            hubDragging = false;
            if (t != CoreTool.Select)
            {
                CoreClearPick();
                HubClearPick();
            }
        }

        static readonly List<string> ArNoProblems = new List<string>();
        List<string> arProbs;
        int arProbsKind = -1, arProbsAt = -1;
        long arProbsKey = -1L;

        /// The open plan's problems (the bar's chip, the right column's list): a core's or a boss arena's (a hub has none), worked out
        /// again after a click or key (`CedCheckKey`), or every event while a drag is on. The ARENAS tab and the START pad share it.
        List<string> ArProblems()
        {
            if (ArNoCore || arKind == 0)
                return ArNoProblems;
            long key = CoreDragOn || arenaDragSide >= 0 ? -1L : CedCheckKey();
            int at = ArIndex(arKind);
            if (key < 0 || key != arProbsKey || arKind != arProbsKind || at != arProbsAt || arProbs == null)
            {
                arProbs = arKind == 1 ? CoreLayoutEdits.Problems(CoreLayouts.All[coreIndex], CorePiecesOfCore()) : BossArenas.Problems(ArenaWork(), ArenaWork().Pieces);
                arProbsKey = key;
                arProbsKind = arKind;
                arProbsAt = at;
            }
            return arProbs;
        }

        // --- The tab ------------------------------------------------------------------------------------------------------------

        void DrawCedArenaTab(Rect body)
        {
            ArKeys();
            if (arKind == 0)
                coreTool = CoreToolOfHub(hubTool);  // (the hub keeps its own tool enum; the tiles show it as the core's)
            const float rightW = 228f;
            var right = new Rect(body.xMax - rightW, body.y, rightW, body.height);
            var left = new Rect(body.x, body.y, right.x - 14f - body.x, body.height);
            var bar = new Rect(left.x, left.y, left.width, 24f);
            var region = new Rect(left.x, bar.yMax + 6f, left.width, left.yMax - bar.yMax - 6f);
            var problems = ArProblems();
            DrawArBar(bar, problems);

            if (arKind == 2)
            {
                coreOnArena = true;  // (the canvas and tools work on the arena)
                coreSpotK = CoreLayouts.FrameToWorld / BossArenas.FrameToWorld;  // (its squares are smaller in the world: a crate takes more of one)
            }
            try
            {
                if (ArNoCore) DrawArNoCore(region);
                else if (arKind == 0) DrawArHubCanvas(region);
                else if (arKind == 1) DrawArCoreCanvas(region);
                else DrawArArenaCanvas(region);
                DrawArRight(right, problems);
            }
            finally { coreOnArena = false; coreSpotK = 1f; }
        }

        /// Over the canvas: < (the plan's kind and name, a list of every plan) >, then how many problems.
        void DrawArBar(Rect bar, List<string> problems)
        {
            var prev = new Rect(bar.x, bar.y, 28f, bar.height);
            if (DkTinyKey(prev, "<", false, 11, CrtStyle.Head)) ArStep(-1);
            var pick = new Rect(prev.xMax + 4f, bar.y, 300f, bar.height);
            int i = ArIndex(arKind);
            bool edited = !ArNoCore && ArEdited(arKind, i);
            DrawCedPopKey(pick, CedPop.Pick, "", edited ? CrtStyle.Gold : CrtStyle.Head);
            Ui.Label(new Rect(pick.x + 8f, pick.y, 90f, pick.height), ArKindNames[arKind], 8, CrtStyle.Muted, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(pick.x + 86f, pick.y, pick.width - 110f, pick.height), ArNoCore ? "NO PLANS YET" : (edited ? "* " : "") + ArName(arKind, i), 11, edited ? CrtStyle.Gold : Color.white, TextAnchor.MiddleLeft, true);
            if (cedPop == CedPop.Pick)
                cedPopRect = ArPickerRect(pick);
            var next = new Rect(pick.xMax + 4f, bar.y, 28f, bar.height);
            if (DkTinyKey(next, ">", false, 11, CrtStyle.Head)) ArStep(1);
            if (arKind != 0 && !ArNoCore)  // (the layers: ArenaSelect.cs)
            {
                bool was = coreOnArena;
                coreOnArena = arKind == 2;
                try { DrawArViewKey(new Rect(next.xMax + 10f, bar.y, 76f, bar.height)); }
                finally { coreOnArena = was; }
            }
            var pr = new Rect(bar.xMax - 110f, bar.y, 110f, bar.height);
            if (problems.Count == 0)
                Ui.Label(pr, arKind == 0 ? "" : "OK", 9, CrtStyle.Head.WithAlpha(0.7f), TextAnchor.MiddleRight, true);
            else
                DkDangerKey(pr, "! " + problems.Count + (problems.Count == 1 ? " PROBLEM" : " PROBLEMS"), true, 10);
        }

        const float ArPickRow = 22f;

        Rect ArPickerRect(Rect key)
        {
            int rows = Mathf.Max(ArCount(0), Mathf.Max(ArCount(1) + 1, ArCount(2)));  // (the core's + NEW PLAN under its plans)
            return new Rect(key.x, key.yMax + 4f, 3 * 170f + 16f, 26f + rows * ArPickRow + 6f);
        }

        /// The picker: three columns (the hub's, the core's, the bosses'), every plan a key, edited ones starred in gold.
        void DrawArPicker()
        {
            var r = cedPopRect;
            Ui.Fill(r, CrtStyle.PanelShade.WithAlpha(1f));
            DkSub(r);
            for (int kind = 0; kind < 3; kind++)
            {
                float x = r.x + 6f + kind * 172f;
                Ui.Label(new Rect(x + 2f, r.y + 6f, 166f, 14f), ArKindNames[kind] + (kind == 2 ? "S" : ""), 9, CrtStyle.Head, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(x, r.y + 6f, 166f, 14f), ArCount(kind).ToString(), 8, CrtStyle.Muted, TextAnchor.MiddleRight);
                for (int i = 0; i < ArCount(kind); i++)
                {
                    var row = new Rect(x, r.y + 24f + i * ArPickRow, 166f, ArPickRow - 3f);
                    bool on = kind == arKind && i == ArIndex(kind), ed = ArEdited(kind, i);
                    if (DkTintKey(row, "", ed ? CrtStyle.Gold : (Color?)null, on, 10))
                    {
                        cedPop = CedPop.None;
                        ArPick(kind, i);
                    }
                    Ui.Label(new Rect(row.x + 8f, row.y, row.width - 16f, row.height), (ed ? "* " : "") + ArName(kind, i), 10, on ? Color.white : ed ? CrtStyle.Gold : CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                }
                if (kind == 1 && DkTintKey(new Rect(x, r.y + 24f + ArCount(1) * ArPickRow, 166f, ArPickRow - 3f), "+ NEW PLAN", CrtStyle.Head, false, 10))
                {
                    cedPop = CedPop.None;
                    CoreNewPlan();
                }
            }
        }

        /// The motion panel's room under a canvas (its heading and four rows), while SHIFT WALL or FLOOR is the tool.
        const float ArMotionH = 24f + 4f * 24f + 8f;

        void DrawArHubCanvas(Rect region)
        {
            var d = HubData();
            bool motion = hubTool == HubTool.Shift;
            float k = Mathf.Min(region.width / Game.Width, (region.height - (motion ? ArMotionH : 36f)) / Game.Height);
            var canvas = new Rect(region.x, region.y, Mathf.Floor(Game.Width * k), Mathf.Floor(Game.Height * k));
            DrawHubCanvas(canvas, k, d);
            var under = new Rect(region.x, canvas.yMax + 8f, canvas.width, region.yMax - canvas.yMax - 8f);
            if (motion && hubShiftSel >= 0 && hubShiftSel < d.Shifters.Length)
                DrawHubShiftPanel(under, d);
            else
                Ui.Label(under, Layouts.Get(hubId).Blurb + "  Everything snaps to the 50 px floor grid; walls are a square thick or more. The grey edge wall and its gates are fixed."
                    + (motion ? "  Drag out a shifting wall; click one for its SLIDE, SPIN or MORPH." : ""), 10, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
        }

        void DrawArCoreCanvas(Rect region)
        {
            var layout = CoreLayouts.All[coreIndex];
            var pieces = CorePieces();
            float k = Mathf.Min(region.width / CoreLayouts.W, (region.height - (CoreMotionTool ? ArMotionH : 0f)) / CoreLayouts.H);
            var cv = new Rect(region.x, region.y, Mathf.Floor(CoreLayouts.W * k), Mathf.Floor(CoreLayouts.H * k));
            DrawCoreCanvas(cv, k, CoreEditArea(layout), pieces, CoreGridAlpha, (At, Spot) =>
            {
                // keep-clear: the door lanes and the gate's floor
                foreach (var dl in CoreLayoutEdits.DoorLanes())
                    Ui.Fill(At(dl[0], dl[1], dl[2] - dl[0], dl[3] - dl[1]), CrtStyle.Head.WithAlpha(0.10f));
                Ui.Dot(At(CoreLayouts.W / 2f - CoreLayouts.GateClear, CoreLayouts.H / 2f - CoreLayouts.GateClear, CoreLayouts.GateClear * 2f, CoreLayouts.GateClear * 2f), CrtStyle.Gold.WithAlpha(0.10f));
            });
            DrawArMotionUnder(new Rect(region.x, cv.yMax + 8f, cv.width, region.yMax - cv.yMax - 8f));
        }

        void DrawArArenaCanvas(Rect region)
        {
            var a = ArenaWork();
            var frame = new Rect(region.x, region.y, region.width, region.height - (CoreMotionTool ? ArMotionH : 16f));
            var cv = DrawArenaFrame(frame, a);
            if (CoreMotionTool)
                DrawArMotionUnder(new Rect(region.x, frame.yMax + 6f, region.width, region.yMax - frame.yMax - 6f));
            else
                Ui.Label(new Rect(cv.x, cv.yMax + 4f, cv.width, 14f), coreZoom > 1f ? "Zoomed in x" + coreZoom.ToString("0.0") + ": the middle button pans, Home shows it all (and the gold handles)." : "Drag a gold handle to grow or shrink a side (50 px a square, up to 800 out, 200 in).", 9, CrtStyle.Muted, TextAnchor.UpperLeft);
        }

        /// Under the core's or an arena's canvas: the picked shifting wall's or moving floor's motion panel, or how to get one.
        void DrawArMotionUnder(Rect pr)
        {
            if (!CoreMotionTool)
                return;
            if (CoreShiftPicked())
                DrawCoreShiftPanel(pr);
            else
                Ui.Label(new Rect(pr.x, pr.y + 4f, pr.width, 30f), coreTool == CoreTool.Floor ? "Drag out a floor over a pit; click one to give it SLIDE, SPIN or MORPH: its motion panel shows here."
                    : "Drag out a shifting wall; click one to give it SLIDE, SPIN or MORPH: its motion panel shows here.", 10, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
        }

        /// The right column: a boss arena's SIZE, the tool tiles, the tool's options, what the plan holds and its problems, the
        /// action bar.
        void DrawArRight(Rect right, List<string> problems)
        {
            var acts = new Rect(right.x, right.yMax - 58f, right.width, 58f);
            var tc = DkStack.Column(new Rect(right.x, right.y, right.width, acts.y - right.y - 4f), 4f);
            if (arKind == 2)
            {
                var a = ArenaWork();
                V2 size = BossArenas.Max(a) - BossArenas.Min(a);
                CedSection(tc.Next(12f), "SIZE", (int)size.X + " x " + (int)size.Y);
                for (int r = 0; r < 2; r++)
                {
                    var cells = DkStack.Cells(tc.Next(22f), 2, 6f);
                    for (int c = 0; c < 2; c++)
                    {
                        int side = r * 2 + c;
                        int st = CedStepRow(cells[c], new[] { "LEFT", "RIGHT", "TOP", "BOTTOM" }[side], MarginText(SideMargin(a, side)), CrtStyle.Gold);
                        if (st != 0)
                        {
                            ArenaPush();
                            SetSideMargin(a, side, SideMargin(a, side) + st * BossArenas.MarginStep);
                        }
                    }
                }
                tc.Space(4f);
            }
            CedSection(tc.Next(12f), "TOOLS", arKind == 0 ? "the hub's six" : "");
            var tiles = new List<ArTile>();
            foreach (var t in ArTiles)
                if (arKind != 0 || HubHas(t.Tool))
                    tiles.Add(t);
            for (int row = 0; row * 4 < tiles.Count; row++)
            {
                var cells = DkStack.Cells(tc.Next(36f), 4, 4f);
                for (int c = 0; c < 4 && row * 4 + c < tiles.Count; c++)
                {
                    var t = tiles[row * 4 + c];
                    if (DrawToolTile(cells[c], coreTool == t.Tool, t.Ink, t.Name, t.Key, r => ArToolIcon(r, t.Tool, t.Ink)))
                        ArSetTool(t.Tool);
                }
            }
            tc.Space(4f);
            if (arKind != 0 && !ArNoCore)
                DrawCoreToolOptions(ref tc);
            if (arKind == 1 && !ArNoCore && CoreLayoutEdits.IsNew(coreIndex))  // (a new plan of yours: its name; one in the code keeps its own)
            {
                tc.Space(4f);
                var nr = tc.Next(20f);
                Ui.Label(new Rect(nr.x, nr.y, 50f, nr.height), "NAME", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                string nn = DkField(new Rect(nr.x + 52f, nr.y, nr.width - 52f, nr.height), CoreLayouts.All[coreIndex].Name, 24, 11);
                if (nn != CoreLayouts.All[coreIndex].Name && CoreLayoutEdits.Rename(coreIndex, nn))
                    coreTested = true;  // (SAVE writes it under its new name)
            }
            tc.Space(4f);
            var info = tc.Rest();
            float y = info.y;
            string what = ArNoCore ? "" : arKind == 0 ? HubCounts(HubData()) : arKind == 2 && BossArenas.Plain(ArenaWork()) ? "plain: fought in the hub as ever" : CoreCounts(CorePieces());
            Ui.Label(new Rect(info.x, y, info.width, 28f), what, 10, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
            y += 28f;
            foreach (var p in problems)
            {
                Ui.Label(new Rect(info.x, y, info.width, 16f), "! " + p, 10, CrtStyle.Danger, TextAnchor.UpperLeft, false, true);
                y += 16f;
            }
            if (ArNote.Length > 0)
                Ui.Label(new Rect(info.x, y + 2f, info.width, info.yMax - y - 2f), ArNote, 9, CrtStyle.Head, TextAnchor.UpperLeft, false, true);

            var more = new List<CedItem>();
            if (arKind == 1)
            {
                more.Add(Item("NEW CORE PLAN", CoreNewPlan, "a blank one"));
                bool canDel = !ArNoCore && CoreLayoutEdits.IsNew(coreIndex);
                more.Add(Item("DELETE PLAN", CoreDeletePlan, canDel ? "not in the code yet" : "code plans stay", true, !canDel));
            }
            DrawCedActionBar(acts, ArCanUndo, ArUndo, ArCanRedo, ArRedo, "TEST", !ArNoCore, ArTest, "SAVE", ArAnyDirty(), ArSave,
                new List<CedItem>(more)
                {
                    Item("REVERT", () => ArRevert(false), "to the last save"),
                    Item("BACK TO CODE", () => ArRevert(true), "the code's plan"),
                    Item("COPY CODE", ArCopyCode, "for Claude"),
                    FolderItem(),
                    Item("CLEAR PLAN", ArClear, "", true),
                });
        }

        /// The core with no plans: what that means, and NEW CORE PLAN.
        void DrawArNoCore(Rect region)
        {
            var empty = new Rect(region.x, region.y, region.width, Mathf.Floor(region.width * CoreLayouts.H / CoreLayouts.W));
            DkSub(empty);
            Ui.Label(new Rect(empty.x + 20f, empty.y, empty.width - 40f, empty.height - 60f), "No core plans yet: the core is bare floor in a run.\nNEW CORE PLAN makes one to draw; SAVE keeps it, and a run picks one of yours each map.", 12, CrtStyle.Muted, TextAnchor.MiddleCenter, false, true);
            if (DkTintKey(new Rect(empty.center.x - 90f, empty.yMax - 60f, 180f, 30f), "+ NEW CORE PLAN", CrtStyle.Head, false, 12))
                CoreNewPlan();
        }

        static string HubCounts(HubLayoutData d) => d.Boxes.Length + d.Pillars.Length + " walls · " + d.Crates.Length + " crates" + (d.Shifters.Length > 0 ? " · " + d.Shifters.Length + " shifting walls" : "");

        /// A tool's little picture on its tile (the CELLS tab's where they share a tool).
        static void ArToolIcon(Rect r, CoreTool t, Color c)
        {
            float cx = r.center.x, cy = r.center.y;
            Func<float, float, float, float, Rect> B = (x, y, w, h) => new Rect(cx + x, cy + y, w, h);
            switch (t)
            {
                case CoreTool.Wall: CedToolIcon(r, CellTool.Wall, c); break;
                case CoreTool.Pit: CedToolIcon(r, CellTool.Pit, c); break;
                case CoreTool.Chest: CedToolIcon(r, CellTool.Chest, c); break;
                case CoreTool.Spikes: CedToolIcon(r, CellTool.Spikes, c); break;
                case CoreTool.Slow: CedToolIcon(r, CellTool.Slow, c); break;
                case CoreTool.Turret: CedToolIcon(r, CellTool.Turret, c); break;
                case CoreTool.Laser: CedToolIcon(r, CellTool.Laser, c); break;
                case CoreTool.Enemy: CedToolIcon(r, CellTool.Enemy, c); break;
                case CoreTool.Select: CedToolIcon(r, CellTool.Select, c); break;
                case CoreTool.Pillar:
                    Ui.Dot(B(-6f, -6f, 12f, 12f), CrtStyle.Ink.WithAlpha(0.7f)); break;
                case CoreTool.Crate:
                case CoreTool.Heavy:
                {
                    var box = B(-6f, -6f, 12f, 12f);
                    Ui.Fill(box, CrtStyle.Gold.WithAlpha(t == CoreTool.Heavy ? 0.55f : 0.22f));
                    CrtKit.Frame(box, 1f, CrtStyle.Gold);
                    break;
                }
                case CoreTool.Shift:  // a wall, its ghost and the track between
                    CrtKit.Dashed(B(-10f, -6f, 8f, 12f), 1f, CrtStyle.Gold.WithAlpha(0.7f));
                    Ui.Fill(B(-2f, -0.5f, 5f, 1f), CrtStyle.Gold);
                    Ui.Fill(B(3f, -6f, 8f, 12f), CrtStyle.Ink.WithAlpha(0.55f)); CrtKit.Frame(B(3f, -6f, 8f, 12f), 1f, CrtStyle.Ink); break;
                case CoreTool.Floor:  // a platform over a pit
                    Ui.Fill(B(-9f, -7f, 18f, 14f), Color.black); CrtKit.Frame(B(-9f, -7f, 18f, 14f), 1f, CrtStyle.Ink.WithAlpha(0.6f));
                    Ui.Fill(B(-5f, -3f, 10f, 6f), CrtStyle.Gold.WithAlpha(0.5f)); CrtKit.Frame(B(-5f, -3f, 10f, 6f), 1f, CrtStyle.Gold); break;
                case CoreTool.Erase:  // a cross
                    for (int i = -5; i <= 5; i++)
                    {
                        Ui.Fill(B(i - 1f, i - 1f, 2f, 2f), CrtStyle.Danger);
                        Ui.Fill(B(i - 1f, -i - 1f, 2f, 2f), CrtStyle.Danger);
                    }
                    break;
            }
        }
    }
}
