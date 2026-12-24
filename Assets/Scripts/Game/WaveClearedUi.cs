using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The full wave report between waves (opened from the card's Wave report key: WaveClearedCard.cs), in the lobby's CRT (look A, "One tube", of Docs/Mockups/crt-wave-cleared.html): one CRT
    /// tube where the old card was, with the title and the wave's two numbers, a row per player (kills, damage, damage taken, award
    /// tags and a ready mark), a Squad row, the next wave's enemy types and the road to the next boss, and along the bottom the Ready
    /// key (Next: readies you, on every tab), the Auto-ready switch, the status and the countdown. Colours come from CrtStyle.cs (they follow the CRT colour setting);
    /// the frame from RoundWindows.cs. Core side: Core/WaveReady.cs.
    public partial class ArenaApp
    {
        // The box's size and place (UI Editor: "wc.box"; the default sits high enough that the new-enemy chips under it clear the XP strip).
        static UiBox WcBox => UiTune.Box("wc.box", new UiBox(W / 2f - 470f, 70f, 940f, 454f));
        static float WcW => WcBox.W;
        static float WcH => WcBox.H;
        static float WcY => WcBox.Y;
        int wcStep;                   // the tab: 0 Results, 2 Next wave (Build isn't a tab of the box: it opens the build window); any order
        bool wcSawWindow;             // the build window was open last frame (closing it goes back to where it was opened from)
        bool wcSawBuild;              // the build window was opened this break (until then the Build tab pulses and Auto-ready waits)
        int autoReadySent = -1;       // the Auto-ready choice the host was last told (-1: not yet this run)
        float wcBorn = -1f;           // unscaled time the box appeared (for its drop-in)
        int wcWave = -1;
        bool wcMin;                   // minimized to the chip in the top-left corner so you can walk to a shop or a chest (until the next break)
        bool wcReport;                // the full wave report is open (Wave report on the card; its Next key goes back to the card)
        bool wcBackToMin;             // the build window was opened from the minimized chip: closing it goes back there, not to the report
        Rect wcChipHit;               // the chip's rect as last drawn (a click on it isn't a shot)

        static bool AutoReadyPref
        {
            get => PlayerPrefs.GetInt("auto_ready", 1) == 1;  // (on by default since the Nov 30 gameplay audit)
            set { PlayerPrefs.SetInt("auto_ready", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// Each frame: tells the host the saved Auto-ready choice, and turns the Ready key into a press.
        void TickWaveReady(Player me)
        {
            if (session.Screen != AppScreen.Game || me == null)
            {
                autoReadySent = -1;
                return;
            }
            TickWcSteps(me);
            if (game.State == MatchState.Intermission)  // the host shows your status chip from this (Core/WaveReady.cs)
                game.SetMyBreakUi(ExpandWindowUp ? Game.BreakUiBuild : ShopScreenUp(me) || game.ShopOpen && InPedestalShop(me) ? Game.BreakUiShop : wcMin ? Game.BreakUiOut : Game.BreakUiBox);
            int pref = (AutoReadyPref || game.Bot) && !WcHoldsAuto(me) ? 1 : 0;  // (a bot playing for you readies itself)  // Auto-ready only counts once you reach the Ready step
            if (autoReadySent != pref)
            {
                autoReadySent = pref;
                game.SetMyAutoReady(pref == 1);
            }
            if (WaveBoxUp(me) && GUIUtility.keyboardControl == 0 && Keybinds.Down(KeyAction.ReadyUp))
            {
                if (game.GateUp)
                    wcMin = true;  // before a boss the key folds the box away (you can walk to the boss gate), and votes to go from here (Core/BossGate.cs)
                PressReady(me);  // the start key works from every tab (Docs/RoundFlow.md)
            }
        }

        // --- The tabs: Results, Build (opens the build window, when a building round is open), Next wave ----------------

        bool WcBuildAvail => game.ExpandOpen && game.Me != null;

        /// The tab shown: without a building round (hunts, the last wave, a full map, other arenas) Results carries the
        /// next wave's panel, so there is no Next wave tab.
        int WcStepNow() => wcStep == 2 && WcBuildAvail ? 2 : 0;

        /// Pieces and service cards in your hand (the Build tab's count and the "saved for later" line).
        int WcPieces(Player me) => me == null ? 0 : Game.HandCount(me);

        /// Auto-ready waits while you're busy: the build window open, or a shop open or stood in (the folded report doesn't hold it:
        /// the chip is where you spend the break). Pieces you hold no longer hold it (they keep for later; Nov 30 gameplay audit).
        bool WcHoldsAuto(Player me) => game.State == MatchState.Intermission
            && (ExpandWindowUp || ShopScreenUp(me) || game.ShopOpen && InPedestalShop(me));

        /// The break's order (owner, Nov 30 and Dec 2): the card picks first, then the WAVE CLEARED banner docking into the card (Wave report,
        /// Build, Ready, Auto-ready; minimize sends it to the top-left chip). The build map never opens by itself (owner, Dec 2): Build opens it
        /// from the card, the report or the chip at any time in the break, and closing it goes back to where you opened it from.
        void TickWcSteps(Player me)
        {
            if (game.State != MatchState.Intermission)
            {
                wcStep = 0;
                wcSawWindow = false;
                wcSawBuild = false;
                wcMin = false;
                wcReport = false;
                wcBackToMin = false;
                return;
            }
            if (expOpen && game.ExpandOpen)
            {
                if (!wcSawWindow)
                    wcBackToMin = wcMin;  // (where closing it goes back to)
                wcSawWindow = true;
                wcSawBuild = true;
            }
            else if (wcSawWindow)
            {
                wcSawWindow = false;
                wcStep = 0;  // closing the build window (Done building, Esc) goes back to the card or the report
                wcMin = wcBackToMin;  // (or to the chip, when it was opened from there)
            }
        }

        /// The Build tab and the build panel's key: the build window.
        void WcOpenBuild()
        {
            wcSawBuild = true;
            expOpen = true;
        }

        /// The start key: ready (or not); pressing it also ends Auto-ready's wait for the build window (you chose to skip building).
        void PressReady(Player me)
        {
            wcSawBuild = true;
            if (me.AutoReady && !game.GateUp)
                return;  // (before a boss, auto-ready doesn't count: the press is your vote to go)
            game.SetMyReady(!me.Ready);
        }

        /// What the start key starts: "WAVE 8", or "THE BOSS".
        string WcNextName() => game.GateUp || game.BossNext ? "THE BOSS" : "WAVE " + (game.Hunt != null ? game.Wave + 1 : game.ShownWave + 1);

        /// The box shows between waves once this wave's numbers have arrived and nothing else (a path, the shop, a portal, your own picks) has the screen.
        bool WaveBoxUp(Player me) =>
            me != null && game.State == MatchState.Intermission && game.Wave > 0 && game.WaveReport != null && game.WaveReport.Wave == game.Wave
            && me.Offer == null && game.PathOffer == null && !game.HuntMapVoting && !ExpandWindowUp && !game.ShopBlocksWave && game.ChallengePhase != RoomPhase.Gathering && !MeInPocket && !BeamShowing;  // (the boss beam-in: BossBeamLook.cs)

        /// The card or the full report is on screen (not minimized): it takes the mouse.
        bool WaveBoxShown(Player me) => WaveBoxUp(me) && !wcMin;

        /// The mouse is over the minimized chip (a click there is the chip's, not a shot).
        bool MouseOnWcChip(Player me)
        {
            if (!wcMin || !WaveBoxUp(me) || wcChipHit.width <= 0f)
                return false;
            Vector3 m = Input.mousePosition;
            return wcChipHit.Contains(new Vector2((m.x - offX) / scale, (UnityEngine.Screen.height - m.y - offY) / scale));
        }

        /// Draws the box; false when it isn't up (the plain banner is drawn instead).
        bool DrawWaveCleared(Player me, string waiting)
        {
            if (!WaveBoxUp(me) || LaunchHoldsBanner)
            {
                wcBorn = -1f;
                return false;
            }
            float now = Time.unscaledTime;
            if (wcIntroWave != game.Wave)  // a new break: the WAVE CLEARED banner plays once, then docks into the card (WaveClearedCard.cs)
            {
                wcIntroWave = game.Wave;
                wcIntroAt = now;
                wcReport = false;
            }
            if (wcBorn < 0f || wcWave != game.Wave)
            {
                wcBorn = now;
                wcWave = game.Wave;
            }
            WcNoteFly(now);  // (the fly between the card and the chip: WaveClearedCard.cs)
            var rep = game.WaveReport;
            bool calm = FxCalm;
            if (wcMin)
            {
                BreakLook(me, () =>
                {
                    DrawWcChip(me, calm);
                    DrawUiLayer("wc");
                });
                return true;
            }
            if (!wcReport)
            {
                BreakLook(me, () =>
                {
                    DrawWcCard(me, rep, calm, now);
                    DrawUiLayer("wc");
                });
                return true;
            }
            // Drops in over a third of a second (at once with Reduced effects), over a light dark layer.
            float t = calm ? 1f : Mathf.Clamp01((now - wcBorn) / 0.35f);
            float ease = 1f - (1f - t) * (1f - t);
            RoundBackdrop(TNum("wc.dark", WaveClearedDark, 0f, 1f) * ease);
            var b = WcBox;
            var r = TRect("wc.box", 0f, -26f * (1f - ease), b.X, b.Y, b.W, b.H);
            wcFade = ease;
            // The Game Mode page's panel and hologram glass in the mode's colour, with its folder tabs standing on the top edge (BreakLook.cs), fading in.
            RoundPart(ease, Vector2.zero, () => BreakLook(me, () =>
            {
                var body = new Rect(r.x, r.y + WcTabTop, r.width, r.height - WcTabTop);
                LobbyKit.Panel(body);
                ModeGlass(body);
                DrawWaveClearedBox(me, r, rep, waiting, calm);
                DrawUiLayer("wc");  // the elements built on this screen in the UI Editor (UiTuneDraw.cs)
            }));
            return true;
        }

        readonly float[] wcHover = new float[10];  // the report's keys' hovers (DlHover): 0-3 tabs, 5 the start key
        float wcFade = 1f;  // the box fading in (the start key's GL fades by hand)

        // Inside the panel: the tabs along the top, then the step: the tally takes the left 596 px, a panel the right 278, the keys the bottom 72.
        // (UI Editor tunables, "wc.*"; the panel starts WcTabTop down: the tabs stand on it)
        static float WcPad => TNum("wc.pad", 22f, 0f, 120f);
        static float WcTallyW => TallyBox.W;
        static float WcRowH => TNum("wc.row.h", 52f, 20f, 120f);
        static float WcRowStep => TNum("wc.row.step", 58f, 20f, 140f);
        static float WcSquadH => TNum("wc.squad.h", 38f, 16f, 100f);
        static float WcTabH => TNum("wc.content.top", 40f, 0f, 200f);
        static float WcTabTop => TNum("wc.tab.h", 32f, 16f, 80f);
        static UiBox TallyBox => UiTune.Box("wc.tally", new UiBox(22f, 84f, 596f, 240f));

        /// The box itself, at `r`: the tabs, the tab's content, and the start key along the bottom (on every tab).
        void DrawWaveClearedBox(Player me, Rect r, WaveSummary rep, string waiting, bool calm)
        {
            int step = WcStepNow();
            DrawWcTabs(me, r, step, calm);
            float x = r.x, y = r.y + WcTabH + 4f;
            Color ink = CrtStyle.Ink;
            bool boss = game.BossNow;
            bool marks = !game.GateUp;  // (no ready marks before a boss: the gate decides)
            if (step == 0)
            {
                // Head: WAVE n CLEARED (gold after a boss) with the blinking cursor, and the wave's two numbers.
                string title = boss ? "BOSS CLEARED" : "WAVE " + game.ShownWave + " CLEARED";
                Color tc = boss ? CrtStyle.Gold : ink;
                bool saved = boss && game.LivesMax > 0;  // the boss is down: the run's checkpoint is here now (Core/Checkpoints.cs)
                DrawWcHead(x, y, title, boss ? tc : Color.white, calm, saved ? "CHECKPOINT SAVED  ·  " + (game.LivesLeft == 1 ? "1 LIFE" : game.LivesLeft + " LIVES") + " LEFT" : TText("wc.text.caption", "WAVE REPORT"));
                if (TShow("wc.show.tiles"))
                {
                    WcTile(TRect("wc.tile.time", x, y, 646f, 16f, 130f, 50f), FormatClear(rep.ClearTime), TText("wc.text.cleartime", "CLEAR TIME"), calm);
                    WcTile(TRect("wc.tile.score", x, y, 786f, 16f, 132f, 50f), "+" + rep.ScoreGain, TText("wc.text.score", "SCORE"), calm);
                }
                if (TShow("wc.show.spoils"))
                    DrawWcSpoils(x, y, rep, calm);
                DrawWcTally(x, y, rep, calm, marks, true);  // (no side panel: Build is on the card and the chip, the next wave on the card; owner, Dec 2)
            }
            else
            {
                DrawWcHead(x, y, WcNextName(), Color.white, calm, TText("wc.text.upnext", "UP NEXT"));
                DrawWcTally(x, y, rep, calm, marks);
                DrawNextPanel(TRect("wc.nexttab", x, y, 640f, 84f, 278f, 222f));  // (room for the "saved for later" line under it)
            }
            DrawReadyBar(me, TRect("wc.ready", x, y, 22f, 338f, 896f, 58f), waiting, calm);
        }

        /// The step's title: a small spaced caption in the heading colour over the title in the lobby's bold caps (its class name).
        void DrawWcHead(float x, float y, string title, Color tc, bool calm, string caption)
        {
            var h = TRect("wc.head", x, y, 22f, 12f, 600f, 60f);
            LobbyKit.Spaced(new Rect(h.x, h.y, Mathf.Min(400f, h.width), 16f), caption, UiTune.I("wc.caption.size", 11, 6, 40), CrtStyle.Head, TextAnchor.MiddleLeft, 1.56f);
            BreakTitle(new Rect(h.x, h.y + 16f, h.width, h.height - 20f), title.ToUpperInvariant(), UiTune.I("wc.title.size", 52, 12, 120), tc, TextAnchor.MiddleLeft, calm);
            if (TShow("wc.show.underline"))
                Ui.Fill(new Rect(h.x, h.yMax - 2f, 76f, 2f), CrtStyle.Ink.WithAlpha(0.6f));  // the short lit underline under the lobby's class name
        }

        /// RESULTS / BUILD · n / NEXT WAVE along the top of the tube, in any order: the tab you are on is lit. Build opens the build window
        /// and carries your piece count; until you open it this break (with pieces in hand) it pulses gold. Without a building round only
        /// Results is shown (it carries the next wave's panel then).
        void DrawWcTabs(Player me, Rect r, int step, bool calm)
        {
            float tw = TNum("wc.tab.w", 150f, 40f, 400f), gap = TNum("wc.tab.gap", 4f, 0f, 60f), x = r.x + WcPad, ty = r.y, th = WcTabTop;
            // The order is the UI Editor's ("wc.tabs": any order; a tab left out isn't shown, Results always is).
            string order = TText("wc.tabs", "results");  // (owner, Dec 2: Results only; Build is on the card and the chip, Next wave was redundant)
            int slot = 0;
            bool results = false;
            foreach (var raw in order.Split(','))
            {
                string t = raw.Trim().ToLowerInvariant();
                if (t == "results" && !results)
                {
                    results = true;
                    if (LobbyKit.FolderTab(WcTabAt(x, ty, tw, gap, th, slot++), TText("wc.text.results", "RESULTS"), step == 0) && step != 0)
                        wcStep = 0;
                }
                else if (t == "build" && WcBuildAvail)
                {
                    int n = WcPieces(me);
                    var br = WcTabAt(x, ty, tw, gap, th, slot++);
                    bool nudge = n > 0 && !wcSawBuild;
                    if (nudge)  // a gold frame round the tab, breathing (steady with Reduced effects)
                    {
                        float a = calm ? 0.9f : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
                        var g = CrtStyle.Gold;
                        Ui.Fill(br, g.WithAlpha(0.12f * a));
                        Ui.Fill(new Rect(br.x + 1f, br.y, br.width - 2f, 2f), g.WithAlpha(a));  // (and a gold bar along its top)
                        CrtKit.Frame(new Rect(br.x - 2f, br.y - 2f, br.width + 4f, br.height + 2f), 1f, g.WithAlpha(a));
                    }
                    string bt = TText("wc.text.build", "BUILD");
                    if (LobbyKit.FolderTab(br, n > 0 ? bt + " · " + n : bt, false))
                        WcOpenBuild();
                }
                else if (t == "next" && WcBuildAvail)
                {
                    if (LobbyKit.FolderTab(WcTabAt(x, ty, tw, gap, th, slot++), game.GateUp ? "THE BOSS" : TText("wc.text.nexttab", "NEXT WAVE"), step == 2) && step != 2)
                        wcStep = 2;
                }
            }
            if (!results)  // (Results can't be left out: it's the report)
                if (LobbyKit.FolderTab(WcTabAt(x, ty, tw, gap, th, slot), TText("wc.text.results", "RESULTS"), step == 0) && step != 0)
                    wcStep = 0;
            // (no Minimize tab: the Next key folds the report into the bar)
        }

        /// The tab in slot `i` along the top.
        Rect WcTabAt(float x, float ty, float tw, float gap, float th, int i)
        {
            var r = new Rect(x + i * (tw + gap), ty, tw, th);
            if (i == 0)
                NotePart("wc.tabs", new Rect(x, ty, tw, th), 0f, 0f, true);
            return r;
        }

        /// Who has the build map open, for the chip's status ("SAM", "YOU", "2").
        string WcBuilders()
        {
            string one = null;
            int n = 0;
            foreach (var p in game.Players.Values)
                if (p.Break == BreakStatus.Building)
                {
                    n++;
                    one = p.Id == game.MyId ? "YOU" : p.Name.ToUpperInvariant();
                }
            return n == 1 ? one : n.ToString();
        }

        /// The squad's tally (Results) or the same rows with the ready marks (Ready); a Squad total row for more than one player.
        void DrawWcTally(float x, float y, WaveSummary rep, bool calm, bool ready, bool yours = false)
        {
            Color ink = CrtStyle.Ink, dim = CrtStyle.Dim;
            var tb = TallyBox;
            float rx = x + tb.X, ry = y + tb.Y, top = ry;
            float rowsH = 20f + game.Players.Count * WcRowStep + (game.Players.Count > 1 ? WcSquadH : 0f);
            NotePart("wc.tally", new Rect(rx, ry, tb.W, rowsH), x, y, true);
            WcCols(rx + 10f, top, top + rowsH);
            if (TShow("wc.show.header"))
                DrawTallyHeader(rx, ry);
            ry += 20f;
            var ids = new List<int>(game.Players.Keys);
            ids.Sort();
            int kills = 0;
            float dmg = 0f, taken = 0f;
            foreach (int id in ids)
            {
                var p = game.Players[id];
                var line = rep.For(id) ?? new WaveLine { Id = id };
                DrawTallyRow(new Rect(rx, ry, WcTallyW, WcRowH), p, line, calm, ready);
                kills += line.Kills; dmg += line.Damage; taken += line.Taken;
                ry += WcRowStep;
            }
            if (ids.Count > 1 && TShow("wc.show.squad"))
            {
                var sq = new Rect(rx, ry, WcTallyW, WcSquadH);
                CrtKit.Dashed(sq, 1f, ink.WithAlpha(0.4f));
                HudCrt(new Rect(sq.x + 10f + WcColName, sq.y, 100f, sq.height), "SQUAD", 26, dim);
                DrawNums(sq, kills, dmg, taken, ink, ink);
                ry += WcSquadH;
            }
            float ytop = ry + 10f, bottom = y + TNum("wc.yourwave.bottom", 328f, 100f, 400f);
            if (yours && bottom - ytop >= 56f && TShow("wc.show.yourwave"))  // (Results only, where the rows leave room)
                DrawWcYourWave(new Rect(rx, ytop, WcTallyW, bottom - ytop), rep.For(game.MyId), calm);
        }

        static readonly string[] DealtNames = { "WEAPON", "ABILITIES", "MINIONS", "OTHER" };
        // (fixed colours, not the mode's ink: on a gold break screen the ink is gold too)
        static Color DealtColor(int i) => i == 0 ? new Color(0.36f, 0.8f, 1f) : i == 1 ? CrtStyle.Gold : i == 2 ? new Color(0.76f, 0.55f, 1f) : new Color(0.62f, 0.64f, 0.68f);

        /// Under the rows, where they leave room: your damage this wave split by source (a bar and its legend) and what hurt you most.
        /// Short on room (a duo) it's one line each; with three players there's none and it isn't drawn.
        void DrawWcYourWave(Rect r, WaveLine line, bool calm)
        {
            if (line == null)
                return;
            LobbyKit.Panel(r, false, false);
            bool roomy = r.height >= 100f;
            float pad = 12f, mid = r.x + r.width * 0.54f;
            float lx = r.x + pad, lw = mid - lx - 14f, ty = r.y + 10f;
            float total = 0f;
            foreach (float d in line.Dealt)
                total += d;
            LobbyKit.Heading(lx, ty - 10f, lw, "Your damage", total > 0f ? Mathf.RoundToInt(total).ToString("N0") + " dealt" : null, calm, 13);
            float by = ty + 28f;
            var bar = new Rect(lx, by, lw, roomy ? 14f : 10f);
            Ui.Fill(bar, new Color(1f, 1f, 1f, 0.07f));
            if (total > 0f)
            {
                float bx = bar.x;
                for (int i = 0; i < line.Dealt.Length; i++)
                {
                    float w = bar.width * line.Dealt[i] / total;
                    if (w <= 0f)
                        continue;
                    Ui.Fill(new Rect(bx, bar.y, Mathf.Max(1f, w - 1f), bar.height), DealtColor(i));
                    bx += w;
                }
            }
            if (roomy)  // the legend: a 2 x 2 grid of swatch, name, amount and share
            {
                float cw = lw / 2f, ly = bar.yMax + 10f;
                for (int i = 0; i < line.Dealt.Length; i++)
                {
                    float cx = lx + (i % 2) * cw, cy = ly + (i / 2) * 22f;
                    bool any = line.Dealt[i] >= 0.5f;
                    Ui.Fill(new Rect(cx, cy + 5f, 9f, 9f), any ? DealtColor(i) : DealtColor(i).WithAlpha(0.3f));
                    HudCrt(new Rect(cx + 15f, cy, cw - 15f, 19f), DealtNames[i], 15, any ? CrtStyle.Dim : CrtStyle.Dim.WithAlpha(0.5f));
                    string v = any ? Mathf.RoundToInt(line.Dealt[i]).ToString("N0") + "  " + Mathf.RoundToInt(100f * line.Dealt[i] / Mathf.Max(1f, total)) + "%" : "–";
                    HudCrt(new Rect(cx + 15f, cy, cw - 24f, 19f), v, 17, any ? Color.white : CrtStyle.Dim.WithAlpha(0.5f), TextAnchor.MiddleRight);
                }
            }
            Ui.Fill(new Rect(mid, r.y + 10f, 1f, r.height - 20f), CrtStyle.Ink.WithAlpha(0.18f));  // the divider

            float hx = mid + 14f, hw = r.xMax - pad - hx;
            LobbyKit.Heading(hx, ty - 10f, hw, "Hurt most by", line.Taken > 0.5f ? Mathf.RoundToInt(line.Taken).ToString("N0") + " taken" : null, calm, 13);
            float hy = ty + 24f;
            if (line.HurtBy.Count == 0)
            {
                HudCrt(new Rect(hx, hy, hw, 22f), "NOTHING TOUCHED YOU", 19, CrtStyle.Good);
                return;
            }
            if (!roomy)  // one line: the top two, by name
            {
                string s = "";
                for (int i = 0; i < line.HurtBy.Count && i < 2; i++)
                    s += (i > 0 ? "  ·  " : "") + line.HurtBy[i].Key.ToUpperInvariant() + " " + Mathf.RoundToInt(line.HurtBy[i].Value);
                HudCrt(new Rect(hx, hy, hw, 20f), s, 16, Color.white);
                return;
            }
            float most = Mathf.Max(1f, line.HurtBy[0].Value);
            var danger = CrtStyle.Danger;
            foreach (var h in line.HurtBy)
            {
                var row = new Rect(hx, hy, hw, 19f);
                Ui.Fill(new Rect(row.x, row.y, row.width * h.Value / most, row.height), danger.WithAlpha(0.16f));
                Ui.Fill(new Rect(row.x, row.y, 2f, row.height), danger.WithAlpha(0.75f));
                float nw = row.width - 60f;
                Ui.Label(new Rect(row.x + 8f, row.y, nw, row.height), LobbyKit.Truncate(h.Key, 13, nw), 13, Color.white, TextAnchor.MiddleLeft, true);
                HudCrt(new Rect(row.xMax - 56f, row.y, 52f, row.height), Mathf.RoundToInt(h.Value).ToString("N0"), 18, danger, TextAnchor.MiddleRight);
                hy += 22f;
            }
        }

        /// Results' build panel, in a gold dashed frame: the pieces in your hand (by name), your vectors and the key to the build window.
        void DrawWcBuildPanel(Player me, Rect r, bool calm)
        {
            var g = CrtStyle.Gold;
            int n = WcPieces(me);
            LobbyKit.Panel(r, false, false);
            if (n > 0)
                CrtKit.Frame(r, 1f, g.WithAlpha(0.7f));  // gold while pieces wait in your hand
            float x = r.x + 14f, y = r.y + 12f, w = r.width - 28f;
            LobbyKit.Heading(x, y - 10f, w, "Build the arena", null, calm, 13);
            y += 24f;
            BreakTitle(new Rect(x, y, 60f, 40f), n.ToString(), 38, n > 0 ? g : CrtStyle.Dim, TextAnchor.MiddleLeft, calm);
            HudCrt(new Rect(x + 34f, y + 9f, w - 34f, 22f), n == 1 ? "PIECE IN HAND" : "PIECES IN HAND", 20, n > 0 ? g : CrtStyle.Dim);
            y += 44f;
            int shown = 0;
            foreach (var c in me.Hand)  // the cards by name, three at most
            {
                if (c == (int)PieceCard.None)
                    continue;
                if (shown == (n > 3 ? 2 : 3))  // (two names and "+n more" when there are more than three: the vectors line sits under them)
                {
                    HudCrt(new Rect(x, y, w, 18f), "+" + (n - shown) + " MORE", 17, CrtStyle.Dim);
                    y += 20f;
                    break;
                }
                HudCrt(new Rect(x, y, w, 18f), "· " + Expansion.CardName((PieceCard)c).ToUpperInvariant(), 17, Color.white);
                y += 20f;
                shown++;
            }
            HudCrt(new Rect(x, r.yMax - 72f, w, 18f), "VECTORS  " + me.Vectors, 17, CrtStyle.Dim);
            if (DkKey(new Rect(x, r.yMax - 48f, w, 38f), "OPEN BUILD MAP", false, calm, size: 20, minSize: 13, accent: n > 0 ? g : (Color?)null))
                WcOpenBuild();
        }

        /// Results' right column under the clear time and score: your vectors earned, the chests opened and your elite kills as tiles,
        /// then the squad's kills by enemy type (job glyph, name, a bar against the most killed, the count), most first.
        void DrawWcSpoils(float x, float y, WaveSummary rep, bool calm)
        {
            var mine = rep.For(game.MyId) ?? new WaveLine();
            var tr = TRect("wc.spoils.tiles", x, y, 646f, 76f, 272f, 50f);
            float gap = 7f, tw = (tr.width - 2f * gap) / 3f;
            WcTile(new Rect(tr.x, tr.y, tw, tr.height), "+" + mine.Vectors, TText("wc.text.vectors", "VECTORS"), calm);
            WcTile(new Rect(tr.x + tw + gap, tr.y, tw, tr.height), rep.Chests.ToString(), TText("wc.text.chests", "CHESTS"), calm);
            WcTile(new Rect(tr.x + 2f * (tw + gap), tr.y, tw, tr.height), mine.Elites.ToString(), TText("wc.text.elites", "ELITES"), calm);

            var r = TRect("wc.kills", x, y, 646f, 136f, 272f, 188f);
            LobbyKit.Panel(r, false, false);
            float px = r.x + 12f, py = r.y + 10f, w = r.width - 24f;
            int total = 0;
            foreach (var k in rep.Kinds)
                total += k.Count;
            LobbyKit.Heading(px, py - 10f, w, TText("wc.text.killshead", "Enemies down"), total > 0 ? total + " · " + rep.Kinds.Count + (rep.Kinds.Count == 1 ? " type" : " types") : null, calm, 13);
            py += 26f;
            if (rep.Kinds.Count == 0)
            {
                HudCrt(new Rect(px, py, w, 20f), "NOTHING KILLED", 18, CrtStyle.Dim);
                return;
            }
            const float rowH = 20f;
            int fit = Mathf.Max(1, Mathf.FloorToInt((r.yMax - 4f - py) / rowH));
            int rows = rep.Kinds.Count > fit ? fit - 1 : rep.Kinds.Count;  // (the last row says how many more when they don't all fit)
            int most = Mathf.Max(1, rep.Kinds[0].Count);
            for (int i = 0; i < rows; i++)
            {
                var k = rep.Kinds[i];
                var d = Defs.Get(k.Type);
                int job = (int)Game.JobOf(k.Type);
                Color jc = d.IsBoss ? CrtStyle.Gold : JobColors[job].ToColor();
                var row = new Rect(px, py, w, rowH - 3f);
                Ui.Fill(new Rect(row.x + 20f, row.y, (row.width - 20f) * k.Count / most, row.height), jc.WithAlpha(0.16f));  // a faint bar behind the name, against the most killed
                Ui.Fill(new Rect(row.x + 20f, row.y, 2f, row.height), jc.WithAlpha(0.7f));
                DrawJobGlyph(new Rect(row.x, row.y + 1f, 16f, 16f), (EnemyJob)job, jc);
                float nw = row.width - 22f - 40f;
                Ui.Label(new Rect(row.x + 27f, row.y, nw, row.height), LobbyKit.Truncate(d.Name, 13, nw), 13, Color.white, TextAnchor.MiddleLeft, true);
                HudCrt(new Rect(row.xMax - 40f, row.y, 40f, row.height), "×" + k.Count, 19, d.IsBoss ? CrtStyle.Gold : CrtStyle.Ink, TextAnchor.MiddleRight);
                py += rowH;
            }
            if (rows < rep.Kinds.Count)
            {
                int left = 0;
                for (int i = rows; i < rep.Kinds.Count; i++)
                    left += rep.Kinds[i].Count;
                int types = rep.Kinds.Count - rows;
                HudCrt(new Rect(px + 22f, py, w - 22f, rowH - 3f), "+" + types + (types == 1 ? " MORE TYPE" : " MORE TYPES") + "  ·  " + left + (left == 1 ? " KILL" : " KILLS"), 16, CrtStyle.Dim);
            }
        }

        static string FormatClear(float s) => Mathf.FloorToInt(s / 60f) + ":" + Mathf.FloorToInt(s % 60f).ToString("00");

        /// A number tile: the value big in gold, its name small under it, in a faint lit box.
        void WcTile(Rect r, string value, string name, bool calm)
        {
            if (breakSans)
            {
                LobbyKit.Tile(r, value, name, calm);  // the lobby's number tile (its weapon's per swing, swings / s)
                return;
            }
            var ink = CrtStyle.Ink;
            Ui.Fill(r, ink.WithAlpha(0.09f));
            CrtKit.Frame(r, 1f, ink.WithAlpha(0.45f));
            CrtUi.Title(new Rect(r.x, r.y + 2f, r.width, 30f), value, 28, CrtStyle.Gold, TextAnchor.MiddleCenter, calm);
            Ui.Label(new Rect(r.x, r.yMax - 17f, r.width, 13f), name, 10, CrtStyle.Dim, TextAnchor.MiddleCenter, true);
        }

        // Columns inside a row (from 10 px in): the player's dot, name, kills, damage, taken, the award tags, the ready mark at the right.
        // (UI Editor: drag them on the tally's header; read once a frame by WcCols)
        static float WcColName = 34f, WcColKills = 143f, WcColDamage = 209f, WcColTaken = 293f, WcColAwards = 363f, WcColAwardsEnd = 534f, WcColTick = 542f;

        /// This frame's columns (from a row's left + 10), noted as the editor's handles over y0..y1.
        void WcCols(float ox, float y0, float y1)
        {
            WcColName = TCol("wc.col.name", ox, 34f, y0, y1);
            WcColKills = TCol("wc.col.kills", ox, 143f, y0, y1);
            WcColDamage = TCol("wc.col.damage", ox, 209f, y0, y1);
            WcColTaken = TCol("wc.col.taken", ox, 293f, y0, y1);
            WcColAwards = TCol("wc.col.awards", ox, 363f, y0, y1);
            WcColAwardsEnd = TCol("wc.col.awardsend", ox, 534f, y0, y1);
            WcColTick = TCol("wc.col.tick", ox, 542f, y0, y1);
        }

        void DrawTallyHeader(float x, float y)
        {
            var c = CrtStyle.Dim;
            x += 10f;
            HudCrt(new Rect(x + WcColName, y, 80f, 16f), TText("wc.text.player", "PLAYER"), 15, c);
            HudCrt(new Rect(x + WcColKills, y, 58f, 16f), TText("wc.text.kills", "KILLS"), 15, c, TextAnchor.MiddleRight);
            HudCrt(new Rect(x + WcColDamage, y, 76f, 16f), TText("wc.text.damage", "DAMAGE"), 15, c, TextAnchor.MiddleRight);
            HudCrt(new Rect(x + WcColTaken, y, 62f, 16f), TText("wc.text.taken", "TAKEN"), 15, c, TextAnchor.MiddleRight);
            if (TShow("wc.show.awards"))
                HudCrt(new Rect(x + WcColAwards, y, 120f, 16f), TText("wc.text.awards", "AWARDS"), 15, c);
        }

        void DrawNums(Rect row, int kills, float damage, float taken, Color numColor, Color takenColor)
        {
            float x = row.x + 10f;
            HudCrt(new Rect(x + WcColKills, row.y, 58f, row.height), kills.ToString(), 26, numColor, TextAnchor.MiddleRight);
            HudCrt(new Rect(x + WcColDamage, row.y, 76f, row.height), Mathf.RoundToInt(damage).ToString("N0"), 26, numColor, TextAnchor.MiddleRight);
            HudCrt(new Rect(x + WcColTaken, row.y, 62f, row.height), Mathf.RoundToInt(taken).ToString("N0"), 26, takenColor, TextAnchor.MiddleRight);
        }

        void DrawTallyRow(Rect row, Player p, WaveLine line, bool calm, bool showReady)
        {
            bool mine = p.Id == game.MyId;
            CrtKit.SoftBox(row, CrtStyle.Ink, mine, false, false);  // yours lit, like a selected key
            float x = row.x + 10f, cy = row.center.y;
            Ui.Dot(new Rect(x + 4f, cy - 9f, 18f, 18f), p.Def.Color.ToColor());  // the only colour on the row besides the awards
            float nw = WcColKills - WcColName - 8f;
            Ui.Label(new Rect(x + WcColName, row.y + 8f, nw, 18f), LobbyKit.Truncate(p.Name, 14, nw), 14, Color.white, TextAnchor.MiddleLeft, true);
            if (TShow("wc.show.class"))
            {
                string cls = (Defs.KitName(p.Kit) + " " + p.Def.Name).ToUpperInvariant();
                if (Ui.TextWidth(cls, 9, true) > nw)
                    cls = Defs.KitName(p.Kit).ToUpperInvariant();  // (too long for the column: the class alone, not a cut-off "ELEMENTALIST TA…")
                Ui.Label(new Rect(x + WcColName, row.y + 27f, nw, 14f), LobbyKit.Truncate(cls, 9, nw), 9, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
            }
            DrawNums(row, line.Kills, line.Damage, line.Taken, Color.white, line.Taken <= 0.5f ? CrtStyle.Good : Color.white);

            // The status chip (Docs/RoundFlow.md step 2): what they're doing in the break, at the row's right end; the awards stop short of it.
            var st = game.State == MatchState.Intermission ? p.Break : BreakStatus.None;
            string chip = st == BreakStatus.Picking ? "PICKING" : st == BreakStatus.Building ? "BUILDING" : st == BreakStatus.Shopping ? "SHOPPING" : st == BreakStatus.Looting ? "LOOTING" : null;
            float limit = x + WcColAwardsEnd;
            if (!TShow("wc.show.chips"))
                chip = null;
            if (chip != null)
            {
                Color cc = BreakChipColor(st);
                float cw = WcTagWidth(chip, 13) + 8f;
                var cr = new Rect(row.xMax - 4f - cw, cy - 10f, cw, 20f);
                Ui.Fill(cr, cc.WithAlpha(0.16f));
                CrtKit.Frame(cr, 1f, cc);
                HudCrt(cr, chip, 13, cc, TextAnchor.MiddleCenter);  // (small enough that two awards still fit beside it)
                limit = Mathf.Min(limit, cr.x - 3f);
            }

            // Awards: inverse-video tags (gold, or the ink for the healers' ones), left to right, as many as fit.
            float ax = x + WcColAwards;
            if (line.Grade != BossGrade.None)  // the boss's grade first, in its own colour (SkillLook.cs)
            {
                string gt = Game.GradeName(line.Grade).ToUpperInvariant();
                float gw = Mathf.Max(22f, WcTagWidth(gt, 15) + 10f);
                var gr = new Rect(ax, cy - 10f, gw, 20f);
                Ui.Fill(gr, GradeColor(line.Grade).WithAlpha(0.14f));
                CrtKit.Frame(gr, 2f, GradeColor(line.Grade));
                HudCrt(gr, gt, 15, GradeColor(line.Grade), TextAnchor.MiddleCenter);
                ax += gw + 5f;
            }
            var awards = AwardList(TShow("wc.show.awards") ? line.Awards : WaveAward.None);
            if (line.Levels > 0 && TShow("wc.show.levels"))
                awards.Add(System.Tuple.Create(line.Levels == 1 ? "LEVEL UP" : "LEVEL +" + line.Levels, true));  // (blue, after the awards)
            foreach (var a in awards)
            {
                float w = WcTagWidth(a.Item1, 15) + 8f;
                if (ax + w > limit)
                    break;
                var tag = new Rect(ax, cy - 9f, w, 18f);
                Ui.Fill(tag, a.Item2 ? CrtStyle.Ink : CrtStyle.Gold);
                WcTagText(tag, a.Item1, 15, a.Item2 ? CrtStyle.Bg : new Color(0.11f, 0.07f, 0f));
                ax += w + 3f;
            }

            // Ready mark (not before a boss): A for auto-ready, a green tick when ready, a dashed empty box while they are not (and have no chip).
            if (!showReady || chip != null || !TShow("wc.show.marks"))
                return;
            var dot = new Rect(x + WcColTick + 8f, cy - 13f, 26f, 26f);
            if (p.AutoReady)
            {
                CrtKit.Frame(dot, 2f, CrtStyle.Ink);
                HudCrt(dot, "A", 20, CrtStyle.Ink, TextAnchor.MiddleCenter);
            }
            else if (p.Ready)
            {
                Ui.Fill(dot, CrtStyle.Good.WithAlpha(0.12f));
                CrtKit.Frame(dot, 2f, CrtStyle.Good);
                Ui.Label(dot, "✓", 15, CrtStyle.Good, TextAnchor.MiddleCenter, true);
            }
            else
                CrtKit.Dashed(dot, 2f, CrtStyle.Dim);
        }

        /// A tag's text width: the pixel font's, or the lobby's small bold sans on a lobby screen (BreakLook.cs).
        float WcTagWidth(string text, int crtSize) => breakSans ? Ui.TextWidth(text, SansSize(crtSize) - 1, true) + 4f : CrtUi.TitleWidth(text, crtSize);

        /// An inverse-video tag's text (award tags, NEW).
        void WcTagText(Rect r, string text, int crtSize, Color c)
        {
            if (breakSans)
            {
                Ui.Label(r, text, SansSize(crtSize) - 1, c, TextAnchor.MiddleCenter, true);
                return;
            }
            bool was = Ui.CrtFont;
            Ui.CrtFont = true;
            Ui.Label(r, text, crtSize, c, TextAnchor.MiddleCenter, false);
            Ui.CrtFont = was;
        }

        /// A status chip's colour: picking orange, building violet, shopping gold, out looting the ink.
        static Color BreakChipColor(BreakStatus st) => st == BreakStatus.Picking ? new Color(1f, 0.54f, 0.24f) : st == BreakStatus.Building ? new Color(0.76f, 0.55f, 1f)
            : st == BreakStatus.Shopping ? CrtStyle.Gold : CrtStyle.Ink;

        /// (text, blue?) for each award someone has, in the order they show.
        static List<System.Tuple<string, bool>> AwardList(WaveAward a)
        {
            var l = new List<System.Tuple<string, bool>>();
            if ((a & WaveAward.Untouched) != 0) l.Add(System.Tuple.Create("UNTOUCHED", false));
            if ((a & WaveAward.MostDamage) != 0) l.Add(System.Tuple.Create("MOST DAMAGE", false));
            if ((a & WaveAward.MostKills) != 0) l.Add(System.Tuple.Create("MOST KILLS", false));
            if ((a & WaveAward.MostHealing) != 0) l.Add(System.Tuple.Create("MOST HEALING", true));
            if ((a & WaveAward.Reviver) != 0) l.Add(System.Tuple.Create("REVIVER", true));
            return l;
        }

        readonly List<EnemyType> nextAll = new List<EnemyType>(), nextFresh = new List<EnemyType>(), nextOrder = new List<EnemyType>();

        /// The panel on the right, in a dashed frame: which enemy types the next wave draws from (a boss wave names its boss), and the road to the next boss.
        void DrawNextPanel(Rect r)
        {
            var ink = CrtStyle.Ink;
            LobbyKit.Panel(r, false, false);
            float x = r.x + 14f, y = r.y + 12f, w = r.width - 28f;
            int next = game.Hunt != null ? game.Wave + 1 : game.ShownWave + 1;  // (shown: a Campaign counts to 100)
            bool bossNext = game.BossNext;  // the boss after wave Wave comes before wave Wave + 1
            LobbyKit.Heading(x, y - 10f, w, bossNext ? "Next: boss" : "Next: wave " + next, null, FxCalm, 13);
            y += 26f;
            if (bossNext)
            {
                var d = Defs.Get(game.BossAt(game.Hunt != null ? next : game.Wave));
                Ui.Dot(new Rect(x, y + 6f, 12f, 12f), d.Color.ToColor());
                BreakTitle(new Rect(x + 22f, y, w - 22f, 26f), d.Name.ToUpperInvariant(), 26, CrtStyle.Gold, TextAnchor.MiddleLeft, FxCalm);
                y += 28f;
                HudCrt(new Rect(x, y, w, 20f), "A BOSS WAVE", 20, CrtStyle.Dim);
            }
            else
            {
                game.NextFightTypes(nextAll, nextFresh);
                var now = nextOrder;
                now.Clear();
                now.AddRange(nextFresh);  // the new types first, then the rest in the order the wave draws them (the boss factions' first)
                foreach (var t in nextAll)
                    if (!nextFresh.Contains(t))
                        now.Add(t);
                int shown = 0;
                int rows = Mathf.Min(5, now.Count);
                float step = rows <= 3 ? 34f : 26f;  // (a short list spreads out, each type with its job under the name)
                for (int i = 0; i < now.Count && shown < 5; i++, shown++)  // the new types first, then the boss factions'
                {
                    var d = Defs.Get(now[i]);
                    int job = (int)Game.JobOf(now[i]);
                    Ui.Dot(new Rect(x, y + 5f, 11f, 11f), d.Color.ToColor());
                    Ui.Label(new Rect(x + 20f, y, w - 70f, 21f), d.Name, 14, Color.white, TextAnchor.MiddleLeft, true);
                    if (rows <= 3)
                        HudCrt(new Rect(x + 20f, y + 18f, w - 70f, 13f), JobNames[job], 13, JobColors[job].ToColor());
                    else
                        HudCrt(new Rect(x + 20f, y, w - 76f, 21f), JobNames[job], 13, JobColors[job].ToColor(), TextAnchor.MiddleRight);
                    if (nextFresh.Contains(now[i]) && TShow("wc.show.newtags"))
                    {
                        var chip = new Rect(r.xMax - 14f - 38f, y + 2f, 38f, 17f);
                        Ui.Fill(chip, CrtStyle.Gold);
                        WcTagText(chip, "NEW", 15, new Color(0.11f, 0.07f, 0f));
                    }
                    y += step;
                }
            }
            if (TShow("wc.show.bossroad"))
                DrawBossRoad(new Rect(x, r.yMax - 12f - 56f, w, 56f));
        }

        void DrawBossRoad(Rect r)
        {
            int next = game.NextBossWave(game.Wave, false);  // a run: the wave the boss follows; a hunt: its last wave
            int prev = game.Hunt != null ? 0 : game.Bosses.LastBossWave(next - 1);
            int steps = game.Hunt != null ? Mathf.Clamp(next - prev, 1, 10) : game.ShownEnd(next) - game.ShownEnd(prev) + 1;  // a run: the cycle's five (a Campaign's or a Quick Play's ten) waves and the boss
            int done = Mathf.Clamp(game.Hunt != null ? game.Wave - prev : game.ShownWave - game.ShownEnd(prev), 0, game.Hunt != null ? steps : steps - 1);
            string boss = Defs.Get(game.BossAt(next)).Name;
            LobbyKit.Heading(r.x, r.y - 10f, r.width, "Road to " + boss, null, FxCalm, 13);
            float gap = 4f, w = (r.width - gap * (steps - 1)) / steps;
            var ink = CrtStyle.Ink;
            for (int i = 0; i < steps; i++)
            {
                var seg = new Rect(r.x + i * (w + gap), r.y + 26f, w, 8f);
                Ui.Fill(seg, i == steps - 1 ? CrtStyle.Gold : i < done ? ink : new Color(1f, 1f, 1f, 0.1f));
            }
            HudCrt(new Rect(r.x, r.y + 38f, r.width, 18f), game.BossNext && game.Hunt == null ? "BOSS NEXT" : "WAVE " + (game.Hunt != null ? game.Wave : game.ShownWave) + " OF " + (game.Hunt != null ? next : game.ShownEnd(next)), 19, CrtStyle.Dim);
        }

        /// Before a boss (Core/BossGate.cs): no Ready, the boss gate instead. A key that folds the box away, who's in, and the fill.
        void DrawGateBar(Rect r, bool calm)
        {
            var ink = CrtStyle.Ink;
            string key = Keybinds.KeyName(Keybinds.Get(KeyAction.ReadyUp)).ToUpperInvariant();
            if (DlProgramKey(wcHover, 5, WcStartKey(r), 0, "GO TO THE GATE", "Stand in it to call the boss", key, CrtStyle.Gold, 0f, wcFade, true))
                wcMin = true;
            int alive, inside;
            game.GateCount(out alive, out inside);
            string st = inside >= alive && alive > 0 ? "EVERYONE IS IN · THE BOSS IS COMING" : "STAND IN THE BOSS GATE · " + inside + " / " + alive + " IN";
            HudCrt(new Rect(r.x, r.y + 10f, r.width - 350f, 26f), st, 22, inside > 0 ? ink : CrtStyle.Dim, TextAnchor.MiddleLeft);
            var bar = new Rect(r.x, r.yMax - 4f, r.width, 10f);
            Ui.Fill(bar, new Color(1f, 1f, 1f, 0.08f));
            float fw = bar.width * Mathf.Clamp01(game.GateFill);
            for (float sx = 0f; sx < fw; sx += 8f)
                Ui.Fill(new Rect(bar.x + sx, bar.y, Mathf.Min(6f, fw - sx), bar.height), CrtStyle.Gold);
        }

        /// Where the start key sits in the bar `r`: on the right, inside the slant of the menu's program key.
        static Rect WcStartKey(Rect r)
        {
            float kw = TNum("wc.startkey.w", 330f, 120f, 600f);
            return new Rect(r.xMax - kw + 14f, r.y - 4f, kw - 28f, 54f);
        }

        /// The Ready key, the Auto-ready switch, the status line, and the countdown bar along the bottom.
        void DrawReadyBar(Player me, Rect r, string waiting, bool calm)
        {
            if (game.GateUp)
            {
                DrawGateBar(r, calm);
                return;
            }
            var ink = CrtStyle.Ink;
            // Close the report: back to the card (Wave report, Build, Ready); it doesn't ready you. Only the key here (owner, Dec 2):
            // auto-ready, the status line and the countdown are on the card.
            if (DlProgramKey(wcHover, 5, WcStartKey(r), 0, TText("wc.text.next", "CLOSE THE REPORT"), TText("wc.text.nextsub", ""), null, CrtStyle.Gold, 0f, wcFade, true))
                wcReport = false;
            if (!TShow("wc.show.readybar", false))
                return;
            float side = TShow("wc.show.autoready") ? 280f : 0f;

            // Auto-ready: the Settings switch (lamp, ON / OFF), remembered between runs; its label takes the click too.
            bool on = AutoReadyPref;
            bool flip = side > 0f && DkToggle(new Rect(r.x, r.y + 7f, 86f, 34f), on, FxCalm, CrtKit.Sz(18), accent: ink);
            var lab = new Rect(r.x + 98f, r.y + 4f, 170f, 40f);
            if (side > 0f)
            {
                Ui.Label(new Rect(lab.x, r.y + 6f, lab.width, 18f), TText("wc.text.autoready", "Auto-ready"), 14, Color.white, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(lab.x, r.y + 24f, lab.width, 15f), TText("wc.text.autosub", "from now on, every wave"), 11, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                Ui.NoteHover(lab);
                if (Ui.HitArea(lab))
                    flip = true;
            }
            if (flip)
                WcSetAuto(!on);

            // Status and the countdown.
            bool allAuto = game.AllAutoReady(), all = game.AllReady();
            string status;
            float frac = 0f;
            if (!string.IsNullOrEmpty(waiting) && waiting.StartsWith("Waiting for"))
                status = waiting;
            else if (!all && game.CoopClockOn)
            {
                var slow = new List<string>();
                foreach (var p in game.Players.Values)
                    if (!p.Ready && !p.AutoReady)
                        slow.Add(p.Id == game.MyId ? "you" : p.Name);
                status = "Waiting for " + string.Join(" and ", slow.ToArray()) + " · wave " + (game.Wave + 1) + " in " + Mathf.CeilToInt(game.StateTimer);
                frac = game.StateTimer / Game.CoopBreakLimit;
            }
            else if (allAuto)
            {
                status = "Wave " + (game.Wave + 1) + " starts in " + Mathf.CeilToInt(game.StateTimer);
                frac = game.StateTimer / Game.AutoReadyCountdown;
            }
            else if (all)
            {
                status = "Everyone is ready · wave " + (game.Wave + 1) + " in " + Mathf.CeilToInt(game.StateTimer);
                frac = game.StateTimer / Game.ReadyCountdown;
            }
            else
            {
                var names = new List<string>();
                foreach (var p in game.Players.Values)
                    if (!p.Ready && !p.AutoReady)
                        names.Add(p.Id == game.MyId ? "you" : p.Name);  // (what they're doing is on their row's chip)
                status = "Waiting for " + string.Join(" and ", names.ToArray()) + " · no timer yet";
            }
            float keyW = TNum("wc.startkey.w", 330f, 120f, 600f) + 20f;
            var sr = new Rect(r.x + side, r.y + 10f, Mathf.Max(10f, r.width - side - keyW), 26f);  // between the switch and the Next key
            string st = status.ToUpperInvariant().Replace("…", "...");
            if (!breakSans)
            {
                bool was = Ui.CrtFont;
                Ui.CrtFont = true;  // (measured in the CRT font it's drawn in)
                st = LobbyKit.Truncate(st, 18, sr.width, false);
                Ui.CrtFont = was;
            }
            if (TShow("wc.show.status"))
                HudCrt(sr, st, 18, frac > 0f ? ink : CrtStyle.Dim, TextAnchor.MiddleRight);
            if (!TShow("wc.show.countdown"))
                return;
            var bar = new Rect(r.x, r.yMax - 4f, r.width, 10f);
            Ui.Fill(bar, new Color(1f, 1f, 1f, 0.08f));
            float fw = bar.width * Mathf.Clamp01(frac);
            for (float sx = 0f; sx < fw; sx += 8f)  // segments, like the XP strip
                Ui.Fill(new Rect(bar.x + sx, bar.y, Mathf.Min(6f, fw - sx), bar.height), ink);
            if (frac <= 0f && !all && !calm)  // waiting: a slow light moving along the empty bar
            {
                float sweep = MathX.Fmod(Time.unscaledTime * 0.35f, 1f);
                Ui.Fill(new Rect(bar.x + sweep * (bar.width - 70f), bar.y, 70f, bar.height), ink.WithAlpha(0.35f));
            }
        }
    }
}
