using UnityEngine;

namespace Arena
{
    /// Who's playing? over the 3D desk (DeskScene.cs; mockup https://claude.ai/artifact/63FpHZF3GixKARvqLkajLe), in the lobby
    /// loadout's style (DevKit.cs: its boxes, keys and headings) instead of the flat machine's keycaps: DISK IN HAND (the middle
    /// disk's name, title, rank, wins and runs) at the top left, the drive's readout at the top right, and under the carousel the
    /// arrows round PROFILE n OF m and MANAGE PROFILES / INSERT DISK / NEW PROFILE; naming a disk opens the name box in a loadout
    /// window. The carousel's state and input are DiskCarousel.cs's own.
    public partial class ArenaApp
    {
        static readonly Rect DeskWhoCard = new Rect(32f, 52f, 264f, 182f), DeskWhoDrive = new Rect(W - 296f, 52f, 264f, 44f);
        static readonly Rect DeskWhoLeft = new Rect(W / 2f - 196f, 592f, 44f, 38f), DeskWhoRight = new Rect(W / 2f + 152f, 592f, 44f, 38f);
        static readonly Rect DeskWhoManage = new Rect(W / 2f - 310f, 644f, 200f, 50f), DeskWhoInsert = new Rect(W / 2f - 100f, 644f, 200f, 50f),
            DeskWhoNew = new Rect(W / 2f + 110f, 644f, 200f, 50f);

        /// A small heading with a line running on from it, as the loadout's ROLE, CLASS...
        void DeskWhoHeading(float x, float y, float w, string text)
        {
            DkTitle(new Rect(x, y, w, 16f), text, 11);
            float tw = Ui.TextWidth(text, 11, true) + 10f;
            Ui.Fill(new Rect(x + tw, y + 8f, w - tw, 1f), CrtStyle.Ink.WithAlpha(0.3f));
        }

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
            var mid = WhoAt(CarMiddle);
            DrawDeskWhoCard(mid);
            DrawDeskWhoDrive();
            if (editing)
            {
                DrawWhoEditor(new Rect(W / 2f - 250f, 590f, 500f, 118f));
                return;
            }
            DrawCarCount(598f);
            if (whoError.Length > 0)
                Ui.Label(new Rect(W / 2f - 250f, 572f, 500f, 18f), whoError, 13, Ui.Warn, TextAnchor.MiddleCenter);
            GUI.enabled = live && CarCount > 1;
            if (DkKey(DeskWhoLeft, "‹", Ui.Neutral, false, 20))
                CarStep(-1);
            if (DkKey(DeskWhoRight, "›", Ui.Neutral, false, 20))
                CarStep(1);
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

        /// DISK IN HAND: the middle disk's label, its name in the disks' marker hand, and three numbers.
        void DrawDeskWhoCard(ProfileInfo p)
        {
            var r = DeskWhoCard;
            DkPanel(r);
            DeskWhoHeading(r.x + 16f, r.y + 12f, r.width - 32f, "DISK IN HAND");
            bool blank = p == null;
            string name = blank ? (whoName.Length > 0 ? whoName : "Blank disk") : p.Name;
            Ui.HandFont = true;
            int size = 26;
            while (size > 14 && Ui.TextWidth(name, size) > r.width - 32f)
                size--;
            Ui.Label(new Rect(r.x + 16f, r.y + 32f, r.width - 32f, 36f), name, size, new Color(0.9f, 0.94f, 1f), TextAnchor.MiddleLeft);
            Ui.HandFont = false;
            string sub = blank ? "NAME IT TO START" : Rank.Title(p.Rank).ToUpperInvariant() + "  ·  RANK " + p.Rank;
            Ui.Label(new Rect(r.x + 16f, r.y + 70f, r.width - 32f, 16f), sub, 12, CrtStyle.PaleText, TextAnchor.MiddleLeft, true);
            string[] lab = { "WINS", "RUNS", "SLOT" };
            string[] val = blank ? new[] { "–", "–", "NEW" } : new[] { p.Wins.ToString(), p.Runs.ToString(), (CarMiddle + 1).ToString() };
            float tw = (r.width - 32f - 12f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var c = new Rect(r.x + 16f + i * (tw + 6f), r.y + 94f, tw, 46f);
                DkSub(c);
                Ui.Label(new Rect(c.x + 8f, c.y + 3f, c.width - 10f, 24f), val[i], 18, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(c.x + 8f, c.y + 26f, c.width - 10f, 14f), lab[i], 9, CrtStyle.Ink, TextAnchor.MiddleLeft, true);
            }
            string hint = whoManage ? "RENAME OR DELETE UNDER THE DISK" : blank ? "TYPE A NAME BELOW" : "ENTER OR CLICK THE DISK TO INSERT";
            Ui.Label(new Rect(r.x + 16f, r.yMax - 30f, r.width - 32f, 16f), hint, 10, CrtStyle.Ink.WithAlpha(0.7f), TextAnchor.MiddleLeft, true);
        }

        /// The drive's readout in a small box: an amber lamp and which disk would go in.
        void DrawDeskWhoDrive()
        {
            var r = DeskWhoDrive;
            DkPanel(r);
            var d = WhoDrive();
            var lamp = new Rect(r.x + 16f, r.center.y - 4f, 8f, 8f);
            if (Event.current.type == EventType.Repaint)
            {
                Ui.Glow(lamp, DriveAmber, 0.4f);
                Ui.Fill(lamp, DriveAmber);
            }
            Ui.Label(new Rect(r.x + 32f, r.y, r.width - 44f, r.height), d.text, 12, CrtStyle.PaleText, TextAnchor.MiddleLeft, true);
        }
    }
}
