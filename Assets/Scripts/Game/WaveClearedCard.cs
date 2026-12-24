using UnityEngine;

namespace Arena
{
    /// The break's first screen (owner, Dec 2; mockup: the "Wave Cleared Flow" artifact): a big WAVE n CLEARED banner (a gold line
    /// sweeps out, a flash, the letters drop in one by one), which then shrinks into the header of a small card under the player:
    /// Wave report (opens the full report, WaveClearedUi.cs), Build (the build map), Ready, the Auto-ready switch, the status, one
    /// dot per player (filled once they're ready) and a countdown line. Its minimize key sends it to a chip in the top-left corner
    /// (Build and Ready still there; a click on it brings the card back). Reduced effects: no banner, the card at once.
    public partial class ArenaApp
    {
        // The card's size and place (UI Editor: "wc.card"; its top bracket in line with the minimap's bottom, owner Dec 2), and the chip's ("wc.chip").
        static UiBox WcCardBox => UiTune.Box("wc.card", new UiBox(W / 2f - 250f, 221f, 500f, 168f));
        static UiBox WcChipBox => UiTune.Box("wc.chip", new UiBox(16f, 16f, 330f, 84f));
        static float WcChipAlpha => TNum("wc.chip.alpha", 0.6f, 0f, 1f);  // the chip's panel: see-through
        static float WcChipKeyBack => TNum("wc.chip.keyback", 0.88f, 0f, 1f);  // its keys sit on near-solid backs

        // The banner's timeline, in seconds from the break's start: the letters, then the dock into the card, then the card's keys.
        const float WcLetters0 = 0.32f, WcLetterStep = 0.045f, WcLetterLen = 0.5f, WcSubAt = 1.3f, WcDockAt = 2.2f, WcDockLen = 0.55f, WcKeysAt = WcDockAt + WcDockLen;
        const int WcBannerSize = 60, WcCardTitleSize = 26;
        static float WcBannerY => H * 0.42f;

        float wcIntroAt = -1f;        // unscaled time this break's banner began
        int wcIntroWave = -1;         // the wave it played for (it plays once a break)
        bool wcMinWas;                // minimized last frame (the fly between the card and the chip)
        float wcFlyAt = -1f;          // when that fly began


        string WcTitle() => game.BossNow ? "BOSS CLEARED" : "WAVE " + game.ShownWave + " CLEARED";

        static float WcEase(float t) => 1f - (1f - t) * (1f - t);

        /// The Auto-ready switch (the card's and the report's): remembered between runs, the host told at once.
        void WcSetAuto(bool v)
        {
            AutoReadyPref = v;
            autoReadySent = v ? 1 : 0;
            game.SetMyAutoReady(v);
        }

        /// Where the new-enemy chips go under the card or the report, and how far faded in; false while the banner is still up.
        bool WcEnemyChipsAt(out float y, out float a)
        {
            float now = Time.unscaledTime;
            a = FxCalm ? 1f : Mathf.Clamp01((now - wcBorn - 0.2f) / 0.3f);
            if (wcReport)
            {
                y = WcY + WcH + 6f;
                return true;
            }
            var c = WcCardBox;
            y = c.Y + c.H + 6f;
            if (!FxCalm)
            {
                float since = now - wcIntroAt - (WcDockAt + WcDockLen);
                if (since < 0f)
                    return false;
                a *= Mathf.Clamp01(since / 0.3f);
            }
            return true;
        }

