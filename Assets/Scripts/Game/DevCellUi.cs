using UnityEngine;

namespace Arena
{
    /// Dev Kit DELETE CELL (F1 > WORLD): the host picks the tool, the cell under the mouse lights red, a left click cuts it off the
    /// map (`Game.DevDeleteCellAt`, Core/DevCells.cs), a right click puts the tool away.
    public partial class ArenaApp
    {
        bool devCellOn;

        bool DevCellPicking => devCellOn && !devMenuOpen && session.Screen == AppScreen.Game && session.IsHost && game.ExpandingOn;

        void DrawDevCellControls(ref DkStack col)
        {
            var row = DkStack.Cells(col.Next(26f), 4, 4f);
            bool was = GUI.enabled;
            GUI.enabled = was && session.IsHost && game.ExpandingOn;
            if (DkChoice(row[0], devCellOn ? "DELETING" : "DELETE CELL", devCellOn, CrtStyle.Danger))
            {
                devCellOn = !devCellOn;
                if (devCellOn)
                {
                    devTrapKind = -1;     // (one click tool at a time)
                    devMenuOpen = false;  // out of the way, so you can click the map
                }
            }
            GUI.enabled = was;
            Ui.Label(new Rect(row[1].x, row[1].y, row[3].xMax - row[1].x, row[1].height),
                game.ExpandingOn ? "click a built cell to cut it off the map" : "Expanding arena only", 10, CrtStyle.Desc, TextAnchor.MiddleLeft);
        }

        void TickDevCellClicks()
        {
            if (devCellOn && !game.ExpandingOn)
                devCellOn = false;
            if (!DevCellPicking || GUIUtility.hotControl != 0)
                return;
            if (Input.GetMouseButtonDown(0))
                game.DevDeleteCellAt(MouseArena());
            else if (Input.GetMouseButtonDown(1))
                devCellOn = false;
        }

        /// World pass: the cell a click would cut, lit red with a cross through it.
        void DrawDevCellPick(float t)
        {
            if (!DevCellPicking)
                return;
            V2 at = MouseArena();
            int i = Expansion.BoxAt(game.Expanded, at);
            if (i < 0)
                return;
            Expansion.CellOf(game.Expanded, i, at, out int x, out int y, out int w, out int h);
            Rgba red = CrtStyle.HudDanger.ToRgba(1f);  // (the HUD's red over the arena)
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f);
            FillRect(x, y, w, h, red.WithAlpha(0.10f + 0.06f * pulse));
            V2 a = new V2(x, y), b = new V2(x + w, y), c = new V2(x + w, y + h), d = new V2(x, y + h);
            Rgba edge = red.WithAlpha(0.85f);
            Line(a, b, 6f, edge); Line(b, c, 6f, edge); Line(c, d, 6f, edge); Line(d, a, 6f, edge);
            Rgba cross = red.WithAlpha(0.35f + 0.2f * pulse);
            Line(a, c, 4f, cross); Line(b, d, 4f, cross);
        }
    }
}
