using UnityEngine;

namespace Arena
{
    /// The between-waves screens (the Wave cleared report, its strip, the build map) in the lobby's look: a grey screen in your role's
    /// colour (CrtStyle.Accent, as LobbyUi.cs sets it), the lobby's panels and folder tabs, and its sans text in place of the pixel font
    /// (`HudCrt` and `BreakTitle` draw sans while `breakSans` is on).
    public partial class ArenaApp
    {
        bool breakSans;  // HudCrt draws the lobby's bold sans (sizes given for the pixel font, scaled to match)

        /// Draws `draw` as a lobby screen: your role's colour as the one accent, sans text.
        void BreakLook(Player me, System.Action draw)
        {
            var oldAccent = CrtStyle.Accent;
            bool oldSans = breakSans;
            if (me != null)
                CrtStyle.Accent = Defs.Get(me.Role).Color.ToColor();
            breakSans = true;
            try
            {
                draw();
            }
            finally
            {
                CrtStyle.Accent = oldAccent;
                breakSans = oldSans;
            }
        }

        /// A pixel-font size as the lobby's sans size (the sans reads bigger at the same size).
        static int SansSize(int crtSize) => Mathf.Max(9, Mathf.RoundToInt(crtSize * 0.7f));

        /// A big heading: the lobby's bold white caps (its class name) on a lobby screen, else the glowing pixel title.
        void BreakTitle(Rect r, string text, int size, Color c, TextAnchor a, bool calm)
        {
            if (!breakSans)
            {
                CrtUi.Title(r, text, size, c, a, calm);
                return;
            }
            LobbyKit.Fit(r, text, Mathf.RoundToInt(size * 0.62f), 12, c, a, calm, false);
        }

        /// BreakTitle's width (for the blinking cursor after it).
        float BreakTitleWidth(string text, int size) => breakSans ? Ui.TextWidth(text, Mathf.RoundToInt(size * 0.62f), true) : CrtUi.TitleWidth(text, size);
    }
}