        /// The card, or the banner while it plays.
        void DrawWcCard(Player me, WaveSummary rep, bool calm, float now)
        {
            float it = calm ? 99f : now - wcIntroAt;
            var b = WcCardBox;
            var c = new Rect(b.X, b.Y, b.W, b.H);
            NotePart("wc.card", c, 0f, 0f, true);
            float drop = calm ? 1f : WcEase(Mathf.Clamp01((now - wcBorn) / 0.35f));  // (coming back from the build map, a shop or the chip)
            float dockT = Mathf.Clamp01((it - WcDockAt) / WcDockLen), dock = WcEase(dockT);
            // The arena darkens for the banner, then lightens to the card's layer as it docks.
            float dark = Mathf.Lerp(0.42f * Mathf.Clamp01(it / 0.25f), TNum("wc.card.dark", 0.2f, 0f, 1f), dock);
            RoundBackdrop(dark * (it < WcDockAt ? 1f : drop));
            if (it < WcDockAt)
            {
                DrawWcBanner(it, calm);
                return;
            }
            string title = WcTitle();
            var tc = new Vector2(c.center.x, c.y + 27f);
            if (dockT < 1f)
            {
                // The frame opens from the middle while the title shrinks into its header.
                var fr = new Rect(c.center.x - c.width * dock / 2f, c.center.y - c.height * dock / 2f, c.width * dock, c.height * dock);
                if (fr.width > 30f && fr.height > 12f)
                {
                    LobbyKit.Panel(fr, dock > 0.6f);
                    ModeGlass(fr);
                }
                var from = new Vector2(W / 2f, WcBannerY);
                var at = new Vector2(Mathf.Lerp(from.x, tc.x, dock), Mathf.Lerp(from.y, tc.y, dock));
                int size = Mathf.RoundToInt(Mathf.Lerp(WcBannerSize, WcCardTitleSize, dock));
                CrtUi.Text(new Rect(at.x - 500f, at.y - size, 1000f, size * 2f), title, size, CrtStyle.Gold, TextAnchor.MiddleCenter, true, calm);
                return;
            }
            DrawWcFly(false, calm);
            RoundPart(drop, new Vector2(0f, -16f * (1f - drop)), () =>
            {
                LobbyKit.Panel(c);
                ModeGlass(c);
                CrtUi.Text(new Rect(c.x + 50f, tc.y - 17f, c.width - 100f, 34f), title, WcCardTitleSize, CrtStyle.Gold, TextAnchor.MiddleCenter, true, calm);
                // The keys and the foot fade in one after another (once, after the dock).
                float k = it - WcKeysAt;
                DrawWcCardBody(me, rep, c, calm, i => calm ? 1f : Mathf.Clamp01((k - i * 0.08f) / 0.25f));
            });
        }

        /// The banner: a gold line sweeping out, a flash, then WAVE n CLEARED dropping in letter by letter, then the wave's numbers under it.
        void DrawWcBanner(float it, bool calm)
        {
            var gold = CrtStyle.Gold;
            float y = WcBannerY;
            if (it < 0.5f)  // the line: out from the middle over 0.3 s, then fading as it swells
            {
                float g = WcEase(Mathf.Clamp01(it / 0.3f)), fade = it < 0.3f ? 1f : 1f - (it - 0.3f) / 0.2f;
                float lw = 900f * g, lh = 3f + (it < 0.3f ? 0f : 40f * (it - 0.3f) / 0.2f);
                Ui.Fill(new Rect(W / 2f - lw / 2f, y - lh / 2f, lw, lh), gold.WithAlpha(fade * (it < 0.3f ? 1f : 0.35f)));
                if (it < 0.3f)
                    Ui.Fill(new Rect(W / 2f - lw / 2f, y - 6f, lw, 12f), gold.WithAlpha(0.18f));  // (its glow)
            }
            if (it >= 0.3f && it < 0.65f)  // the flash
                Ui.Fill(new Rect(0f, 0f, W, H), new Color(1f, 1f, 1f, 0.22f * (1f - (it - 0.3f) / 0.35f)));
            // The letters, each dropping from above and settling from a bigger size, with one flicker as it lands.
            string title = WcTitle();
            int size = WcBannerSize;
            float total = Ui.TextWidth(title, size, true), x0 = W / 2f - total / 2f;
            for (int i = 0; i < title.Length; i++)
            {
                if (title[i] == ' ')
                    continue;
                float lt = (it - WcLetters0 - i * WcLetterStep) / WcLetterLen;
                if (lt <= 0f)
                    continue;
                float e = WcEase(Mathf.Clamp01(lt / 0.7f));
                float a = Mathf.Clamp01(lt / 0.4f) * (lt > 0.78f && lt < 0.86f ? 0.45f : 1f);
                string ch = title[i].ToString();
                float cx = x0 + Ui.TextWidth(title.Substring(0, i), size, true) + Ui.TextWidth(ch, size, true) / 2f;
                int s = Mathf.RoundToInt(size * (1f + 0.6f * (1f - e)));
                float cy = y - size * 0.6f * (1f - e);
                CrtUi.Text(new Rect(cx - s, cy - s, s * 2f, s * 2f), ch, s, gold.WithAlpha(a), TextAnchor.MiddleCenter, true, calm);
            }
            // The wave's numbers under it, then everything fades a touch before the dock.
            float sa = Mathf.Clamp01((it - WcSubAt) / 0.3f);
            if (sa > 0f)
                LobbyKit.Spaced(new Rect(W / 2f - 300f, y + size * 0.62f + 6f, 600f, 18f), WcMeta(), 14, CrtStyle.Head.WithAlpha(sa), TextAnchor.MiddleCenter, 1.8f);
            DrawGradeStamp(new Vector2(W / 2f, y + size * 0.62f + 72f), MyGrade(), 44, it - WcSubAt - 0.15f, calm);  // after a boss (SkillLook.cs)
        }

