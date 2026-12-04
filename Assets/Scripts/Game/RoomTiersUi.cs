using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The ROOMS tab's tiers (Docs/RoomTiers.md, owner Dec 4): BASE / I / II / III tabs over the room, each tier's variants (contents only:
    /// chests, loot, enemies, traps; the walls and pits are BASE's), drawn on the whole-room canvas (EDIT VARIANT: RoomWholeUi.cs's tier mode),
    /// a variant's weight and DELETE; and the room's COPY CODE (`LayoutFold.RoomCopyText`). A variant is a content set on each of the room's
    /// cells (`RoomDesigns.PutVariant`), so it saves with the cells.
    public partial class ArenaApp
    {
        int rdTier;        // the tab shown: 0 BASE, 1-3 mystery tiers I-III
        int rdVariant;     // ...and its variant shown (a number from `RoomDesigns.Variants`; 0: none)
        bool rdCellsTouched;  // a variant changed the cells: SAVE saves them too

        static string RdTierName(int t) => t == 0 ? "BASE" : t == 1 ? "I" : t == 2 ? "II" : "III";
        static Color RdTierInk(int t) => t == 0 ? CrtStyle.Head : MysteryTierColor((MysteryTier)(t - 1));

        /// Changed cells into the pile (and out of the CELLS tab's working copies), for SAVE.
        void RdApplyCells(Dictionary<int, CellLayout> changed)
        {
            if (changed.Count == 0) return;
            CedLayout();  // (the working copies sized to the pile)
            foreach (var kv in changed)
            {
                CellLayoutEdits.Set(kv.Key, kv.Value);
                if (cedWork != null && kv.Key < cedWork.Length) cedWork[kv.Key] = null;
            }
            rdCellsTouched = true;
            cedTested = true;
        }

        /// The room drawn with the tab's variant in its cells (where a cell has it).
        Dictionary<long, CellLayouts.CellPlan> RdTiered(RoomDesign d, Dictionary<long, CellLayouts.CellPlan> plans)
        {
            if (rdTier == 0 || rdVariant == 0) return plans;
            foreach (var k in new List<long>(plans.Keys))
            {
                var p = plans[k];
                if (p.Layout < 0 || p.Layout >= CellLayouts.All.Length) continue;
                var sets = CellLayouts.All[p.Layout].Sets ?? new CellSet[0];
                for (int i = 0; i < sets.Length; i++)
                    if (RoomDesigns.IsVariant(sets[i], d.Name, rdTier, rdVariant)) { p.Set = i + 1; break; }
                plans[k] = p;
            }
            return plans;
        }

        /// TIER: BASE I II III, then the tier's variants (a click shows one) and + (a new variant copied from BASE).
        void DrawRdTierRow(Rect r, RoomDesign room)
        {
            Ui.Label(new Rect(r.x, r.y, 36f, r.height), "TIER", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            var tabs = DkStack.Cells(new Rect(r.x + 38f, r.y, 168f, r.height), 4, 2f);
            for (int t = 0; t <= RoomDesigns.Tiers; t++)
            {
                int n = t == 0 ? 0 : RoomDesigns.Variants(room, t).Count;
                if (DkToolKey(tabs[t], RdTierName(t) + (n > 0 ? " ·" + n : ""), rdTier == t, 10, false, RdTierInk(t)) && rdTier != t)
                {
                    rdTier = t;
                    var vs = t == 0 ? new List<int[]>() : RoomDesigns.Variants(room, t);
                    rdVariant = vs.Count > 0 ? vs[0][0] : 0;
                }
            }
            float x = tabs[3].xMax + 10f;
            if (rdTier == 0)
            {
                Ui.Label(new Rect(x, r.y, r.xMax - x, r.height), "mystery tiers: pick I-III to add variants", 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
                return;
            }
            var list = RoomDesigns.Variants(room, rdTier);
            if (rdVariant != 0 && !list.Exists(v => v[0] == rdVariant))
                rdVariant = list.Count > 0 ? list[0][0] : 0;
            foreach (var v in list)
            {
                var k = new Rect(x, r.y, 26f, r.height);
                if (k.xMax > r.xMax - 30f) break;
                if (DkToolKey(k, v[0].ToString(), rdVariant == v[0], 10, false, RdTierInk(rdTier)))
                    rdVariant = v[0];
                x = k.xMax + 2f;
            }
            if (DkTintKey(new Rect(x, r.y, 26f, r.height), "+", RdTierInk(rdTier), false, 12))
                RdNewVariant(room);
            if (list.Count == 0)
                Ui.Label(new Rect(x + 30f, r.y, r.xMax - x - 30f, r.height), "none: BASE", 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
        }

        /// + : a new variant of the tab's tier, BASE's contents to start from, opened on the whole-room canvas.
        void RdNewVariant(RoomDesign room)
        {
            if (RoomDesigns.Problems(room).Count > 0)
            {
                rdNote = "Fix the room first: " + RoomDesigns.Problems(room)[0] + ".";
                return;
            }
            int set = room.Sets ? rdSet : 0;
            var shown = RoomDesigns.Shown(room, set);
            var names = shown.ConvertAll(p => p.Cell);
            var parts = RoomWhole.Split(room.Shape, RoomWhole.Compose(room.Shape, shown), names);
            int v = RoomDesigns.NewVariant(room, rdTier);
            RdApplyCells(RoomDesigns.PutVariant(room, shown, parts, rdTier, v, 1));
            rdVariant = v;
            CedOpenWhole(room.Shape, room, set, rdTier, v);
            cedNote = room.Name + ", tier " + RdTierName(rdTier) + " variant " + v + ": BASE's contents to start from. Change the chests, loot, enemies and traps; walls and pits stay BASE's.";
        }

        /// The variant box under THIS ROOM: its weight (its share of the tier) and DELETE; how many variants each tier has.
        float DrawRdVariantBox(Rect col, float y, RoomDesign room)
        {
            if (rdTier == 0 || rdVariant == 0) return y;
            var list = RoomDesigns.Variants(room, rdTier);
            var me = list.Find(v => v[0] == rdVariant);
            if (me == null) return y;
            var box = new Rect(col.x, y, col.width, 46f);
            DkSub(box);
            var inner = new Rect(box.x + 6f, box.y + 4f, box.width - 12f, box.height - 8f);
            int total = 0;
            foreach (var v in list) total += v[1];
            CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "TIER " + RdTierName(rdTier) + " · VARIANT " + rdVariant,
                list.Count + " in tier " + RdTierName(rdTier) + (total > 0 ? " · " + Mathf.RoundToInt(100f * me[1] / total) + "% of them" : ""));
            float ry = inner.y + 16f;
            Ui.Label(new Rect(inner.x, ry, 50f, 18f), "WEIGHT", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            int w = RdWeight(new Rect(inner.x + 52f, ry, 66f, 18f), me[1]);
            if (w != me[1])
                RdApplyCells(RoomDesigns.EditVariant(room, rdTier, rdVariant, w));
            if (DkDangerKey(new Rect(inner.xMax - 70f, ry, 70f, 18f), "DELETE", false, 9))
            {
                RdApplyCells(RoomDesigns.EditVariant(room, rdTier, rdVariant));
                rdNote = "Tier " + RdTierName(rdTier) + " variant " + rdVariant + " deleted (SAVE keeps it gone).";
                rdVariant = 0;
            }
            return box.yMax + 6f;
        }

        /// COPY CODE: the room's line and its cells (with their tier variants), to paste to Claude.
        void RdCopyCode(RoomDesign room)
        {
            GUIUtility.systemCopyBuffer = LayoutFold.RoomCopyText(room, i => CedDirty(i) ? cedWork[i] : null);
            rdNote = "Copied " + room.Name + "'s code (its line and " + RoomDesigns.CellsOf(room).Count + " cells, with their tier variants): paste it to Claude to put in the game as is.";
        }

        /// The ROOMS tab's SAVE: the rooms, and the cells too when a variant changed them (tier variants live on the cells).
        void RdSaveAll()
        {
            if (!rdCellsTouched) { RdSave(); return; }
            CedSaveCells();  // (saves the rooms with them)
            rdNote = cedNote;
            if (!cedNote.StartsWith("Not saved") && !cedNote.StartsWith("Couldn't")) rdCellsTouched = false;
        }

        /// A room renamed: its variants on the cells follow it.
        void RdRenamed(RoomDesign room, string from) => RdApplyCells(RoomDesigns.RenameVariants(room, from));
    }
}
