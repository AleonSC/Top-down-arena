using UnityEngine;

namespace Arena
{
    /// Opening your profile from the main menu with effects on: the "disk read" (Docs/Mockups/profile-open.html, B), 1.8 s:
    ///   0.0 s   YOUR PROFILE is pressed: the whole menu squashes to a white-hot line about the middle, whitening as it closes
    ///   0.28 s  the disk is read on the line (half speed, so it reads): READING PROFILE.DAT, a row of bytes ticking over, a
    ///           20-segment bar filling with its percent
    ///   1.32 s  the profile opens out of the line with a slight overshoot (OpenProfile here), white at first, the flash fading
    ///   1.56 s  the profile takes clicks; the scanlines fade by 1.8 s
    /// The squash is one transform for everything, as LobbyCrtLeave.cs: GUI.matrix for IMGUI, crtSquashOn in CanvasPx for GL.
    /// The menu and the opening profile are drawn only (Repaint, Ui.NoHit). Reduced effects or Visual effects off: the profile
    /// opens at once. Preview: `PROFBOOT=<s> shot.sh x menu` (0.15, 0.3, 0.8, 1.4, 1.5).
    public partial class ArenaApp
    {
        const float PbOffEnd = 0.28f, PbReadLen = 1.04f, PbLineEnd = PbOffEnd + PbReadLen, PbOnEnd = PbLineEnd + 0.24f, PbLen = PbOnEnd + 0.24f;
        const int PbSegs = 20;
        float profBootT = -1f;  // seconds into the disk read; below 0 when not opening

        bool ProfileBooting => profBootT >= 0f;

        /// The main menu's ways into the profile (YOUR PROFILE, the player card, the nudge).
        void OpenProfileFromMenu()
        {
            if (ProfileBooting)
                return;
            if (FxCalm)
            {
                OpenProfile();
                return;
            }
            profBootT = 0f;
            PlayProfBootCues(-1f, 0f);
        }

        /// Update: run the read's clock (a hitch pauses it), and open the profile as the line opens.
        void TickProfileBoot(float dt)
        {
            if (profBootT < 0f)
                return;
            if (session.Screen != AppScreen.Menu)
            {
                profBootT = -1f;  // gone some other way
                return;
            }
            float was = profBootT;
            profBootT += Mathf.Min(dt, EnterMaxStep);
            PlayProfBootCues(was, profBootT);
            if (was < PbLineEnd && profBootT >= PbLineEnd)
                ProfBootOpen();
            if (profBootT >= PbLen)
                profBootT = -1f;
        }

        /// The profile opens, already settled (its own fade-in would fight the tube's).
        void ProfBootOpen()
        {
            OpenProfile();
            DrawerIn("profile", true);
            winOpenAt -= 1f;
        }

        /// The read's sounds for a..b seconds in (New run's CRT set): a beep as the line forms, a key every other segment as the
        /// bar fills, the sweep as it opens and the ready chime once it has.
        void PlayProfBootCues(float a, float b)
        {
            if (sounds == null)  // the preview tool has no sound bank
                return;
            float now = Time.unscaledTime;
            if (a < PbOffEnd && b >= PbOffEnd)
                sounds.Play(Sfx.CrtLine, 0.5f, now);
            int sa = Mathf.FloorToInt(ProfBootRead(a) * PbSegs), sb = Mathf.FloorToInt(ProfBootRead(b) * PbSegs);
            if (sb > sa && sb % 2 == 0 && sb < PbSegs)
                sounds.Play(Sfx.CrtType, 0.4f, now);
            if (a < PbLineEnd && b >= PbLineEnd)
                sounds.Play(Sfx.CrtSweep, 0.5f, now);
            if (a < PbOnEnd && b >= PbOnEnd)
                sounds.Play(Sfx.CrtReady, 0.5f, now);
        }

        /// How much of the disk is read, 0..1: eased so it starts briskly, slows in the middle and finishes in a rush.
        static float ProfBootRead(float k)
        {
            float x = PbSeg(k, PbOffEnd + 0.1f, PbLineEnd - 0.08f);
            return Mathf.Clamp01(x + 0.12f * Mathf.Sin(x * Mathf.PI * 2f));
        }

