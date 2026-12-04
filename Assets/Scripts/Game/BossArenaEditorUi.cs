using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's BOSS ARENAS tab (Docs/BossArenas.md): the eleven boss arenas (`BossArenas`), each a box round the hub grown or
    /// shrunk on each side (LEFT / RIGHT / TOP / BOTTOM steppers, or drag the gold handles on the canvas's edges) and a plan drawn with
    /// the GRID CORE tab's tools (CoreEditorUi.cs: the canvas and tool keys work on the arena while this tab draws, `coreOnArena`).
    /// COPY CODE, SAVE (BossArenaEdits.txt; in the Unity editor `LayoutFold.Arenas` puts it in BossArenas.cs), TEST beams you into it.
    public partial class ArenaApp
    {
        int arenaIndex;
        readonly BossArena[] arenaWork = new BossArena[BossArenas.All.Length];
        readonly List<BossArena> arenaUndo = new List<BossArena>();
        bool arenaTested;
        string arenaNote = "";
        int arenaDragSide = -1;  // a margin handle held: 0 left, 1 right, 2 top, 3 bottom
        int arenaDragStart;      // its margin as grabbed
        float arenaDragK;        // the canvas's scale and the hub corner's place on screen, held while dragging
        Vector2 arenaDragFrom, arenaDragOrigin;

        static string ArenaEditPath => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", BossArenaEdits.FileName))
            : Path.Combine(Application.persistentDataPath, BossArenaEdits.FileName);

        void LoadBossArenaEdits()
        {
            try { BossArenaEdits.Load(ArenaEditPath); }
            catch (Exception e) { Debug.Log("Couldn't read " + ArenaEditPath + ": " + e.Message); }
        }

        BossArena ArenaWork() => arenaWork[arenaIndex] ?? (arenaWork[arenaIndex] = BossArenaEdits.CopyOf(BossArenas.All[arenaIndex]));

        bool ArenaDirty(int i) => arenaWork[i] != null && BossArenaEdits.Line("", arenaWork[i]) != BossArenaEdits.Line("", BossArenas.All[i]);

        void ArenaPush()
        {
            arenaUndo.Add(BossArenaEdits.CopyOf(ArenaWork()));
            if (arenaUndo.Count > 60)
                arenaUndo.RemoveAt(0);
        }

        void ArenaUndo()
        {
            arenaWork[arenaIndex] = arenaUndo[arenaUndo.Count - 1];
            arenaUndo.RemoveAt(arenaUndo.Count - 1);
        }

        void ArenaApplyAll()
        {
            for (int i = 0; i < arenaWork.Length; i++)
                if (ArenaDirty(i))
                {
                    BossArenaEdits.Set(i, arenaWork[i]);
                    arenaTested = true;
                }
        }

        void ArenaSave()
        {
            for (int i = 0; i < arenaWork.Length; i++)
                if (ArenaDirty(i))
                {
                    var problems = BossArenas.Problems(arenaWork[i], arenaWork[i].Pieces);
                    if (problems.Count > 0)
                    {
                        arenaNote = "Not saved: " + arenaWork[i].Name + ": " + problems[0] + ". Fix it first.";
                        return;
                    }
                }
            ArenaApplyAll();
            try
            {
                BossArenaEdits.Save(ArenaEditPath);
                arenaNote = "Saved to " + (FoldIntoCode(LayoutFold.ArenaCode, ArenaEditPath, LayoutFold.Arenas, BossArenaEdits.Folded) ?? BossArenaEdits.FileName) + ".";
                arenaTested = false;
            }
            catch (Exception e)
            {
                arenaNote = "Couldn't write the file: " + e.Message;
            }
        }

        /// The arena's grid lines: faint, the hub's own edges brighter.
        static float ArenaGridAlpha(int at, bool vertical) => at == 0 || at == (vertical ? (int)Game.Width * 2 : (int)Game.Height * 2) ? 0.16f : 0.05f;

        static string MarginText(int px) => px > 0 ? "+" + px : px.ToString();

        void DrawCedArenas(Rect body)
        {
            coreOnArena = true;  // (the canvas and tools work on the arena)
            coreSpotK = CoreLayouts.FrameToWorld / BossArenas.FrameToWorld;  // (its squares are smaller in the world: a crate takes more of one)
            try { DrawCedArenasIn(body); }
            finally { coreOnArena = false; coreSpotK = 1f; }
        }

        void DrawCedArenasIn(Rect body)
        {
            // the eleven arenas, two rows
            var rows = DkStack.Column(new Rect(body.x, body.y, body.width, 54f), 4f);
            int n = BossArenas.All.Length, perRow = (n + 1) / 2;
            for (int r = 0; r < 2; r++)
            {
                var row = DkStack.Cells(rows.Next(25f), perRow, 4f);
                for (int c = 0; c < perRow; c++)
                {
                    int i = r * perRow + c;
                    if (i >= n)
                        break;
                    bool edited = ArenaDirty(i) || BossArenaEdits.IsEdited(i);
                    bool drawn = !BossArenas.Plain(arenaWork[i] ?? BossArenas.All[i]);
                    string label = (edited ? "* " : "") + BossArenas.All[i].Name.ToUpperInvariant();
                    if (DkChoice(row[c], label, i == arenaIndex, edited ? CrtStyle.Gold : drawn ? CrtStyle.Head : (Color?)null) && i != arenaIndex)
                    {
                        arenaIndex = i;
                        arenaUndo.Clear();
                        coreDragging = false;
                        coreMoveIdx = -1;
                        arenaDragSide = -1;
                    }
                }
            }

            var a = ArenaWork();
            // (the SHIFT WALL tool keeps room under the canvas for the selected wall's motion panel, as the GRID CORE tab)
            float panelH = CoreMotionTool ? ArenaShiftPanelH : 0f;
            var region = new Rect(body.x, body.y + 62f, 588f, body.height - 66f - panelH);
            var cv = DrawArenaFrame(region, a);
            if (CoreMotionTool)
            {
                var pr = new Rect(region.x, region.yMax + 6f, region.width, panelH - 6f);
                if (CoreShiftPicked())
                    DrawCoreShiftPanel(pr);
                else
                    Ui.Label(new Rect(pr.x, pr.y + 4f, pr.width, 30f), coreTool == CoreTool.Floor ? "Drag out a floor over a pit; click one to give it SLIDE, SPIN or MORPH: its motion panel shows here." : "Drag out a shifting wall; click one to give it SLIDE, SPIN or MORPH: its motion panel shows here.", 10, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
            }

            var tools = new Rect(region.xMax + 16f, body.y + 62f, body.xMax - region.xMax - 16f, body.height - 62f);
            var tc = DkStack.Column(tools, 4f);
            V2 size = BossArenas.Max(a) - BossArenas.Min(a);
            DkHeading(tools.x, tc.Next(20f).y, tools.width, "Size  " + (int)size.X + " x " + (int)size.Y);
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
            tc.Space(2f);
            DrawCoreTools(ref tc, tools);
            var pieces = a.Pieces;
            var rr = DkStack.Cells(tc.Next(26f), 2, 4f);
            if (DkKey(rr[0], "REVERT", false, 11))
            {
                ArenaPush();
                arenaWork[arenaIndex] = BossArenaEdits.CopyOf(BossArenas.All[arenaIndex]);
                arenaNote = "Back to the last save.";
            }
            if (DkKey(rr[1], "BACK TO CODE", false, 10))
            {
                ArenaPush();
                arenaWork[arenaIndex] = BossArenaEdits.Original(arenaIndex);
                arenaNote = "The code's arena (SAVE to keep it).";
            }
            if (DkTintKey(tc.Next(24f), "COPY CODE", CrtStyle.Head, false, 10))
            {
                // (the arena as you have it now, as its exact code entry: paste it to Claude to put in the game verbatim)
                GUIUtility.systemCopyBuffer = LayoutFold.ArenaCopyText(a);
                arenaNote = "Copied the " + a.Name + " arena's code (" + pieces.Length + " pieces) to the clipboard: paste it to Claude to put in the game as is.";
            }
            bool dirty = arenaTested;
            for (int i = 0; i < arenaWork.Length; i++)
                dirty |= ArenaDirty(i);
            var sr = DkStack.Cells(tc.Next(30f), 3, 4f);
            if (DkTintKey(sr[0], dirty ? "SAVE *" : "SAVE", CrtStyle.Gold, dirty, 14))
                ArenaSave();
            LayoutFolderKey(sr[2]);
            if (DkTintKey(sr[1], "TEST", CrtStyle.Head, false, 13))
            {
                ArenaApplyAll();
                string why = game.DevTestBossArena(arenaIndex);
                if (why.Length > 0)
                    arenaNote = why;
                else
                    cellEditorOpen = false;
            }
            tc.Space(4f);
            var info = tc.Rest();
            float y = info.y;
            string what = BossArenas.Plain(a) ? "plain: fought in the hub as ever" : CoreCounts(pieces);
            Ui.Label(new Rect(info.x, y, info.width, 28f), what, 10, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
            y += 30f;
            foreach (var p in BossArenas.Problems(a, pieces))
            {
                Ui.Label(new Rect(info.x, y, info.width, 16f), "! " + p, 10, CrtStyle.Danger, TextAnchor.UpperLeft, false, true);
                y += 16f;
            }
            if (arenaNote.Length > 0)
                Ui.Label(new Rect(info.x, y + 4f, info.width, 40f), arenaNote, 10, CrtStyle.Head, TextAnchor.UpperLeft, false, true);
            Ui.Label(new Rect(cv.x, cv.yMax + 4f, cv.width, 14f), "Drag a gold handle to grow or shrink a side (50 px a square, up to 800 out, 200 in).", 9, CrtStyle.Muted, TextAnchor.UpperLeft);
        }

        /// The room the SHIFT WALL tool keeps under the arena's canvas for the motion panel (its heading and four rows).
        const float ArenaShiftPanelH = 24f + 4f * 24f + 8f;

        static int SideMargin(BossArena a, int side) => side == 0 ? a.Left : side == 1 ? a.Right : side == 2 ? a.Top : a.Bottom;

        static void SetSideMargin(BossArena a, int side, int px)
        {
            px = BossArenas.Margin(px);
            if (side == 0) a.Left = px; else if (side == 1) a.Right = px; else if (side == 2) a.Top = px; else a.Bottom = px;
        }

        /// The arena's canvas fitted into `region` (held still while a handle is dragged), its four margin handles, then the plan's
        /// canvas (DrawCoreCanvas) with the hub's box and the boss's spot under it. Returns the canvas.
        Rect DrawArenaFrame(Rect region, BossArena a)
        {
            var box = BossArenas.FrameBox(a);
            float w = box[2] - box[0], h = box[3] - box[1];
            float k;
            Vector2 origin;  // the hub's top-left corner (the frame's 0, 0) on screen
            if (arenaDragSide >= 0)
            {
                k = arenaDragK;
                origin = arenaDragOrigin;
            }
            else
            {
                k = Mathf.Min((region.width - 24f) / w, (region.height - 40f) / h);
                origin = new Vector2(region.x + 12f + ((region.width - 24f) - w * k) / 2f - box[0] * k, region.y + 12f - box[1] * k);
            }
            var cv = new Rect(origin.x + box[0] * k, origin.y + box[1] * k, w * k, h * k);

            // The handles: a grip at the middle of each side.
            var e = Event.current;
            var grips = new[]
            {
                new Rect(cv.x - 6f, cv.center.y - 18f, 12f, 36f), new Rect(cv.xMax - 6f, cv.center.y - 18f, 12f, 36f),
                new Rect(cv.center.x - 18f, cv.y - 6f, 36f, 12f), new Rect(cv.center.x - 18f, cv.yMax - 6f, 36f, 12f),
            };
            if (e.type == EventType.MouseDown && e.button == 0 && GUI.enabled)
                for (int s = 0; s < 4; s++)
                    if (grips[s].Contains(e.mousePosition))
                    {
                        ArenaPush();
                        arenaDragSide = s;
                        arenaDragStart = SideMargin(a, s);
                        arenaDragK = k;
                        arenaDragOrigin = origin;
                        arenaDragFrom = e.mousePosition;
                        e.Use();
                        break;
                    }
            if (arenaDragSide >= 0 && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                Vector2 d = (e.mousePosition - arenaDragFrom) * (0.5f / k);  // (px in the world: 2 frame units a px)
                int s = arenaDragSide;
                float want = s == 0 ? arenaDragStart - d.x : s == 1 ? arenaDragStart + d.x : s == 2 ? arenaDragStart - d.y : arenaDragStart + d.y;
                // (held inside the canvas's region while the scale is held; let go and it fits again, to drag on)
                float room = s == 0 ? (origin.x - region.x) / k / 2f : s == 1 ? (region.xMax - origin.x) / k / 2f - Game.Width
                    : s == 2 ? (origin.y - region.y) / k / 2f : (region.yMax - origin.y) / k / 2f - Game.Height;
                want = Mathf.Min(want, Mathf.Floor(room / BossArenas.MarginStep) * BossArenas.MarginStep);
                SetSideMargin(a, s, Mathf.RoundToInt(want));
                if (e.type == EventType.MouseUp)
                    arenaDragSide = -1;
                e.Use();
                box = BossArenas.FrameBox(a);
                cv = new Rect(origin.x + box[0] * k, origin.y + box[1] * k, (box[2] - box[0]) * k, (box[3] - box[1]) * k);
            }

            var area = new Rect(box[0], box[1], box[2] - box[0], box[3] - box[1]);
            DrawCoreCanvas(cv, k, area, a.Pieces, ArenaGridAlpha, (At, Spot) =>
            {
                // the hub's box (the arena's anchor) and the boss's spot in its middle (keep it clear: BossArenas.BossClear)
                var hub = At(0f, 0f, Game.Width * 2f, Game.Height * 2f);
                CrtKit.Frame(hub, 1f, CrtStyle.Head.WithAlpha(0.35f));
                Ui.Label(new Rect(hub.x + 4f, hub.y + 2f, 60f, 12f), "HUB", 8, CrtStyle.Head.WithAlpha(0.6f), TextAnchor.UpperLeft, true);
                float c = BossArenas.BossClear;
                Ui.Dot(At(Game.Width - c, Game.Height - c, c * 2f, c * 2f), CrtStyle.Gold.WithAlpha(0.10f));
            });

            // the grips over the canvas, each with its margin
            for (int s = 0; s < 4; s++)
            {
                var g = s == 0 ? new Rect(cv.x - 6f, cv.center.y - 18f, 12f, 36f) : s == 1 ? new Rect(cv.xMax - 6f, cv.center.y - 18f, 12f, 36f)
                    : s == 2 ? new Rect(cv.center.x - 18f, cv.y - 6f, 36f, 12f) : new Rect(cv.center.x - 18f, cv.yMax - 6f, 36f, 12f);
                bool hot = arenaDragSide == s || arenaDragSide < 0 && g.Contains(e.mousePosition);
                Ui.Fill(g, CrtStyle.Gold.WithAlpha(hot ? 0.9f : 0.55f));
                CrtKit.Frame(g, 1f, CrtStyle.Gold);
                int m = SideMargin(a, s);
                if (m != 0 || hot)
                {
                    var lr = s == 0 ? new Rect(g.xMax + 3f, g.y - 14f, 60f, 12f) : s == 1 ? new Rect(g.x - 63f, g.y - 14f, 60f, 12f)
                        : s == 2 ? new Rect(g.xMax + 4f, g.yMax - 1f, 60f, 12f) : new Rect(g.xMax + 4f, g.y - 11f, 60f, 12f);
                    Ui.Label(lr, MarginText(m), 9, CrtStyle.Gold, s == 1 ? TextAnchor.UpperRight : TextAnchor.UpperLeft, true);
                }
            }
            return cv;
        }
    }
}