        /// The wave's numbers in one line ("CLEAR TIME 0:42 · SCORE +120"), or the checkpoint after a boss.
        string WcMeta()
        {
            var rep = game.WaveReport;
            if (game.BossNow && game.LivesMax > 0)
                return "CHECKPOINT SAVED  ·  " + (game.LivesLeft == 1 ? "1 LIFE" : game.LivesLeft + " LIVES") + " LEFT";
            return rep == null ? "" : "CLEAR TIME " + FormatClear(rep.ClearTime) + "  ·  SCORE +" + rep.ScoreGain;
        }

        /// Inside the card: the minimize key, the wave's numbers, the three keys, the switch, the status, the dots and the countdown line.
        /// `fade(i)`: how far part i (0-2 the keys, 3 the foot) has faded in.
        void DrawWcCardBody(Player me, WaveSummary rep, Rect c, bool calm, System.Func<int, float> fade)
        {
            float now = Time.unscaledTime;
            // Minimize: to the chip in the top-left corner.
            var mr = new Rect(c.xMax - 46f, c.y + 12f, 32f, 26f);
            if (DkKey(mr, "", false, calm, size: 14, rawSize: true))
                wcMin = true;
            Ui.Fill(new Rect(mr.center.x - 7f, mr.center.y + 3f, 14f, 2f), CrtStyle.Ink);
            DrawGradeStamp(new Vector2(c.x + (MyGrade() == BossGrade.Flawless ? 62f : 38f), c.y + 28f), MyGrade(), MyGrade() == BossGrade.Flawless ? 14 : 22, 99f, calm);
            LobbyKit.Spaced(new Rect(c.x + 40f, c.y + 46f, c.width - 80f, 14f), WcMeta(), 11, CrtStyle.Head, TextAnchor.MiddleCenter, 1.56f);

            float kw = (c.width - 40f - 16f) / 3f, ky = c.y + 68f, kh = 50f;
            RoundPart(fade(0), new Vector2(0f, 8f * (1f - fade(0))), () =>
            {
                if (DkKey(new Rect(c.x + 20f, ky, kw, kh), TText("wc.text.report", "WAVE REPORT"), false, calm, size: 17, minSize: 12, rawSize: true, sub: "KILLS · AWARDS"))
                {
                    wcReport = true;
                    wcStep = 0;
                    wcBorn = now;  // (the report drops in)
                }
            });
            RoundPart(fade(1), new Vector2(0f, 8f * (1f - fade(1))), () =>
            {
                bool build = WcBuildAvail;
                int n = WcPieces(me);
                string sub = !build ? "NOT THIS BREAK" : n > 0 ? (n == 1 ? "1 PIECE IN HAND" : n + " PIECES IN HAND") : "THE BUILD MAP";
                if (DkKey(new Rect(c.x + 20f + kw + 8f, ky, kw, kh), TText("wc.text.build", "BUILD"), false, calm, size: 17, minSize: 12, rawSize: true, sub: sub,
                        locked: !build, accent: build && n > 0 && !wcSawBuild ? CrtStyle.Gold : (Color?)null))
                    WcOpenBuild();
            });
            RoundPart(fade(2), new Vector2(0f, 8f * (1f - fade(2))), () => DrawWcReadyKey(me, new Rect(c.x + 20f + (kw + 8f) * 2f, ky, kw, kh), calm, 17, true));
            RoundPart(fade(3), Vector2.zero, () =>
            {
                float fy = c.y + 128f;
                bool on = AutoReadyPref;
                bool v = DkSwitch(new Rect(c.x + 20f, fy, 126f, 22f), on, TText("wc.text.autoready", "Auto-ready"));
                if (v != on)
                    WcSetAuto(v);
                float frac;
                string st = WcStatus(me, out frac);
                float dotsX = DrawWcDots(c.xMax - 20f, fy + 11f);
                HudCrt(new Rect(c.x + 150f, fy, dotsX - 12f - (c.x + 150f), 22f), st, 15, frac > 0f ? CrtStyle.Ink : CrtStyle.Dim, TextAnchor.MiddleRight);
                DrawWcCountdown(new Rect(c.x + 20f, c.yMax - 10f, c.width - 40f, 3f), frac, calm);
            });
        }

