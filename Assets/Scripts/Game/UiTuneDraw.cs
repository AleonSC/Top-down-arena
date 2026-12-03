using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The UI Editor's side of every screen (Docs/UiEditor.md): reading a part's box through `UiTune` and noting where it was drawn
    /// (`TRect`, `TCol`: the editor puts its handles there), and drawing the elements you built on a screen (`DrawUiLayer`) with the
    /// CRT widgets, their live values (`UiTokens`), show rules (`UiShow`) and actions (`RunUiAction`, the same code the real keys run).
    public partial class ArenaApp
    {
        /// Where a part was last drawn: its rect on screen, its parent's origin (the stored box is from there) and the frame.
        struct UiPart
        {
            public Rect R;
            public Vector2 O;
            public int Frame;
            public bool FixedH;  // its height follows its content (only the width resizes)
        }

        /// A column handle: its x on screen, the run of y it covers, the origin its value is from.
        struct UiColHandle
        {
            public float X, Y0, Y1, Ox;
            public int Frame;
        }

        readonly Dictionary<string, UiPart> uiParts = new Dictionary<string, UiPart>();
        readonly Dictionary<string, UiColHandle> uiCols = new Dictionary<string, UiColHandle>();

        static string UiEditPath => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", UiEdits.FileName))
            : Path.Combine(Application.persistentDataPath, UiEdits.FileName);

        /// At start: the saved edits (the file, else the baked ones).
        void LoadUiEdits()
        {
            UiShow.Extra = UiMenuWord;
            try { UiEdits.Load(UiEditPath); }
            catch (Exception e) { Debug.Log("Couldn't read " + UiEditPath + ": " + e.Message); UiEdits.ReadBaked(); }
        }

        /// The Esc menu's window words for show rules (UiShow.Extra): which window is out.
        bool? UiMenuWord(string w)
        {
            switch (w)
            {
                case "main": return !pauseSettings && !pauseHowTo && !pauseRecords && !pauseConfirmLobby;
                case "settings": return pauseSettings;
                case "howto": return pauseHowTo;
                case "records": return pauseRecords;
                case "quit": return pauseConfirmLobby;
            }
            return null;
        }

        /// A part's box from the origin (ox, oy), the edit or the default; noted for the editor.
        Rect TRect(string key, float ox, float oy, float x, float y, float w, float h, bool fixedH = false)
        {
            var b = UiTune.Box(key, new UiBox(x, y, w, h));
            var r = new Rect(ox + b.X, oy + b.Y, Mathf.Max(1f, b.W), Mathf.Max(1f, b.H));
            NotePart(key, r, ox, oy, fixedH);
            return r;
        }

        Rect TRect(string key, Rect def, bool fixedH = false) => TRect(key, 0f, 0f, def.x, def.y, def.width, def.height, fixedH);

        /// A box tunable as a rect from the screen's corner (static layout properties; the screen notes it with NotePart where it draws).
        static Rect UiBoxRect(string key, float x, float y, float w, float h)
        {
            var b = UiTune.Box(key, new UiBox(x, y, w, h));
            return new Rect(b.X, b.Y, Mathf.Max(1f, b.W), Mathf.Max(1f, b.H));
        }

        /// Notes a part drawn somewhere else (a rect worked out by the screen) so the editor can show it and anchor to it.
        void NotePart(string key, Rect r, float ox = 0f, float oy = 0f, bool fixedH = false)
        {
            uiParts[key] = new UiPart { R = r, O = new Vector2(ox, oy), Frame = Time.frameCount, FixedH = fixedH };
        }

        /// A column's x from `ox` (a table's columns), noted as a handle over y0..y1.
        float TCol(string key, float ox, float def, float y0, float y1, float min = 0f, float max = 1200f)
        {
            float v = UiTune.F(key, def, min, max);
            uiCols[key] = new UiColHandle { X = ox + v, Y0 = y0, Y1 = y1, Ox = ox, Frame = Time.frameCount };
            return v;
        }

        /// A number, a switch, words (plain reads, here so the screens read alike).
        static float TNum(string key, float def, float min = 0f, float max = 2000f) => UiTune.F(key, def, min, max);
        static bool TShow(string key, bool def = true) => UiTune.B(key, def);
        static string TText(string key, string def) => UiTune.S(key, def);

        /// Was the part drawn in the last frame or two (so it is on screen now)?
        bool UiPartLive(string key, out UiPart p) => uiParts.TryGetValue(key, out p) && p.Frame >= Time.frameCount - 2;

        // --- The elements you built ---------------------------------------------------------------------------------

        static Color UiColor(string name)
        {
            switch (name)
            {
                case "Dim": return CrtStyle.Dim;
                case "Head": return CrtStyle.Head;
                case "Body": return CrtStyle.Body;
                case "Desc": return CrtStyle.Desc;
                case "Gold": return CrtStyle.Gold;
                case "Danger": return CrtStyle.Danger;
                case "Good": return CrtStyle.Good;
                case "White": return Color.white;
                case "Bg": return CrtStyle.Bg;
            }
            return CrtStyle.Ink;
        }

        static TextAnchor UiAnchor(int align) => align == 1 ? TextAnchor.MiddleCenter : align == 2 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;

        readonly Dictionary<int, string> uiFieldText = new Dictionary<int, string>();  // a field's words, while the game runs
        readonly Dictionary<int, int> uiDropPick = new Dictionary<int, int>();         // a dropdown's pick
        int uiDropOpen = -1;                                                          // the element whose list is open

        /// Where an element is drawn now (from its anchor), or false when its anchor isn't on screen.
        bool UiElRect(UiEl e, out Rect r)
        {
            r = new Rect(e.X, e.Y, Mathf.Max(2f, e.W), Mathf.Max(2f, e.H));
            if (string.IsNullOrEmpty(e.Anchor))
                return true;
            UiPart p;
            if (!UiPartLive(e.Anchor, out p))
                return false;
            r.x += p.R.x;
            r.y += p.R.y;
            return true;
        }

        /// Draws the elements built on `screen`, in order. `live`: they take clicks (false under the editor or in a preview).
        void DrawUiLayer(string screen)
        {
            if (UiDoc.All.Count == 0)
                return;
            bool editing = uiEdOpen && !uiedPlay;
            bool live = !editing && Event.current.type != EventType.Layout;
            bool host = session != null && session.IsHost;
            UiEl openEl = null;
            Rect openR = default(Rect);
            // An open dropdown's list takes its click before anything under it.
            if (live && uiDropOpen >= 0)
            {
                var oe = UiDoc.Find(uiDropOpen);
                Rect or;
                if (oe == null || oe.Screen != screen || !UiElRect(oe, out or))
                    uiDropOpen = -1;
                else
                {
                    var items = UiChoices(oe);
                    int hit = DkDropClick(or, items.Length, false);
                    if (hit >= 0)
                    {
                        uiDropPick[oe.Id] = hit;
                        RunUiAction(oe.Action, hit);
                        uiDropOpen = -1;
                    }
                    else if (hit == -2)
                        uiDropOpen = -1;
                }
            }
            float alphaWas = Ui.Alpha;
            foreach (var e in UiDoc.All)
            {
                if (e.Screen != screen || e.Hidden)
                    continue;
                if (!UiShow.Holds(game, host, e.Show, editing))  // (editing: only the Esc menu's window words, so each window shows its own)
                    continue;
                Rect r;
                if (!UiElRect(e, out r))
                    continue;
                Ui.Alpha = alphaWas * Mathf.Clamp01(e.Alpha);
                DrawUiEl(e, r, live);
                if (e.Id == uiDropOpen)
                {
                    openEl = e;
                    openR = r;
                }
            }
            Ui.Alpha = alphaWas;
            if (openEl != null)
                DkDropList(openR, UiChoices(openEl), UiDropNow(openEl), false);
        }

        static string[] UiChoices(UiEl e)
        {
            var l = string.IsNullOrEmpty(e.Choices) ? new[] { "(no choices)" } : e.Choices.Split('|');
            return l;
        }

        /// A dropdown's shown pick: the box's tab for the "tab" action, else the last one picked.
        int UiDropNow(UiEl e)
        {
            if (e.Action == "tab")
                return wcStep == 2 ? 1 : wcStep == 3 ? 2 : 0;
            int v;
            return uiDropPick.TryGetValue(e.Id, out v) ? v : 0;
        }

        /// One element at `r`, as its kind looks.
        void DrawUiEl(UiEl e, Rect r, bool live)
        {
            Color c = UiColor(e.Color);
            string text = UiTokens.Fill(e.Text, game);
            var inner = new Rect(r.x + e.Pad, r.y, Mathf.Max(1f, r.width - 2f * e.Pad), r.height);
            bool wasEnabled = GUI.enabled;
            bool wasNoHit = Ui.NoHit;
            if (!live)
                Ui.NoHit = true;  // (drawn only: the editor or a preview)
            switch (e.Kind)
            {
                case UiElKind.Box:
                    Ui.Fill(r, c.WithAlpha(0.1f));
                    CrtKit.Frame(r, 1f, c.WithAlpha(0.6f));
                    if (text.Length > 0)
                        Ui.Label(inner, text, e.Size, Color.white, UiAnchor(e.Align), e.Bold, true);
                    break;
                case UiElKind.Panel:
                    LobbyKit.Panel(r, true, true);
                    if (text.Length > 0)
                        DkTitle(new Rect(r.x + e.Pad + 8f, r.y + 6f, r.width - 2f * e.Pad - 16f, e.Size + 8f), text, e.Size, c, UiAnchor(e.Align));
                    break;
                case UiElKind.Header:
                    DkTitle(inner, text, e.Size, c, UiAnchor(e.Align));
                    break;
                case UiElKind.Text:
                    Ui.Label(inner, text, e.Size, c, UiAnchor(e.Align), e.Bold, true);
                    break;
                case UiElKind.Key:
                    if (DkKey(r, text, false, FxCalm, size: e.Size, minSize: Mathf.Min(e.Size, 10), rawSize: true,
                            accent: e.Color == "Ink" ? (Color?)null : c, danger: e.Color == "Danger", enabled: live) && live)
                        RunUiAction(e.Action, -1);
                    break;
                case UiElKind.Switch:
                {
                    bool on = UiTokens.Frac(string.IsNullOrEmpty(e.Value) && e.Action == "autoready" ? "{autoready}" : e.Value, game) > 0.5f;
                    bool now = DkSwitch(r, on, text);
                    if (live && now != on)
                        RunUiAction(e.Action, now ? 1 : 0);
                    break;
                }
                case UiElKind.Dropdown:
                {
                    var items = UiChoices(e);
                    int pick = Mathf.Clamp(UiDropNow(e), 0, items.Length - 1);
                    if (DkDrop(r, items[pick], uiDropOpen == e.Id, FxCalm) && live)
                        uiDropOpen = uiDropOpen == e.Id ? -1 : e.Id;
                    break;
                }
                case UiElKind.Field:
                {
                    string v;
                    if (!uiFieldText.TryGetValue(e.Id, out v))
                        v = text;
                    if (live)
                        uiFieldText[e.Id] = DkField(r, v, 64, e.Size);
                    else
                    {
                        Ui.Fill(r, new Color(0f, 0f, 0f, 0.35f));
                        CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.35f));
                        Ui.Label(new Rect(r.x + 6f, r.y, r.width - 12f, r.height), v, e.Size, Color.white);
                    }
                    break;
                }
                case UiElKind.Bar:
                    DkBar(r, UiTokens.Frac(e.Value, game), c);
                    if (text.Length > 0)
                        Ui.Label(inner, text, e.Size, Color.white, UiAnchor(e.Align), e.Bold);
                    break;
                case UiElKind.Tag:
                    DkTag(r, text, c);
                    break;
                case UiElKind.Divider:
                    if (r.width >= r.height)
                        Ui.Fill(new Rect(r.x, r.center.y - 0.5f, r.width, Mathf.Max(1f, Mathf.Min(r.height, 2f))), c.WithAlpha(0.6f));
                    else
                        Ui.Fill(new Rect(r.center.x - 0.5f, r.y, Mathf.Max(1f, Mathf.Min(r.width, 2f)), r.height), c.WithAlpha(0.6f));
                    break;
            }
            Ui.NoHit = wasNoHit;
            GUI.enabled = wasEnabled;
        }

        /// What an element's action does (UiActions.All): the same calls the real keys make. `index`: a dropdown's pick, a switch's state.
        void RunUiAction(string action, int index)
        {
            var me = game?.Me;
            switch (action)
            {
                case "ready":
                    if (me != null && game.State == MatchState.Intermission)
                        PressReady(me);
                    break;
                case "autoready":
                {
                    bool v = index >= 0 ? index == 1 : !AutoReadyPref;
                    AutoReadyPref = v;
                    autoReadySent = v ? 1 : 0;
                    game.SetMyAutoReady(v);
                    break;
                }
                case "build":
                    if (WcBuildAvail)
                        WcOpenBuild();
                    break;
                case "minimize": wcMin = true; break;
                case "summary": wcMin = false; wcStep = 0; break;
                case "tab": wcStep = index == 1 && WcBuildAvail ? 2 : index == 2 && WcChestsAvail ? 3 : 0; break;
                case "tab.results": wcStep = 0; break;
                case "tab.next": if (WcBuildAvail) wcStep = 2; break;
                case "tab.chests": if (WcChestsAvail) wcStep = 3; break;
                case "hudmode": SetHudMode(hudMode + 1); break;
            }
        }
    }
}
