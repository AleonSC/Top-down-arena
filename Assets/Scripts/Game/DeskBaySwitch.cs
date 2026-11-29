using System;
using UnityEngine;

namespace Arena
{
    /// The 3D desk menu's NOW PLAYING screen switching between pages (DeskMenu.cs: the idle disk, Play, Join, Wiki, Settings):
    /// instead of a hard cut, the old page gives way to the new one (dlSwitchStyle: 0 tube flip, as Settings' groups;
    /// 1 scan wipe; 2 slide in the direction of the program key). Reduced effects or effects off: the plain cut.
    /// Preview `BAYSWITCH=<from>,<to>,<s>[,<style>] shot.sh x menu`.
    public partial class ArenaApp
    {
        const float DlSwitchLen = 0.34f;
        int dlSwitchStyle = 1;
        BayPage dlPrev = BayPage.None, dlFrom = BayPage.None;
        float dlSwitchAt = -10f;

        /// The screen: the page open, mid-switch both, each cut to the screen (GUI by groups, GL by the piece clip).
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
            switch (dlSwitchStyle)
            {
                case 0:  // tube flip: the old page squashed to a bright line, the new one opening from it
                {
                    bool outgoing = k < 0.42f;
                    float sy = outgoing ? Mathf.Lerp(1f, 0.01f, EaseIn(k / 0.42f)) : Mathf.Lerp(0.01f, 1f, EaseOut((k - 0.42f) / 0.58f));
                    float h = scr.height * sy;
                    var clip = new Rect(scr.x, scr.center.y - h / 2f, scr.width, h);
                    var old = GUI.matrix;
                    GUIUtility.ScaleAroundPivot(new Vector2(1f, sy), scr.center);
                    DlPageIn(outgoing ? dlFrom : bayPage, clip, V2.Zero, 1f, t);
                    GUI.matrix = old;
                    float g = sy < 0.2f ? 1f : 1f - sy;
                    Ui.RadialGlow(new Rect(scr.x - 20f, scr.center.y - 26f, scr.width + 40f, 52f), new Color(0.61f, 0.75f, 1f, 0.6f * g));
                    Ui.Fill(new Rect(scr.x + 6f, scr.center.y - 1.5f, scr.width - 12f, 3f), new Color(0.81f, 0.878f, 1f, g));
                    break;
                }
                case 1:  // scan wipe: a bright line sweeps down, the new page written above it, the old one dimming below
                {
                    float y = scr.y + EaseInOut(k) * scr.height;
                    DlPageIn(dlFrom, new Rect(scr.x, y, scr.width, scr.yMax - y), V2.Zero, 1f - 0.5f * k, t);
                    DlPageIn(bayPage, new Rect(scr.x, scr.y, scr.width, y - scr.y), V2.Zero, 1f, t);
                    float a = Mathf.Sin(k * Mathf.PI);  // the line fades in and out at the ends
                    var neon = new Color(0.61f, 0.75f, 1f);
                    for (int i = 1; i <= 6; i++)  // a fading trail of scan lines above it
                        Ui.Fill(new Rect(scr.x, y - i * 6f, scr.width, 1f), neon.WithAlpha(0.18f * a * (1f - i / 7f)));
                    Ui.RadialGlow(new Rect(scr.x - 20f, y - 22f, scr.width + 40f, 44f), neon.WithAlpha(0.55f * a));
                    Ui.Fill(new Rect(scr.x, y - 1f, scr.width, 2f), new Color(0.86f, 0.92f, 1f, a));
                    break;
                }
                default:  // slide: the pages move a little toward the key's side and cross-fade
                {
                    int from = Array.IndexOf(DlPages, dlFrom), to = Array.IndexOf(DlPages, bayPage);
                    float dir = to >= from ? 1f : -1f, e = EaseInOut(k), d = 46f;
                    DlPageIn(dlFrom, scr, new V2(0f, -dir * d * e), 1f - e, t);
                    DlPageIn(bayPage, scr, new V2(0f, dir * d * (1f - e)), e, t);
                    break;
                }
            }
        }

        /// Page p drawn cut to clip, moved by shift, at alpha a; never live (no clicks while it switches).
        void DlPageIn(BayPage p, Rect clip, V2 shift, float a, float t)
        {
            if (clip.width <= 0f || clip.height <= 0f || a <= 0f)
                return;
            var keepAlpha = Ui.Alpha;
            Ui.Alpha = keepAlpha * a;
            GUI.BeginGroup(clip);
            GUI.BeginGroup(new Rect(-clip.x + shift.X, -clip.y + shift.Y, W, H));
            bool keepOn = pieceGlOn;
            var keepClip = pieceGlClip;
            var keepShift = uiShift;
            pieceGlOn = true;
            pieceGlClip = clip;
            uiShift = new V2(keepShift.X + shift.X, keepShift.Y + shift.Y);
            DlPage(p, false, t);
            pieceGlOn = keepOn;
            pieceGlClip = keepClip;
            uiShift = keepShift;
            GUI.EndGroup();
            GUI.EndGroup();
            Ui.Alpha = keepAlpha;
        }
    }
}