        /// The Ready key (the card's and the chip's): before a boss it sends you to the gate; on Auto-ready it just says so.
        void DrawWcReadyKey(Player me, Rect r, bool calm, int size, bool withSub)
        {
            string key = Keybinds.KeyName(Keybinds.Get(KeyAction.ReadyUp)).ToUpperInvariant();
            if (game.GateUp)
            {
                if (DkKey(r, "TO THE GATE", false, calm, size: size, minSize: 11, rawSize: true, accent: CrtStyle.Gold, sub: withSub ? "[" + key + "]" : null))
                {
                    wcMin = true;  // (out of the way: walk to the boss gate)
                    PressReady(me);
                }
            }
            else if (me.AutoReady)
                DkKey(r, "READY", true, calm, size: size, minSize: 11, rawSize: true, isStatic: true, accent: CrtStyle.Good, sub: withSub ? "AUTO" : null);
            else if (DkKey(r, me.Ready || withSub ? "READY" : "READY  [" + key + "]", me.Ready, calm, size: size, minSize: 11, rawSize: true,
                         accent: me.Ready ? CrtStyle.Good : CrtStyle.Gold, sub: withSub ? (me.Ready ? "CLICK TO CANCEL" : "[" + key + "]") : null))
                PressReady(me);
        }

        /// One dot per player, right-aligned at `right` (filled once they're ready, a ring until then); returns the row's left edge.
        float DrawWcDots(float right, float cy)
        {
            var ids = new System.Collections.Generic.List<int>(game.Players.Keys);
            ids.Sort();
            float x = right - ids.Count * 18f + 6f;
            float left = x;
            foreach (int id in ids)
            {
                var p = game.Players[id];
                bool ready = game.GateUp ? false : p.Ready || p.AutoReady;
                Ui.Dot(new Rect(x, cy - 6f, 12f, 12f), p.Def.Color.ToColor(), !ready);
                x += 18f;
            }
            return left;
        }

        /// The countdown line: lit segments while a clock runs, a slow light moving along it while nobody has started one.
        void DrawWcCountdown(Rect bar, float frac, bool calm)
        {
            var ink = CrtStyle.Ink;
            Ui.Fill(bar, new Color(1f, 1f, 1f, 0.08f));
            float fw = bar.width * Mathf.Clamp01(frac);
            for (float sx = 0f; sx < fw; sx += 8f)
                Ui.Fill(new Rect(bar.x + sx, bar.y, Mathf.Min(6f, fw - sx), bar.height), game.GateUp ? CrtStyle.Gold : ink);
            if (frac <= 0f && !calm)
            {
                float sweep = MathX.Fmod(Time.unscaledTime * 0.35f, 1f), sw = Mathf.Min(70f, bar.width * 0.25f);
                Ui.Fill(new Rect(bar.x + sweep * (bar.width - sw), bar.y, sw, bar.height), ink.WithAlpha(0.35f));
            }
        }

        /// The short status (the card's and the chip's): "2 / 3 READY", "WAVE 5 IN 12", "SAM BUILDING · WAVE 5 IN 12", "1 / 3 IN THE GATE";
        /// `frac` how much of the running clock is left (0: no clock).
        string WcStatus(Player me, out float frac)
        {
            frac = 0f;
            if (game.GateUp)
            {
                int alive, inside;
                game.GateCount(out alive, out inside);
                frac = game.GateFill;
                return inside + " / " + alive + " IN THE GATE";
            }
            bool all = game.AllReady(), allAuto = game.AllAutoReady();
            if (me.AutoReady || allAuto || all || game.CoopClockOn)
            {
                if (!all && game.CoopClockOn)
                    frac = game.StateTimer / Game.CoopBreakLimit;
                else if (allAuto)
                    frac = game.StateTimer / Game.AutoReadyCountdown;
                else if (all)
                    frac = game.StateTimer / Game.ReadyCountdown;
                return (game.AnyoneBuilding() ? WcBuilders() + " BUILDING · " : "") + WcNextName() + " IN " + Mathf.CeilToInt(game.StateTimer);
            }
            int ready = 0, n = 0;
            foreach (var p in game.Players.Values)
            {
                n++;
                if (p.Ready || p.AutoReady)
                    ready++;
            }
            return ready + " / " + n + " READY";
        }

