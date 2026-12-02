using System;
using UnityEngine;

namespace Arena
{
    /// The F1 dock's window (DevDock.cs draws what's in it): moved by its title bar, sized from its bottom right corner, folded to
    /// the title bar with its "-" key (or a double click on the title), and with AUTO HIDE on it fades away unless the mouse is over
    /// it (or one of its sheets). Its height follows what's in it, up to the height you gave it (then the wheel scrolls it).
    /// Where it is and how it's set are kept in PlayerPrefs (dev_win, dev_win_fold, dev_win_hide).
    public partial class ArenaApp
    {
        Rect devWin;              // the window as you sized it (UI px); drawn no taller than what's in it
        bool devWinLoaded;
        bool devWinFolded;        // only the title bar
        bool devWinAutoHide;      // fades away unless the mouse is over it
        float devWinFade = 1f;    // 0 hidden .. 1 shown
        float devWinIdle;         // seconds since the mouse left it
        float devWinScroll;       // the body scrolled down by this much
        float devWinContentH = 200f;  // the body's height as last drawn
        int devWinGrab;           // 0 none, 1 moving it, 2 sizing it
        Vector2 devWinGrabAt;
        Rect devWinGrabFrom;

        const float DevWinHead = 34f, DevWinMinW = 300f, DevWinMinH = 120f;
        static readonly Rect DevWinDefault = new Rect(16f, 24f, 440f, 680f);  // (tall: the Console has every tool in one column)

        void LoadDevWin()
        {
            if (devWinLoaded)
                return;
            devWinLoaded = true;
            devWin = DevWinDefault;
            var parts = PlayerPrefs.GetString("dev_win", "").Split(',');
            float[] v = new float[4];
            if (parts.Length == 4)
            {
                bool ok = true;
                for (int i = 0; i < 4; i++)
                    ok &= float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v[i]);
                if (ok)
                    devWin = new Rect(v[0], v[1], v[2], v[3]);
            }
            devWinFolded = PlayerPrefs.GetInt("dev_win_fold", 0) == 1;
            devWinAutoHide = PlayerPrefs.GetInt("dev_win_hide", 0) == 1;
            ClampDevWin();
        }

        void SaveDevWin()
        {
            var c = System.Globalization.CultureInfo.InvariantCulture;
            PlayerPrefs.SetString("dev_win", devWin.x.ToString("0", c) + "," + devWin.y.ToString("0", c) + "," + devWin.width.ToString("0", c) + "," + devWin.height.ToString("0", c));
            PlayerPrefs.SetInt("dev_win_fold", devWinFolded ? 1 : 0);
            PlayerPrefs.SetInt("dev_win_hide", devWinAutoHide ? 1 : 0);
        }

        /// On the screen, never smaller than the least size.
        void ClampDevWin()
        {
            devWin.width = Mathf.Clamp(devWin.width, DevWinMinW, W - 16f);
            devWin.height = Mathf.Clamp(devWin.height, DevWinMinH, H - 16f);
            devWin.x = Mathf.Clamp(devWin.x, 0f, W - devWin.width);
            devWin.y = Mathf.Clamp(devWin.y, 0f, H - DevWinHead);
        }

        /// The window as drawn: folded to its title bar, or as tall as what's in it up to the height you gave it.
        Rect DevWinShown()
        {
            if (devWinFolded)
                return new Rect(devWin.x, devWin.y, devWin.width, DevWinHead);
            float h = Mathf.Min(devWin.height, DevWinHead + devWinContentH + 1f);  // (+1: the bottom rim)
            return new Rect(devWin.x, devWin.y, devWin.width, Mathf.Min(h, H - devWin.y));
        }