        static float PbSeg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));

        /// In place of the main menu (or the profile) while the disk is read (the Menu screen's draw, ArenaApp.cs).
        void DrawProfileBoot()
        {
            float k = profBootT, t = Time.unscaledTime;
            var full = new Rect(0f, 0f, W, H);
            if (k >= PbOnEnd)  // open: the profile as usual, the scanlines fading off it
            {
                DrawerIn("profile", true);
                DrawProfile();
                if (Event.current.type == EventType.Repaint)
                    CrtScanlines(full, 0.35f * (1f - PbSeg(k, PbOnEnd, PbLen)));
                return;
            }
            if (Event.current.type != EventType.Repaint)
                return;  // drawn only: nothing takes a click

            bool profile = k >= PbLineEnd;
            float sx, sy;
            if (k < PbOffEnd)
            {
                float c = Mathf.SmoothStep(0f, 1f, PbSeg(k, 0f, PbOffEnd));
                sx = 1f + 0.04f * c;
                sy = Mathf.Max(0.006f, 1f - c * c);
            }
            else if (profile)
            {
                float o = PbSeg(k, PbLineEnd, PbOnEnd);
                sx = 1.03f - 0.03f * EaseOut(o);
                sy = Mathf.Max(0.006f, EaseBackOut(o));
            }
            else
            {
                Ui.Fill(new Rect(-W, -H, 3f * W, 3f * H), Color.black);
                DrawProfBootRead(k, t);
                CrtScanlines(full, 0.35f);
                return;
            }

            // Black round the band (the background pass drew the whole screen).
            float bandH = H * Mathf.Min(1f, sy), bandY = (H - bandH) / 2f;
            Ui.Fill(new Rect(-W, -H, 3f * W, H + bandY), Color.black);
            Ui.Fill(new Rect(-W, bandY + bandH, 3f * W, H + bandY), Color.black);
            var old = GUI.matrix;
            float sc = old.m00, tx = old.m03, ty = old.m13;
            GUI.matrix = Matrix4x4.TRS(new Vector3(tx + sc * W / 2f * (1f - sx), ty + sc * H / 2f * (1f - sy), 0f), Quaternion.identity, new Vector3(sc * sx, sc * sy, 1f));
            crtSquashOn = true;
            crtSqX = sx;
            crtSqY = sy;
            bool noHit = Ui.NoHit;
            Ui.NoHit = true;  // no hover lights under the pointer
            if (profile)
            {
                DrawerIn("profile", true);
                DrawProfile();
            }
            else
                DrawMenu();
            Ui.NoHit = noHit;
            // The tube's white: building as it closes, fading as it opens.
            float flash = profile ? 0.6f * (1f - PbSeg(k, PbLineEnd, PbOnEnd)) : 0.9f * Mathf.Pow(PbSeg(k, 0.04f, PbOffEnd), 2f);
            if (flash > 0f)
                Ui.Fill(full, CrtStyle.PaleText.WithAlpha(flash));
            crtSquashOn = false;
            GUI.matrix = old;
            CrtScanlines(full, 0.35f * Mathf.SmoothStep(0f, 1f, PbSeg(k, 0f, 0.12f)));
        }

        /// The read on the line: the line itself (narrowing to half the width, blooming and flickering), READING PROFILE.DAT
        /// above it, the bytes going by under it, then the segment bar and its percent.
        void DrawProfBootRead(float k, float t)
        {
            float cx = W / 2f, cy = H / 2f;
            float lw = W * 1.04f * (1f - 0.5f * EaseOut(PbSeg(k, PbOffEnd, PbOffEnd + 0.2f)));
            float flick = 0.85f + 0.15f * Mathf.Sin(t * 90f);
            Ui.RadialGlow(new Rect(cx - 260f, cy - 150f, 520f, 300f), CrtStyle.LeaveGlow.WithAlpha(0.22f));
            Ui.Fill(new Rect(cx - lw / 2f, cy - 4f, lw, 8f), CrtStyle.LeaveLine.WithAlpha(0.3f * flick));
            Ui.Fill(new Rect(cx - lw / 2f, cy - 1.5f, lw, 3f), Color.white.WithAlpha(flick));

            float a = PbSeg(k, PbOffEnd + 0.06f, PbOffEnd + 0.18f);
            if (a <= 0f)
                return;
            var ink = CrtStyle.Ink;
            LobbyKit.Spaced(new Rect(cx - 300f, cy - 58f, 600f, 24f), "READING  PROFILE.DAT", 15, ink.WithAlpha(a), TextAnchor.MiddleCenter, 3.5f);

            // The bytes: sixteen, a new row every 1/30 s while it reads, frozen once it's done.
            float read = ProfBootRead(k);
            uint s = (uint)(read < 1f ? Mathf.FloorToInt(t * 30f) : 7) * 2654435761u + 977u;
            var sb = new System.Text.StringBuilder(48);
            for (int i = 0; i < 16; i++)
            {
                s = s * 1664525u + 1013904223u;
                sb.Append("0123456789ABCDEF"[(int)(s >> 28)]).Append("0123456789ABCDEF"[(int)((s >> 24) & 15u)]).Append(' ');
            }
            Ui.Label(new Rect(cx - 300f, cy + 18f, 600f, 20f), sb.ToString().TrimEnd(), 12, ink.WithAlpha(0.6f * a), TextAnchor.MiddleCenter, true);

            // The bar: the segment being read white, the read ones gold.
            const float segW = 16f, gap = 4.5f;
            float bx = cx - (PbSegs * (segW + gap) - gap) / 2f, by = cy + 48f;
            int lit = Mathf.FloorToInt(read * PbSegs);
            for (int i = 0; i < PbSegs; i++)
            {
                var c = i < lit ? CrtStyle.Gold : i == lit && read < 1f ? Color.white : CrtStyle.Gold.WithAlpha(0.14f);
                Ui.Fill(new Rect(bx + i * (segW + gap), by, segW, 8f), c.WithAlpha(c.a * a));
            }
            Ui.Label(new Rect(cx - 100f, by + 14f, 200f, 18f), Mathf.RoundToInt(read * 100f) + "%", 11, CrtStyle.Gold.WithAlpha(a), TextAnchor.MiddleCenter, true);
        }
    }
}