        /// Notes the moment the card is minimized or brought back (the fly between the two), and drops the card in on the way back.
        void WcNoteFly(float now)
        {
            if (wcMin == wcMinWas)
                return;
            wcMinWas = wcMin;
            wcFlyAt = now;
            if (!wcMin)
                wcBorn = now;
        }

        /// A frame flying between the card and the chip (0.3 s; none with Reduced effects): `toChip` for minimizing.
        void DrawWcFly(bool toChip, bool calm)
        {
            float t = (Time.unscaledTime - wcFlyAt) / 0.3f;
            if (calm || t >= 1f || wcFlyAt < 0f)
                return;
            var cb = WcCardBox;
            var hb = WcChipBox;
            Rect a = new Rect(cb.X, cb.Y, cb.W, cb.H), b = new Rect(hb.X, hb.Y, hb.W, hb.H);
            if (!toChip)
            {
                var s = a;
                a = b;
                b = s;
            }
            float e = WcEase(Mathf.Clamp01(t));
            var r = new Rect(Mathf.Lerp(a.x, b.x, e), Mathf.Lerp(a.y, b.y, e), Mathf.Lerp(a.width, b.width, e), Mathf.Lerp(a.height, b.height, e));
            CrtKit.Frame(r, 2f, CrtStyle.Ink.WithAlpha(0.8f * (1f - e * 0.5f)));
            LobbyKit.Corners(r, 14f, 2f);
        }

        /// The minimized card: a chip in the top-left corner with the title, the dots and an OPEN key, then Build and Ready, and the
        /// status under it. A click on the title (or OPEN) brings the card back.
        void DrawWcChip(Player me, bool calm)
        {
            float now = Time.unscaledTime;
            DrawWcFly(true, calm);
            var hb = WcChipBox;
            var r = new Rect(hb.X, hb.Y, hb.W, hb.H);
            NotePart("wc.chip", r, 0f, 0f, true);
            wcChipHit = new Rect(r.x, r.y, r.width, r.height + 20f);
            float a = calm ? 1f : Mathf.Clamp01((now - wcFlyAt - 0.18f) / 0.2f);
            RoundPart(a, Vector2.zero, () =>
            {
                float washWas = LobbyKit.WashAlpha;
                LobbyKit.WashAlpha = WcChipAlpha;  // see-through, as the menu's panels over its scene
                LobbyKit.Panel(r, false);
                LobbyKit.WashAlpha = washWas;
                // Top row: the title (a click brings the card back), the dots, OPEN.
                var head = new Rect(r.x, r.y, r.width - 70f, 32f);
                float dotsX = DrawWcDots(r.xMax - 74f, r.y + 18f);
                CrtUi.Text(new Rect(r.x + 12f, r.y + 6f, dotsX - 8f - (r.x + 12f), 24f), WcTitle(), 15, CrtStyle.Gold, TextAnchor.MiddleLeft, true, calm);
                Ui.NoteHover(head);
                if (Ui.HitArea(head) || DkKey(new Rect(r.xMax - 62f, r.y + 7f, 52f, 22f), "OPEN", false, calm, size: 12, rawSize: true))
                    wcMin = false;
                // Build and Ready, on solid backs (they don't wash out over the arena).
                float kw = (r.width - 24f - 6f) / 2f, ky = r.y + 36f, kh = 36f;
                var back = CrtStyle.Bg.WithAlpha(WcChipKeyBack);
                var br = new Rect(r.x + 12f, ky, kw, kh);
                var rr = new Rect(br.xMax + 6f, ky, kw, kh);
                Ui.Fill(br, back);
                Ui.Fill(rr, back);
                bool build = WcBuildAvail;
                int n = WcPieces(me);
                if (DkKey(br, build && n > 0 ? "BUILD · " + n : "BUILD", false, calm, size: 15, rawSize: true, locked: !build,
                        accent: build && n > 0 && !wcSawBuild ? CrtStyle.Gold : (Color?)null))
                    WcOpenBuild();
                DrawWcReadyKey(me, rr, calm, 15, false);
                float frac;
                string st = WcStatus(me, out frac);
                DrawWcCountdown(new Rect(r.x + 12f, r.yMax - 7f, r.width - 24f, 2f), frac, calm);
                HudCrt(new Rect(r.x + 4f, r.yMax + 3f, r.width, 16f), st, 14, frac > 0f ? CrtStyle.Ink : CrtStyle.Dim, TextAnchor.MiddleLeft);
            });
        }
    }
}
