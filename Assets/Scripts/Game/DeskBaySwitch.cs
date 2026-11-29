using UnityEngine;

namespace Arena
{
    /// The 3D desk menu's NOW PLAYING screen switching between pages (DeskMenu.cs: the idle disk, Play, Join, Wiki, Settings):
    /// a 0.34 s tube flip instead of a hard cut, as Settings' groups switch (picked over a scan wipe and a slide, Nov 29).
    /// Reduced effects or effects off: the plain cut. Preview `BAYSWITCH=<from>,<to>,<s> shot.sh x menu`.
    public partial class ArenaApp
    {
        const float DlSwitchLen = 0.34f;
        BayPage dlPrev = BayPage.None, dlFrom = BayPage.None;
        float dlSwitchAt = -10f;
        float dlSquash = 1f, dlSquashY;  // DlLine's squash while the page flips (1: none) and its middle line

        /// The screen: the page open, mid-switch both, one at a time.
        void DlScreen(bool live, float t)
        {
            var scr = BayRect;
            if (bayPage != dlPrev)
            {
                dlFrom = dlPrev;
                dlPrev = bayPage;
                dlSwitchAt = fxOn && !fxReduced ? Time.unscaledTime : -10f;
            }
            float k = (Time.unscaledTime - dlSwitchAt) / DlSwitchLen;
            if (k < 0f || k >= 1f)
            {
                DlPage(bayPage, live, t);
                return;
            }
            // the old page squashed to a bright line, the new one opening from it (Settings' group switch, BaySettings.cs)
            bool outgoing = k < 0.42f;
            float sy = outgoing ? Mathf.Lerp(1f, 0.01f, EaseIn(k / 0.42f)) : Mathf.Lerp(0.01f, 1f, EaseOut((k - 0.42f) / 0.58f));
            float h = scr.height * sy;
            DlPageIn(outgoing ? dlFrom : bayPage, new Rect(scr.x, scr.center.y - h / 2f, scr.width, h), sy, t);
            float g = sy < 0.2f ? 1f : 1f - sy;
            Ui.RadialGlow(new Rect(scr.x - 20f, scr.center.y - 26f, scr.width + 40f, 52f), new Color(0.61f, 0.75f, 1f, 0.6f * g));
            Ui.Fill(new Rect(scr.x + 6f, scr.center.y - 1.5f, scr.width - 12f, 3f), new Color(0.81f, 0.878f, 1f, g));
        }

        /// Page p squashed to sy about the screen's middle line and cut to clip, the squashed screen: GUI by groups (pushed
        /// before the squash, so the clip isn't squashed twice), GL by the piece clip (it ignores both), the desk look's own strokes squashed by DlLine; never live.
        void DlPageIn(BayPage p, Rect clip, float sy, float t)
        {
            if (clip.width <= 0f || clip.height <= 0f)
                return;
            GUI.BeginGroup(clip);
            GUI.BeginGroup(new Rect(-clip.x, -clip.y, W, H));
            var old = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(1f, sy), BayRect.center);
            bool keepOn = pieceGlOn;
            var keepClip = pieceGlClip;
            pieceGlOn = true;
            pieceGlClip = clip;
            dlSquash = sy;
            dlSquashY = BayRect.center.y;
            DlPage(p, false, t);
            dlSquash = 1f;
            pieceGlOn = keepOn;
            pieceGlClip = keepClip;
            GUI.matrix = old;
            GUI.EndGroup();
            GUI.EndGroup();
        }
    }
}
