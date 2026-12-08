using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's boss arenas (the ARENAS tab, CellEditorArenas.cs; Docs/BossArenas.md): the eleven boss arenas (`BossArenas`), each a box round the hub grown or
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
            arenaRedo.Clear();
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
            bool zoomed = coreZoom > 1f && !CedInPlace;  // (zoomed in, the canvas fills its frame: the handles wait for Home)
            if (e.type == EventType.MouseDown && e.button == 0 && GUI.enabled && !zoomed)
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
            for (int s = 0; s < 4 && coreZoom <= 1f; s++)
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