        /// Moving and sizing: a press on the title bar (left of its keys) moves it, one on the corner grip sizes it. Before the
        /// keys are drawn, so the press is the window's alone.
        void DevWinGrab(Rect shown, Rect titleGrab)
        {
            var e = Event.current;
            var grip = new Rect(shown.xMax - 18f, shown.yMax - 18f, 18f, 18f);
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0)
                        break;
                    if (!devWinFolded && grip.Contains(e.mousePosition))
                        devWinGrab = 2;
                    else if (titleGrab.Contains(e.mousePosition))
                    {
                        if (e.clickCount == 2)
                        {
                            devWinFolded = !devWinFolded;
                            SaveDevWin();
                            e.Use();
                            break;
                        }
                        devWinGrab = 1;
                    }
                    else
                        break;
                    devWinGrabAt = e.mousePosition;
                    devWinGrabFrom = devWinGrab == 2 ? shown : devWin;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (devWinGrab == 0)
                        break;
                    var d = e.mousePosition - devWinGrabAt;
                    if (devWinGrab == 1)
                    {
                        devWin.x = devWinGrabFrom.x + d.x;
                        devWin.y = devWinGrabFrom.y + d.y;
                    }
                    else
                    {
                        devWin.width = devWinGrabFrom.width + d.x;
                        devWin.height = devWinGrabFrom.height + d.y;
                    }
                    ClampDevWin();
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (devWinGrab == 0)
                        break;
                    devWinGrab = 0;
                    SaveDevWin();
                    e.Use();
                    break;
            }
        }

        /// AUTO HIDE: shown while the mouse is over the window or its sheets (as last drawn: dockHit), while it's being moved or sized
        /// or a field in it has the keyboard; otherwise it fades away after a moment. Ticks once a frame (on Repaint).
        void TickDevWinFade()
        {
            var e = Event.current;
            if (e.type != EventType.Repaint)
                return;
            bool wanted = !devWinAutoHide || devWinGrab != 0 || GUIUtility.keyboardControl != 0 || dockPress;
            if (!wanted)
                foreach (var r in dockHit)
                    if (new Rect(r.x - 6f, r.y - 6f, r.width + 12f, r.height + 12f).Contains(e.mousePosition))
                    {
                        wanted = true;
                        break;
                    }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (wanted)
            {
                devWinIdle = 0f;
                devWinFade = Mathf.Min(1f, devWinFade + dt / 0.12f);
            }
            else
            {
                devWinIdle += dt;
                if (devWinIdle > 0.5f)
                    devWinFade = Mathf.Max(0f, devWinFade - dt / 0.45f);
            }
        }

        /// Where a sheet goes beside the window: on the side with more room, next to the one already there (`taken`), kept on screen.
        Rect BesideDevWin(Rect shown, float pw, float ph, Rect taken)
        {
            float roomR = W - 8f - (shown.xMax + 8f), roomL = shown.x - 16f;
            bool right = roomR >= pw || roomR >= roomL;
            float x = right ? shown.xMax + 8f : shown.x - 8f - pw;
            if (taken.width > 0f)
            {
                float nx = right ? taken.xMax + 8f : taken.x - 8f - pw;
                float ox = right ? shown.x - 8f - pw : shown.xMax + 8f;  // the other side
                x = nx >= 8f && nx + pw <= W - 8f ? nx : ox;
            }
            x = Mathf.Clamp(x, 8f, W - 8f - pw);
            float y = Mathf.Clamp(shown.y, 8f, Mathf.Max(8f, H - 8f - ph));
            return new Rect(x, y, pw, Mathf.Min(ph, H - 16f));
        }

        /// The window's frame and title bar: the grip dots, DEV, the wave, then AUTO HIDE, fold and close on the right.
        /// Returns false once X closed it.
        bool DrawDevWinFrame(Rect shown, bool inMatch)
        {
            var ink = CrtStyle.Ink;
            Ui.Fill(new Rect(shown.x + 4f, shown.y + 6f, shown.width, shown.height), new Color(0f, 0f, 0.02f, 0.35f));  // a soft drop shadow
            Ui.Fill(shown, CrtStyle.Bg.WithAlpha(0.96f));
            CrtKit.Frame(shown, 1f, ink.WithAlpha(devWinGrab != 0 ? 0.9f : 0.6f));
            var head = new Rect(shown.x, shown.y, shown.width, DevWinHead);
            Ui.Fill(new Rect(head.x + 1f, head.y + 1f, head.width - 2f, head.height - 1f), ink.WithAlpha(0.06f));
            if (!devWinFolded)
                Ui.Fill(new Rect(head.x, head.yMax - 1f, head.width, 1f), ink.WithAlpha(0.35f));
            for (int i = 0; i < 3; i++)  // the grip dots: drag here
                for (int j = 0; j < 2; j++)
                    Ui.Fill(new Rect(head.x + 10f + j * 5f, head.y + 11f + i * 5f, 2f, 2f), ink.WithAlpha(0.6f));
            DkTitle(new Rect(head.x + 24f, head.y, 48f, head.height), "DEV", 18);
            string wave = inMatch ? (session.IsHost ? "HOST" : "GUEST") : "NO MATCH";  // (the wave is in the status strip)
            Ui.Label(new Rect(head.x + 74f, head.y, 120f, head.height), wave, 11, CrtStyle.Desc, TextAnchor.MiddleLeft, true);

            float ky = head.y + 6f, kh = 22f;
            float rx = head.xMax - 6f - 26f;
            if (DkKey(new Rect(rx, ky, 26f, kh), "X", CrtStyle.Danger, false, 12))
            {
                devMenuOpen = false;
                return false;
            }
            rx -= 30f;
            if (DkKey(new Rect(rx, ky, 26f, kh), devWinFolded ? "+" : "-", CrtStyle.Head, false, 14))
            {
                devWinFolded = !devWinFolded;
                SaveDevWin();
            }
            rx -= 90f;
            if (DkKey(new Rect(rx, ky, 86f, kh), "AUTO HIDE", CrtStyle.Gold, devWinAutoHide, 10))
            {
                devWinAutoHide = !devWinAutoHide;
                SaveDevWin();
            }
            return true;
        }

        /// The corner grip (three short diagonals) and, when the body scrolls, its bar.
        void DrawDevWinGrip(Rect shown, Rect body)
        {
            var ink = CrtStyle.Ink.WithAlpha(devWinGrab == 2 ? 1f : 0.55f);
            for (int i = 0; i < 3; i++)
                for (int j = 0; i + j < 3; j++)
                    Ui.Fill(new Rect(shown.xMax - 6f - i * 4f, shown.yMax - 6f - j * 4f, 2f, 2f), ink);
            float max = devWinContentH - body.height;
            if (max <= 0.5f)
                return;
            var track = new Rect(body.xMax - 5f, body.y + 4f, 3f, body.height - 24f);
            Ui.Fill(track, CrtStyle.Ink.WithAlpha(0.12f));
            float th = Mathf.Max(18f, track.height * body.height / devWinContentH);
            Ui.Fill(new Rect(track.x, track.y + (track.height - th) * Mathf.Clamp01(devWinScroll / max), 3f, th), CrtStyle.Head.WithAlpha(0.8f));
        }
    }
}
