using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The 3D desk behind Who's playing? and the main menu (Docs/DeskMenu3D.md): a CRT monitor with the floppy drive in its chin, a
    /// keyboard in front of it, a desk and a lamp, built from code (no scene assets) and seen by its own perspective camera. The
    /// menu itself is drawn as always, but into a RenderTexture shown on the curved glass (OnGUI: DeskGlassBegin / DeskGlassEnd), and
    /// the pointer is moved onto the glass so its keys still take clicks. The keyboard's lit keys work (DeskKeyAction); every key
    /// presses down as you type (the lit ones: 1-4 Play / Join game / Wiki / Settings, Enter, N, Delete, the arrows, Esc). The 2D / 3D switch sits at the top left (DrawDeskToggle).
    public partial class ArenaApp
    {
        const int DeskLayer = 31;
        bool deskPref = true;         // the switch: the desk, or the flat machine
        bool deskPrefLoaded;
        bool deskBuilt, deskShown;
        float deskShownAt = -1f;      // when the desk first came up (the camera eases in)
        GameObject deskRoot;
        Camera deskCam;
        Light deskScreenLight;
        RenderTexture deskRt, deskKeyRt;
        Material deskGlassMat, deskLedMat, deskEjectMat;
        Mesh deskGlassMesh;
        int deskRtW, deskRtH;
        DriveState deskDrive;         // the last drive drawn (DriveSlot.cs): the 3D drive light follows it
        Vector2 deskSavedMouse;
        bool deskRemapped;
        float deskSwayX, deskSwayY;
        int deskHover = -1;           // the key under the pointer (or DeskEjectHover)
        const int DeskEjectHover = 1000;

        // --- Layout (world units; left-handed, y up, the camera looks along +z) -----------------------------------------------
        const float DeskGlassW = 4.2f, DeskGlassH = DeskGlassW * H / W;    // the glass is the menu's own shape
        const float DeskBezelW = DeskGlassW + 0.5f;
        static readonly D3 DeskMon = new D3(0f, 2.15f, 0f);                // the glass's centre
        const float DeskMonFront = -0.3f;                                  // the bezel's front face (z)
        static float DeskChinY => DeskMon.y - DeskGlassH / 2f - 0.35f;
        static readonly D3 DeskSlot = new D3(1.05f, 0f, 0f);               // the drive's slit: x from the glass's centre (y on the chin)
        const float DeskU = 0.19f;                                         // one key unit
        static readonly D3 DeskKb = new D3(-0.35f, 0.03f, -2.0f);          // the keyboard's centre on the desk

        /// One keyboard key: its key code (None for a key that only shows), the cap's legend, its width in units, the action written
        /// on it (null for a plain key), its colour, and where it sits.
        class DeskKeyCap
        {
            public KeyCode code;
            public string legend, act;
            public float w, col;
            public int row;
            public Color color;
            public GameObject go;
            public Mesh top;
            public Material topMat;
            public D3 rest, half;      // world centre of the cap at rest, its half size (for the pointer)
            public float press, hover;
            public Rect cell;          // where its face is drawn on the key atlas (UI canvas)
        }
        readonly List<DeskKeyCap> deskKeys = new List<DeskKeyCap>();
        Rect deskBadgeCell;
        Mesh deskBadgeMesh;
        int deskUvW = -1, deskUvH = -1;

        static readonly Color DeskKeyInk = new Color(0.37f, 0.41f, 0.5f);

        static KeyCode DeskCode(string name)
        {
            try { return (KeyCode)Enum.Parse(typeof(KeyCode), name); }
            catch { return KeyCode.None; }
        }

        /// The rows: "code|legend|width|action|colour" (colour: g gold, r red, a amber, n the arrows' teal, b the menu blue).
        static readonly string[][] DeskRows =
        {
            new[] { "Escape|ESC|1|QUIT|r", "-|1", "F1|F1", "F2|F2", "F3|F3", "F4|F4", "-|0.5",
                    "F5|F5", "F6|F6", "F7|F7", "F8|F8", "-|0.5", "F9|F9", "F10|F10", "F11|F11", "F12|F12" },
            new[] { "BackQuote|`", "Alpha1|1|1|PLAY|g", "Alpha2|2|1|JOIN|b", "Alpha3|3|1|WIKI|b", "Alpha4|4|1|SETTINGS|b", "Alpha5|5", "Alpha6|6", "Alpha7|7", "Alpha8|8", "Alpha9|9",
                    "Alpha0|0", "Minus|-", "Equals|=", "Backspace|BKSP|2" },
            new[] { "Tab|TAB|1.5", "Q|Q", "W|W", "E|E", "R|R", "T|T", "Y|Y", "U|U", "I|I", "O|O", "P|P", "LeftBracket|[", "RightBracket|]",
                    "Backslash|\\|1.5" },
            new[] { "CapsLock|CAPS|1.75", "A|A", "S|S", "D|D", "F|F", "G|G", "H|H", "J|J", "K|K", "L|L", "Semicolon|;", "Quote|'",
                    "Return|ENTER|2.25|SELECT|g" },
            new[] { "LeftShift|SHIFT|2.25", "Z|Z", "X|X", "C|C", "V|V", "B|B", "N|N|1|NEW DISK|b", "M|M", "Comma|,", "Period|.", "Slash|/",
                    "RightShift|SHIFT|2.75" },
            new[] { "LeftControl|CTRL|1.25", "LeftWindows|WIN|1.25", "LeftAlt|ALT|1.25", "Space||6.25|SELECT|b", "RightAlt|ALT|1.25",
                    "None|FN|1.25", "Menu|MENU|1.25", "RightControl|CTRL|1.25" },
        };
        /// The keys right of the main block: "key description@column@row".
        static readonly string[] DeskSide =
        {
            "Delete|DEL|1|EJECT|a@15.5@1", "UpArrow|▲|1|▲|n@16.5@4", "LeftArrow|◄|1|◄|n@15.5@5", "DownArrow|▼|1|▼|n@16.5@5",
            "RightArrow|►|1|►|n@17.5@5",
        };

        static Color DeskKeyColor(string c)
        {
            switch (c)
            {
                case "g": return CrtStyle.Gold;
                case "r": return CrtStyle.Danger;
                case "a": return DriveAmber;
                case "n": return CrtStyle.Head;
                default: return new Color(0.4f, 0.64f, 1f);
            }
        }

        // --- When it shows ------------------------------------------------------------------------------------------------------

        /// The desk is up on the menus (Who's playing?, the main menu and its drawers), not over Pac-Man.
        bool DeskWanted => deskPref && session.Screen == AppScreen.Menu && !pacOpen;
        bool DeskOn => deskShown && deskBuilt;

        /// Every frame (Update): build it once wanted, show or hide it, move the keys and the camera.
        void TickDesk()
        {
            if (!deskPrefLoaded)
            {
                deskPrefLoaded = true;
                deskPref = PlayerPrefs.GetInt("desk_menu", 1) == 1;
            }
            bool want = DeskWanted;
            if (want && !deskBuilt)
                BuildDesk();
            if (deskBuilt && want != deskShown)
            {
                deskRoot.SetActive(want);
                deskCam.enabled = want;
                if (want && deskShownAt < 0f)
                    deskShownAt = Time.unscaledTime;
            }
            deskShown = want && deskBuilt;
            if (!deskShown)
                return;
            float dt = Time.unscaledDeltaTime;
            foreach (var k in deskKeys)
            {
                bool held = k.code != KeyCode.None && Input.GetKey(k.code) && GUIUtility.keyboardControl == 0;
                if (held)
                    k.press = 1f;
                else
                    k.press = Mathf.MoveTowards(k.press, 0f, dt * 9f);
                int i = deskKeys.IndexOf(k);
                k.hover = Mathf.MoveTowards(k.hover, deskHover == i ? 1f : 0f, dt * 8f);
                float down = 0.045f * Mathf.Min(1f, k.press * 1.6f) - 0.012f * k.hover;
                k.go.transform.position = new D3(k.rest.x, k.rest.y - k.half.y - down, k.rest.z).V;
                float glow = (k.act != null ? 0.9f : 0.3f) + 0.8f * k.hover + 1.2f * k.press;
                if (k.code == KeyCode.Return)
                    glow += 0.3f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f);
                if (k.code == KeyCode.Delete && (whoOpen || !EjectAvailable))
                    glow -= 0.6f;
                k.topMat.SetColor("_EmissionColor", Color.white * Mathf.Max(0.15f, glow));
            }
            // the drive light follows the 2D drive (DriveSlot.cs), the eject button lights on hover
            var led = deskDrive.ledOn ? deskDrive.led : new Color(0.1f, 0.13f, 0.19f);
            if (deskDrive.flash > 0f)
                led = Color.Lerp(led, Color.white, deskDrive.flash);
            deskLedMat.color = led;
            deskLedMat.SetColor("_EmissionColor", led * (deskDrive.ledOn ? 2f : 0f));
            deskEjectMat.SetColor("_EmissionColor", DriveAmber * (deskHover == DeskEjectHover ? 0.8f : 0.08f));
            // the screen's light on the desk, with a faint flicker
            deskScreenLight.intensity = 1.5f + (fxReduced ? 0f : 0.05f * Mathf.Sin(Time.unscaledTime * 50f));
            PlaceDeskCamera();
        }

        // --- Camera and the pointer ---------------------------------------------------------------------------------------------

        static readonly D3 DeskLook = new D3(0.3f, 1.8f, -1.1f);
        static readonly D3 DeskDir = new D3(0f, 0.36f, -1f).Norm;   // from the look point back to the camera
        const float DeskFov = 40f;
        D3 deskCamPos, deskCamF, deskCamR, deskCamU;

        void PlaceDeskCamera()
        {
            float aspect = Mathf.Max(0.3f, (float)UnityEngine.Screen.width / Mathf.Max(1, UnityEngine.Screen.height));
            float tv = Mathf.Tan(DeskFov * 0.5f * Mathf.Deg2Rad);
            float dist = Mathf.Max(2.5f / tv, 3.45f / (tv * aspect));
            if (deskShownAt >= 0f && !fxReduced)
            {
                float k = Mathf.Clamp01((Time.unscaledTime - deskShownAt) / 1.8f);
                dist *= 1f + 0.55f * (1f - k) * (1f - k) * (1f - k);  // the first look: the camera eases in from the dark
            }
            float mx = Input.mousePosition.x / Mathf.Max(1, UnityEngine.Screen.width) * 2f - 1f;
            float my = Input.mousePosition.y / Mathf.Max(1, UnityEngine.Screen.height) * 2f - 1f;
            float sway = fxReduced ? 0f : 1f;
            deskSwayX += (Mathf.Clamp(mx, -1f, 1f) * 0.3f * sway - deskSwayX) * Mathf.Min(1f, Time.unscaledDeltaTime * 3f);
            deskSwayY += (Mathf.Clamp(my, -1f, 1f) * 0.15f * sway - deskSwayY) * Mathf.Min(1f, Time.unscaledDeltaTime * 3f);
            var pos = DeskLook + DeskDir * dist + new D3(deskSwayX, deskSwayY, 0f);
            deskCamPos = pos;
            deskCamF = (DeskLook - pos).Norm;
            deskCamR = D3.Cross(new D3(0f, 1f, 0f), deskCamF).Norm;
            deskCamU = D3.Cross(deskCamF, deskCamR);
            deskCam.fieldOfView = DeskFov;
            deskCam.transform.position = pos.V;
            deskCam.transform.rotation = Quaternion.LookRotation(deskCamF.V, deskCamU.V);
        }

        /// The ray under a screen point (pixels, origin bottom left).
        void DeskRay(float sx, float sy, out D3 o, out D3 d)
        {
            float w = Mathf.Max(1, UnityEngine.Screen.width), h = Mathf.Max(1, UnityEngine.Screen.height);
            float tv = Mathf.Tan(DeskFov * 0.5f * Mathf.Deg2Rad);
            float nx = sx / w * 2f - 1f, ny = sy / h * 2f - 1f;
            o = deskCamPos;
            d = (deskCamF + deskCamR * (nx * tv * w / h) + deskCamU * (ny * tv)).Norm;
        }

        /// Where a ray meets the glass, on the UI canvas (false: off the glass).
        static bool DeskGlassPoint(D3 o, D3 d, out Vector2 canvas)
        {
            canvas = new Vector2(-10000f, -10000f);
            float z = DeskMonFront + 0.06f;  // (about where the curved glass is)
            if (Mathf.Abs(d.z) < 1e-5f)
                return false;
            float t = (z - o.z) / d.z;
            if (t <= 0f)
                return false;
            var p = o + d * t;
            float u = (p.x - (DeskMon.x - DeskGlassW / 2f)) / DeskGlassW, v = (p.y - (DeskMon.y - DeskGlassH / 2f)) / DeskGlassH;
            if (u < 0f || u > 1f || v < 0f || v > 1f)
                return false;
            canvas = new Vector2(u * W, (1f - v) * H);
            return true;
        }

        static bool DeskHitBox(D3 o, D3 d, D3 c, D3 half, out float tHit)
        {
            float t0 = 0f, t1 = 1e6f;
            tHit = 0f;
            for (int a = 0; a < 3; a++)
            {
                float oa = a == 0 ? o.x : a == 1 ? o.y : o.z, da = a == 0 ? d.x : a == 1 ? d.y : d.z;
                float lo = (a == 0 ? c.x - half.x : a == 1 ? c.y - half.y : c.z - half.z), hi = (a == 0 ? c.x + half.x : a == 1 ? c.y + half.y : c.z + half.z);
                if (Mathf.Abs(da) < 1e-7f)
                {
                    if (oa < lo || oa > hi)
                        return false;
                    continue;
                }
                float ta = (lo - oa) / da, tb = (hi - oa) / da;
                if (ta > tb) { float s = ta; ta = tb; tb = s; }
                t0 = Mathf.Max(t0, ta);
                t1 = Mathf.Min(t1, tb);
                if (t0 > t1)
                    return false;
            }
            tHit = t0;
            return true;
        }

        static D3 DeskEjectAt => new D3(DeskMon.x + DeskSlot.x + 0.38f, DeskChinY - 0.07f, DeskMonFront - 0.02f);

        /// What's under the pointer: a key's index, DeskEjectHover, or -1.
        int DeskPick(D3 o, D3 d)
        {
            int best = -1;
            float bestT = 1e9f;
            for (int i = 0; i < deskKeys.Count; i++)
                if (DeskHitBox(o, d, deskKeys[i].rest, deskKeys[i].half, out float t) && t < bestT)
                {
                    bestT = t;
                    best = i;
                }
            if (DeskHitBox(o, d, DeskEjectAt, new D3(0.08f, 0.035f, 0.04f), out float te) && te < bestT)
                best = DeskEjectHover;
            return best;
        }

        // --- OnGUI: the menu onto the glass -------------------------------------------------------------------------------------

        /// Before the menu draws: a click on a key or the eject button is taken here; the pointer moves onto the glass; and on Repaint
        /// the drawing goes into the glass's texture. Returns false when the menu shouldn't be drawn this event (a key took it).
        bool DeskGlassBegin()
        {
            deskRemapped = false;
            if (!DeskOn)
                return true;
            var e = Event.current;
            EnsureDeskTextures();
            // the real pointer, in screen pixels from the bottom left
            var mp = e.mousePosition;
            float sx = offX + mp.x * scale, sy = UnityEngine.Screen.height - (offY + mp.y * scale);
            DeskRay(sx, sy, out var o, out var d);
            if (e.type == EventType.Repaint || e.type == EventType.MouseMove || e.type == EventType.MouseDown)
                deskHover = DeskPick(o, d);
            if (e.type == EventType.MouseDown && e.button == 0 && deskHover >= 0)
            {
                if (deskHover == DeskEjectHover)
                    DeskKeyAction(KeyCode.Delete, true);
                else
                {
                    var k = deskKeys[deskHover];
                    k.press = 1f;
                    if (k.code != KeyCode.None)
                        DeskKeyAction(k.code, true);
                }
                e.Use();
                return false;
            }
            if (e.type == EventType.KeyDown && GUIUtility.keyboardControl == 0 && DeskRealKey(e.keyCode))
            {
                e.Use();
                return false;
            }
            deskSavedMouse = e.mousePosition;
            DeskGlassPoint(o, d, out var canvas);
            e.mousePosition = canvas;
            deskRemapped = true;
            if (e.type == EventType.Repaint)
            {
                DrawDeskKeyAtlas();
                RenderTexture.active = deskRt;
                GL.Clear(true, true, Color.black);
            }
            return true;
        }

        /// After the menu: scanlines over the glass, back to the screen, the pointer back where it was.
        void DeskGlassEnd()
        {
            if (!deskRemapped)
                return;
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                var line = new Color(0f, 0f, 0f, 0.16f);
                for (float y = 0f; y < H; y += 3f)
                    Ui.Fill(new Rect(0f, y, W, 1f), line);
                RenderTexture.active = null;
            }
            e.mousePosition = deskSavedMouse;
            deskRemapped = false;
        }

        /// The keys the menu doesn't read itself: 1-4, Delete and N (the arrows and Enter it already does; F1 and F2 are the dev menu
        /// and the log folder, so the menu keys are on the number row). With the Wiki open, the number keys type into its search.
        bool DeskRealKey(KeyCode c)
        {
            if (c == KeyCode.N && (!whoOpen || whoEdit != null))
                return false;
            bool number = c == KeyCode.Alpha1 || c == KeyCode.Alpha2 || c == KeyCode.Alpha3 || c == KeyCode.Alpha4;
            if (number && menuWikiOpen)
                return false;
            if (number || c == KeyCode.Delete || c == KeyCode.N)
                return DeskKeyAction(c, false);
            return false;
        }

        /// A lit key pressed (clicked, or typed for the keys the menu doesn't read): what it does on this screen.
        bool DeskKeyAction(KeyCode c, bool clicked)
        {
            if (profTr || pacOpen)
                return false;
            if (whoOpen)
            {
                if (whoEdit != null)
                    return false;
                if (c == KeyCode.LeftArrow && clicked) { CarStep(-1); return true; }
                if (c == KeyCode.RightArrow && clicked) { CarStep(1); return true; }
                if ((c == KeyCode.Return || c == KeyCode.Space) && clicked && !whoManage && WhoAt(CarMiddle) != null)
                {
                    ChooseProfile(WhoAt(CarMiddle).Id);
                    return true;
                }
                if (c == KeyCode.N)
                {
                    StartNewProfile();
                    return true;
                }
                return false;
            }
            if (settingsOpen || profileOpen || MenuIntroPlaying)
                return false;
            switch (c)
            {
                case KeyCode.Alpha1:
                    MenuSound(Sfx.MenuPlay);
                    if (PacSkin)
                        OpenPacman();
                    else if (menuPlayOpen)
                        PlayPickerBack();
                    else
                        OpenPlayPicker();
                    return true;
                case KeyCode.Alpha2:
                    MenuSound(Sfx.MenuKey);
                    SetBay(menuJoinOpen ? BayPage.None : BayPage.Join);
                    return true;
                case KeyCode.Alpha3:
                    MenuSound(Sfx.MenuKey);
                    ToggleMenuWiki();
                    return true;
                case KeyCode.Alpha4:
                    MenuSound(Sfx.MenuKey);
                    ToggleMenuSettings();
                    return true;
                case KeyCode.Delete:
                    if (!EjectAvailable)
                        return false;
                    StartProfEject();
                    return true;
                case KeyCode.Escape:
                    if (!clicked)
                        return false;
                    QuitWithSound();
                    return true;
            }
            return false;
        }

        /// The 2D / 3D switch at the top left of the menus (drawn over everything, with the real pointer).
        void DrawDeskToggle()
        {
            if (session.Screen != AppScreen.Menu || pacOpen)
                return;
            bool v = DkSwitch(new Rect(14f, 10f, 120f, 24f), deskPref, deskPref ? "3D DESK" : "3D DESK (OFF)");
            if (v != deskPref)
            {
                deskPref = v;
                PlayerPrefs.SetInt("desk_menu", v ? 1 : 0);
                SavePrefsSoon();
            }
        }

        // --- Textures -----------------------------------------------------------------------------------------------------------

        /// The glass's texture and the key atlas, the size of the screen (the menu draws into them with its usual matrix), and the
        /// glass's texture window: the UI canvas inside the screen.
        void EnsureDeskTextures()
        {
            int w = Mathf.Max(64, UnityEngine.Screen.width), h = Mathf.Max(64, UnityEngine.Screen.height);
            if (deskRt == null || deskRtW != w || deskRtH != h)
            {
                if (deskRt != null) { deskRt.Release(); deskKeyRt.Release(); }
                deskRt = new RenderTexture(w, h, 24);
                deskKeyRt = new RenderTexture(w, h, 24);
                deskRt.Create();
                deskKeyRt.Create();
                deskRtW = w;
                deskRtH = h;
                deskGlassMat.mainTexture = deskRt;
                foreach (var k in deskKeys)
                {
                    k.topMat.mainTexture = deskKeyRt;
                    k.topMat.SetTexture("_EmissionMap", deskKeyRt);
                }
                deskBadgeMat.mainTexture = deskKeyRt;
            }
            deskGlassMat.mainTextureScale = new Vector2(W * scale / w, H * scale / h);
            deskGlassMat.mainTextureOffset = new Vector2(offX / w, (h - offY - H * scale) / h);
            if (deskUvW != w || deskUvH != h)
            {
                deskUvW = w;
                deskUvH = h;
                foreach (var k in deskKeys)
                    k.top.uv = CellUv(k.cell, w, h);
                deskBadgeMesh.uv = CellUv(deskBadgeCell, w, h);
            }
        }

        /// A cell of the atlas (UI canvas) as the four corners' texture points, in the order DeskQuad lays them out.
        Vector2[] CellUv(Rect c, int w, int h)
        {
            float u0 = (offX + c.x * scale) / w, u1 = (offX + c.xMax * scale) / w;
            float v1 = 1f - (offY + c.y * scale) / h, v0 = 1f - (offY + c.yMax * scale) / h;
            return new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) };
        }

        /// Every key face (and the chin's badge) into the atlas, each in its cell: the cap, the small legend top left, the action.
        void DrawDeskKeyAtlas()
        {
            RenderTexture.active = deskKeyRt;
            GL.Clear(true, true, new Color(0.1f, 0.11f, 0.14f));
            foreach (var k in deskKeys)
            {
                var r = k.cell;
                Ui.Fill(r, new Color(0.14f, 0.16f, 0.2f));
                Ui.Fill(new Rect(r.x, r.y, r.width, r.height * 0.5f), new Color(0.17f, 0.19f, 0.24f));
                if (k.act != null && k.code.ToString().EndsWith("Arrow"))
                    Ui.Label(r, k.act, 34, k.color, TextAnchor.MiddleCenter, true);
                else if (k.act != null)
                {
                    if (k.legend.Length > 0)
                        Ui.Label(new Rect(r.x + 8f, r.y + 4f, r.width - 12f, 18f), k.legend, 13, k.color.WithAlpha(0.7f));
                    Ui.Label(new Rect(r.x + 4f, r.y + 20f, r.width - 8f, r.height - 30f), k.act, k.act.Length > 6 && k.w < 1.5f ? 13 : 17, k.color, TextAnchor.MiddleCenter, true);
                    Ui.Fill(new Rect(r.center.x - 10f, r.yMax - 12f, 20f, 3f), k.color);
                }
                else
                    Ui.Label(new Rect(r.x + 9f, r.y + 6f, r.width - 12f, 28f), k.legend, k.legend.Length > 2 ? 14 : 22, DeskKeyInk);
            }
            Ui.Fill(deskBadgeCell, new Color(0.085f, 0.09f, 0.11f));
            Ui.Label(deskBadgeCell, "ARENA CRT-14", 22, new Color(0.49f, 0.54f, 0.66f), TextAnchor.MiddleLeft, true);
            RenderTexture.active = null;
        }

        // --- Building it --------------------------------------------------------------------------------------------------------

        Material deskLit, deskGlassBase, deskBadgeMat;

        Material DeskMat(Color c, float gloss, float metal)
        {
            var m = new Material(deskLit) { color = c };
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metal);
            m.SetColor("_EmissionColor", Color.black);
            return m;
        }

        GameObject DeskPart(string name, Mesh mesh, Material m)
        {
            var go = new GameObject(name) { layer = DeskLayer };
            go.transform.SetParent(deskRoot.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        void BuildDesk()
        {
            deskBuilt = true;
            // the materials: from Resources so a build keeps their shaders (Docs/DeskMenu3D.md)
            var lit = Resources.Load<Material>("Desk/DeskLit");
            deskLit = lit != null ? new Material(lit) : new Material(Shader.Find("Standard"));
            deskLit.EnableKeyword("_EMISSION");
            var glass = Resources.Load<Material>("Desk/DeskGlass");
            deskGlassBase = glass != null ? new Material(glass) : new Material(Shader.Find("Unlit/Texture"));

            deskRoot = new GameObject("Desk") { layer = DeskLayer };
            DontDestroyOnLoad(deskRoot);
            var main = Camera.main;
            if (main != null)
                main.cullingMask &= ~(1 << DeskLayer);
            var camGo = new GameObject("Desk Camera") { layer = DeskLayer };
            camGo.transform.SetParent(deskRoot.transform, false);
            deskCam = camGo.AddComponent<Camera>();
            deskCam.clearFlags = CameraClearFlags.SolidColor;
            deskCam.backgroundColor = new Color(0.02f, 0.027f, 0.047f);
            deskCam.cullingMask = 1 << DeskLayer;
            deskCam.depth = (main != null ? main.depth : 0f) + 1f;
            deskCam.nearClipPlane = 0.1f;
            deskCam.farClipPlane = 60f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;  // (the default, the skybox's light, would wash it out)
            RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.12f);

            DeskLight(LightType.Spot, new D3(-4.5f, 6f, -4.5f), new D3(1.2f, 0.2f, -1.6f), new Color(1f, 0.84f, 0.63f), 2.2f, 18f, 45f, true);
            DeskLight(LightType.Directional, new D3(5f, 4f, 3f), new D3(0f, 0f, 0f), new Color(0.44f, 0.49f, 1f), 0.25f, 0f, 0f, false);
            deskScreenLight = DeskLight(LightType.Point, new D3(DeskMon.x, DeskMon.y, DeskMonFront - 1.4f), default, new Color(0.31f, 0.53f, 1f), 1.5f, 6f, 0f, false);

            var graphite = DeskMat(new Color(0.105f, 0.12f, 0.155f), 0.5f, 0.25f);
            var dark = DeskMat(new Color(0.012f, 0.014f, 0.02f), 0.1f, 0f);
            var deskMat = DeskMat(new Color(0.05f, 0.058f, 0.078f), 0.2f, 0.1f);
            // the desk and the wall behind
            DeskPart("Desk top", DeskBox(new D3(0f, -0.1f, -1.4f), new D3(8f, 0.1f, 3.5f)), deskMat);
            DeskPart("Wall", DeskBox(new D3(0f, 5f, 2.6f), new D3(15f, 7f, 0.05f)), DeskMat(new Color(0.03f, 0.035f, 0.05f), 0f, 0f));
            BuildDeskMonitor(graphite, dark);
            BuildDeskKeyboard();
            deskRoot.SetActive(false);
            deskCam.enabled = false;
        }

        Light DeskLight(LightType type, D3 pos, D3 at, Color c, float intensity, float range, float angle, bool shadows)
        {
            var go = new GameObject("Desk light") { layer = DeskLayer };
            go.transform.SetParent(deskRoot.transform, false);
            go.transform.position = pos.V;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = c;
            l.intensity = intensity;
            l.cullingMask = 1 << DeskLayer;
            if (type == LightType.Directional)
                go.transform.rotation = Quaternion.LookRotation((at - pos).Norm.V);
            if (type == LightType.Spot)
            {
                go.transform.rotation = Quaternion.LookRotation((at - pos).Norm.V);
                l.spotAngle = angle;
            }
            if (type != LightType.Directional)
                l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        void BuildDeskMonitor(Material graphite, Material dark)
        {
            float gx = DeskMon.x, gy = DeskMon.y, f = DeskMonFront;
            float bw = DeskBezelW, top = gy + DeskGlassH / 2f, bot = gy - DeskGlassH / 2f;
            float yTop = top + 0.25f, yBot = bot - 0.7f, sideW = (bw - DeskGlassW) / 4f;
            // the bezel round the glass: the top bar, the chin under it (deeper, for the drive) and the two sides
            DeskPart("Bezel top", DeskBox(new D3(gx, (top + yTop) / 2f, f + 0.15f), new D3(bw / 2f, (yTop - top) / 2f, 0.15f)), graphite);
            DeskPart("Bezel chin", DeskBox(new D3(gx, (bot + yBot) / 2f, f + 0.15f), new D3(bw / 2f, (bot - yBot) / 2f, 0.15f)), graphite);
            DeskPart("Bezel left", DeskBox(new D3(gx - DeskGlassW / 2f - sideW, gy, f + 0.15f), new D3(sideW, DeskGlassH / 2f, 0.15f)), graphite);
            DeskPart("Bezel right", DeskBox(new D3(gx + DeskGlassW / 2f + sideW, gy, f + 0.15f), new D3(sideW, DeskGlassH / 2f, 0.15f)), graphite);
            // a lit top edge, the housing behind, the neck and the foot
            DeskPart("Bezel rim", DeskBox(new D3(gx, yTop - 0.05f, f - 0.004f), new D3(bw / 2f - 0.12f, 0.006f, 0.004f)), DeskMat(new Color(0.3f, 0.42f, 0.7f), 0.8f, 0.6f));
            DeskPart("Housing", DeskBox(new D3(gx, (yTop + yBot) / 2f, f + 0.9f), new D3(bw / 2f - 0.15f, (yTop - yBot) / 2f - 0.15f, 0.6f)), DeskMat(new Color(0.085f, 0.095f, 0.12f), 0.4f, 0.2f));
            DeskPart("Housing back", DeskBox(new D3(gx, (yTop + yBot) / 2f, f + 1.9f), new D3(bw / 2f - 0.7f, (yTop - yBot) / 2f - 0.6f, 0.5f)), DeskMat(new Color(0.075f, 0.085f, 0.11f), 0.4f, 0.2f));
            DeskPart("Glass well", DeskBox(new D3(gx, gy, f + 0.2f), new D3(DeskGlassW / 2f + 0.02f, DeskGlassH / 2f + 0.02f, 0.05f)), dark);
            DeskPart("Neck", DeskBox(new D3(gx, (0.08f + yBot) / 2f, f + 0.6f), new D3(0.35f, (yBot - 0.08f) / 2f + 0.02f, 0.22f)), graphite);
            DeskPart("Foot", DeskBox(new D3(gx, 0.04f, f + 0.6f), new D3(1.2f, 0.04f, 0.75f)), DeskMat(new Color(0.09f, 0.1f, 0.13f), 0.55f, 0.3f));

            // the glass: a gently curved sheet showing the menu
            deskGlassMat = new Material(deskGlassBase);
            deskGlassMesh = DeskCurvedGlass(24, 14);
            DeskPart("Glass", deskGlassMesh, deskGlassMat);

            // the chin: the badge, two grilles, the drive (housing, slit, lip, light, eject) and the power light
            float cy = DeskChinY, cz = f - 0.005f;
            deskBadgeMat = new Material(deskLit);
            deskBadgeMat.SetFloat("_Glossiness", 0.6f);
            deskBadgeMat.SetFloat("_Metallic", 0.5f);
            deskBadgeMat.SetColor("_EmissionColor", Color.black);
            deskBadgeMesh = DeskQuad(new D3(gx - 1.55f, cy + 0.05f, cz - 0.002f), 0.62f, 0.09f);
            DeskPart("Badge", deskBadgeMesh, deskBadgeMat);
            var vent = DeskMat(new Color(0.02f, 0.022f, 0.03f), 0.1f, 0f);
            for (int i = 0; i < 5; i++)
            {
                DeskPart("Grille", DeskBox(new D3(gx - 1.55f, cy - 0.06f - i * 0.03f, cz), new D3(0.32f, 0.006f, 0.006f)), vent);
                DeskPart("Grille", DeskBox(new D3(gx - 0.2f, cy + 0.06f - i * 0.03f, cz), new D3(0.28f, 0.006f, 0.006f)), vent);
            }
            float dx = gx + DeskSlot.x;
            DeskPart("Drive", DeskBox(new D3(dx, cy, cz + 0.005f), new D3(0.52f, 0.12f, 0.015f)), DeskMat(new Color(0.05f, 0.055f, 0.07f), 0.5f, 0.5f));
            DeskPart("Slit", DeskBox(new D3(dx, cy + 0.025f, cz - 0.012f), new D3(0.42f, 0.022f, 0.006f)), dark);
            DeskPart("Lip", DeskBox(new D3(dx, cy - 0.005f, cz - 0.014f), new D3(0.43f, 0.006f, 0.006f)), DeskMat(new Color(0.24f, 0.26f, 0.3f), 0.8f, 0.8f));
            deskLedMat = DeskMat(new Color(0.1f, 0.13f, 0.19f), 0.3f, 0f);
            DeskPart("Drive light", DeskBox(new D3(dx - 0.4f, cy - 0.075f, cz - 0.012f), new D3(0.035f, 0.014f, 0.008f)), deskLedMat);
            deskEjectMat = DeskMat(new Color(0.16f, 0.18f, 0.22f), 0.6f, 0.6f);
            DeskPart("Eject", DeskBox(DeskEjectAt, new D3(0.08f, 0.035f, 0.025f)), deskEjectMat);
            var power = DeskMat(LampGreen, 0.3f, 0f);
            power.SetColor("_EmissionColor", LampGreen * 1.5f);
            DeskPart("Power light", DeskBox(new D3(gx + DeskGlassW / 2f - 0.05f, cy, cz - 0.01f), new D3(0.025f, 0.025f, 0.01f)), power);
        }

        void BuildDeskKeyboard()
        {
            var skirt = DeskMat(new Color(0.11f, 0.125f, 0.16f), 0.45f, 0.2f);
            float tw = 18.5f * DeskU, kd = (5f + 1.35f) * DeskU;
            DeskPart("Keyboard case", DeskBox(new D3(DeskKb.x, DeskKb.y + 0.07f, DeskKb.z), new D3(tw / 2f + 0.17f, 0.075f, kd / 2f + 0.17f)), DeskMat(new Color(0.1f, 0.11f, 0.145f), 0.55f, 0.35f));
            DeskPart("Keyboard well", DeskBox(new D3(DeskKb.x, DeskKb.y + 0.15f, DeskKb.z), new D3(tw / 2f + 0.04f, 0.01f, kd / 2f + 0.04f)), DeskMat(new Color(0.04f, 0.045f, 0.06f), 0.1f, 0f));
            deskKeys.Clear();
            for (int r = 0; r < DeskRows.Length; r++)
            {
                float c = 0f;
                foreach (var s in DeskRows[r])
                {
                    var f = s.Split('|');
                    if (f[0] == "-")
                    {
                        c += float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture);
                        continue;
                    }
                    var k = DeskParseKey(f, r, c);
                    c += k.w;
                }
            }
            foreach (var side in DeskSide)
            {
                var p = side.Split('@');
                DeskParseKey(p[0].Split('|'), int.Parse(p[2]), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) - 0.5f);
            }
            // the atlas cells, packed in rows across the UI canvas
            float x = 4f, y = 4f, unit = 86f, rowH = 72f;
            foreach (var k in deskKeys)
            {
                float cw = k.w * unit;
                if (x + cw > W - 4f)
                {
                    x = 4f;
                    y += rowH + 4f;
                }
                k.cell = new Rect(x, y, cw, rowH);
                x += cw + 4f;
            }
            deskBadgeCell = new Rect(4f, y + rowH + 8f, 300f, 44f);
            foreach (var k in deskKeys)
            {
                float w = k.w * DeskU - 0.022f, d = DeskU - 0.022f;
                k.half = new D3(w / 2f, 0.05f, d / 2f);
                var go = new GameObject("Key " + k.legend) { layer = DeskLayer };
                go.transform.SetParent(deskRoot.transform, false);
                var cap = new GameObject("Cap") { layer = DeskLayer };
                cap.transform.SetParent(go.transform, false);
                cap.AddComponent<MeshFilter>().sharedMesh = DeskBox(new D3(0f, 0.05f, 0f), new D3(w / 2f, 0.05f, d / 2f));
                cap.AddComponent<MeshRenderer>().sharedMaterial = skirt;
                var face = new GameObject("Face") { layer = DeskLayer };
                face.transform.SetParent(go.transform, false);
                k.top = DeskTopQuad(new D3(0f, 0.102f, 0f), w / 2f - 0.015f, d / 2f - 0.015f);
                face.AddComponent<MeshFilter>().sharedMesh = k.top;
                k.topMat = new Material(deskLit);
                k.topMat.EnableKeyword("_EMISSION");
                k.topMat.SetFloat("_Glossiness", 0.45f);
                k.topMat.SetFloat("_Metallic", 0.1f);
                face.AddComponent<MeshRenderer>().sharedMaterial = k.topMat;
                k.go = go;
                go.transform.position = new D3(k.rest.x, k.rest.y - k.half.y, k.rest.z).V;
            }
        }

        DeskKeyCap DeskParseKey(string[] f, int row, float col)
        {
            var k = new DeskKeyCap
            {
                code = DeskCode(f[0]),
                legend = f.Length > 1 ? f[1] : "",
                w = f.Length > 2 ? float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture) : 1f,
                act = f.Length > 3 ? f[3] : null,
                color = f.Length > 4 ? DeskKeyColor(f[4]) : DeskKeyInk,
                row = row,
                col = col,
            };
            // rows run from the back (row 0, the function keys) to the front
            float z = (row == 0 ? 0f : row + 0.35f) * DeskU;
            float tw = 18.5f * DeskU, kd = (5f + 1.35f) * DeskU;
            float x = DeskKb.x - tw / 2f + (col + k.w / 2f) * DeskU;
            float zz = DeskKb.z + kd / 2f - z - DeskU / 2f;
            k.rest = new D3(x, DeskKb.y + 0.21f, zz);
            deskKeys.Add(k);
            return k;
        }

        // --- Meshes -------------------------------------------------------------------------------------------------------------

        /// An axis-aligned box around c with half sizes h (each face its own corners, so it shades flat).
        static Mesh DeskBox(D3 c, D3 h)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            D3[] n = { new D3(0, 0, -1), new D3(0, 0, 1), new D3(1, 0, 0), new D3(-1, 0, 0), new D3(0, 1, 0), new D3(0, -1, 0) };
            foreach (var nn in n)
            {
                D3 a1 = Mathf.Abs(nn.y) > 0.5f ? new D3(1, 0, 0) : new D3(0, 1, 0);
                D3 u = D3.Cross(a1, nn), w = D3.Cross(nn, u);
                if (D3.Dot(D3.Cross(w, u), nn) < 0f)
                    u = u * -1f;
                var cc = c + new D3(nn.x * h.x, nn.y * h.y, nn.z * h.z);
                var uu = new D3(u.x * h.x, u.y * h.y, u.z * h.z);
                var ww = new D3(w.x * h.x, w.y * h.y, w.z * h.z);
                DeskFace(v, uv, t, cc, uu, ww);
            }
            return DeskMesh(v, uv, t);
        }

        /// A face round c spanning ±u and ±w, facing Cross(w, u).
        static void DeskFace(List<Vector3> v, List<Vector2> uv, List<int> t, D3 c, D3 u, D3 w)
        {
            int i = v.Count;
            v.Add((c - u - w).V);
            v.Add((c - u + w).V);
            v.Add((c + u + w).V);
            v.Add((c + u - w).V);
            uv.Add(new Vector2(0f, 0f));
            uv.Add(new Vector2(0f, 1f));
            uv.Add(new Vector2(1f, 1f));
            uv.Add(new Vector2(1f, 0f));
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        /// A flat face toward the camera (−z) round c: half width hw, half height hh.
        static Mesh DeskQuad(D3 c, float hw, float hh)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            DeskFace(v, uv, t, c, new D3(hw, 0f, 0f), new D3(0f, hh, 0f));
            return DeskMesh(v, uv, t);
        }

        /// A key's face: flat, facing up, its top edge away from you.
        static Mesh DeskTopQuad(D3 c, float hw, float hd)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            DeskFace(v, uv, t, c, new D3(hw, 0f, 0f), new D3(0f, 0f, hd));
            return DeskMesh(v, uv, t);
        }

        /// The glass: a grid bulging toward you in the middle, its texture the whole menu.
        static Mesh DeskCurvedGlass(int nx, int ny)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float u = (float)i / nx, w = (float)j / ny, ax = u * 2f - 1f, ay = w * 2f - 1f;
                    float bulge = 0.1f * (1f - ax * ax * 0.9f) * (1f - ay * ay * 0.9f);
                    v.Add(new D3(DeskMon.x - DeskGlassW / 2f + u * DeskGlassW, DeskMon.y - DeskGlassH / 2f + w * DeskGlassH, DeskMonFront + 0.12f - bulge).V);
                    uv.Add(new Vector2(u, w));
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + nx + 1;
                    t.Add(a); t.Add(b); t.Add(b + 1);
                    t.Add(a); t.Add(b + 1); t.Add(a + 1);
                }
            return DeskMesh(v, uv, t);
        }

        static Mesh DeskMesh(List<Vector3> v, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh();
            m.vertices = v.ToArray();
            m.uv = uv.ToArray();
            m.triangles = t.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// A small 3D vector for the desk's own maths (kept off Unity's types so the stubs stay small).
        struct D3
        {
            public float x, y, z;
            public D3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
            public static D3 operator +(D3 a, D3 b) => new D3(a.x + b.x, a.y + b.y, a.z + b.z);
            public static D3 operator -(D3 a, D3 b) => new D3(a.x - b.x, a.y - b.y, a.z - b.z);
            public static D3 operator *(D3 a, float k) => new D3(a.x * k, a.y * k, a.z * k);
            public static float Dot(D3 a, D3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
            public static D3 Cross(D3 a, D3 b) => new D3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
            public float Len => Mathf.Sqrt(x * x + y * y + z * z);
            public D3 Norm { get { float l = Len; return l > 1e-6f ? this * (1f / l) : this; } }
            public Vector3 V => new Vector3(x, y, z);
        }
    }
}
