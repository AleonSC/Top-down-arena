using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The F1 developer tools as a window over the live game (DevWindow.cs: moved, sized, folded, AUTO HIDE): the Console, one
    /// column with every tool in view (status, toggles, run, spawn, party, account, world, labs; DrawDevWinBody), and the stat editor and the bigger tools (Spawn an upgrade, enemy, gadget or relic; Snapshots) as sheets beside it. In a match the game keeps running and
    /// only the mouse is blocked over the dock; in the lobby and menus it is modal. Esc and F1 close it (UiScreens.cs).
    public partial class ArenaApp
    {
        bool devSide;             // the stat editor, as a side drawer
        int devSheet;             // 0 none, 4 Spawn an upgrade, 5 Spawn an enemy, 6 Snapshots, 7 Spawn a gadget or relic
        readonly List<Rect> dockHit = new List<Rect>();  // the dock's rects as last drawn (the mouse over one doesn't shoot)

        /// The F1 dock or the wiki's dock (WikiDock.cs) is up: the mouse over dockHit is the dock's.
        bool DockScreenUp => devMenuOpen || WikiDockOpen && session.Screen == AppScreen.Game;

        /// Is the mouse over the dock or one of its drawers? (Then a click is the dock's, not a shot.)
        bool MouseOnDock()
        {
            if (!DockScreenUp || dockHit.Count == 0)
                return false;
            Vector3 m = Input.mousePosition;
            var p = new Vector2((m.x - offX) / scale, (UnityEngine.Screen.height - m.y - offY) / scale);
            foreach (var r in dockHit)
                if (r.Contains(p))
                    return true;
            return false;
        }

        bool dockPress;  // the mouse went down on the dock: its drags and release are the dock's too

        bool MouseOverDockRects(Vector2 p)
        {
            if (!DockScreenUp)
                return false;
            foreach (var r in dockHit)
                if (r.Contains(p))
                    return true;
            return false;
        }

        /// OnGUI: is this mouse event the dock's alone? A press or a wheel turn over the dock or a drawer, or the drags and release of a
        /// press that began there. IMGUI hands a click to the first control drawn under it and the dock is drawn last, so without this a
        /// button, card or list under the dock (the HUD, the Wave cleared box, the build screen, the shop) took clicks meant for the dock.
        bool DockOwnsEvent()
        {
            var e = Event.current;
            if (!DockScreenUp)
            {
                dockPress = false;
                return false;
            }
            switch (e.type)
            {
                case EventType.MouseDown:
                    dockPress = MouseOverDockRects(e.mousePosition);
                    return dockPress;
                case EventType.ScrollWheel:
                    return MouseOverDockRects(e.mousePosition);
                case EventType.MouseDrag:
                    return dockPress;
                case EventType.MouseUp:
                    bool mine = dockPress;
                    dockPress = false;
                    return mine;
            }
            return false;
        }

        /// A drawer's box: the screen colour, a thin rim, a small title. Returns the area inside.
        Rect DockBox(Rect r, string title)
        {
            dockHit.Add(r);
            var ink = CrtStyle.Ink;
            Ui.Fill(r, CrtStyle.Bg.WithAlpha(0.97f));
            CrtKit.Frame(r, 1f, ink.WithAlpha(0.55f));
            Ui.Fill(new Rect(r.x, r.y + 10f, 3f, 20f), CrtStyle.Head);
            Ui.Label(new Rect(r.x + 14f, r.y + 8f, r.width - 28f, 22f), title.ToUpperInvariant(), 12, CrtStyle.Head, TextAnchor.MiddleLeft, true);
            return new Rect(r.x + 14f, r.y + 38f, r.width - 28f, r.height - 52f);
        }

        /// A switch with its hotkey drawn as a small keycap on the right.
        bool DockSwitch(Rect r, bool value, string label, string hot = null)
        {
            if (string.IsNullOrEmpty(hot))
                return DkSwitch(r, value, label);
            bool now = DkSwitch(new Rect(r.x, r.y, r.width - 46f, r.height), value, label);
            var kc = new Rect(r.xMax - 40f, r.y + r.height / 2f - 10f, 40f, 20f);
            CrtKit.Frame(kc, 1f, CrtStyle.Ink.WithAlpha(0.5f));
            Ui.Label(kc, hot, 11, CrtStyle.Desc, TextAnchor.MiddleCenter, true);
            return now;
        }

        /// The screen: the window (DevWindow.cs) with the pinned keys, the drawer tabs and the open drawer in it; the stat editor
        /// and the big sheets beside it.
        void DrawDevMenu()
        {
            LoadDevWin();
            TickDevWinFade();  // (reads last frame's dockHit, so before it's cleared)
            var e = Event.current;
            if (e.type == EventType.Repaint)
                dockHit.Clear();
            bool inMatch = session.Screen == AppScreen.Game;
            bool host = session.IsHost;
            if (!inMatch && (devSide || devSheet == 4 || devSheet == 5 || devSheet == 7 || devSheet == 9))
            {
                devSide = false;
                devSheet = 0;
            }

            float oldAlpha = Ui.Alpha;
            float fade = devWinFade * devWinFade * (3f - 2f * devWinFade);
            var shown = DevWinShown();
            dockHit.Add(shown);
            DevWinGrab(shown, new Rect(shown.x, shown.y, shown.width - 160f, DevWinHead));
            shown = DevWinShown();
            if (fade < 1f)  // AUTO HIDE: a faint outline keeps its place
            {
                CrtKit.Frame(shown, 1f, CrtStyle.Ink.WithAlpha(0.22f * (1f - fade) * oldAlpha));
                Ui.Label(new Rect(shown.x + 10f, shown.y + 4f, 60f, 18f), "DEV", 10, CrtStyle.Head.WithAlpha(0.35f * (1f - fade) * oldAlpha), TextAnchor.MiddleLeft, true);
            }
            var oldColor = GUI.color;
            Ui.Alpha = oldAlpha * fade;  // the fills
            GUI.color = oldColor.ScaleAlpha(fade);  // the text
            try
            {
                if (!DrawDevWinFrame(shown, inMatch) || devWinFolded)
                    return;
                var body = new Rect(shown.x + 1f, shown.y + DevWinHead, shown.width - 2f, shown.height - DevWinHead - 1f);
                float max = Mathf.Max(0f, devWinContentH - body.height);
                if (e.type == EventType.ScrollWheel && max > 0f && body.Contains(e.mousePosition))
                {
                    devWinScroll += e.delta.y * 24f;
                    e.Use();
                }
                devWinScroll = Mathf.Clamp(devWinScroll, 0f, max);
                // A mouse event outside the body doesn't reach the keys clipped away in it.
                bool mouseEv = e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.MouseDrag || e.type == EventType.ScrollWheel;
                if (!mouseEv || body.Contains(e.mousePosition))
                {
                    GUI.BeginGroup(body);
                    GUI.BeginGroup(new Rect(-body.x, -body.y - devWinScroll, W, H + 4000f));  // back to screen coordinates, clipped to the body
                    devWinContentH = DrawDevWinBody(new Rect(body.x + 12f, body.y + 10f, body.width - 24f, 4000f), inMatch, host) + 20f;
                    GUI.EndGroup();
                    GUI.EndGroup();
                }
                DrawDevWinGrip(shown, body);

                // The stat editor and the big sheets, beside the window.
                var sheetR = devSheet != 0 ? BesideDevWin(shown, 744f, 560f, default(Rect)) : default(Rect);
                if (devSide && inMatch)
                    DrawDockStats(BesideDevWin(shown, 470f, 548f, sheetR), host);
                if (devSheet != 0)
                    DrawDockSheet(sheetR, inMatch);
            }
            finally
            {
                Ui.Alpha = oldAlpha;
                GUI.color = oldColor;
            }
        }

        float devFps;  // the status line's frame rate, smoothed

        /// The window's body, the Console: one column with every tool in view, no tabs. A status strip (in a match), then sections
        /// TOGGLES (lamp keys), RUN, SPAWN, PARTY, ACCOUNT, WORLD and LABS, the ERRORS key and a line of hotkeys. Returns the height used.
        float DrawDevWinBody(Rect area, bool inMatch, bool host)
        {
            var col = DkStack.Column(area, 5f);
            bool was = GUI.enabled;
            if (inMatch)
            {
                DrawDockStatus(col.Next(40f));

                // TOGGLES: lamp keys, lit while on.
                DockHead(col.Next(18f), "TOGGLES");
                var t = DkStack.Cells(col.Next(30f), 5, 6f);
                GUI.enabled = was && host;
                bool allGod = game.Players.Count > 0;
                foreach (var p in game.Players.Values)
                    allGod &= p.DevGod;
                if (DockLamp(t[0], "GOD", allGod))
                    foreach (var p in game.Players.Values)
                        game.DevSetGod(p.Id, !allGod);
                GUI.enabled = was;
                if (DockLamp(t[1], "BOT", game.Bot))
                {
                    game.Bot = !game.Bot;
                    game.BotLevel = game.Bot ? BotSkill.Good : BotSkill.Off;  // the smart bot; the sim tests keep the simple one
                }
                GUI.enabled = was && host;
                if (DockLamp(t[2], "FREEZE", game.DevFreeze))
                    game.DevSetFreeze(!game.DevFreeze);  // enemies stand still, still killable
                GUI.enabled = was;
                if (DockLamp(t[3], "B = KILL", devKillAllKey, CrtStyle.Head))
                {
                    devKillAllKey = !devKillAllKey;
                    PlayerPrefs.SetInt("dev_killall", devKillAllKey ? 1 : 0);
                }
                GUI.enabled = was && host;
                if (DockLamp(t[4], "PATHS", game.DevPaths))
                    game.DevPaths = !game.DevPaths;  // each enemy's steering route over the arena (DevPathsLook.cs)
                GUI.enabled = was;

                // RUN: the wave, and the data gates (between waves).
                DockHead(col.Next(18f), "RUN");
                var a = DkStack.Cells(col.Next(30f), 4, 6f);
                GUI.enabled = was && host;
                if (DkKey(a[0], "HEAL", false, 12))
                    foreach (var p in game.Players.Values)
                        game.DevHeal(p.Id);
                if (DkKey(a[1], "SKIP WAVE", false, 12))
                {
                    if (game.BossNext && game.Wave > 0)
                        game.DevJumpToWave(game.Wave, true);  // the boss comes after every fifth wave
                    else
                        game.DevJumpToWave(Mathf.Max(1, game.Wave) + 1);
                }
                GUI.enabled = was;
                if (DkKey(a[2], "SNAP", devSheet == 6, 12))  // run snapshots (SnapshotUi.cs)
                    devSheet = devSheet == 6 ? 0 : 6;
                GUI.enabled = was && host;
                if (DkDangerKey(a[3], "KILL ALL", false, 12))
                    game.DevKillAll(game.MyId);
                if (game.Mode == GameMode.Campaign)
                {
                    int boss = game.DevNextBoss;
                    GUI.enabled = was && host && boss > 0;
                    if (DkKey(col.Next(40f), "SKIP TO BOSS", false, FxCalm, size: 12, minSize: 9, accent: CrtStyle.Gold, locked: !GUI.enabled, rawSize: true,
                            sub: boss > 0 ? Defs.ListName(game.BossAt(boss)) + " after wave " + game.ShownEnd(boss) + "  ·  everyone to level " + Game.TypicalBossLevel(boss) : "no boss left"))
                        game.DevSkipToBoss();
                }
                GUI.enabled = was && host && game.State == MatchState.Intermission && game.ChallengePhase == RoomPhase.None;
                var gates = DkStack.Cells(col.Next(24f), Challenges.All.Length, 4f);
                string[] gateNames = { "Crystal", "Gatekeeper", "Kill Rush", "Zones", "Mirror" };
                for (int i = 0; i < Challenges.All.Length; i++)
                    if (DkTintKey(gates[i], gateNames[i], Challenges.Accent(Challenges.All[i]).ToColor(), false, 10))
                        game.DevOpenPortal(Challenges.All[i], true);
                GUI.enabled = was;

                // SPAWN: each opens its sheet beside the window.
                DockHead(col.Next(18f), "SPAWN", "opens a sheet");
                var sp = DkStack.Cells(col.Next(30f), 4, 6f);
                GUI.enabled = was && host;
                if (DkTintKey(sp[0], "ENEMY…", CrtStyle.Head, devSheet == 5, 12))
                    devSheet = devSheet == 5 ? 0 : 5;
                GUI.enabled = was;
                if (DkTintKey(sp[1], "UPGRADE…", CrtStyle.Head, devSheet == 4, 12))
                    devSheet = devSheet == 4 ? 0 : 4;
                if (DkTintKey(sp[2], "ITEMS…", CrtStyle.Head, devSheet == 7, 12))
                    devSheet = devSheet == 7 ? 0 : 7;
                if (DkTintKey(sp[3], "ROOMS…", CrtStyle.Head, devSheet == 9, 12))  // piece cards and FORCE OPEN (DevRoomsUi.cs)
                    devSheet = devSheet == 9 ? 0 : 9;

                // PARTY: every player at once; STATS… opens the stat editor.
                DockHead(col.Next(18f), "PARTY");
                var pa = DkStack.Cells(col.Next(30f), 4, 6f);
                GUI.enabled = was && host;
                if (DkKey(pa[0], "LEVEL UP", false, 12))
                    foreach (var p in game.Players.Values) game.DevLevelUp(p.Id);
                if (DkKey(pa[1], "MASTERY", false, 12))
                    foreach (var p in game.Players.Values) game.DevMasterAll(p.Id);
                GUI.enabled = was;
                if (DkTintKey(pa[2], "STATS…", CrtStyle.Head, devSide, 12))
                    devSide = !devSide;
                GUI.enabled = was && host;
                if (DkDangerKey(pa[3], "RESET", false, 12))
                    foreach (var p in game.Players.Values) game.DevResetStats(p.Id);
                GUI.enabled = was;
                if (!host)
                    DockMessage(col.Next(16f), "Only the host changes the run.");
            }

            // ACCOUNT: the profile's rank (MAX also unlocks everything).
            var prof = Profile.Current;
            DockHead(col.Next(18f), "ACCOUNT", "rank " + prof.RankNow + "  ·  " + prof.Xp.ToString("N0") + " xp");
            var rk = DkStack.Cells(col.Next(26f), 5, 4f);
            string[] rn = { "+1", "+10", "30", "MAX", "RESET" };
            bool maxed = prof.RankNow >= Rank.MaxRank && prof.DevAllUnlocked;
            for (int i = 0; i < 5; i++)
                if (DkToolKey(rk[i], rn[i], i == 3 && maxed, 11, i == 4, i == 3 ? CrtStyle.Gold : (Color?)null))
                    DevSetRank(i == 0 ? prof.RankNow + 1 : i == 1 ? prof.RankNow + 10 : i == 2 ? 30 : i == 3 ? Rank.MaxRank : 1);  // RankUi.cs

            // WORLD: delete cells and the view.
            DockHead(col.Next(18f), "WORLD", "click the arena · right click removes");
            DrawDevCellControls(ref col);  // DELETE CELL (DevCellUi.cs)
            bool m3 = DkSwitch(col.Next(24f), Model3D, "3D Engineer (prototype)");  // Engineer3D.cs
            if (m3 != Model3D)
                Model3D = m3;
            bool vg = DkSwitch(col.Next(24f), ViewGpu, "3D view on the graphics card");  // ProjectionGpu.cs
            if (vg != ViewGpu)
                ViewGpu = vg;
            bool vp = DkSwitch(col.Next(24f), ViewPose, "Models posed on the graphics card");  // GpuModels.cs
            if (vp != ViewPose)
                ViewPose = vp;
            bool wb = DkSwitch(col.Next(24f), WardenBlender, "Blender Warden (3D view)");  // WardenBlender.cs
            if (wb != WardenBlender)
                WardenBlender = wb;
            bool hb = DkSwitch(col.Next(24f), HiveBlender, "Blender Hive bees (3D view)");  // HiveBlender.cs
            if (hb != HiveBlender)
                HiveBlender = hb;
            bool pb = DkSwitch(col.Next(24f), PenumbralBlender, "Blender Penumbral Court (3D view)");  // PenumbralBlender.cs
            if (pb != PenumbralBlender)
                PenumbralBlender = pb;
            bool cb = DkSwitch(col.Next(24f), CultBlender, "Blender cult (3D view)");  // CultBlender.cs
            if (cb != CultBlender)
                CultBlender = cb;
            bool ib = DkSwitch(col.Next(24f), InfallBlender, "Blender Infall (3D view)");  // InfallBlender.cs
            if (ib != InfallBlender)
                InfallBlender = ib;
            bool sb = DkSwitch(col.Next(24f), SquallBlender, "Blender Squall (3D view)");  // SquallBlender.cs
            if (sb != SquallBlender)
                SquallBlender = sb;
            bool mb = DkSwitch(col.Next(24f), CourtBlender, "Blender Masked Court (3D view)");  // CourtBlender.cs
            if (mb != CourtBlender)
                CourtBlender = mb;
            bool qb = DkSwitch(col.Next(24f), QuarryBlender, "Blender Quarry (3D view)");  // QuarryBlender.cs
            if (qb != QuarryBlender)
                QuarryBlender = qb;
            bool lb = DkSwitch(col.Next(24f), LarderBlender, "Blender Larder (3D view)");  // LarderBlender.cs
            if (lb != LarderBlender)
                LarderBlender = lb;
            bool zb = DkSwitch(col.Next(24f), ZombieBlender, "Blender zombies (3D view)");  // ZombieBlender.cs
            if (zb != ZombieBlender)
                ZombieBlender = zb;
            bool hero = DkSwitch(col.Next(24f), HeroBlender, "Blender players and weapons (3D view)");  // HeroBlender.cs
            if (hero != HeroBlender)
                HeroBlender = hero;
            if (DkKey(col.Next(24f), "KATANA MOVES (3D MOCKUP): " + KatanaMoveNames[KatanaMoves].ToUpperInvariant(), KatanaMoves > 0, 11))  // KatanaMoves.cs
                KatanaMoves = (KatanaMoves + 1) % KatanaMoveNames.Length;
            if (DkKey(col.Next(24f), "KATANA TRAIL: " + KatanaTrailNames[KatanaTrail].ToUpperInvariant(), false, 11))
                KatanaTrail = (KatanaTrail + 1) % KatanaTrailNames.Length;
            bool bb = DkSwitch(col.Next(24f), BossBlender, "Blender bosses (3D view)");  // BossBlender.cs
            if (bb != BossBlender)
                BossBlender = bb;
            bool cd = DkSwitch(col.Next(24f), DeskCream, "Cream 3D desk (Blender)");  // DeskCream.cs
            if (cd != DeskCream)
                DeskCream = cd;

            // LABS: the editors.
            DockHead(col.Next(18f), "LABS");
            var l = DkStack.Cells(col.Next(44f), 3, 6f);
            if (DkKey(l[0], "BOSS LAB", false, FxCalm, size: 12, minSize: 9, accent: CrtStyle.Gold, sub: "bots vs a boss", rawSize: true))
                OpenBossLab();  // BossLabUi.cs
            if (DkKey(l[1], "CELL EDITOR", false, FxCalm, size: 12, minSize: 9, accent: CrtStyle.Gold, sub: LayoutEditorsOn ? "room layouts" : "dev builds only", rawSize: true) && LayoutEditorsOn)
                OpenCellEditor();  // CellEditorUi.cs
            if (DkKey(l[2], "UI EDITOR", false, FxCalm, size: 12, minSize: 9, accent: CrtStyle.Gold, sub: "any screen", rawSize: true))
                OpenUiEditor();  // UiEditorUi.cs

            DrawErrorLogKey(col.Next(26f));  // ErrorLogUi.cs
            var foot = col.Next(18f);
            Ui.Fill(new Rect(foot.x, foot.y, foot.width, 1f), CrtStyle.Ink.WithAlpha(0.18f));
            Ui.Label(new Rect(foot.x, foot.y + 2f, foot.width, foot.height - 2f),
                "F1 close   ·   F6 snap   ·   F7 load" + (devKillAllKey ? "   ·   B kill all" : ""), 9, CrtStyle.Desc.WithAlpha(0.8f), TextAnchor.MiddleLeft);
            return col.Used;
        }

        /// A section heading: a small title, a thin rule to the right and an optional hint at its end.
        void DockHead(Rect r, string title, string hint = null)
        {
            r = new Rect(r.x, r.yMax - 14f, r.width, 14f);  // (sits at the bottom: a little air above it)
            Ui.Label(r, title, 10, CrtStyle.Head, TextAnchor.MiddleLeft, true);
            float tw = 10f + title.Length * 7f, hw = hint != null ? 10f + hint.Length * 5.2f : 0f;
            if (r.width - tw - hw > 8f)
                Ui.Fill(new Rect(r.x + tw, r.y + r.height / 2f, r.width - tw - hw, 1f), CrtStyle.Ink.WithAlpha(0.18f));
            if (hint != null)
                Ui.Label(r, hint, 9, CrtStyle.Desc.WithAlpha(0.75f), TextAnchor.MiddleRight);
        }

        /// A named toggle (DkToggle): lit with a tick while it's on. Returns true when pressed.
        bool DockLamp(Rect r, string text, bool on, Color? accent = null) =>
            DkKey(r, text, on, FxCalm, on ? PixelArt.Get("ui_check") : null, size: 12, minSize: 9, accent: accent ?? CrtStyle.Gold, locked: !GUI.enabled, rawSize: true);

        /// The status strip: wave, enemies left, players, frame rate.
        void DrawDockStatus(Rect r)
        {
            DkSub(r);
            if (Event.current.type == EventType.Repaint && Time.unscaledDeltaTime > 0f)
                devFps = devFps <= 0f ? 1f / Time.unscaledDeltaTime : Mathf.Lerp(devFps, 1f / Time.unscaledDeltaTime, 0.05f);
            var c = DkStack.Cells(new Rect(r.x, r.y + 2f, r.width, r.height - 4f), 4, 0f);
            string wave = Mathf.Max(1, game.ShownWave) + (game.Endless ? " ∞" : "/" + game.ShownLastWave);
            DockStat(c[0], "WAVE", wave, CrtStyle.Ink);
            DockStat(c[1], "LEFT", game.Remaining.ToString(), game.Remaining > 0 ? CrtStyle.HudDanger : CrtStyle.Ink);
            DockStat(c[2], "PLAYERS", game.Players.Count.ToString(), CrtStyle.Ink);
            DockStat(c[3], "FPS", devFps > 0f ? Mathf.RoundToInt(devFps).ToString() : "–", devFps > 0f && devFps < 50f ? CrtStyle.Gold : CrtStyle.Head);
            for (int i = 1; i < 4; i++)
                Ui.Fill(new Rect(c[i].x, r.y + 8f, 1f, r.height - 16f), CrtStyle.Ink.WithAlpha(0.15f));
        }

        void DockStat(Rect r, string label, string value, Color c)
        {
            Ui.Label(new Rect(r.x, r.y + 1f, r.width, 12f), label, 9, CrtStyle.Desc, TextAnchor.MiddleCenter, true);
            CrtUi.Text(new Rect(r.x, r.y + 12f, r.width, 22f), value, 17, c, TextAnchor.MiddleCenter, true, FxCalm);
        }

        void DockMessage(Rect inner, string text)
        {
            Ui.Label(new Rect(inner.x, inner.y, inner.width, 60f), text, 13, CrtStyle.Desc, TextAnchor.UpperLeft, false, true);
        }

        // --- Stat editor and the big sheets ------------------------------------------------------------------------

        void DrawDockStats(Rect r, bool host)
        {
            var inner = DockBox(r, "Stat editor");
            if (DkKey(new Rect(r.xMax - 40f, r.y + 6f, 30f, 22f), "x", false, 11))
                devSide = false;
            DrawDevPlayers(inner.x, inner.y, inner.width, inner.yMax);
        }

        void DrawDockSheet(Rect r, bool inMatch)
        {
            string title = devSheet == 8 ? "Error log" : devSheet == 6 ? "Run snapshots" : devSheet == 4 ? "Spawn an upgrade" : devSheet == 7 ? "Spawn items: vectors, gadgets, chests, relics"
                : devSheet == 9 ? "Rooms: piece cards, force open" : "Spawn an enemy";
            var inner = DockBox(r, title);
            if (DkKey(new Rect(r.xMax - 40f, r.y + 6f, 30f, 22f), "x", false, 11))
                devSheet = 0;
            if (devSheet == 8)
                DrawErrorLog(inner);  // ErrorLogUi.cs
            else if (devSheet == 6)
                DrawDevSnapshots(inner, inMatch);  // SnapshotUi.cs
            else if (devSheet == 4)
            {
                if (inMatch) DrawDockUpgrades(inner); else DevNotInMatch(inner, "spawn an upgrade");
            }
            else if (devSheet == 7)
            {
                if (inMatch) DrawDockGadgetsRelics(inner); else DevNotInMatch(inner, "spawn a gadget, chest or relic");  // DevSpawnItems.cs
            }
            else if (devSheet == 9)
            {
                if (inMatch) DrawDockRooms(inner); else DevNotInMatch(inner, "give piece cards or force rooms open");  // DevRoomsUi.cs
            }
            else if (inMatch)
                DrawDockEnemies(inner);
            else
                DevNotInMatch(inner, "spawn an enemy");
        }

        /// The Spawn-an-enemy sheet's enemies: boss factions' first (they're the point of hunts and approaches), then the rest; or the bosses.
        static List<EnemyType> EnemyPalette(bool bosses)
        {
            var list = new List<EnemyType>();
            if (bosses)
            {
                foreach (var t in Defs.Pickable)
                    if (Defs.Get(t).IsBoss)
                        list.Add(t);
                return list;
            }
            foreach (var f in Approaches.All)
                foreach (var m in f.Members)
                    if (!list.Contains(m.Type))
                        list.Add(m.Type);
            foreach (var t in Defs.Pickable)
                if (!Defs.Get(t).IsBoss && !list.Contains(t))
                    list.Add(t);
            return list;
        }

        // --- Spawn an upgrade ---------------------------------------------------------------------------------

        int devUpRarity = -1;     // -1 every rarity
        string devUpFilter = "";
        float devUpScroll;
        int devUpPlayer;          // whose build the list is for (player id)
        string devUpNote = "";

        /// Every upgrade, filtered, as the chest's item for the chosen player: click one and it drops in front of them. Greyed ones
        /// can't be offered to that build (another class, a missing ability or weapon, taken the most times).
        void DrawDockUpgrades(Rect r)
        {
            bool host = session.IsHost;
            var players = new List<Player>(game.Players.Values);
            players.Sort((a, b) => a.Id.CompareTo(b.Id));
            Player who = players.Find(q => q.Id == devUpPlayer) ?? game.Me ?? (players.Count > 0 ? players[0] : null);
            if (who == null)
                return;
            devUpPlayer = who.Id;
            var col = DkStack.Column(r, 8f);
            var top = col.Next(30f);
            devUpFilter = DkField(new Rect(top.x, top.y, 240f, 30f), devUpFilter, 24);
            if (devUpFilter.Length == 0)
                Ui.Label(new Rect(top.x + 10f, top.y, 220f, 30f), "Filter by name or text", 13, new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleLeft);
            float px = top.x + 256f;
            if (players.Count > 1)
                for (int i = 0; i < players.Count; i++)
                {
                    var q = players[i];
                    float pw = Mathf.Min(150f, (top.xMax - px - 6f * (players.Count - 1)) / players.Count);
                    if (DkTintKey(new Rect(px, top.y, pw, 30f), q.Name + (q.Id == game.MyId ? " (you)" : ""), q.Def.Color.ToColor(), q.Id == who.Id, 12))
                        devUpPlayer = q.Id;
                    px += pw + 6f;
                }
            else
                Ui.Label(new Rect(px, top.y, top.xMax - px, 30f), "for " + who.Name + "  ·  " + who.Def.Name, 13, CrtStyle.Desc, TextAnchor.MiddleLeft, true);

            var chips = DkStack.Cells(col.Next(28f), 8, 4f);
            string[] names = { "ALL", "COMMON", "UNCOMMON", "RARE", "VERY RARE", "LEGENDARY", "MOD", "MILESTONE" };
            for (int i = 0; i < 8; i++)
                if (DkTintKey(chips[i], names[i], i == 0 ? (Color?)null : Upgrades.LookColor((CardLook)(i - 1)).ToColor(), devUpRarity == i - 1, 10))
                {
                    devUpRarity = i - 1;
                    devUpScroll = 0f;
                }

            var ids = new List<int>();
            string f = devUpFilter.Trim();
            for (int i = 0; i < Upgrades.All.Length; i++)
            {
                var u = Upgrades.All[i];
                if (u.Unoffered || devUpRarity >= 0 && (int)Upgrades.Look(u) != devUpRarity)
                    continue;
                if (f.Length > 0 && (u.Name + " " + u.Desc).IndexOf(f, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                ids.Add(i);
            }
            ids.Sort((a, b) =>
            {
                int c = Upgrades.Look(Upgrades.All[a]).CompareTo(Upgrades.Look(Upgrades.All[b]));
                return c != 0 ? c : string.Compare(Upgrades.All[a].Name, Upgrades.All[b].Name, StringComparison.Ordinal);
            });
            var list = col.Rest();
            list.height -= 26f;
            DkSub(list);
            const float row = 34f;
            float maxScroll = Mathf.Max(0f, ids.Count * row - list.height + 6f);
            var ev = Event.current;
            if (ev.type == EventType.ScrollWheel && list.Contains(ev.mousePosition))
            {
                devUpScroll = Mathf.Clamp(devUpScroll + ev.delta.y * 24f, 0f, maxScroll);
                ev.Use();
            }
            devUpScroll = Mathf.Clamp(devUpScroll, 0f, maxScroll);
            GUI.BeginGroup(list);
            bool was = GUI.enabled;
            for (int k = 0; k < ids.Count; k++)
            {
                float ry = 3f + k * row - devUpScroll;
                if (ry < -row || ry > list.height)
                    continue;
                int id = ids[k];
                var u = Upgrades.All[id];
                bool ok = host && Upgrades.Available(id, game.OfferFor(who));
                Color rc = Upgrades.ColorOf(u).ToColor();
                var rr = new Rect(4f, ry, list.width - 12f, row - 2f);
                bool hover = ok && rr.Contains(Event.current.mousePosition);
                if (hover)
                    Ui.Fill(rr, rc.WithAlpha(0.16f));
                Ui.Fill(new Rect(rr.x, rr.y + 4f, 3f, rr.height - 8f), rc.WithAlpha(ok ? 1f : 0.35f));
                float a = ok ? 1f : 0.45f;
                Ui.Label(new Rect(rr.x + 12f, rr.y, 190f, rr.height), u.Name, 14, rc.WithAlpha(a), TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(rr.x + 206f, rr.y, rr.width - 310f, rr.height), u.Desc, 11, CrtStyle.Desc.WithAlpha(a), TextAnchor.MiddleLeft);
                string only = Upgrades.FilterNote(u);  // a class or weapon card says whose it is
                string tag = !ok ? (!host ? "host only" : only.Length > 0 ? only + " only" : "not for this build") : only.Length > 0 ? only : Upgrades.TagOf(u);
                Ui.Label(new Rect(rr.xMax - 96f, rr.y, 92f, rr.height), tag, 10, rc.WithAlpha(a), TextAnchor.MiddleRight, true);
                if (ok && Ui.HitArea(rr) && game.DevSpawnLoot(who.Id, id))
                    devUpNote = "Dropped " + u.Name + " in front of " + (who.Id == game.MyId ? "you" : who.Name) + ": walk onto it, F takes it, B scraps it for vectors.";
            }
            GUI.enabled = was;
            GUI.EndGroup();
            if (ids.Count == 0)
                Ui.Label(new Rect(list.x + 12f, list.y + 10f, list.width - 24f, 24f), "Nothing matches.", 13, CrtStyle.Desc);
            Ui.Label(new Rect(r.x, r.yMax - 20f, r.width, 18f), devUpNote.Length > 0 ? devUpNote : ids.Count + " upgrades  ·  click one to drop it like a chest's item (host only; marks the run as a dev run)",
                11, devUpNote.Length > 0 ? CrtStyle.Gold : CrtStyle.Desc);
        }

        // --- Spawn an enemy -----------------------------------------------------------------------------------

        int devEnemyTab;          // 0 enemies, 1 bosses
        int devEnemyCount = 1;
        bool devEnemyElite;
        float devEnemyScroll;
        string devEnemyFilter = "";
        string devEnemyNote = "";
        bool devSpawnerMode;      // a click places a spawner of that enemy instead (Core/DevSpawners.cs)
        int devSpawnerEvery = 1;  // index into Game.DevSpawnerEvery
        int devSpawnerCap = 2;    // index into Game.DevSpawnerCaps

        /// Every enemy (or boss) with its live model: click one to put it in front of you (several with the count keys, tougher with
        /// Elite). Needs a wave under way, and the host.
        void DrawDockEnemies(Rect r)
        {
            bool host = session.IsHost, fighting = game.State == MatchState.Fighting;
            var col = DkStack.Column(r, 8f);
            var top = col.Next(30f);
            string[] tabs = { "ENEMIES", "BOSSES" };
            for (int i = 0; i < 2; i++)
                if (DkChoice(new Rect(top.x + i * 92f, top.y, 88f, 30f), tabs[i], devEnemyTab == i, CrtStyle.Head))
                {
                    devEnemyTab = i;
                    devEnemyScroll = 0f;
                }
            devEnemyFilter = DkField(new Rect(top.x + 196f, top.y, 190f, 30f), devEnemyFilter, 20);
            if (devEnemyFilter.Length == 0)
                Ui.Label(new Rect(top.x + 206f, top.y, 170f, 30f), "Filter by name", 13, new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleLeft);
            float cx = top.x + 400f;
            Ui.Label(new Rect(cx, top.y, 50f, 30f), "COUNT", 10, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            int[] counts = { 1, 3, 5, 10 };
            for (int i = 0; i < counts.Length; i++)
                if (DkChoice(new Rect(cx + 50f + i * 38f, top.y, 34f, 30f), counts[i].ToString(), devEnemyCount == counts[i], CrtStyle.Gold))
                    devEnemyCount = counts[i];
            devEnemyElite = DkSwitch(new Rect(cx + 212f, top.y, top.xMax - cx - 212f, 30f), devEnemyElite, "Elite");

            DrawSpawnerRow(col.Next(30f), host);  // DevSpawnerLook.cs

            var all = EnemyPalette(devEnemyTab == 1);
            var list = new List<EnemyType>();
            string f = devEnemyFilter.Trim();
            foreach (var t in all)
                if (f.Length == 0 || Defs.ListName(t).IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0)
                    list.Add(t);
            var area = col.Rest();
            area.height -= 26f;
            DkSub(area);
            const int cols = 9;
            float gap = 4f, cw = (area.width - 12f - gap * (cols - 1)) / cols, chh = 78f;
            int rowsAll = (list.Count + cols - 1) / cols;
            int rowsVisible = Mathf.Max(1, Mathf.FloorToInt((area.height - 8f + gap) / (chh + gap)));
            var ev = Event.current;
            if (ev.type == EventType.ScrollWheel && area.Contains(ev.mousePosition))
            {
                devEnemyScroll += ev.delta.y > 0 ? 1 : -1;
                ev.Use();
            }
            devEnemyScroll = Mathf.Clamp(devEnemyScroll, 0, Mathf.Max(0, rowsAll - rowsVisible));
            int first = (int)devEnemyScroll * cols;
            var cells = new List<KeyValuePair<EnemyType, Rect>>();
            bool spawnerMode = devSpawnerMode;
            bool canSpawn = host && (fighting || spawnerMode && game.State != MatchState.Idle);
            for (int i = first; i < list.Count && i < first + rowsVisible * cols; i++)
            {
                int k = i - first;
                var cell = new Rect(area.x + 6f + (k % cols) * (cw + gap), area.y + 4f + (k / cols) * (chh + gap), cw, chh);
                bool hover = canSpawn && cell.Contains(ev.mousePosition);
                bool boss = Defs.Get(list[i]).IsBoss;
                if (spawnerMode && boss)
                    hover = false;
                Color tint = boss ? CrtStyle.Danger : Approaches.Of(list[i]) != null ? CrtStyle.Gold : CrtStyle.Ink;
                Ui.Fill(cell, tint.WithAlpha(hover ? 0.16f : 0.05f));
                CrtKit.Frame(cell, 1f, tint.WithAlpha(hover ? 0.8f : 0.25f));
                Ui.Label(new Rect(cell.x, cell.yMax - 15f, cell.width, 13f), Defs.ListName(list[i]), 9, canSpawn ? CrtStyle.Body : CrtStyle.Desc, TextAnchor.MiddleCenter);
                cells.Add(new KeyValuePair<EnemyType, Rect>(list[i], cell));
                bool hitCell = canSpawn && Ui.HitArea(cell);
                if (hitCell && spawnerMode)
                {
                    if (boss)
                        devEnemyNote = "Bosses can't have a spawner.";
                    else
                        devEnemyNote = game.DevPlaceSpawner(game.MyId, list[i], Game.DevSpawnerEvery[devSpawnerEvery], Game.DevSpawnerCaps[devSpawnerCap], devEnemyElite) > 0
                            ? "Placed a spawner of " + Defs.ListName(list[i]) + " in front of you: one every " + Game.DevSpawnerEvery[devSpawnerEvery] + " s while a wave is on, up to " + Game.DevSpawnerCaps[devSpawnerCap] + " alive."
                            : game.DevSpawners.Count >= Game.DevSpawnerMax ? "That's the most spawners at once (" + Game.DevSpawnerMax + "): clear some first." : "Couldn't place it.";
                }
                else if (hitCell)
                {
                    int n = game.DevSpawnEnemy(game.MyId, list[i], boss ? 1 : devEnemyCount, devEnemyElite && !boss);
                    devEnemyNote = n > 0 ? "Spawned " + (n > 1 ? n + " " : "") + Defs.ListName(list[i]) + " in front of you." : "Couldn't spawn it.";
                }
            }
            if (BeginUiGl())
            {
                foreach (var kv in cells)
                {
                    UiClip(kv.Value);
                    DrawEnemyPreview(kv.Key, new V2(kv.Value.center.x, kv.Value.y + 30f), 40f, Time.unscaledTime, kv.Value.Contains(ev.mousePosition));
                }
                EndUiGl();
            }
            if (rowsAll > rowsVisible)
                Ui.Label(new Rect(area.xMax - 110f, area.yMax + 6f, 104f, 16f), "scroll " + ((int)devEnemyScroll + 1) + "/" + (rowsAll - rowsVisible + 1), 10, CrtStyle.Desc, TextAnchor.MiddleRight);
            string idle = !host ? "Only the host can spawn enemies." : spawnerMode && game.State != MatchState.Idle ? list.Count + " " + (devEnemyTab == 1 ? "bosses (no spawners)" : "enemies") + "  ·  click one to place a spawner of it in front of you" : !fighting ? "Start a wave first: enemies can only be spawned while one is under way." : list.Count + " " + (devEnemyTab == 1 ? "bosses" : "enemies") + "  ·  click one to put it in front of you (marks the run as a dev run)";
            Ui.Label(new Rect(r.x, r.yMax - 20f, r.width - 120f, 18f), devEnemyNote.Length > 0 && canSpawn ? devEnemyNote : idle, 11, devEnemyNote.Length > 0 && canSpawn ? CrtStyle.Gold : CrtStyle.Desc);
        }

    }
}