using UnityEngine;

namespace Arena
{
    /// Who's playing? over the 3D desk (DeskScene.cs; mockup https://claude.ai/artifact/63FpHZF3GixKARvqLkajLe), in the lobby
    /// loadout's style (DevKit.cs: its keys) instead of the flat machine's keycaps. The carousel stays in the disk rack until it's clicked
    /// (DeskRack.cs: a hint says so); out, floating arrows beside the middle disk, PROFILE n OF m and BACK / MANAGE PROFILES /
    /// INSERT DISK / NEW PROFILE; naming a disk opens the name box in a loadout window. The carousel's state and input are DiskCarousel.cs's own.
    public partial class ArenaApp
    {
        static readonly Rect DeskWhoBack = new Rect(W / 2f - 430f, 644f, 110f, 50f);
        static readonly Rect DeskWhoManage = new Rect(W / 2f - 310f, 644f, 200f, 50f), DeskWhoInsert = new Rect(W / 2f - 100f, 644f, 200f, 50f),
            DeskWhoNew = new Rect(W / 2f + 110f, 644f, 200f, 50f);

        const float DeskWhoFade = 0.3f;
        float deskWhoInAt = -10f;  // when an eject ended: the keys and windows fade back in over DeskWhoFade (DiskCarousel.cs)

        /// While a disk goes into the drive: the keys and windows fade out as it lifts, instead of vanishing on the pick (DeskScene.cs).
        void DrawDeskWhoLeaving()
        {
            if (!deskLoad || Event.current.type != EventType.Repaint)
                return;
            float a = 1f - Seg(deskT, 0f, DeskWhoFade);
            if (a <= 0f)
                return;
            bool noHit = Ui.NoHit;
            Ui.NoHit = true;
            try { WithAlpha(a, () => DrawDeskWho(false, false)); }
            finally { Ui.NoHit = noHit; }
        }

        void DrawDeskWho(bool live, bool editing)
        {
            var oldAccent = CrtStyle.Accent;
            CrtStyle.Accent = null;  // the menus' blue
            try { DrawDeskWhoNow(live, editing); }
            finally { CrtStyle.Accent = oldAccent; }
        }

        void DrawDeskWhoNow(bool live, bool editing)
        {
            if (deskHueOpen)
            {
                DrawDeskHuePicker();  // the phone's LED colour picker, modal (DeskPhone.cs)
                return;
            }
            var mid = WhoAt(CarMiddle);
            if (editing)
            {
                DrawWhoEditor(new Rect(W / 2f - 250f, 590f, 500f, 118f));
                return;
            }
            if (!DeskCarouselOut)
            {
                // the carousel is put away in the rack (DeskRack.cs): a quiet line saying how to get it out
                float pulse = fxReduced || !fxOn ? 1f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 2.2f);
                Ui.Label(new Rect(0f, 664f, W, 20f), "CLICK THE DISK RACK  ·  OR PRESS ENTER", 12, BarCyan.WithAlpha(0.8f * pulse), TextAnchor.MiddleCenter, true);
                return;
            }
            DrawCarCount(598f);
            if (whoError.Length > 0)
                Ui.Label(new Rect(W / 2f - 250f, 572f, 500f, 18f), whoError, 13, Ui.Warn, TextAnchor.MiddleCenter);
            DrawDeskFloatArrows(live);  // glowing chevrons floating beside the middle disk (DeskRack.cs)
            GUI.enabled = live;
            if (DkKey(DeskWhoBack, "‹ BACK", Ui.Neutral, false, 14))
                CloseDeskRack();
            GUI.enabled = live || whoManage;
            if (DkKey(DeskWhoManage, whoManage ? "DONE" : "MANAGE PROFILES", Ui.Neutral, whoManage, 14))
            {
                MenuSound(Sfx.MenuKey);
                whoManage = !whoManage;
                whoArmed = null;
                whoError = "";
            }
            GUI.enabled = live && !whoManage && mid != null;
            if (DkKey(DeskWhoInsert, "INSERT DISK", CrtStyle.Gold, false, 15) && mid != null)
                ChooseProfile(mid.Id);
            GUI.enabled = live && !WhoFull;
            if (DkKey(DeskWhoNew, "+  NEW PROFILE", Ui.Neutral, false, 14))
            {
                MenuSound(Sfx.MenuKey);
                StartNewProfile();
            }
            GUI.enabled = true;
        }
    }
}
