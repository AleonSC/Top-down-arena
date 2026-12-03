using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The UI Editor (F1 > LABS > UI EDITOR, Docs/UiEditor.md): pick a screen and change it live. SAMPLE shows the Wave cleared
    /// window with made-up data (party, statuses, pieces, chests, tab); LIVE edits whatever screen is up behind it. In EDIT, the
    /// parts the screen noted (`TRect`, UiTuneDraw.cs) get dashed outlines: drag to move, corners to resize, the tally's column
    /// handles sideways; your own elements (`UiDoc`) the same. PLAY lets the clicks through to try it. Left: the screen's parts,
    /// your elements (eye, lock, order) and the palette to add one; right: the inspector (a part's box, an element's words, look,
    /// anchor, action and show rule, or with nothing picked every number, switch and word the screen reads). SAVE writes UiEdits.txt
    /// (Tools/UiEdits/fold.py bakes it in). Keys: arrows nudge (Shift 10), Del, Ctrl+Z / Y / C / V / D, H hides the panels.
    public partial class ArenaApp
    {
        UiScreen screenUiEd;
        bool uiEdOpen => screenUiEd != null && screenUiEd.IsOpen;

        static readonly string[] UiEdScreens = { "wc", "hud", "pick", "shop", "lobby", "menu" };
        static readonly string[] UiEdScreenNames = { "Wave cleared", "Corner HUD", "Upgrade picker", "Shop", "Lobby", "Pause & settings" };
        static readonly int[] UiEdGrids = { 1, 2, 5, 10 };

        int uiedScreen;
        bool uiedSample = true;            // the Wave cleared window with made-up data (else LIVE: the screen behind)
        bool uiedPlay;                     // clicks go to the screen (try it), not the editor
        int uiedGrid = 2;                  // index in UiEdGrids
        bool uiedPanels = true;
        bool uiedHelp;
        string uiedSel;                    // the picked part's key
        int uiedSelEl = -1;                // ...or element's id
        string uiedSelCol;                 // ...or column's key
        UiElKind uiedAddKind;
        bool uiedAdding;                   // the next drag on the canvas makes a uiedAddKind
        int uiedDrag;                      // 0 none, 1 move, 2 resize (uiedCorner), 3 a column, 4 drawing a new element
        int uiedCorner;
        Vector2 uiedGrab;
        UiBox uiedStart;
        readonly List<UiBox> uiedGroupStart = new List<UiBox>();
        float uiedStartCol;
        string uiedMoveX, uiedMoveY;       // a part with no box of its own moves by its "<key>.x" / "<key>.y" numbers
        int uiedDrop;                      // the open dropdown: 0 none, 1 screen, 2 anchor, 3 action
        Rect uiedDropRect;
        float uiedScrollL, uiedScrollR;
        string uiedNote = "";
        string uiedSavedText;
        UiEl uiedClip;

        struct UiEdState
        {
            public UiTune.Snap T;
            public List<UiEl> E;
        }

        readonly List<UiEdState> uiedUndo = new List<UiEdState>();
        readonly List<UiEdState> uiedRedo = new List<UiEdState>();
        string uiedLastPushSrc;
        float uiedLastPushAt;

        const float UiEdTop = 40f, UiEdSideW = 224f;

        string UiEdPrefix => UiEdScreens[uiedScreen] + ".";
        /// The screens SAMPLE can draw from made-up data (the lobby is always LIVE: it's one key away).
        static bool UiEdHasSample(string screen) => screen != "lobby";
        bool UiEdSampleNow => uiedSample && UiEdHasSample(UiEdScreens[uiedScreen]);
        int uiedMenuWin;  // SAMPLE of the Esc menu: 0 its list, 1 Settings, 2 How to play, 3 Records, 4 the Quit question
        static readonly string[] UiEdMenuWins = { "MENU", "SETTINGS", "HOW TO", "RECORDS", "QUIT" };

        void OpenUiEditor()
        {
            InitScreens();
            devMenuOpen = false;
            uiedUndo.Clear();
            uiedRedo.Clear();
            uiedSel = null;
            uiedSelEl = -1;
            uiedSelCol = null;
            uiedDrag = 0;
            uiedDrop = 0;
            uiedAdding = false;
            uiedPlay = false;
            uiedSavedText = UiEdits.Serialize();
            uiedNote = "";
            // LIVE straight away when the screen behind is one of the editable ones.
            if (session.Screen == AppScreen.Lobby)
            {
                uiedScreen = Array.IndexOf(UiEdScreens, "lobby");
                uiedSample = false;
            }
            OpenScreen(screenUiEd);
        }

        /// Esc: closes the open list, then the add tool, then the pick, then the editor.
        bool UiEdEsc()
        {
            if (uiedDrop != 0) { uiedDrop = 0; return true; }
            if (uiedAdding) { uiedAdding = false; return true; }
            if (uiedHelp) { uiedHelp = false; return true; }
            if (uiedSel != null || uiedSelEl >= 0 || uiedSelCol != null) { UiEdPick(null, -1, null); return true; }
            return false;
        }

        void UiEdPick(string part, int el, string col)
        {
            uiedSel = part;
            uiedSelEl = el;
            uiedSelCol = col;
            uiedScrollR = 0f;
            GUIUtility.keyboardControl = 0;
        }

        bool UiEdDirty => uiedSavedText != null && UiEdits.Serialize() != uiedSavedText;

        // --- Undo ------------------------------------------------------------------------------------------------------

        /// Keep the state before a change. Changes from the same source within a moment (a held stepper, typing) are one step.
        void UiEdPush(string src)
        {
            float now = Time.unscaledTime;
            if (src != null && src == uiedLastPushSrc && now - uiedLastPushAt < 0.8f)
            {
                uiedLastPushAt = now;
                return;
            }
            uiedLastPushSrc = src;
            uiedLastPushAt = now;
            uiedUndo.Add(new UiEdState { T = UiTune.Take(), E = UiDoc.Copy() });
            if (uiedUndo.Count > 80)
                uiedUndo.RemoveAt(0);
            uiedRedo.Clear();
        }

        void UiEdUndo(bool redo)
        {
            var from = redo ? uiedRedo : uiedUndo;
            var to = redo ? uiedUndo : uiedRedo;
            if (from.Count == 0)
                return;
            to.Add(new UiEdState { T = UiTune.Take(), E = UiDoc.Copy() });
            var s = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            UiTune.Restore(s.T);
            UiDoc.Restore(s.E);
            uiedLastPushSrc = null;
            if (uiedSelEl >= 0 && UiDoc.Find(uiedSelEl) == null)
                uiedSelEl = -1;
        }

        void UiEdSave()
        {
            try
            {
                // in the Unity editor, straight into the code (UiEdits.Generated.cs), so a build has it; in a build, the file
                if (Application.isEditor)
                    UiEdits.Bake(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), UiEditPath);
                else
                    UiEdits.Save(UiEditPath);
                uiedSavedText = UiEdits.Serialize();
                uiedNote = "Saved " + UiTune.EditCount + " change" + (UiTune.EditCount == 1 ? "" : "s") + " and " + UiDoc.All.Count + " element" + (UiDoc.All.Count == 1 ? "" : "s") + " to "
                    + (Application.isEditor ? "UiEdits.Generated.cs" : UiEdits.FileName) + ".";
            }
            catch (Exception e)
            {
                uiedNote = "Couldn't write the file: " + e.Message;
            }
        }

        void UiEdRevert()
        {
            UiEdPush(null);
            UiEdits.Read(uiedSavedText.Split('\n'));
            uiedNote = "Back to the last save.";
            if (uiedSelEl >= 0 && UiDoc.Find(uiedSelEl) == null)
                uiedSelEl = -1;
        }

        // --- The made-up Wave cleared break (SAMPLE) ------------------------------------------------------------------

        Session uiedSampleSession;
        string uiedSampleKey;
        int uiedParty = 3, uiedPieces = 2, uiedChests = 2, uiedWave = 4;
        string uiedStatus = "-p-";
        bool uiedAwards = true, uiedBuildRound = true;
        // the box's own state while the sample is drawn (the real break's is kept aside)
        int sampleStep;
        bool sampleMin, sampleSawBuild;

        string UiEdSampleKeyNow() => uiedParty + "/" + uiedPieces + "/" + uiedChests + "/" + uiedWave + "/" + uiedStatus + "/" + uiedAwards + "/" + uiedBuildRound;

        /// The made-up game behind SAMPLE: a private match (no network) in the break after a wave, with the sample's party.
        Game UiEdSampleGame()
        {
            string key = UiEdSampleKeyNow();
            if (uiedSampleSession != null && key == uiedSampleKey)
                return uiedSampleSession.Game;
            uiedSampleKey = key;
            try
            {
                if (uiedSampleSession != null)
                    uiedSampleSession.Leave("");
                uiedSampleSession = null;
                var s = new Session();
                s.Game.ProfileOverride = new Profile();  // (a throwaway profile: the sample never touches yours)
                s.HostOffline(Role.Tank, Kit.Soldier, 0, 0, uiedParty - 1);
                var g = s.Game;
                g.HostStart();
                if (uiedBuildRound)
                    g.Diff.Set(DiffKnob.ArenaExpanding, 1f);
                g.State = MatchState.Intermission;
                g.Wave = uiedWave;
                g.StateTimer = 7f;
                g.ExpandOpen = uiedBuildRound;
                var rep = new WaveSummary { Wave = g.Wave, ClearTime = 42f, ScoreGain = 120 };
                var ids = new List<int>(g.Players.Keys);
                ids.Sort();
                string[] names = { "Nova", "Rook", "Sable" };
                for (int i = 0; i < ids.Count; i++)
                {
                    var p = g.Players[ids[i]];
                    p.Name = names[i % 3];
                    p.Offer = null;  // (the starting piece pick HostStart dealt)
                    p.Offering = OfferKind.LevelUp;
                    p.PendingPicks = 0;
                    rep.Lines.Add(new WaveLine { Id = p.Id, Kills = new[] { 18, 21, 13 }[i % 3], Damage = new[] { 2140f, 2880f, 1310f }[i % 3], Taken = new[] { 0f, 96f, 22f }[i % 3],
                        Awards = !uiedAwards ? WaveAward.None : new[] { WaveAward.Untouched, WaveAward.MostDamage | WaveAward.MostKills, WaveAward.Reviver }[i % 3] });
                    char c = i < uiedStatus.Length ? uiedStatus[i] : '-';
                    p.Break = (BreakStatus)Math.Max(0, "-pbslr".IndexOf(c));
                    p.Ready = c == 'r';
                    p.AutoReady = false;
                    for (int k = 0; k < p.Hand.Length; k++)
                        p.Hand[k] = 0;
                }
                var me = g.Me;
                var cards = new[] { Expansion.MakePieceCard(PieceShape.Mono), Expansion.MakePieceCard(PieceShape.Domino), Expansion.MakePieceCard(PieceShape.TriL), PieceCard.Shop, Expansion.MakePieceCard(PieceShape.TetT), PieceCard.Medic };
                for (int k = 0; k < uiedPieces && k < me.Hand.Length; k++)
                    me.Hand[k] = (int)cards[k];
                var ckinds = new[] { ChestKind.Upgrade, ChestKind.Vector, ChestKind.Buildable, ChestKind.Piece, ChestKind.Upgrade, ChestKind.Vector };
                var cspots = new[] { new V2(1750f, 200f), new V2(150f, 1100f), new V2(1700f, 1150f), new V2(-250f, 300f), new V2(900f, -250f), new V2(1850f, 650f) };
                for (int k = 0; k < uiedChests && k < cspots.Length; k++)
                    g.AddProp(PropKind.Chest, cspots[k]).Chest = ckinds[k];
                me.Vectors = 112;
                rep.Chests = 2;
                foreach (var l in rep.Lines)
                {
                    l.Vectors = 46; l.Elites = 2; l.Levels = l.Id == me.Id ? 1 : 0;
                }
                var kinds = new[] { EnemyType.Swarmer, EnemyType.Grunt, EnemyType.TaserGuard, EnemyType.Shiv, EnemyType.Brute };
                for (int k = 0; k < kinds.Length; k++)
                    rep.Kinds.Add(new WaveKill { Type = kinds[k], Count = new[] { 9, 6, 3, 2, 1 }[k] });
                g.WaveReport = rep;
                uiedSampleSession = s;
                return g;
            }
            catch (Exception e)
            {
                uiedNote = "The sample couldn't be made: " + e.Message;
                uiedSampleSession = null;
                return null;
            }
        }

        /// Draws the picked screen from the made-up game (the Wave cleared box keeps its own tab and strip state, the real break's kept aside).
        void UiEdDrawSample()
        {
            float alphaWas = Ui.Alpha;
            var colorWas = GUI.color;
            try { UiEdDrawSampleIn(); }
            finally
            {
                Ui.Alpha = alphaWas;
                GUI.color = colorWas;
                cabEdgeVis = 0f;  // (the menu sample's soft screen edges: the editor isn't in the cabinet)
            }
        }

        void UiEdDrawSampleIn()
        {
            string screen = UiEdScreens[uiedScreen];
            if (screen == "menu")
            {
                UiEdDrawMenuSample();
                return;
            }
            var g = UiEdSampleGame();
            if (g == null || g.Me == null)
                return;
            var me = g.Me;
            var realGame = game;
            var realSession = session;
            int step = wcStep; bool min = wcMin, saw = wcSawBuild; float born = wcBorn; int wave = wcWave;
            string offerWas = shownOffer; int selWas = selectedCard;
            shownOffer = sampleShownOffer;  // (the picker's own "cards seen", so its opening plays once, not every frame)
            if (screen != "pick")
                me.Offer = null;  // (one screen at a time: the cards would hide the box)
            g.ShopOpen = screen == "shop";
            int modeWas = hudMode; float miniWas = miniT;
            game = g;
            session = uiedSampleSession;
            wcStep = sampleStep; wcMin = sampleMin; wcSawBuild = sampleSawBuild;
            wcBorn = Time.unscaledTime - 5f;
            wcWave = g.Wave;
            try
            {
                Ui.Fill(new Rect(0f, 0f, W, H), CrtStyle.DeepShade.WithAlpha(0.82f));  // (the screen behind, out of the way)
                if (screen == "wc")
                {
                    if (!DrawWaveCleared(me, ""))
                        Ui.Label(new Rect(0f, 300f, W, 30f), "The sample's box isn't up (" + uiedNote + ")", 16, CrtStyle.Dim, TextAnchor.MiddleCenter, true);
                }
                else if (screen == "hud")
                {
                    hudMode = HudCorner;
                    miniT = 1f;
                    DrawMiniHud(me);
                }
                else if (screen == "pick")
                {
                    if (me.Offer == null)
                        me.Offer = UiEdSampleCards(g, 3, 0);
                    SyncSelection(me);
                    offerShownAt = Time.unscaledTime - 10f;  // (settled: the opening isn't what's being edited)
                    introFull = false;
                    selectedCard = sampleCard;
                    DrawUpgradePicker(me);
                    sampleCard = selectedCard;
                }
                else if (screen == "shop")
                {
                    if (me.ShelfLen == 0)
                    {
                        var cards = UiEdSampleCards(g, 4, 3);
                        for (int i = 0; i < cards.Length && i < me.Shelf.Length; i++)
                            me.Shelf[i] = cards[i];
                        me.ShelfLen = cards.Length;
                    }
                    DrawShop(me, Time.unscaledTime);
                }
            }
            finally
            {
                sampleStep = wcStep; sampleMin = wcMin; sampleSawBuild = wcSawBuild;
                game = realGame;
                session = realSession;
                wcStep = step; wcMin = min; wcSawBuild = saw; wcBorn = born; wcWave = wave;
                sampleShownOffer = shownOffer;
                shownOffer = offerWas; selectedCard = selWas;
                hudMode = modeWas; miniT = miniWas;
            }
        }

        int sampleCard = 1;  // the picker sample's picked card
        string sampleShownOffer = "";

        /// `n` upgrade cards you could be offered, skipping the first `skip` (the picker's cards, the shop's shelf).
        static int[] UiEdSampleCards(Game g, int n, int skip)
        {
            var l = new List<int>();
            var ctx = g.OfferFor(g.Me);
            for (int i = 0; i < Upgrades.All.Length && l.Count < n; i++)
                if (Upgrades.Available(i, ctx) && skip-- <= 0)
                    l.Add(i);
            return l.ToArray();
        }

        /// The pause menu (or its Settings window) as it opens over a run, settled; drawn only, so nothing on it can be pressed.
        void UiEdDrawMenuSample()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            float openWas = winOpenAt, closeWas = winCloseK, freezeWas = winFreeze, inWas = cabWinInAt, outWas = cabWinOutAt;
            bool setWas = pauseSettings, howWas = pauseHowTo, recWas = pauseRecords, quitWas = pauseConfirmLobby, winWas = cabWin, noHit = Ui.NoHit;
            int kindWas = cabKind;
            winOpenAt = WinNow - 10f;
            winCloseK = 0f;
            winFreeze = 0f;
            pauseSettings = uiedMenuWin == 1;
            pauseHowTo = uiedMenuWin == 2;
            pauseRecords = uiedMenuWin == 3;
            pauseConfirmLobby = uiedMenuWin == 4;
            cabWin = uiedMenuWin == 1 || uiedMenuWin == 2;  // (Settings with its section out, How to play's window; Records draws its own)
            cabKind = uiedMenuWin == 1 ? 1 : uiedMenuWin == 2 ? 2 : 0;
            cabWinInAt = WinNow - 10f;
            cabWinOutAt = -1f;
            string keyWas = drawerKey;
            drawerKey = uiedMenuWin == 3 ? "pause-profile" : "pause";  // (the menu's own key: drawing it doesn't count as a new window and close the sample's)
            Ui.NoHit = true;
            var oldAccent = CrtStyle.Accent;
            try
            {
                Ui.Fill(new Rect(0f, 0f, W, H), CrtStyle.DeepShade.WithAlpha(0.82f));
                docking = true;
                CrtStyle.Accent = ModeColor();
                DrawPauseWindow();
                docking = false;
                CrtStyle.Accent = oldAccent;
                DrawMenuUiLayer();  // (while the sample's window flags hold: each window's own elements)
            }
            finally
            {
                CrtStyle.Accent = oldAccent;
                docking = false;
                winOpenAt = openWas; winCloseK = closeWas; winFreeze = freezeWas;
                pauseSettings = setWas; pauseHowTo = howWas; pauseRecords = recWas; pauseConfirmLobby = quitWas;
                cabWin = winWas; cabKind = kindWas; cabWinInAt = inWas; cabWinOutAt = outWas;
                drawerKey = keyWas;
                Ui.NoHit = noHit;
            }
        }

        // --- The window ------------------------------------------------------------------------------------------------

        Rect UiEdLeft => new Rect(0f, UiEdTop, UiEdSideW, H - UiEdTop);
        Rect UiEdRight => new Rect(W - UiEdSideW, UiEdTop, UiEdSideW, H - UiEdTop);

        bool UiEdOverPanels(Vector2 m) => m.y < UiEdTop || uiedPanels && !uiedPlay && (UiEdLeft.Contains(m) || UiEdRight.Contains(m))
            || uiedDrop != 0 && DkDropListRect(uiedDropRect, UiEdDropItems().Length, false).Contains(m);

        void DrawUiEditor()
        {
            // An open dropdown's list takes its click first.
            if (uiedDrop != 0)
            {
                var items = UiEdDropItems();
                int hit = DkDropClick(uiedDropRect, items.Length, false);
                if (hit >= 0)
                    UiEdDropPicked(hit);
                if (hit != -1)
                    uiedDrop = 0;
            }
            if (UiEdSampleNow && (uiedPlay && UiEdScreens[uiedScreen] != "menu" || Event.current.type == EventType.Repaint))
                UiEdDrawSample();  // (the pause menu's sample is the real menu: drawn only, never clicked)
            if (!uiedPlay)
            {
                UiEdCanvas();
                if (uiedPanels)
                {
                    UiEdLayers(UiEdLeft);
                    UiEdInspector(UiEdRight);
                }
                UiEdKeys();
            }
            UiEdTopBar();
            if (uiedHelp)
                UiEdHelp();
            if (uiedDrop != 0)
            {
                var items = UiEdDropItems();
                DkDropList(uiedDropRect, items, UiEdDropSel(), false);
            }
        }

        string[] UiEdDropItems()
        {
            if (uiedDrop == 1)
                return UiEdScreenNames;
            if (uiedDrop == 2)
                return UiEdAnchors().ToArray();
            if (uiedDrop == 3)
            {
                var l = new string[UiActions.All.Length];
                for (int i = 0; i < l.Length; i++)
                    l[i] = UiActions.All[i][0].Length == 0 ? "(none)" : UiActions.All[i][0];
                return l;
            }
            return new string[0];
        }

        int UiEdDropSel()
        {
            var e = UiDoc.Find(uiedSelEl);
            if (uiedDrop == 1)
                return uiedScreen;
            if (uiedDrop == 2 && e != null)
                return Mathf.Max(0, UiEdAnchors().IndexOf(e.Anchor.Length == 0 ? "(screen)" : e.Anchor));
            if (uiedDrop == 3 && e != null)
                for (int i = 0; i < UiActions.All.Length; i++)
                    if (UiActions.All[i][0] == e.Action)
                        return i;
            return 0;
        }

        void UiEdDropPicked(int i)
        {
            var e = UiDoc.Find(uiedSelEl);
            if (uiedDrop == 1 && i != uiedScreen)
            {
                uiedScreen = i;
                UiEdPick(null, -1, null);
                uiedSample = UiEdHasSample(UiEdScreens[i]);
            }
            else if (uiedDrop == 2 && e != null)
            {
                string a = UiEdAnchors()[i];
                a = a == "(screen)" ? "" : a;
                if (a != e.Anchor)
                {
                    UiEdPush(null);
                    Rect was;
                    bool had = UiElRect(e, out was);
                    e.Anchor = a;
                    UiPart p;
                    if (had)  // keep it where it is on screen
                    {
                        e.X = was.x - (a.Length > 0 && UiPartLive(a, out p) ? p.R.x : 0f);
                        e.Y = was.y - (a.Length > 0 && UiPartLive(a, out p) ? p.R.y : 0f);
                    }
                    UiDoc.Touch();
                }
            }
            else if (uiedDrop == 3 && e != null)
            {
                UiEdPush(null);
                e.Action = UiActions.All[i][0];
                UiDoc.Touch();
            }
        }

        /// The anchors an element on this screen can take: the screen, or any part it noted.
        List<string> UiEdAnchors()
        {
            var l = new List<string> { "(screen)" };
            foreach (var k in UiEdPartKeys())
                l.Add(k);
            return l;
        }

        /// This screen's parts (every one noted so far, live or not), sorted.
        List<string> UiEdPartKeys()
        {
            var l = new List<string>();
            string pre = UiEdPrefix;
            foreach (var k in uiParts.Keys)
                if (k.StartsWith(pre, StringComparison.Ordinal))
                    l.Add(k);
            l.Sort(string.CompareOrdinal);
            return l;
        }

        float UiEdSnap(float v)
        {
            float g = UiEdGrids[uiedGrid];
            return Mathf.Round(v / g) * g;
        }

        // --- The top bar ----------------------------------------------------------------------------------------------

        void UiEdTopBar()
        {
            var bar = new Rect(0f, 0f, W, UiEdTop - 4f);
            Ui.Fill(bar, CrtStyle.Bg.WithAlpha(0.96f));
            Ui.Fill(new Rect(0f, bar.yMax, W, 1f), CrtStyle.Gold.WithAlpha(0.6f));
            var row = DkStack.Row(new Rect(8f, 4f, W - 16f, 28f), 6f);
            DkTitle(row.Next(104f), "UI EDITOR", 16, CrtStyle.Gold);
            var sr = row.Next(170f);
            if (DkDrop(sr, UiEdScreenNames[uiedScreen], uiedDrop == 1, FxCalm))
            {
                uiedDrop = uiedDrop == 1 ? 0 : 1;
                uiedDropRect = sr;
            }
            bool wc = UiEdHasSample(UiEdScreens[uiedScreen]);
            var src = DkStack.Cells(row.Next(150f), 2, 4f);
            bool was = GUI.enabled;
            GUI.enabled = was && wc;
            if (DkChoice(src[0], "SAMPLE", UiEdSampleNow, CrtStyle.Gold))
                uiedSample = true;
            GUI.enabled = was;
            if (DkChoice(src[1], "LIVE", !UiEdSampleNow, CrtStyle.Gold))
                uiedSample = false;
            var md = DkStack.Cells(row.Next(130f), 2, 4f);
            if (DkChoice(md[0], "EDIT", !uiedPlay, null))
                uiedPlay = false;
            if (DkChoice(md[1], "PLAY", uiedPlay, null))
            {
                uiedPlay = true;
                uiedDrag = 0;
                uiedAdding = false;
            }
            if (DkKey(row.Next(78f), "GRID " + UiEdGrids[uiedGrid]))
                uiedGrid = (uiedGrid + 1) % UiEdGrids.Length;
            GUI.enabled = was && uiedUndo.Count > 0;
            if (DkKey(row.Next(58f), "UNDO"))
                UiEdUndo(false);
            GUI.enabled = was && uiedRedo.Count > 0;
            if (DkKey(row.Next(58f), "REDO"))
                UiEdUndo(true);
            GUI.enabled = was;
            if (DkKey(row.Next(78f), uiedPanels ? "PANELS" : "PANELS ·", uiedPanels))
                uiedPanels = !uiedPanels;
            if (DkKey(row.Next(34f), "?", uiedHelp))
                uiedHelp = !uiedHelp;
            bool dirty = UiEdDirty;
            GUI.enabled = was && dirty;
            if (DkDangerKey(row.Next(78f), "REVERT"))
                UiEdRevert();
            GUI.enabled = was;
            if (DkGoldKey(row.Next(78f), dirty ? "SAVE *" : "SAVE"))
                UiEdSave();
            var rest = row.Rest();
            if (DkKey(new Rect(rest.xMax - 30f, rest.y, 30f, rest.height), "x"))
                CloseScreen(screenUiEd);
            string note = uiedAdding ? "Drag on the screen to place a new " + uiedAddKind.ToString().ToUpperInvariant() + "  (ESC  CANCEL)"
                : uiedPlay ? "PLAY: the screen takes the clicks" : uiedNote;
            Ui.Label(new Rect(rest.x + 4f, rest.y, rest.width - 40f, rest.height), note, 11, uiedAdding ? CrtStyle.Gold : CrtStyle.Dim, TextAnchor.MiddleLeft, true);
        }

        // --- The canvas ----------------------------------------------------------------------------------------------

        /// The outlines and handles over the screen, and the mouse on it.
        void UiEdCanvas()
        {
            var e = Event.current;
            var m = e.mousePosition;
            string pre = UiEdPrefix;
            bool repaint = e.type == EventType.Repaint;
            var gold = CrtStyle.Gold;
            var ink = CrtStyle.Ink;

            // Parts: a dashed outline each (the picked one gold, with its corners).
            if (repaint)
            {
                foreach (var kv in uiParts)
                {
                    if (!kv.Key.StartsWith(pre, StringComparison.Ordinal) || kv.Value.Frame < Time.frameCount - 2)
                        continue;
                    bool sel = kv.Key == uiedSel;
                    var r = kv.Value.R;
                    CrtKit.Dashed(r, sel ? 2f : 1f, sel ? gold : ink.WithAlpha(UiTune.IsEdited(kv.Key) ? 0.75f : 0.35f));
                    if (sel)
                        UiEdHandles(r, kv.Value.FixedH, gold, kv.Key.Substring(pre.Length), UiEdIsBox(kv.Key));
                }
                foreach (var kv in uiCols)
                {
                    if (!kv.Key.StartsWith(pre, StringComparison.Ordinal) || kv.Value.Frame < Time.frameCount - 2)
                        continue;
                    bool sel = kv.Key == uiedSelCol;
                    var c = kv.Value;
                    Ui.Fill(new Rect(c.X - 0.5f, c.Y0, 1f, c.Y1 - c.Y0), (sel ? gold : CrtStyle.Head).WithAlpha(sel ? 0.9f : 0.35f));
                    Ui.Fill(new Rect(c.X - 4f, c.Y0 - 8f, 8f, 8f), sel ? gold : CrtStyle.Head.WithAlpha(0.8f));  // the grip on top
                }
                foreach (var el in UiDoc.For(UiEdScreens[uiedScreen]))
                {
                    Rect r;
                    if (el.Hidden || !UiElRect(el, out r))
                        continue;
                    bool sel = el.Id == uiedSelEl;
                    CrtKit.Frame(r, sel ? 2f : 1f, sel ? gold : CrtStyle.Head.WithAlpha(0.45f));
                    if (sel)
                        UiEdHandles(r, false, gold, el.Kind.ToString().ToUpperInvariant(), true);
                }
                if (uiedDrag == 4)
                    CrtKit.Dashed(UiEdDragRect(m), 2f, gold);
            }

            // The mouse.
            if (e.type == EventType.MouseDown && e.button == 0 && !UiEdOverPanels(m))
            {
                GUIUtility.keyboardControl = 0;
                uiedGrab = m;
                if (uiedAdding)
                {
                    uiedDrag = 4;
                    e.Use();
                    return;
                }
                // The picked thing's corners first, then columns' grips, then elements (top first), then the smallest part.
                Rect sr;
                bool fixedH;
                if (UiEdSelRect(out sr, out fixedH))
                {
                    int corner = UiEdCornerAt(sr, m, fixedH);
                    if (corner >= 0)
                    {
                        UiEdBeginDrag(2, corner);
                        e.Use();
                        return;
                    }
                }
                foreach (var kv in uiCols)
                    if (kv.Key.StartsWith(pre, StringComparison.Ordinal) && kv.Value.Frame >= Time.frameCount - 2
                        && Mathf.Abs(m.x - kv.Value.X) <= 4f && m.y >= kv.Value.Y0 - 10f && m.y <= kv.Value.Y1)
                    {
                        UiEdPick(null, -1, kv.Key);
                        UiEdPush(null);
                        uiedStartCol = UiTune.F(kv.Key, 0f);
                        uiedDrag = 3;
                        e.Use();
                        return;
                    }
                var els = UiDoc.For(UiEdScreens[uiedScreen]);
                for (int i = els.Count - 1; i >= 0; i--)
                {
                    Rect r;
                    if (els[i].Hidden || els[i].Locked || !UiElRect(els[i], out r) || !r.Contains(m))
                        continue;
                    UiEdPick(null, els[i].Id, null);
                    UiEdBeginDrag(1, 0);
                    e.Use();
                    return;
                }
                string best = null;
                float area = float.MaxValue;
                foreach (var kv in uiParts)
                {
                    if (!kv.Key.StartsWith(pre, StringComparison.Ordinal) || kv.Value.Frame < Time.frameCount - 2 || !kv.Value.R.Contains(m))
                        continue;
                    float a = kv.Value.R.width * kv.Value.R.height;
                    if (a < area)
                    {
                        area = a;
                        best = kv.Key;
                    }
                }
                UiEdPick(best, -1, null);
                if (best != null)
                    UiEdBeginDrag(1, 0);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && uiedDrag != 0)
            {
                UiEdDragTo(m, e.shift);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && uiedDrag != 0)
            {
                if (uiedDrag == 4)
                    UiEdCreate(UiEdDragRect(m));
                uiedDrag = 0;
                e.Use();
            }
        }

        /// The picked part's or element's rect on screen.
        bool UiEdSelRect(out Rect r, out bool fixedH)
        {
            fixedH = false;
            r = default(Rect);
            UiPart p;
            if (uiedSel != null && UiPartLive(uiedSel, out p))
            {
                r = p.R;
                fixedH = p.FixedH;
                return UiEdIsBox(uiedSel);  // (a part with no box has no corners to drag)
            }
            var el = UiDoc.Find(uiedSelEl);
            return el != null && UiElRect(el, out r);
        }

        static void UiEdHandles(Rect r, bool fixedH, Color c, string label, bool corners)
        {
            foreach (var p in UiEdCorners(r, fixedH))
            {
                if (!corners)
                    break;
                Ui.Fill(new Rect(p.x - 4f, p.y - 4f, 8f, 8f), CrtStyle.Bg);
                CrtKit.Frame(new Rect(p.x - 4f, p.y - 4f, 8f, 8f), 1f, c);
            }
            string t = label + "  " + Mathf.RoundToInt(r.x) + ", " + Mathf.RoundToInt(r.y) + "  ·  " + Mathf.RoundToInt(r.width) + " x " + Mathf.RoundToInt(r.height);
            float tw = Ui.TextWidth(t, 11, true) + 12f;
            var tr = new Rect(r.x, r.y - 20f < UiEdTop ? r.yMax + 3f : r.y - 20f, tw, 17f);
            Ui.Fill(tr, c);
            Ui.Label(tr, t, 11, CrtStyle.Bg, TextAnchor.MiddleCenter, true);
        }

        /// The handles: four corners, or with a fixed height the left and right edges' middles.
        static Vector2[] UiEdCorners(Rect r, bool fixedH) => fixedH
            ? new[] { new Vector2(r.x, r.center.y), new Vector2(r.xMax, r.center.y) }
            : new[] { new Vector2(r.x, r.y), new Vector2(r.xMax, r.y), new Vector2(r.x, r.yMax), new Vector2(r.xMax, r.yMax) };

        /// Which corner is under the mouse: 0 top left, 1 top right, 2 bottom left, 3 bottom right (a fixed height: 4 left, 5 right).
        static int UiEdCornerAt(Rect r, Vector2 m, bool fixedH)
        {
            var cs = UiEdCorners(r, fixedH);
            for (int i = 0; i < cs.Length; i++)
                if (Mathf.Abs(m.x - cs[i].x) <= 6f && Mathf.Abs(m.y - cs[i].y) <= 6f)
                    return fixedH ? 4 + i : i;
            return -1;
        }

        static bool UiEdIsBox(string key)
        {
            var d = UiTune.Get(key);
            return d != null && d.Kind == UiTune.Kind.Box;
        }

        /// A part with no box: the numbers that move it, if it has them.
        static string UiEdAxis(string key, string axis)
        {
            var d = UiTune.Get(key + "." + axis);
            return d != null && d.Kind == UiTune.Kind.Num ? d.Key : null;
        }

        void UiEdBeginDrag(int kind, int corner)
        {
            uiedMoveX = uiedMoveY = null;
            UiEdPush(null);
            uiedDrag = kind;
            uiedCorner = corner;
            uiedGroupStart.Clear();
            var el = UiDoc.Find(uiedSelEl);
            if (el != null)
            {
                uiedStart = new UiBox(el.X, el.Y, el.W, el.H);
                if (el.Group != 0)
                    foreach (var o in UiDoc.All)
                        uiedGroupStart.Add(new UiBox(o.X, o.Y, o.W, o.H));
            }
            else if (uiedSel != null)
            {
                var d = UiTune.Get(uiedSel);
                if (d != null && d.Kind == UiTune.Kind.Box)
                    uiedStart = UiTune.Box(uiedSel, d.Box);
                else
                {
                    uiedMoveX = UiEdAxis(uiedSel, "x");
                    uiedMoveY = UiEdAxis(uiedSel, "y");
                    if (uiedMoveX == null && uiedMoveY == null)
                    {
                        uiedDrag = 0;  // (worked out from other values: nothing to drag)
                        return;
                    }
                    uiedStart = new UiBox(uiedMoveX != null ? UiTune.F(uiedMoveX, 0f) : 0f, uiedMoveY != null ? UiTune.F(uiedMoveY, 0f) : 0f, 0f, 0f);
                }
            }
        }

        void UiEdDragTo(Vector2 m, bool fine)
        {
            float dx = m.x - uiedGrab.x, dy = m.y - uiedGrab.y;
            if (uiedDrag == 3 && uiedSelCol != null)
            {
                UiTune.SetNum(uiedSelCol, UiEdSnap(uiedStartCol + dx));
                return;
            }
            if (uiedDrag != 1 && uiedDrag != 2)
                return;
            if (uiedSelEl < 0 && (uiedMoveX != null || uiedMoveY != null))
            {
                if (uiedMoveX != null) UiTune.SetNum(uiedMoveX, UiEdSnap(uiedStart.X + dx));
                if (uiedMoveY != null) UiTune.SetNum(uiedMoveY, UiEdSnap(uiedStart.Y + dy));
                return;
            }
            var b = uiedStart;
            if (uiedDrag == 1)
            {
                b.X = UiEdSnap(b.X + dx);
                b.Y = UiEdSnap(b.Y + dy);
            }
            else
            {
                float x0 = b.X, y0 = b.Y, x1 = b.X + b.W, y1 = b.Y + b.H;
                switch (uiedCorner)
                {
                    case 0: x0 += dx; y0 += dy; break;
                    case 1: x1 += dx; y0 += dy; break;
                    case 2: x0 += dx; y1 += dy; break;
                    case 3: x1 += dx; y1 += dy; break;
                    case 4: x0 += dx; break;
                    case 5: x1 += dx; break;
                }
                x0 = UiEdSnap(x0); x1 = UiEdSnap(x1); y0 = UiEdSnap(y0); y1 = UiEdSnap(y1);
                b = new UiBox(Mathf.Min(x0, x1 - 4f), Mathf.Min(y0, y1 - 4f), Mathf.Max(4f, x1 - x0), Mathf.Max(4f, y1 - y0));
            }
            var el = UiDoc.Find(uiedSelEl);
            if (el != null)
            {
                if (el.Group != 0 && uiedDrag == 1 && uiedGroupStart.Count == UiDoc.All.Count)
                {
                    float mx = b.X - uiedStart.X, my = b.Y - uiedStart.Y;
                    for (int i = 0; i < UiDoc.All.Count; i++)
                    {
                        var o = UiDoc.All[i];
                        if (o.Group == el.Group && o.Screen == el.Screen)
                        {
                            o.X = uiedGroupStart[i].X + mx;
                            o.Y = uiedGroupStart[i].Y + my;
                        }
                    }
                }
                else
                {
                    el.X = b.X; el.Y = b.Y; el.W = b.W; el.H = b.H;
                }
                UiDoc.Touch();
            }
            else if (uiedSel != null)
            {
                UiPart p;
                if (UiPartLive(uiedSel, out p) && p.FixedH)
                    b.H = uiedStart.H;  // (its height follows its content)
                UiTune.SetBox(uiedSel, b);
            }
        }

        Rect UiEdDragRect(Vector2 m)
        {
            float x0 = UiEdSnap(Mathf.Min(uiedGrab.x, m.x)), y0 = UiEdSnap(Mathf.Min(uiedGrab.y, m.y));
            float x1 = UiEdSnap(Mathf.Max(uiedGrab.x, m.x)), y1 = UiEdSnap(Mathf.Max(uiedGrab.y, m.y));
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }

        /// A new element where it was drawn (a click: its kind's usual size), anchored to the smallest part under it.
        void UiEdCreate(Rect r)
        {
            uiedAdding = false;
            var e = UiEdNewEl(uiedAddKind);
            if (r.width >= 8f && r.height >= 4f)
            {
                e.W = r.width;
                e.H = r.height;
            }
            string pre = UiEdPrefix, anchor = "";
            float area = float.MaxValue;
            foreach (var kv in uiParts)
                if (kv.Key.StartsWith(pre, StringComparison.Ordinal) && kv.Value.Frame >= Time.frameCount - 2 && kv.Value.R.Contains(new Vector2(r.x, r.y)))
                {
                    float a = kv.Value.R.width * kv.Value.R.height;
                    if (a < area)
                    {
                        area = a;
                        anchor = kv.Key;
                    }
                }
            e.Anchor = anchor;
            UiPart p;
            float ox = 0f, oy = 0f;
            if (anchor.Length > 0 && UiPartLive(anchor, out p))
            {
                ox = p.R.x;
                oy = p.R.y;
            }
            e.X = r.x - ox;
            e.Y = r.y - oy;
            UiEdPush(null);
            UiDoc.Add(e);
            UiEdPick(null, e.Id, null);
        }

        UiEl UiEdNewEl(UiElKind k)
        {
            var e = new UiEl { Kind = k, Screen = UiEdScreens[uiedScreen] };
            switch (k)
            {
                case UiElKind.Box: e.W = 200f; e.H = 80f; e.Text = ""; e.Size = 13; break;
                case UiElKind.Panel: e.W = 260f; e.H = 160f; e.Text = "PANEL"; e.Size = 14; e.Color = "Head"; break;
                case UiElKind.Header: e.W = 260f; e.H = 32f; e.Text = "HEADER"; e.Size = 22; break;
                case UiElKind.Text: e.W = 240f; e.H = 24f; e.Text = "You have {vectors} vectors"; e.Size = 14; e.Color = "Body"; break;
                case UiElKind.Key: e.W = 160f; e.H = 36f; e.Text = "READY"; e.Size = 16; e.Action = "ready"; break;
                case UiElKind.Switch: e.W = 180f; e.H = 24f; e.Text = "Auto-ready"; e.Action = "autoready"; e.Value = "{autoready}"; break;
                case UiElKind.Dropdown: e.W = 180f; e.H = 30f; e.Choices = "Results|Next wave"; e.Action = "tab"; break;
                case UiElKind.Field: e.W = 180f; e.H = 28f; e.Text = "type here"; e.Size = 13; break;
                case UiElKind.Bar: e.W = 200f; e.H = 10f; e.Value = "{countdown%}"; e.Color = "Gold"; break;
                case UiElKind.Tag: e.W = 90f; e.H = 20f; e.Text = "NEW"; e.Color = "Gold"; break;
                case UiElKind.Divider: e.W = 200f; e.H = 4f; e.Color = "Ink"; break;
            }
            return e;
        }

        /// Keys while editing (not while typing in a field).
        void UiEdKeys()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || GUIUtility.keyboardControl != 0)
                return;
            bool ctrl = e.control || e.command;
            var el = UiDoc.Find(uiedSelEl);
            float step = e.shift ? 10f : 1f;
            Vector2 nudge = e.keyCode == KeyCode.LeftArrow ? new Vector2(-step, 0f) : e.keyCode == KeyCode.RightArrow ? new Vector2(step, 0f)
                : e.keyCode == KeyCode.UpArrow ? new Vector2(0f, -step) : e.keyCode == KeyCode.DownArrow ? new Vector2(0f, step) : Vector2.zero;
            if (nudge != Vector2.zero)
            {
                UiEdPush("nudge");
                if (el != null)
                {
                    el.X += nudge.x;
                    el.Y += nudge.y;
                    UiDoc.Touch();
                }
                else if (uiedSel != null)
                {
                    var d = UiTune.Get(uiedSel);
                    if (d != null && d.Kind == UiTune.Kind.Box)
                    {
                        var b = UiTune.Box(uiedSel, d.Box);
                        b.X += nudge.x;
                        b.Y += nudge.y;
                        UiTune.SetBox(uiedSel, b);
                    }
                }
                else if (uiedSelCol != null)
                    UiTune.SetNum(uiedSelCol, UiTune.F(uiedSelCol, 0f) + nudge.x);
                e.Use();
            }
            else if (ctrl && e.keyCode == KeyCode.Z) { UiEdUndo(e.shift); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.Y) { UiEdUndo(true); e.Use(); }
            else if (ctrl && e.keyCode == KeyCode.C && el != null) { uiedClip = el.Clone(); e.Use(); }
            else if (ctrl && (e.keyCode == KeyCode.V || e.keyCode == KeyCode.D))
            {
                var src = e.keyCode == KeyCode.D ? el : uiedClip;
                if (src != null)
                    UiEdDuplicate(src);
                e.Use();
            }
            else if ((e.keyCode == KeyCode.Delete || e.keyCode == KeyCode.Backspace) && el != null)
            {
                UiEdPush(null);
                UiDoc.Remove(el);
                uiedSelEl = -1;
                e.Use();
            }
            else if (e.keyCode == KeyCode.H && !ctrl)
            {
                uiedPanels = !uiedPanels;
                e.Use();
            }
        }

        void UiEdDuplicate(UiEl src)
        {
            UiEdPush(null);
            var c = src.Clone();
            c.Id = 0;
            c.Screen = UiEdScreens[uiedScreen];
            c.X += 10f;
            c.Y += 10f;
            UiDoc.Add(c);
            UiEdPick(null, c.Id, null);
        }

        // --- The left panel: parts, elements, add --------------------------------------------------------------------

        void UiEdPanelBack(Rect r)
        {
            Ui.Fill(r, CrtStyle.Bg.WithAlpha(0.94f));
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.3f));
        }

        void UiEdLayers(Rect r)
        {
            UiEdPanelBack(r);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && r.Contains(e.mousePosition) && e.mousePosition.y < r.yMax - 170f)
            {
                uiedScrollL = Mathf.Max(0f, uiedScrollL + e.delta.y * 20f);
                e.Use();
            }
            string pre = UiEdPrefix;
            var list = new Rect(r.x + 8f, r.y + 6f, r.width - 16f, r.height - 180f);
            float y = list.y - uiedScrollL;
            const float rowH = 20f;
            Func<float, bool> shown = h => y >= list.y - 1f && y + h <= list.yMax + 1f;

            if (UiEdSampleNow)
                y = UiEdSampleControls(list, y, shown);
            if (shown(18f)) DkTitle(new Rect(list.x, y, list.width, 18f), "PARTS", 13, CrtStyle.Head);
            y += 22f;
            var parts = UiEdPartKeys();
            if (parts.Count == 0 && shown(rowH * 2f))
                Ui.Label(new Rect(list.x, y, list.width, rowH * 2f), UiEdSampleNow ? "Drawing the sample..." : "Open the " + UiEdScreenNames[uiedScreen] + " in the game: its parts show here.", 11, CrtStyle.Dim, TextAnchor.UpperLeft, true, true);
            if (parts.Count == 0)
                y += rowH * 2f;
            foreach (var k in parts)
            {
                if (shown(rowH))
                {
                    UiPart p;
                    bool live = UiPartLive(k, out p);
                    string name = (UiTune.IsEdited(k) ? "* " : "") + k.Substring(pre.Length) + (live ? "" : "  (off)");
                    if (DkChoice(new Rect(list.x, y, list.width, rowH), name, uiedSel == k, UiTune.IsEdited(k) ? CrtStyle.Gold : (Color?)null))
                        UiEdPick(k, -1, null);
                }
                y += rowH + 2f;
            }
            bool anyCol = false;
            foreach (var kv in uiCols)
            {
                if (!kv.Key.StartsWith(pre, StringComparison.Ordinal))
                    continue;
                if (!anyCol)
                {
                    y += 6f;
                    if (shown(18f)) DkTitle(new Rect(list.x, y, list.width, 18f), "COLUMNS", 13, CrtStyle.Head);
                    y += 22f;
                    anyCol = true;
                }
                if (shown(rowH) && DkChoice(new Rect(list.x, y, list.width, rowH), (UiTune.IsEdited(kv.Key) ? "* " : "") + kv.Key.Substring(pre.Length), uiedSelCol == kv.Key, UiTune.IsEdited(kv.Key) ? CrtStyle.Gold : (Color?)null))
                    UiEdPick(null, -1, kv.Key);
                y += rowH + 2f;
            }
            y += 6f;
            if (shown(18f)) DkTitle(new Rect(list.x, y, list.width, 18f), "YOUR ELEMENTS", 13, CrtStyle.Head);
            y += 22f;
            var els = UiDoc.For(UiEdScreens[uiedScreen]);
            if (els.Count == 0 && shown(rowH))
                Ui.Label(new Rect(list.x, y, list.width, rowH), "None yet: pick one below.", 11, CrtStyle.Dim);
            for (int i = els.Count - 1; i >= 0; i--)  // (top first, as they stack)
            {
                var el = els[i];
                if (shown(rowH))
                {
                    var cells = new Rect(list.x, y, list.width, rowH);
                    if (DkKey(new Rect(cells.x, y, 22f, rowH), el.Hidden ? "-" : "o", !el.Hidden, 11))
                    {
                        UiEdPush(null);
                        el.Hidden = !el.Hidden;
                        UiDoc.Touch();
                    }
                    if (DkKey(new Rect(cells.x + 24f, y, 22f, rowH), el.Locked ? "L" : ".", el.Locked, 11))
                    {
                        UiEdPush(null);
                        el.Locked = !el.Locked;
                        UiDoc.Touch();
                    }
                    string t = el.Text.Length > 0 ? el.Text : el.Kind == UiElKind.Dropdown ? el.Choices : "";
                    string name = el.Kind.ToString().ToUpperInvariant() + (el.Group != 0 ? " g" + el.Group : "") + (t.Length > 0 ? ": " + t : "");
                    if (DkChoice(new Rect(cells.x + 48f, y, cells.width - 48f, rowH), LobbyKit.Truncate(name, 11, cells.width - 60f), uiedSelEl == el.Id, null))
                        UiEdPick(null, el.Id, null);
                }
                y += rowH + 2f;
            }
            float total = y + uiedScrollL - list.y;
            uiedScrollL = Mathf.Clamp(uiedScrollL, 0f, Mathf.Max(0f, total - list.height));

            // The palette.
            var add = new Rect(r.x + 8f, r.yMax - 168f, r.width - 16f, 160f);
            Ui.Fill(new Rect(r.x, add.y - 6f, r.width, 1f), CrtStyle.Ink.WithAlpha(0.3f));
            DkTitle(new Rect(add.x, add.y, add.width, 18f), "ADD", 13, CrtStyle.Head);
            var kinds = (UiElKind[])Enum.GetValues(typeof(UiElKind));
            var cellsR = DkStack.Grid(new Rect(add.x, add.y + 22f, add.width, add.height - 22f), kinds.Length, 2, 21f, 4f);
            for (int i = 0; i < kinds.Length; i++)
                if (DkChoice(cellsR[i], kinds[i].ToString().ToUpperInvariant(), uiedAdding && uiedAddKind == kinds[i], CrtStyle.Gold))
                {
                    bool same = uiedAdding && uiedAddKind == kinds[i];
                    uiedAdding = !same;
                    uiedAddKind = kinds[i];
                }
        }

        /// SAMPLE's made-up break: party size, each player's status chip, your pieces, chests round the map, the wave, awards,
        /// a building round. Returns the y under it.
        float UiEdSampleControls(Rect list, float y, Func<float, bool> shown)
        {
            const float rowH = 20f;
            if (shown(18f)) DkTitle(new Rect(list.x, y, list.width, 18f), "SAMPLE DATA", 13, CrtStyle.Head);
            y += 22f;
            Action<string, int, int, int, Action<int>> stepper = (label, v, lo, hi, set) =>
            {
                if (shown(rowH))
                {
                    Ui.Label(new Rect(list.x, y, 90f, rowH), label, 12, CrtStyle.Body, TextAnchor.MiddleLeft, true);
                    var c = DkStack.Cells(new Rect(list.x + 92f, y, list.width - 92f, rowH), 3, 3f);
                    if (DkKey(c[0], "-", false, 12) && v > lo) set(v - 1);
                    Ui.Label(c[1], v.ToString(), 13, Color.white, TextAnchor.MiddleCenter, true);
                    if (DkKey(c[2], "+", false, 12) && v < hi) set(v + 1);
                }
                y += rowH + 3f;
            };
            string screen = UiEdScreens[uiedScreen];
            if (screen == "menu")
            {
                var cells = DkStack.Grid(new Rect(list.x, y, list.width, 3f * (rowH + 4f)), UiEdMenuWins.Length, 2, rowH, 4f);
                for (int i = 0; i < UiEdMenuWins.Length; i++)
                    if (cells[i].y >= list.y - 1f && cells[i].yMax <= list.yMax + 1f && DkChoice(cells[i], UiEdMenuWins[i], uiedMenuWin == i, null))
                        uiedMenuWin = i;
                y += 3f * (rowH + 4f) + 8f;
                return y;
            }
            stepper("PLAYERS", uiedParty, 1, 3, v => uiedParty = v);
            if (screen == "pick")
                stepper("PICKED", sampleCard + 1, 0, 3, v => sampleCard = v - 1);
            if (screen != "wc")
            {
                y += 6f;
                return y;
            }
            stepper("PIECES", uiedPieces, 0, 6, v => uiedPieces = v);
            stepper("CHESTS", uiedChests, 0, 6, v => uiedChests = v);
            stepper("WAVE", uiedWave, 1, 30, v => uiedWave = v);
            if (shown(rowH))
            {
                Ui.Label(new Rect(list.x, y, 90f, rowH), "STATUS", 12, CrtStyle.Body, TextAnchor.MiddleLeft, true);
                var c = DkStack.Cells(new Rect(list.x + 92f, y, list.width - 92f, rowH), 3, 3f);
                const string codes = "-pbslr";
                string[] names = { "-", "PICK", "BUILD", "SHOP", "LOOT", "READY" };
                for (int i = 0; i < 3; i++)
                {
                    char ch = i < uiedStatus.Length ? uiedStatus[i] : '-';
                    int k = Mathf.Max(0, codes.IndexOf(ch));
                    bool was = GUI.enabled;
                    GUI.enabled = was && i < uiedParty;
                    if (DkKey(c[i], names[k], k > 0, 10))
                    {
                        var a = uiedStatus.PadRight(3, '-').ToCharArray();
                        a[i] = codes[(k + 1) % codes.Length];
                        uiedStatus = new string(a);
                    }
                    GUI.enabled = was;
                }
            }
            y += rowH + 3f;
            if (shown(rowH))
            {
                var c = DkStack.Cells(new Rect(list.x, y, list.width, rowH), 2, 4f);
                uiedAwards = DkSwitch(c[0], uiedAwards, "Awards");
                uiedBuildRound = DkSwitch(c[1], uiedBuildRound, "Build round");
            }
            y += rowH + 3f;
            if (shown(rowH))
            {
                var c = DkStack.Cells(new Rect(list.x, y, list.width, rowH), 2, 4f);
                if (DkChoice(c[0], "REPORT", !sampleMin, null)) sampleMin = false;
                if (DkChoice(c[1], "STRIP", sampleMin, null)) sampleMin = true;
            }
            y += rowH + 10f;
            return y;
        }

        // --- The right panel: the inspector --------------------------------------------------------------------------

        void UiEdInspector(Rect r)
        {
            UiEdPanelBack(r);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && r.Contains(e.mousePosition))
            {
                uiedScrollR = Mathf.Max(0f, uiedScrollR + e.delta.y * 20f);
                e.Use();
            }
            var inner = new Rect(r.x + 8f, r.y + 6f, r.width - 16f, r.height - 12f);
            var el = UiDoc.Find(uiedSelEl);
            if (el != null)
                UiEdInspectEl(inner, el);
            else if (uiedSel != null)
                UiEdInspectPart(inner, uiedSel);
            else if (uiedSelCol != null)
                UiEdInspectCol(inner, uiedSelCol);
            else
                UiEdInspectScreen(inner);
        }

        /// A label and a number with − / + (Shift: 10) and a field to type it.
        float UiEdNum(Rect row, string label, float v, float step, string src)
        {
            Ui.Label(new Rect(row.x, row.y, 70f, row.height), label, 12, CrtStyle.Body, TextAnchor.MiddleLeft, true);
            var cells = new Rect(row.x + 72f, row.y, row.width - 72f, row.height);
            float big = Event.current.shift ? 10f : 1f;
            float nv = v;
            if (DkKey(new Rect(cells.x, cells.y, 22f, cells.height), "-", false, 12))
                nv = v - step * big;
            string s = UiTune.Num(v);
            string t = DkField(new Rect(cells.x + 24f, cells.y, cells.width - 48f, cells.height), s, 10, 12);
            float parsed;
            if (t != s && float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                nv = parsed;
            if (DkKey(new Rect(cells.xMax - 22f, cells.y, 22f, cells.height), "+", false, 12))
                nv = v + step * big;
            if (nv != v)
                UiEdPush(src);
            return nv;
        }

        string UiEdText(Rect row, string label, string v, string src, int max = 200)
        {
            Ui.Label(new Rect(row.x, row.y, 70f, row.height), label, 12, CrtStyle.Body, TextAnchor.MiddleLeft, true);
            string t = DkField(new Rect(row.x + 72f, row.y, row.width - 72f, row.height), v ?? "", max, 12);
            if (t != v)
                UiEdPush(src);
            return t;
        }

        void UiEdInspectPart(Rect r, string key)
        {
            var col = DkStack.Column(r, 4f);
            DkTitle(col.Next(20f), "PART", 14, CrtStyle.Gold);
            Ui.Label(col.Next(18f), key, 12, Color.white, TextAnchor.MiddleLeft, true);
            var d = UiTune.Get(key);
            UiPart p;
            bool live = UiPartLive(key, out p);
            if (d == null || d.Kind != UiTune.Kind.Box)
            {
                bool moves = UiEdAxis(key, "x") != null || UiEdAxis(key, "y") != null;
                Ui.Label(col.Next(60f), moves ? "Drag it to move it; its size and spacing are the values below." : "This part is worked out from the screen's other values (see SCREEN VALUES with nothing picked)."
                    + (live ? "\nOn screen at " + Mathf.RoundToInt(p.R.x) + ", " + Mathf.RoundToInt(p.R.y) + "." : ""), 11, CrtStyle.Dim, TextAnchor.UpperLeft, true, true);
                UiEdPartValues(ref col, key);
                return;
            }
            var b = UiTune.Box(key, d.Box);
            var nb = b;
            nb.X = UiEdNum(col.Next(22f), "X", b.X, 1f, key + ".x");
            nb.Y = UiEdNum(col.Next(22f), "Y", b.Y, 1f, key + ".y");
            nb.W = Mathf.Max(4f, UiEdNum(col.Next(22f), "WIDTH", b.W, 1f, key + ".w"));
            if (!(live && p.FixedH))
                nb.H = Mathf.Max(4f, UiEdNum(col.Next(22f), "HEIGHT", b.H, 1f, key + ".h"));
            else
                Ui.Label(col.Next(18f), "Its height follows what's in it.", 11, CrtStyle.Dim);
            if (nb.ToString() != b.ToString())
                UiTune.SetBox(key, nb);
            Ui.Label(col.Next(30f), "From " + (live && (p.O.x != 0f || p.O.y != 0f) ? "its window's corner" : "the screen's top left") + ". The code's: " + d.Box, 11, CrtStyle.Dim, TextAnchor.UpperLeft, true, true);
            bool was = GUI.enabled;
            GUI.enabled = was && UiTune.IsEdited(key);
            if (DkKey(col.Next(26f), "RESET TO THE CODE'S"))
            {
                UiEdPush(null);
                UiTune.Reset(key);
            }
            GUI.enabled = was;
            UiEdPartValues(ref col, key);
        }

        /// The screen values whose key starts with the part's ("wc.strip" → wc.strip.alpha, ...).
        void UiEdPartValues(ref DkStack col, string key)
        {
            var defs = UiTune.Of(key + ".");
            if (defs.Count == 0)
                return;
            col.Space(8f);
            DkTitle(col.Next(18f), "ITS VALUES", 13, CrtStyle.Head);
            foreach (var d in defs)
                UiEdValueRow(col.Next(22f), d, key + ".");
        }

        void UiEdInspectCol(Rect r, string key)
        {
            var col = DkStack.Column(r, 4f);
            DkTitle(col.Next(20f), "COLUMN", 14, CrtStyle.Gold);
            Ui.Label(col.Next(18f), key, 12, Color.white, TextAnchor.MiddleLeft, true);
            var d = UiTune.Get(key);
            float v = UiTune.F(key, d != null ? d.Num : 0f);
            float nv = UiEdNum(col.Next(22f), "X", v, 1f, key);
            if (nv != v)
                UiTune.SetNum(key, nv);
            Ui.Label(col.Next(30f), "From the row's left edge. The code's: " + (d != null ? UiTune.Num(d.Num) : "?"), 11, CrtStyle.Dim, TextAnchor.UpperLeft, true, true);
            bool was = GUI.enabled;
            GUI.enabled = was && UiTune.IsEdited(key);
            if (DkKey(col.Next(26f), "RESET TO THE CODE'S"))
            {
                UiEdPush(null);
                UiTune.Reset(key);
            }
            GUI.enabled = was;
        }

        /// One screen value: a number with steppers, a switch or words; gold while edited, with an x to reset.
        void UiEdValueRow(Rect row, UiTune.Def d, string pre)
        {
            string name = d.Key.Substring(pre.Length).Replace('.', ' ');
            bool edited = UiTune.IsEdited(d.Key);
            var main = new Rect(row.x, row.y, row.width - 24f, row.height);
            if (d.Kind == UiTune.Kind.Flag)
            {
                bool v = UiTune.B(d.Key, d.Num > 0.5f);
                bool nv = DkSwitch(main, v, name);
                if (nv != v)
                {
                    UiEdPush(null);
                    UiTune.SetFlag(d.Key, nv);
                }
            }
            else if (d.Kind == UiTune.Kind.Num)
            {
                float v = UiTune.F(d.Key, d.Num);
                float step = d.Max - d.Min <= 2f ? 0.05f : 1f;
                float nv = UiEdNum(main, LobbyKit.Truncate(name, 12, 70f), v, step, d.Key);
                if (nv != v)
                    UiTune.SetNum(d.Key, nv);
            }
            else if (d.Kind == UiTune.Kind.Text)
            {
                string v = UiTune.S(d.Key, d.Text);
                string nv = UiEdText(main, LobbyKit.Truncate(name, 12, 70f), v, d.Key);
                if (nv != v)
                    UiTune.SetText(d.Key, nv);
            }
            else
            {
                if (DkChoice(main, name, uiedSel == d.Key, null))
                    UiEdPick(d.Key, -1, null);
            }
            if (edited)
            {
                Ui.Fill(new Rect(row.x - 6f, row.y + 3f, 2f, row.height - 6f), CrtStyle.Gold);
                if (DkKey(new Rect(row.xMax - 20f, row.y, 20f, row.height), "x", false, 11))
                {
                    UiEdPush(null);
                    UiTune.Reset(d.Key);
                }
            }
        }

        /// Nothing picked: every value the screen reads (numbers, switches, words, the tab order), scrolling.
        void UiEdInspectScreen(Rect r)
        {
            DkTitle(new Rect(r.x, r.y, r.width, 20f), "SCREEN VALUES", 14, CrtStyle.Gold);
            string pre = UiEdPrefix;
            var defs = UiTune.Of(pre);
            defs.RemoveAll(d => d.Kind == UiTune.Kind.Box);
            var list = new Rect(r.x + 6f, r.y + 50f, r.width - 6f, r.height - 50f);
            bool was = GUI.enabled;
            GUI.enabled = was && UiTune.EditCount > 0;
            if (DkDangerKey(new Rect(r.x, r.y + 22f, r.width, 22f), "RESET THIS SCREEN TO THE CODE'S", false, 11))
            {
                UiEdPush(null);
                UiTune.ResetAll(pre);
            }
            GUI.enabled = was;
            if (defs.Count == 0)
            {
                Ui.Label(new Rect(list.x, list.y, list.width, 60f), "Nothing yet: the screen's values show here once it has been drawn (open it in the game, or SAMPLE).", 11, CrtStyle.Dim, TextAnchor.UpperLeft, true, true);
                return;
            }
            float y = list.y - uiedScrollR;
            foreach (var d in defs)
            {
                if (y >= list.y - 1f && y + 22f <= list.yMax + 1f)
                    UiEdValueRow(new Rect(list.x, y, list.width, 22f), d, pre);
                y += 26f;
            }
            uiedScrollR = Mathf.Clamp(uiedScrollR, 0f, Mathf.Max(0f, defs.Count * 26f - list.height));
        }

        void UiEdInspectEl(Rect r, UiEl el)
        {
            float y0 = r.y - uiedScrollR;
            var col = DkStack.Column(new Rect(r.x, y0, r.width, 2000f), 4f);
            Func<Rect, bool> on = rr => rr.y >= r.y - 1f && rr.yMax <= r.yMax + 1f;
            var t = col.Next(20f);
            if (on(t)) DkTitle(t, el.Kind.ToString().ToUpperInvariant() + "  #" + el.Id, 14, CrtStyle.Gold);
            string src = "el" + el.Id + ".";
            bool changed = false;

            var row = col.Next(22f);
            if (on(row))
            {
                string nt = UiEdText(row, el.Kind == UiElKind.Field ? "HINT" : "TEXT", el.Text, src + "text");
                if (nt != el.Text) { el.Text = nt; changed = true; }
            }
            if (el.Kind != UiElKind.Divider && el.Kind != UiElKind.Dropdown)
            {
                row = col.Next(22f);
                if (on(row))
                {
                    int ns = Mathf.Clamp(Mathf.RoundToInt(UiEdNum(row, "SIZE", el.Size, 1f, src + "size")), 6, 120);
                    if (ns != el.Size) { el.Size = ns; changed = true; }
                }
                row = col.Next(22f);
                if (on(row))
                {
                    var al = DkStack.Cells(new Rect(row.x + 72f, row.y, row.width - 72f, row.height), 4, 3f);
                    Ui.Label(new Rect(row.x, row.y, 70f, row.height), "ALIGN", 12, CrtStyle.Body, TextAnchor.MiddleLeft, true);
                    string[] an = { "L", "C", "R" };
                    for (int i = 0; i < 3; i++)
                        if (DkChoice(al[i], an[i], el.Align == i, null) && el.Align != i) { UiEdPush(null); el.Align = i; changed = true; }
                    if (DkChoice(al[3], "B", el.Bold, null)) { UiEdPush(null); el.Bold = !el.Bold; changed = true; }
                }
            }
            // Colour swatches.
            row = col.Next(22f);
            if (on(row))
            {
                Ui.Label(new Rect(row.x, row.y, 70f, row.height), "COLOUR", 12, CrtStyle.Body, TextAnchor.MiddleLeft, true);
                var sw = DkStack.Cells(new Rect(row.x + 72f, row.y + 2f, row.width - 72f, row.height - 4f), UiDoc.Colors.Length, 2f);
                for (int i = 0; i < UiDoc.Colors.Length; i++)
                {
                    Ui.Fill(sw[i], UiColor(UiDoc.Colors[i]));
                    bool sel = el.Color == UiDoc.Colors[i];
                    CrtKit.Frame(sw[i], sel ? 2f : 1f, sel ? Color.white : CrtStyle.Ink.WithAlpha(0.3f));
                    if (Ui.HitArea(sw[i]) && !sel) { UiEdPush(null); el.Color = UiDoc.Colors[i]; changed = true; }
                }
            }
            row = col.Next(16f);
            if (on(row)) Ui.Label(row, el.Color, 11, CrtStyle.Dim, TextAnchor.MiddleRight);
            row = col.Next(22f);
            if (on(row))
            {
                float na = Mathf.Clamp01(UiEdNum(row, "ALPHA", el.Alpha, 0.05f, src + "alpha"));
                if (na != el.Alpha) { el.Alpha = na; changed = true; }
            }
            row = col.Next(22f);
            if (on(row))
            {
                float np = Mathf.Max(0f, UiEdNum(row, "PADDING", el.Pad, 1f, src + "pad"));
                if (np != el.Pad) { el.Pad = np; changed = true; }
            }
            // Place.
            foreach (var f in new[] { "X", "Y", "WIDTH", "HEIGHT" })
            {
                row = col.Next(22f);
                if (!on(row))
                    continue;
                float v = f == "X" ? el.X : f == "Y" ? el.Y : f == "WIDTH" ? el.W : el.H;
                float nv = UiEdNum(row, f, v, 1f, src + f);
                if (nv != v)
                {
                    if (f == "X") el.X = nv; else if (f == "Y") el.Y = nv; else if (f == "WIDTH") el.W = Mathf.Max(2f, nv); else el.H = Mathf.Max(2f, nv);
                    changed = true;
                }
            }
            row = col.Next(24f);
            if (on(row))
            {
                Ui.Label(new Rect(row.x, row.y, 70f, row.height), "ANCHOR", 12, CrtStyle.Body, TextAnchor.MiddleLeft, true);
                var dr = new Rect(row.x + 72f, row.y, row.width - 72f, row.height);
                if (DkDrop(dr, el.Anchor.Length == 0 ? "(screen)" : el.Anchor.Substring(Math.Min(el.Anchor.Length, UiEdPrefix.Length)), uiedDrop == 2, FxCalm))
                {
                    uiedDrop = uiedDrop == 2 ? 0 : 2;
                    uiedDropRect = dr;
                }
            }
            row = col.Next(22f);
            if (on(row))
            {
                var al = DkStack.Cells(new Rect(row.x + 72f, row.y, row.width - 72f, row.height), 3, 3f);
                Ui.Label(new Rect(row.x, row.y, 70f, row.height), "CENTRE", 12, CrtStyle.Body, TextAnchor.MiddleLeft, true);
                UiPart ap;
                bool hasA = el.Anchor.Length > 0 && UiPartLive(el.Anchor, out ap);
                float aw = hasA ? uiParts[el.Anchor].R.width : W, ah = hasA ? uiParts[el.Anchor].R.height : H;
                if (DkKey(al[0], "ACROSS", false, 11)) { UiEdPush(null); el.X = Mathf.Round((aw - el.W) / 2f); changed = true; }
                if (DkKey(al[1], "DOWN", false, 11)) { UiEdPush(null); el.Y = Mathf.Round((ah - el.H) / 2f); changed = true; }
                if (DkKey(al[2], "FILL W", false, 11)) { UiEdPush(null); el.X = 0f; el.W = aw; changed = true; }
            }
            if (el.Kind == UiElKind.Key || el.Kind == UiElKind.Switch || el.Kind == UiElKind.Dropdown)
            {
                row = col.Next(24f);
                if (on(row))
                {
                    Ui.Label(new Rect(row.x, row.y, 70f, row.height), "ACTION", 12, CrtStyle.Body, TextAnchor.MiddleLeft, true);
                    var dr = new Rect(row.x + 72f, row.y, row.width - 72f, row.height);
                    if (DkDrop(dr, el.Action.Length == 0 ? "(none)" : el.Action, uiedDrop == 3, FxCalm))
                    {
                        uiedDrop = uiedDrop == 3 ? 0 : 3;
                        uiedDropRect = dr;
                    }
                }
            }
            if (el.Kind == UiElKind.Dropdown)
            {
                row = col.Next(22f);
                if (on(row))
                {
                    string nc = UiEdText(row, "CHOICES", el.Choices, src + "choices");
                    if (nc != el.Choices) { el.Choices = nc; changed = true; }
                }
                row = col.Next(14f);
                if (on(row)) Ui.Label(row, "split with |", 10, CrtStyle.Dim, TextAnchor.MiddleRight);
            }
            if (el.Kind == UiElKind.Bar || el.Kind == UiElKind.Switch)
            {
                row = col.Next(22f);
                if (on(row))
                {
                    string nv = UiEdText(row, "VALUE", el.Value, src + "value");
                    if (nv != el.Value) { el.Value = nv; changed = true; }
                }
                row = col.Next(14f);
                if (on(row)) Ui.Label(row, el.Kind == UiElKind.Bar ? "0..1: {hp%}, {xp%}, {countdown%}" : "on above 0.5: {autoready}", 10, CrtStyle.Dim, TextAnchor.MiddleRight);
            }
            row = col.Next(22f);
            if (on(row))
            {
                string ns = UiEdText(row, "SHOW", el.Show, src + "show");
                if (ns != el.Show) { el.Show = ns; changed = true; }
            }
            var unknown = UiShow.Unknown(el.Show);
            row = col.Next(14f);
            if (on(row))
                Ui.Label(row, unknown.Count > 0 ? "unknown: " + string.Join(" ", unknown.ToArray()) : el.Show.Length == 0 ? "always (? lists the words)" : "when all hold", 10, unknown.Count > 0 ? CrtStyle.Danger : CrtStyle.Dim, TextAnchor.MiddleRight);
            row = col.Next(22f);
            if (on(row))
            {
                int ng = Mathf.Clamp(Mathf.RoundToInt(UiEdNum(row, "GROUP", el.Group, 1f, src + "group")), 0, 99);
                if (ng != el.Group) { el.Group = ng; changed = true; }
            }
            row = col.Next(26f);
            if (on(row))
            {
                var ks = DkStack.Cells(row, 4, 3f);
                if (DkKey(ks[0], "UP", false, 11)) UiDoc.Move(el, 1);
                if (DkKey(ks[1], "DOWN", false, 11)) UiDoc.Move(el, -1);
                if (DkKey(ks[2], "COPY", false, 11)) UiEdDuplicate(el);
                if (DkDangerKey(ks[3], "DEL", false, 11))
                {
                    UiEdPush(null);
                    UiDoc.Remove(el);
                    uiedSelEl = -1;
                    return;
                }
            }
            row = col.Next(16f);
            if (on(row)) Ui.Label(row, "UP / DOWN: the draw order", 10, CrtStyle.Dim, TextAnchor.MiddleRight);
            if (changed)
                UiDoc.Touch();
            uiedScrollR = Mathf.Clamp(uiedScrollR, 0f, Mathf.Max(0f, col.Used - r.height));
        }

        /// ? : the live values, show words and actions.
        void UiEdHelp()
        {
            var r = new Rect(W / 2f - 380f, 70f, 760f, 560f);
            Ui.Fill(r, CrtStyle.Bg.WithAlpha(0.98f));
            CrtKit.Frame(r, 1f, CrtStyle.Gold.WithAlpha(0.8f));
            if (DkKey(new Rect(r.xMax - 34f, r.y + 6f, 28f, 22f), "x"))
                uiedHelp = false;
            var cols = DkStack.Cells(new Rect(r.x + 16f, r.y + 12f, r.width - 32f, r.height - 24f), 3, 16f);
            Action<Rect, string, string[][], string> list = (c, title, items, wrap) =>
            {
                DkTitle(new Rect(c.x, c.y, c.width, 20f), title, 14, CrtStyle.Gold);
                float y = c.y + 26f;
                foreach (var it in items)
                {
                    Ui.Label(new Rect(c.x, y, c.width, 15f), string.Format(wrap, it[0].Length == 0 ? "(none)" : it[0]), 12, Color.white, TextAnchor.MiddleLeft, true);
                    Ui.Label(new Rect(c.x + 8f, y + 14f, c.width - 8f, 14f), it[1], 10, CrtStyle.Dim);
                    y += 31f;
                }
            };
            list(cols[0], "VALUES  {name:format}", UiTokens.Names, "{{{0}}}");
            list(cols[1], "SHOW WHEN  (! = not)", UiShow.Names, "{0}");
            list(cols[2], "ACTIONS", UiActions.All, "{0}");
            Ui.Label(new Rect(cols[1].x, r.yMax - 110f, cols[1].width + cols[2].width + 16f, 90f),
                "Formats: {vectors:n0} 1,250 · {hp%:%} 82% · {name:upper}\nKeys: arrows nudge (Shift 10) · Del · Ctrl+Z / Y undo, redo · Ctrl+C / V copy, paste · Ctrl+D duplicate · H hides the panels\nSAVE writes UiEdits.txt; python3 Tools/UiEdits/fold.py bakes it into the game.", 11, CrtStyle.Body, TextAnchor.UpperLeft, true, true);
        }
    }
}
