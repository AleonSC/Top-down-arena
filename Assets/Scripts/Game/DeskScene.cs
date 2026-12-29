using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The 3D desk of Who's playing? (Docs/DeskMenu3D.md), built from code (no scene assets) and seen by its own perspective camera:
    /// a CRT monitor on a hard drive unit with the floppy slot in its front, on a textured desk with the keyboard in front, seen from above and in front, in front of a backdrop
    /// (DeskBackdrops.cs), and the profiles' floppy disks as flat cards up close in an endless carousel laid out as the 2D one (the
    /// carousel's own place and clicks, DiskCarousel.cs; its keys and windows in DeskWho.cs). The monitor shows a standby screen until a disk is
    /// picked: the disk flies into the drive, the drive reads it, and the camera zooms into the glass, where the digital main menu
    /// (DeskMenu.cs) takes over the whole screen. Ejecting plays it backwards. Delete and N still work from the real keyboard
    /// (DeskKeyAction). The 2D / 3D switch at the menus' top left, back to the flat machine (DrawDeskToggle),
    /// is retired with the rest of the 2D game (`Flat2D`, Views/ViewMode.cs).
    public partial class ArenaApp
    {
        const int DeskLayer = 31;
        bool deskPref = true;         // the switch: the desk and its digital menu, or the flat machine
        bool deskPrefLoaded;
        bool deskBuilt, deskShown;
        float deskShownAt = -1f;      // when the desk first came up (the camera eases in)
        GameObject deskRoot, deskGlass;
        Camera deskCam;
        Light deskScreenLight;
        RenderTexture deskRt, deskKeyRt, deskDiskRt, deskBackRt;
        Material deskGlassMat, deskReadLed, deskReadyLed, deskLit, deskGlassBase;
        int deskRtW, deskRtH, deskUvW = -1, deskUvH = -1;
        float deskSwayX, deskSwayY;
        int deskHover = -1;           // the key under the pointer

        // The disk going in (deskLoad) or coming out (deskEject): its clock, and which profile it is.
        bool deskLoad, deskEject;
        float deskT, deskPrevT;
        float deskFf;  // skipped: the clock's speed while it fast-forwards to the end in ProfTrFfLen (0: playing normally)
        int deskSlotProfile = -1;
        string deskDiskName = "";
        const float DeskLoadLen = 4.2f, DeskLoadMove = 1.6f, DeskReadEnd = 2.5f, DeskZoomAt = 2.9f;
        const float DeskMenuWarmAt = 1.9f;  // READING..., the disk in: the menu's warm-up draw (DrawDeskTextures)
        bool deskMenuWarm;
        const float DeskEjectLen = 3.1f, DeskUnzoomEnd = 1.1f, DeskOutAt = 1.5f;

        // --- Layout (world units; left-handed, y up, the camera looks along +z) -----------------------------------------------
        const float DeskGlassW = 4.2f, DeskGlassH = DeskGlassW * H / W;    // the glass is the menu's own shape, so the zoom ends on it
        const float DeskBezelW = DeskGlassW + 0.5f;
        const float DeskMonFront = -1.3f;                                  // the bezel's front face (z; moved 1 forward on the desk, owner Nov 29)
        const float DeskGlassZ = DeskMonFront + 0.12f;                     // the glass's flat plane (it bulges toward you from here)
        const float DeskDriveTop = 0.64f, DeskDriveFront = -1.45f;         // the hard drive unit the monitor sits on
        const float DeskChin = 0.32f;
        static readonly D3 DeskMon = new D3(0f, DeskDriveTop + DeskChin + DeskGlassH / 2f, 0f);  // the glass's centre
        static readonly D3 DeskSlot = new D3(0f, 0.4f, DeskDriveFront);    // the floppy slot's centre, on the drive's front
        const float DeskU = 0.19f;                                         // one key unit
        static readonly D3 DeskKb = new D3(-0.3f, 0.03f, -2.7f);           // the keyboard's centre on the desk, just in front of the drive; 0.3 left so it and its trackpad (DeskTrackpad.cs) sit centred together
        const float DeskDiskHalf = 0.58f, DeskDiskT = 0.035f;
        const float DeskCarDepth = 3.2f;                                   // how far in front of the camera the carousel's disks float

        // --- When it shows ------------------------------------------------------------------------------------------------------

        /// The desk and its digital menu are in use: the switch is on, on the menus, not over Pac-Man.
        bool DeskMode => deskPref && session.Screen == AppScreen.Menu && !pacOpen;
        /// The 3D scene is up: Who's playing?, or a disk going in or out (the menu itself is drawn flat, zoomed in).
        bool DeskOn => deskShown && deskBuilt;
        bool DeskSceneWanted => DeskMode && (whoOpen || deskLoad || deskEject);

        /// Every frame (Update): build it once wanted, show or hide it, run the disk's clock, move the disks, keys and camera.
        void TickDesk()
        {
            if (!deskPrefLoaded)
            {
                deskPrefLoaded = true;
                deskPref = !Flat2D || PlayerPrefs.GetInt("desk_menu", 1) == 1;
            }
            if (!DeskMode && (deskLoad || deskEject))
                EndDeskMove();  // the switch went off (or the screen changed) mid-move: finish it at once
            bool want = DeskSceneWanted;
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
            PickDeskLook();  // the cream one made in Blender, or the one built in code (DeskCream.cs)
            TickDeskMove(Time.unscaledDeltaTime);
            PlaceDeskCamera();
            PlaceDeskDisks();
            TickDeskKeys(Time.unscaledDeltaTime);
            TickDeskLights();
            TickDeskRack(Time.unscaledDeltaTime);
            TickDeskPhone(Time.unscaledDeltaTime);
            TickDeskTrackpad();
            TickDeskNeonSign();
            TickDeskCream();
        }

        // --- The disk going in and out ------------------------------------------------------------------------------------------

        /// A profile was picked with the desk up (from StartProfTrIn): the disk flies into the drive, then the zoom into the menu.
        void StartDeskLoad(string id)
        {
            whoOpen = false;
            int slot = whoList.FindIndex(p => p.Id == id);
            if (slot < 0)
            {
                WhoRefresh();  // (the list is read from disk: only when it's stale, not on every pick)
                slot = whoList.FindIndex(p => p.Id == id);
            }
            menuIntroDone = true;  // the menu's own intro (the machine's) never plays here
            menuIntroT = MenuIntroLen;
            ShutBay();
            if (slot < 0 || !fxOn)
                return;  // no move: straight to the menu
            whoManage = false;
            whoCarPos = whoCarTarget = slot;
            deskSlotProfile = slot;
            deskDiskName = whoList[slot].Name.ToUpperInvariant();
            deskLoad = true;
            deskEject = false;
            deskT = 0f;
            deskPrevT = -0.0001f;
            deskFf = 0f;
        }

        /// The menu's eject (from StartProfEject): the zoom back out, the disk out of the drive and back onto the carousel, Who's playing?.
        void StartDeskEject()
        {
            WhoRefresh();
            int slot = whoList.FindIndex(p => p.Id == ProfileStore.ActiveId);
            whoManage = false;
            whoEdit = null;
            whoError = "";
            whoArmed = null;
            SetBay(BayPage.None);
            if (slot < 0 || !fxOn)
            {
                OpenWho();
                return;
            }
            whoCarPos = whoCarTarget = slot;
            deskSlotProfile = slot;
            deskDiskName = whoList[slot].Name.ToUpperInvariant();
            deskRackOpen = true;  // the disk comes back out into the carousel (DeskRack.cs)
            deskRackOpenK = 1f;
            deskEject = true;
            deskLoad = false;
            deskT = 0f;
            deskPrevT = -0.0001f;
            deskFf = 0f;
        }

        void TickDeskMove(float dt)
        {
            if (!deskLoad && !deskEject)
                return;
            float len = deskLoad ? DeskLoadLen : DeskEjectLen;
            if (deskFf <= 0f && Input.anyKeyDown && deskT > 0.25f)
                deskFf = Mathf.Max(1f, (len - deskT) / ProfTrFfLen);  // skipped: fast-forward the rest in half a second, as the 2D move
            dt = Mathf.Min(dt, EnterMaxStep);  // a hitch pauses the move instead of jumping it ahead (as the lobby's entrance, LobbyEnter.cs)
            if (deskFf > 0f)
                deskT = Mathf.Min(len, deskT + dt * deskFf);  // silently
            else
            {
                deskT += fxReduced ? dt * 1.6f : dt;
                PlayDeskCues(deskPrevT, deskT);
            }
            deskPrevT = deskT;
            if (deskT >= len)
                EndDeskMove();
        }

        void EndDeskMove()
        {
            bool ejecting = deskEject;
            deskLoad = deskEject = false;
            if (ejecting)
            {
                OpenWho();
                deskWhoInAt = Time.unscaledTime;  // its keys and windows fade back in (DeskWho.cs)
            }
        }

        static readonly Sfx[] DeskLoadSfx = { Sfx.ProfSelect, Sfx.DiskFly, Sfx.DiskTip, Sfx.DiskSlide, Sfx.DiskClick, Sfx.DiskRead, Sfx.DiskReady, Sfx.BossWhoosh };
        static readonly float[] DeskLoadAt = { 0f, 0.35f, 0.9f, 1.15f, 1.6f, 1.75f, 2.5f, 2.95f };
        static readonly Sfx[] DeskEjectSfx = { Sfx.MenuEject, Sfx.BossWhoosh, Sfx.DiskClick, Sfx.DiskEject, Sfx.DiskFly, Sfx.DiskLift };
        static readonly float[] DeskEjectAt = { 0f, 0.1f, 1.5f, 1.55f, 1.95f, 2.75f };

        void PlayDeskCues(float a, float b)
        {
            if (sounds == null || b <= a)
                return;
            var sfx = deskLoad ? DeskLoadSfx : DeskEjectSfx;
            var at = deskLoad ? DeskLoadAt : DeskEjectAt;
            for (int i = 0; i < at.Length; i++)
                if (a < at[i] && at[i] <= b)
                    sounds.Play(sfx[i], 0.65f, Time.unscaledTime);
        }

        /// How far the camera is zoomed into the glass (0: the desk, 1: the glass fills the screen).
        float DeskZoom
        {
            get
            {
                if (deskLoad)
                    return EaseInOut(Seg(deskT, DeskZoomAt, DeskLoadLen));
                if (deskEject)
                    return 1f - EaseInOut(Seg(deskT, 0f, DeskUnzoomEnd));
                return 0f;
            }
        }

        /// The flying disk's path, u from 0 (the middle of the carousel, up close: a0, facing you, at scale s0) to 1 (in the drive): back
        /// and up, across and down to the slot growing to its real size and tipping flat (its shutter first), then in.
        static void DeskDiskPath(float u, D3 a0, Quaternion up, float s0, out D3 pos, out Quaternion rot, out float s)
        {
            var a = a0;
            var b = a + new D3(0f, 0.35f, 1.2f);
            var c = DeskSlot + new D3(0f, 0.02f, -0.95f);
            var d = DeskSlot + new D3(0f, 0.02f, 0.55f);
            var flat = Quaternion.LookRotation(new Vector3(0f, -1f, 0f), new Vector3(0f, 0f, 1f));
            if (u < 0.22f)
            {
                float k = EaseInOut(u / 0.22f);
                pos = a + (b - a) * k;
                rot = up;
                s = s0;
            }
            else if (u < 0.72f)
            {
                float k = EaseInOut((u - 0.22f) / 0.5f);
                pos = b + (c - b) * k + new D3(0f, Mathf.Sin(k * Mathf.PI) * 0.2f, 0f);
                rot = Quaternion.Slerp(up, flat, k);
                s = Mathf.Lerp(s0, 1f, k);
            }
            else
            {
                float k = EaseInOut(Mathf.Min(1f, (u - 0.72f) / 0.28f));
                pos = c + (d - c) * k;
                rot = flat;
                s = 1f;
            }
        }

        // --- The floating disks -------------------------------------------------------------------------------------------------

        /// One disk on the carousel (or the one flying): its object, its face's cell on the disk atlas, and which disk it shows.
        class DeskDisk
        {
            public GameObject go;
            public Mesh face;
            public Material faceMat;
            public float dim = 1f;     // how much of its face shows (1 the middle, less toward the ends, as the 2D carousel fades)
            public Rect cell;
            public int profile = -1;   // its place on the carousel (the blank disk too, while a new profile is named)
            public float off;          // its offset from the middle
            public D3 pos, right, up;  // where it is now (for clicks)
            public float half;
            public bool shown;
            public int drawn = -1;     // the profile its atlas cell holds (DrawDeskTextures draws after the frame is rendered)
            public bool taken;         // (PlaceDeskDisks' bookkeeping)
        }
        readonly List<DeskDisk> deskDisks = new List<DeskDisk>();
        const int DeskDiskSlots = 8;   // the flying disk and the carousel's places (offsets -3 to 3), any disk any place (PlaceDeskDisks)

        /// Where a disk sits on the carousel, offset `off` from the middle: the 2D carousel's own layout (CarRect), a little smaller and
        /// lower so the glass shows above it. alpha: its fade toward the ends.
        static Rect DeskCarRect(float off, out float alpha)
        {
            var r = CarRect(off, out alpha);
            float size = r.width * 0.84f;
            return new Rect(r.center.x - size / 2f, r.center.y + 88f - size / 2f, size, size);
        }

        /// A canvas point, depth units in front of the desk camera.
        D3 DeskFromCanvas(Vector2 c, float depth)
        {
            float w = Mathf.Max(1, UnityEngine.Screen.width), h = Mathf.Max(1, UnityEngine.Screen.height);
            float tv = Mathf.Tan(DeskFov * 0.5f * Mathf.Deg2Rad);
            float nx = (offX + c.x * scale) / w * 2f - 1f, ny = 1f - (offY + c.y * scale) / h * 2f;
            return deskCamPos + deskCamF * depth + deskCamR * (nx * depth * tv * w / h) + deskCamU * (ny * depth * tv);
        }

        /// A disk flat toward you, up close, filling canvas rect r: where, which way and how big (1: its real size).
        void DeskCarPose(Rect r, float depth, out D3 pos, out Quaternion rot, out float s)
        {
            float h = Mathf.Max(1, UnityEngine.Screen.height), tv = Mathf.Tan(DeskFov * 0.5f * Mathf.Deg2Rad);
            pos = DeskFromCanvas(r.center, depth);
            s = r.width / 2f * (2f * depth * tv / h * scale) / DeskDiskHalf;
            rot = Quaternion.LookRotation(deskCamF.V, deskCamU.V);
        }

        /// The disks as the 2D carousel shows them, but real: flat cards up close in front of the desk, the middle one large, the reel
        /// endless (each disk at every place it holds within reach); they sink away while a disk goes in. The one going in or out
        /// flies between the middle of the carousel and the drive (DeskDiskPath).
        void PlaceDeskDisks()
        {
            foreach (var d in deskDisks)
                d.shown = d.taken = false;
            deskFlyer = null;
            float t = Time.unscaledTime;
            if ((deskLoad || deskEject) && deskSlotProfile >= 0)
            {
                float u = deskLoad ? Seg(deskT, 0f, DeskLoadMove) : 1f - Seg(deskT, DeskOutAt, DeskEjectLen);
                if (u < 0.999f)
                {
                    var d = deskDisks[0];
                    foreach (var c in deskDisks)
                        if (c.drawn == deskSlotProfile)
                        {
                            d = c;  // the one already showing its face (the middle disk as it lifts off)
                            break;
                        }
                    deskFlyer = d;
                    d.taken = true;
                    d.profile = deskSlotProfile;
                    d.off = 0f;
                    DeskCarPose(DeskCarRect(0f, out _), DeskCarDepth, out var p0, out var r0, out float s0);
                    DeskDiskPath(u, p0, r0, s0, out var pos, out var rot, out float s);
                    SetDeskDisk(d, pos, rot, s);
                    d.dim = 1f;
                }
            }
            bool arc = whoOpen && deskRackOpenK > 0.001f || deskLoad && deskT < 0.4f || deskEject && deskT > DeskEjectLen - 0.4f;  // (put away in the rack until it's clicked, DeskRack.cs)
            if (arc)
            {
                int n = CarCount;
                float sink = deskLoad ? Seg(deskT, 0.05f, 0.4f) : deskEject ? 1f - Seg(deskT, DeskEjectLen - 0.4f, DeskEjectLen) : 0f;
                if (!deskLoad && !deskEject)
                    sink = 1f - EaseInOut(deskRackOpenK);  // rising out as the rack opens, sinking away as it's put away
                deskCarPlaces.Clear();
                for (int i = 0; i < n; i++)
                {
                    float off = CarOffset(i);
                    for (int w = -1; w <= 1; w++)
                    {
                        float o = off + w * n;
                        if ((w != 0 && n <= 1) || Mathf.Abs(o) > 2.7f)
                            continue;
                        if ((deskLoad || deskEject) && i == deskSlotProfile && Mathf.Abs(o) < 0.5f)
                            continue;  // the flying one
                        deskCarPlaces.Add(new DeskPlace { profile = i, off = o });
                    }
                }
                // each place goes to a disk whose atlas cell already holds that profile's face where one can: the faces are drawn
                // after the frame renders, so a disk handed a new profile would show the old one's face (or a blank) for a frame. That
                // was the flicker as the carousel came back after an eject (the flying disk landing shifted every disk after it).
                for (int pass = 0; pass < 2; pass++)
                    foreach (var place in deskCarPlaces)
                    {
                        int i = place.profile;
                        float o = place.off;
                        if (PlacedDeskDisk(i, o))
                            continue;
                        DeskDisk d = null;
                        foreach (var c in deskDisks)
                            if (!c.taken && (pass == 1 || c.drawn == i))
                            {
                                d = c;
                                break;
                            }
                        if (d == null)
                            continue;
                        d.taken = true;
                        d.profile = i;
                        d.off = o;
                        var r = DeskCarRect(o, out float a);
                        r.y += (fxReduced ? 0f : Mathf.Sin(t * 1.4f + i * 1.7f) * 3f) + sink * 340f;
                        DeskCarPose(r, DeskCarDepth + Mathf.Abs(o) * 0.12f, out var pos, out var rot, out float s);
                        SetDeskDisk(d, pos, rot, s);
                        d.dim = Mathf.Lerp(0.04f, 1f, a * a * a);  // fading out hard toward the ends (owner, Nov 29; drawn into its face, DrawDeskTextures)
                    }
            }
            foreach (var d in deskDisks)
                d.go.SetActive(d.shown && d.drawn == d.profile);  // (a face not drawn yet waits a frame instead of showing another's)
        }

        DeskDisk deskFlyer;  // the disk going in or out, if one is up
        struct DeskPlace { public int profile; public float off; }
        readonly List<DeskPlace> deskCarPlaces = new List<DeskPlace>();

        bool PlacedDeskDisk(int profile, float off)
        {
            foreach (var d in deskDisks)
                if (d.taken && d.profile == profile && d.off == off)
                    return true;
            return false;
        }

        void SetDeskDisk(DeskDisk d, D3 pos, Quaternion rot, float s)
        {
            d.shown = true;
            d.go.transform.position = pos.V;
            d.go.transform.rotation = rot;
            d.go.transform.localScale = new Vector3(s, s, s);
            var r = rot * new Vector3(1f, 0f, 0f);
            var u = rot * new Vector3(0f, 1f, 0f);
            d.pos = pos;
            d.right = new D3(r.x, r.y, r.z);
            d.up = new D3(u.x, u.y, u.z);
            d.half = DeskDiskHalf * s;
        }

        /// A disk's outline on the UI canvas (for the carousel's clicks and the Rename / Delete chips under the middle one).
        Rect DeskDiskRect(DeskDisk d)
        {
            float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
            for (int i = 0; i < 4; i++)
            {
                var p = d.pos + d.right * (d.half * ((i & 1) == 0 ? -1f : 1f)) + d.up * (d.half * (i < 2 ? -1f : 1f));
                var c = DeskToCanvas(p);
                x0 = Mathf.Min(x0, c.x); x1 = Mathf.Max(x1, c.x);
                y0 = Mathf.Min(y0, c.y); y1 = Mathf.Max(y1, c.y);
            }
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }

        /// Who's playing?'s carousel with the desk up (in place of DrawCarousel): clicks on the 3D disks (a side one comes to the
        /// middle, the middle one goes in; hit where each disk comes to rest), and Rename / Delete under the middle one while managing.
        void DrawDeskCarousel(bool live)
        {
            DeskDisk mid = null;
            var order = new List<DeskDisk>();
            for (int i = 0; i < deskDisks.Count; i++)
                if (deskDisks[i].shown && deskDisks[i] != deskFlyer)
                    order.Add(deskDisks[i]);
            order.Sort((a, b) => Mathf.Abs(b.off).CompareTo(Mathf.Abs(a.off)));
            // Clicks hit each disk where it comes to rest (its place once the carousel stops easing and the disks finish rising out of
            // the rack), not where it is drawn this frame: Ui.HitArea wants the press and the release in one rect, and a disk still
            // rising ~340 px in its first 0.3 s left a quick click on it with nothing.
            float settle = whoCarPos - whoCarTarget;
            live &= DeskCarouselOut;  // (not while the disks sink back into the rack)
            foreach (var d in order)
            {
                float rest = d.off + settle;
                if (Mathf.Abs(rest) < 0.5f)
                {
                    mid = d;
                    continue;
                }
                if (Mathf.Abs(rest) < 2.5f && live && whoEdit == null && Ui.HitArea(DeskCarRect(rest, out _)) && !carDragged)
                {
                    whoCarTarget = Mathf.Round(whoCarTarget) + Mathf.Round(rest);
                    MenuSound(Sfx.MenuKey, 0.45f);
                }
            }
            if (mid == null)
                return;
            var p = WhoAt(mid.profile);
            if (p == null)
                return;
            if (whoManage && whoEdit == null)
                DrawManageChips(DeskDiskRect(mid), p);
            else if (live && whoEdit == null && Ui.HitArea(DeskCarRect(0f, out _)) && !carDragged)
                ChooseProfile(p.Id);
        }

        // --- The keyboard -------------------------------------------------------------------------------------------------------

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
            public Material topMat, cream;  // (cream: its look on the cream desk, DeskCream.cs)
            public D3 rest, half;      // world centre of the cap at rest, its half size (for the pointer)
            public float press, hover;
            public Rect cell;          // where its face is drawn on the key atlas (UI canvas)
        }
        readonly List<DeskKeyCap> deskKeys = new List<DeskKeyCap>();
        Rect deskCrtBadge, deskHdBadge;
        Mesh deskCrtBadgeMesh, deskHdBadgeMesh;
        Material deskBadgeMat;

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
            new[] { "BackQuote|`", "Alpha1|1", "Alpha2|2", "Alpha3|3", "Alpha4|4", "Alpha5|5", "Alpha6|6",
                    "Alpha7|7", "Alpha8|8", "Alpha9|9", "Alpha0|0", "Minus|-", "Equals|=", "Backspace|BKSP|2" },
            new[] { "Tab|TAB|1.5", "Q|Q", "W|W", "E|E", "R|R", "T|T", "Y|Y", "U|U", "I|I", "O|O", "P|P", "LeftBracket|[", "RightBracket|]",
                    "Backslash|\\|1.5" },
            new[] { "CapsLock|CAPS|1.75", "A|A", "S|S", "D|D", "F|F", "G|G", "H|H", "J|J", "K|K", "L|L", "Semicolon|;", "Quote|'",
                    "Return|ENTER|2.25|LOAD DISK|g" },
            new[] { "LeftShift|SHIFT|2.25", "Z|Z", "X|X", "C|C", "V|V", "B|B", "N|N|1|NEW DISK|b", "M|M", "Comma|,", "Period|.", "Slash|/",
                    "RightShift|SHIFT|2.75" },
            new[] { "LeftControl|CTRL|1.25", "LeftWindows|WIN|1.25", "LeftAlt|ALT|1.25", "Space||6.25|LOAD DISK|b", "RightAlt|ALT|1.25",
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

        void TickDeskKeys(float dt)
        {
            for (int i = 0; i < deskKeys.Count; i++)
            {
                var k = deskKeys[i];
                bool held = k.code != KeyCode.None && Input.GetKey(k.code) && GUIUtility.keyboardControl == 0;
                k.press = held ? 1f : Mathf.MoveTowards(k.press, 0f, dt * 9f);
                k.hover = Mathf.MoveTowards(k.hover, deskHover == i ? 1f : 0f, dt * 8f);
                k.go.transform.position = new D3(k.rest.x, k.rest.y - k.half.y - DeskKeyDown(k), k.rest.z).V;
                float glow = (k.act != null ? 0.9f : 0.3f) + 0.8f * k.hover + 1.2f * k.press;
                if (k.code == KeyCode.Return && whoOpen)
                    glow += 0.3f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f);
                bool menuKey = k.code == KeyCode.Delete || k.act != null && k.code.ToString().StartsWith("Alpha");  // dark until the menu is up
                if (menuKey && whoOpen)
                    glow -= 0.7f;
                k.topMat.SetColor("_EmissionColor", Color.white * Mathf.Max(0.12f, glow));
            }
        }

        /// How far down a key is: pressed, or a hair up under the pointer.
        static float DeskKeyDown(DeskKeyCap k) => 0.045f * Mathf.Min(1f, k.press * 1.6f) - 0.012f * k.hover;

        bool DeskReading => deskLoad && deskT > DeskLoadMove && deskT < DeskReadEnd || deskEject && deskT > DeskUnzoomEnd && deskT < DeskOutAt;
        bool DeskLoaded => deskLoad && deskT >= DeskReadEnd || deskEject && deskT < DeskOutAt;

        /// The drive's lights: the read light blinks amber while a disk goes in or out, the ready light is green with one in.
        void TickDeskLights()
        {
            float t = Time.unscaledTime;
            bool reading = DeskReading, loaded = DeskLoaded;
            var amber = reading && Mathf.FloorToInt(t * 8f) % 2 == 0 ? DriveAmber : new Color(0.16f, 0.11f, 0.04f);
            deskReadLed.color = amber;
            deskReadLed.SetColor("_EmissionColor", reading ? amber * 2f : Color.black);
            var green = loaded ? LampGreen : new Color(0.05f, 0.1f, 0.07f);
            deskReadyLed.color = green;
            deskReadyLed.SetColor("_EmissionColor", loaded ? green * 2f : Color.black);
            TickDeskSlotGlow(reading, Time.unscaledDeltaTime);  // the slot brightens while it reads (DeskLedGlow.cs)
            deskScreenLight.intensity = 1.4f + (fxReduced ? 0f : 0.05f * Mathf.Sin(t * 50f)) + 0.6f * DeskZoom;
        }

        // --- Camera -------------------------------------------------------------------------------------------------------------

        // the monitor and drive on the desk in the top part of the view (canvas y ~20 to ~356), the disks over the desk below them
        static readonly D3 DeskLook = new D3(0f, -0.05f, -0.4f);
        static readonly D3 DeskDir = new D3(0f, 0.5f, -1f).Norm;    // from the look point back to the camera: above and in front, looking down at the desk (owner, Nov 29)
        const float DeskFov = 40f;
        D3 deskCamPos, deskCamF, deskCamR, deskCamU;

        /// The desk view, or (zooming) on the way into the glass: at 1 the glass fills the screen just as the menu's canvas does.
        void PlaceDeskCamera()
        {
            float aspect = Mathf.Max(0.3f, (float)UnityEngine.Screen.width / Mathf.Max(1, UnityEngine.Screen.height));
            float tv = Mathf.Tan(DeskFov * 0.5f * Mathf.Deg2Rad);
            float dist = Mathf.Max(4.0f / tv, 4.52f / (tv * aspect));  // (4.0 units above and below the look point: the whole stack fits)
            if (deskShownAt >= 0f && !fxReduced)
            {
                float e = Mathf.Clamp01((Time.unscaledTime - deskShownAt) / 1.8f);
                dist *= 1f + 0.55f * (1f - e) * (1f - e) * (1f - e);  // the first look: the camera eases in from the dark
            }
            float mx = Input.mousePosition.x / Mathf.Max(1, UnityEngine.Screen.width) * 2f - 1f;
            float my = Input.mousePosition.y / Mathf.Max(1, UnityEngine.Screen.height) * 2f - 1f;
            float zoom = DeskZoom, sway = fxReduced ? 0f : 1f - zoom;
            float ease = Mathf.Min(1f, Time.unscaledDeltaTime * 3f);
            deskSwayX += (Mathf.Clamp(mx, -1f, 1f) * 0.3f * sway - deskSwayX) * ease;
            deskSwayY += (Mathf.Clamp(my, -1f, 1f) * 0.15f * sway - deskSwayY) * ease;
            var look0 = DeskLook;
            var pos0 = DeskLook + DeskDir * dist + new D3(deskSwayX, deskSwayY, 0f);
            var look1 = new D3(DeskMon.x, DeskMon.y, DeskGlassZ);
            float d1 = Mathf.Max(DeskGlassH / 2f / tv, DeskGlassW / 2f / (tv * aspect));
            var pos1 = look1 + new D3(0f, 0f, -d1);
            var look = look0 + (look1 - look0) * zoom;
            var pos = pos0 + (pos1 - pos0) * zoom;
            deskCamPos = pos;
            deskCamF = (look - pos).Norm;
            deskCamR = D3.Cross(new D3(0f, 1f, 0f), deskCamF).Norm;
            deskCamU = D3.Cross(deskCamF, deskCamR);
            deskCam.fieldOfView = DeskFov;
            deskCam.transform.position = pos.V;
            deskCam.transform.rotation = Quaternion.LookRotation(deskCamF.V, deskCamU.V);
            deskGlass.transform.localScale = new Vector3(1f, 1f, Mathf.Max(0.001f, 1f - zoom));  // the bulge flattens: the cut to the flat menu is clean
        }

        /// A world point on the UI canvas.
        Vector2 DeskToCanvas(D3 p)
        {
            float w = Mathf.Max(1, UnityEngine.Screen.width), h = Mathf.Max(1, UnityEngine.Screen.height);
            float tv = Mathf.Tan(DeskFov * 0.5f * Mathf.Deg2Rad);
            var v = p - deskCamPos;
            float z = Mathf.Max(0.01f, D3.Dot(v, deskCamF));
            float nx = D3.Dot(v, deskCamR) / (z * tv * w / h), ny = D3.Dot(v, deskCamU) / (z * tv);
            float sx = (nx + 1f) / 2f * w, sy = (1f - ny) / 2f * h;
            return new Vector2((sx - offX) / scale, (sy - offY) / scale);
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

        static bool DeskHitBox(D3 o, D3 d, D3 c, D3 half, out float tHit)
        {
            float t0 = 0f, t1 = 1e6f;
            tHit = 0f;
            for (int a = 0; a < 3; a++)
            {
                float oa = a == 0 ? o.x : a == 1 ? o.y : o.z, da = a == 0 ? d.x : a == 1 ? d.y : d.z;
                float lo = a == 0 ? c.x - half.x : a == 1 ? c.y - half.y : c.z - half.z, hi = a == 0 ? c.x + half.x : a == 1 ? c.y + half.y : c.z + half.z;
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

        /// The key under the pointer (its index), or -1.
        int DeskPickKey(D3 o, D3 d)
        {
            int best = -1;
            float bestT = 1e9f;
            for (int i = 0; i < deskKeys.Count; i++)
                if (DeskHitBox(o, d, deskKeys[i].rest, deskKeys[i].half, out float t) && t < bestT)
                {
                    bestT = t;
                    best = i;
                }
            return best;
        }

        /// The band the carousel's disks (and their arrows) float in on Who's playing? (DiskCarousel.cs: its drags and wheel too).
        static readonly Rect DeskCarBand = new Rect(0f, 290f, W, 300f);

        /// The carousel is out and the pointer is over it: the keyboard under the floating disks is covered, so its keys take no
        /// press there (they took the click on the middle disk, and a still mouse never got it).
        bool DeskCarouselCovers(Vector2 p) => whoOpen && DeskCarouselOut && DeskCarBand.Contains(p);

        // --- OnGUI ----------------------------------------------------------------------------------------------------------------

        /// Before the menus draw: the typed keys the menu doesn't read itself, a click on a 3D key, and on Repaint the textures (the
        /// glass, the key faces, the disk faces). Returns false when a key took this event.
        bool DeskGuiBegin()
        {
            var e = Event.current;
            if (DeskMode && e.type == EventType.KeyDown && GUIUtility.keyboardControl == 0 && DeskRackKey(e.keyCode))
            {
                e.Use();  // the rack: open it, or put the carousel away (DeskRack.cs)
                return false;
            }
            if (DeskMode && e.type == EventType.KeyDown && GUIUtility.keyboardControl == 0 && DeskRealKey(e.keyCode))
            {
                e.Use();
                return false;
            }
            if (!DeskOn)
                return true;
            EnsureDeskTextures();
            var mp = e.mousePosition;
            DeskRay(offX + mp.x * scale, UnityEngine.Screen.height - (offY + mp.y * scale), out var o, out var d);
            if (e.type == EventType.Repaint || e.type == EventType.MouseMove || e.type == EventType.MouseDown)
            {
                deskHover = DeskZoom > 0.01f || DeskCarouselCovers(mp) ? -1 : DeskPickKey(o, d);
                deskRackHover = deskHover < 0 && DeskRackUnder(o, d);
                deskPhoneHover = deskHover < 0 && !deskRackHover && DeskPhoneUnder(o, d);
            }
            if (e.type == EventType.MouseDown && e.button == 0 && deskPhoneHover)
            {
                OpenDeskHue();  // the phone clicked: the LED colour picker (DeskPhone.cs)
                e.Use();
                return false;
            }
            if (e.type == EventType.MouseDown && e.button == 0 && deskRackHover)
            {
                OpenDeskRack();  // the rack clicked: the carousel comes out (DeskRack.cs)
                e.Use();
                return false;
            }
            if (e.type == EventType.MouseDown && e.button == 0 && deskHover >= 0)
            {
                var k = deskKeys[deskHover];
                k.press = 1f;
                if (k.code != KeyCode.None)
                    DeskKeyAction(k.code, true);
                e.Use();
                return false;
            }
            if (e.type == EventType.Repaint)
            {
                DrawDeskTextures();
                if (!deskCreamOn)
                {
                    DrawDeskNeonGlow();  // the sign's halo, under the menus (DeskNeonSign.cs)
                    DrawDeskLightCone();  // the overhead light's beam (DeskLightCone.cs; the cream desk's is in its pictures)
                }
                DrawDeskSlotRay();  // the floppy slot's ray of LED light (DeskLedGlow.cs)
                DrawDeskRackGlow();  // the light bar's halo and the hovered rack's (DeskRack.cs)
                DrawDeskPhoneGlow();
            }
            return true;
        }

        /// The keys the menu doesn't read itself: Delete and N (the arrows and Enter it already does). The menu has no number-key
        /// shortcuts: they're often players' ability keys.
        bool DeskRealKey(KeyCode c)
        {
            if (c == KeyCode.N && (!whoOpen || whoEdit != null))
                return false;
            if (c == KeyCode.Delete || c == KeyCode.N)
                return DeskKeyAction(c, false);
            return false;
        }

        /// A lit key pressed (clicked, or typed for the keys the menu doesn't read): what it does on this screen.
        bool DeskKeyAction(KeyCode c, bool clicked)
        {
            if (profTr || pacOpen || deskLoad || deskEject)
                return false;
            if (whoOpen)
            {
                if (whoEdit != null || WhoBootPlaying)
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
                if (c == KeyCode.Escape && clicked)
                {
                    QuitWithSound();
                    return true;
                }
                return false;
            }
            if (profileOpen || ProfileBooting)
                return false;
            switch (c)
            {
                case KeyCode.Delete:
                    if (!EjectAvailable)
                        return false;
                    StartProfEject();
                    return true;
            }
            return false;
        }

        /// The 2D / 3D switch at the top left of the menus (over everything), while there is a 2D game (`Flat2D`).
        void DrawDeskToggle()
        {
            if (!Flat2D || session.Screen != AppScreen.Menu || pacOpen || deskLoad || deskEject || profTr)
                return;
            bool v = DkSwitch(new Rect(14f, 10f, 130f, 24f), deskPref, "3D DESK");
            if (v != deskPref)
            {
                deskPref = v;
                PlayerPrefs.SetInt("desk_menu", v ? 1 : 0);
                SavePrefsSoon();
            }
        }

        // --- Textures -----------------------------------------------------------------------------------------------------------

        /// The glass's texture and the two atlases, the size of the screen (drawn with the menus' usual matrix), and the glass's
        /// texture window: the UI canvas inside the screen.
        void EnsureDeskTextures()
        {
            int w = Mathf.Max(64, UnityEngine.Screen.width), h = Mathf.Max(64, UnityEngine.Screen.height);
            if (deskRt == null || deskRtW != w || deskRtH != h)
            {
                if (deskRt != null) { deskRt.Release(); deskKeyRt.Release(); deskDiskRt.Release(); deskBackRt.Release(); }
                deskRt = new RenderTexture(w, h, 24);
                deskKeyRt = new RenderTexture(w, h, 24);
                deskDiskRt = new RenderTexture(w, h, 24);
                deskBackRt = new RenderTexture(w, h, 24);
                deskBackRt.Create();
                deskBackMat.mainTexture = deskBackRt;
                deskRt.Create();
                deskKeyRt.Create();
                deskDiskRt.Create();
                deskRtW = w;
                deskRtH = h;
                deskGlassMat.mainTexture = deskRt;
                foreach (var k in deskKeys)
                {
                    k.topMat.mainTexture = deskKeyRt;
                    k.topMat.SetTexture("_EmissionMap", deskKeyRt);
                }
                deskBadgeMat.mainTexture = deskKeyRt;
                foreach (var d in deskDisks)
                    d.faceMat.mainTexture = deskDiskRt;
                DeskRackTextures(true, w, h);  // the rack's faces too (DeskRack.cs)
                DeskPhoneTextures(true, w, h);
            }
            deskGlassMat.mainTextureScale = new Vector2(W * scale / w, H * scale / h);
            deskGlassMat.mainTextureOffset = new Vector2(offX / w, (h - offY - H * scale) / h);
            if (deskUvW != w || deskUvH != h)
            {
                deskUvW = w;
                deskUvH = h;
                foreach (var k in deskKeys)
                    k.top.uv = CellUv(k.cell, w, h);
                deskCrtBadgeMesh.uv = CellUv(deskCrtBadge, w, h);
                deskHdBadgeMesh.uv = CellUv(deskHdBadge, w, h);
                foreach (var d in deskDisks)
                    d.face.uv = CellUv(d.cell, w, h);
                DeskRackTextures(false, w, h);
                DeskPhoneTextures(false, w, h);
                deskBackMesh.uv = CellUv(new Rect(0f, 0f, W, H), w, h);
            }
        }

        /// A cell (UI canvas) as the four corners' texture points, in the order DeskFace lays them out.
        Vector2[] CellUv(Rect c, int w, int h)
        {
            float u0 = (offX + c.x * scale) / w, u1 = (offX + c.xMax * scale) / w;
            float v1 = 1f - (offY + c.y * scale) / h, v0 = 1f - (offY + c.yMax * scale) / h;
            return new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) };
        }

        /// On Repaint: the glass (standby, or the menu while zooming), the key faces and the disk faces, each into its texture. The
        /// pointer is moved away meanwhile and nothing takes hover or clicks.
        void DrawDeskTextures()
        {
            var e = Event.current;
            var keepMouse = e.mousePosition;
            bool keepNoHit = Ui.NoHit;
            e.mousePosition = new Vector2(-10000f, -10000f);
            Ui.NoHit = true;
            try
            {
                RenderTexture.active = deskRt;
                if (!deskMenuWarm && deskLoad && deskT >= DeskMenuWarmAt && deskT < DeskZoomAt)
                {
                    // the menu drawn once (then cleared) while the drive reads, so its first draw (fonts, models, the code's first run)
                    // isn't a hitch as the zoom starts
                    deskMenuWarm = true;
                    DrawDeskGlassBackground();
                    DrawDeskMenu(false);
                }
                GL.Clear(true, true, Color.black);
                bool menu = deskLoad && deskT >= DeskZoomAt || deskEject && deskT < DeskUnzoomEnd;
                if (menu)
                {
                    DrawDeskGlassBackground();
                    DrawDeskMenu(false);
                }
                else
                    DrawDeskStandby(Time.unscaledTime);
                var line = new Color(0f, 0f, 0f, 0.16f * (1f - DeskZoom));
                if (line.a > 0.005f)
                    for (float y = 0f; y < H; y += 3f)
                        Ui.Fill(new Rect(0f, y, W, 1f), line);

                if (!deskCreamOn)  // (the cream desk's keys and room are in its own pictures)
                {
                    RenderTexture.active = deskKeyRt;
                    GL.Clear(true, true, new Color(0.1f, 0.11f, 0.14f));
                    DrawDeskKeyAtlas();

                    RenderTexture.active = deskBackRt;
                    GL.Clear(true, true, Color.black);
                    DrawDeskBackdrop(Time.unscaledTime);
                }

                RenderTexture.active = deskDiskRt;
                var diskClear = new Color(0.05f, 0.055f, 0.07f);
                GL.Clear(true, true, diskClear);
                foreach (var d in deskDisks)
                {
                    d.drawn = d.shown ? d.profile : -1;
                    if (d.shown && d.profile >= 0)
                    {
                        // drawn whole, then darkened toward the clear colour: fading every layer's alpha instead kept the pale plastic
                        // and paper light while the ink and edges faded out, so the outer disks looked washed out
                        DrawCarDisk(d.cell, d.profile);
                        if (d.dim < 0.999f)
                            Ui.Fill(d.cell, diskClear.WithAlpha(1f - d.dim));
                    }
                }
                DrawDeskRackFaces();  // the rack's disks: each profile's own disk art (DeskRack.cs)
                DrawDeskPhoneScreen();  // the phone's hue circle (DeskPhone.cs)
            }
            finally
            {
                RenderTexture.active = null;
                e.mousePosition = keepMouse;
                Ui.NoHit = keepNoHit;
            }
        }

        /// The menu's background (the Holo Floor, drawn by the main camera when the menu is flat) onto the glass.
        void DrawDeskGlassBackground()
        {
            if (glMaterial == null)
                return;
            Gl.Use(glMaterial);
            GL.PushMatrix();
            GL.LoadPixelMatrix();
            Gl.Begin();
            drawScale = scale;
            DrawMenuBackground(Time.time);
            Gl.End();
            GL.PopMatrix();
        }

        /// The standby screen: dark glass, a slowly drifting VECTOR SECTOR logo, STANDBY, and INSERT DISK with the middle disk's name;
        /// while a disk goes in, DISK DETECTED, READING <name>… and <name> READY; on the way out, EJECTING and TAKE DISK.
        void DrawDeskStandby(float t)
        {
            Ui.Fill(new Rect(0f, 0f, W, H), new Color(0.012f, 0.02f, 0.045f));
            Ui.RadialGlow(new Rect(W * 0.1f, H * 0.05f, W * 0.8f, H * 0.9f), new Color(0.1f, 0.22f, 0.55f, 0.35f));
            Color ink = CrtStyle.Ink, dim = CrtStyle.Ink.WithAlpha(0.45f);
            bool blink = Mathf.FloorToInt(t * 1.6f) % 2 == 0;
            if (blink)
                Ui.Fill(new Rect(40f, 34f, 10f, 10f), CrtStyle.Gold.WithAlpha(0.8f));  // the standby light
            Ui.Label(new Rect(60f, 26f, 300f, 26f), "STANDBY", 18, dim, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(W - 340f, 26f, 300f, 26f), "ARENA OS  ·  CRT-14", 16, dim, TextAnchor.MiddleRight, true);
            bool busy = deskLoad || deskEject;
            // the drifting logo, bouncing slowly between the edges
            float lw = 520f, lh = 120f, sx = W - 120f - lw, sy = H - 240f - lh;
            var logo = new Rect(60f + Mathf.PingPong(t * 38f, sx), 90f + Mathf.PingPong(t * 23f, sy), lw, lh);
            var hue = Color.Lerp(CrtStyle.Head, ink, 0.5f + 0.5f * Mathf.Sin(t * 0.4f)).WithAlpha(busy ? 0.25f : 0.85f);
            Ui.RadialGlow(new Rect(logo.x - 40f, logo.y - 30f, lw + 80f, lh + 60f), hue.WithAlpha(0.12f));
            Ui.Label(new Rect(logo.x, logo.y, lw, 70f), "VECTOR SECTOR", 58, hue, TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(logo.x, logo.y + 66f, lw, 44f), "A R E N A", 28, hue.WithAlpha(hue.a * 0.8f), TextAnchor.MiddleCenter, true);
            var box = new Rect(W / 2f - 330f, H - 190f, 660f, 130f);
            if (deskLoad)
            {
                DkPanel(box);
                Ui.Label(new Rect(box.x + 30f, box.y + 14f, 600f, 26f), "> DISK DETECTED", 20, CrtStyle.Body, TextAnchor.MiddleLeft, true);
                if (deskT > DeskLoadMove + 0.15f)
                {
                    float k = Seg(deskT, DeskLoadMove + 0.15f, DeskReadEnd);
                    bool done = k >= 1f;
                    var c = done ? LampGreen : DriveAmber;
                    Ui.Label(new Rect(box.x + 30f, box.y + 44f, 600f, 26f), done ? "> " + deskDiskName + " READY" : "> READING " + deskDiskName + " …", 20, c, TextAnchor.MiddleLeft, true);
                    for (int i = 0; i < 14; i++)
                        Ui.Fill(new Rect(box.x + 30f + i * 42f, box.y + 84f, 34f, 22f), i < k * 14f ? c : c.WithAlpha(0.12f));
                }
                return;
            }
            if (deskEject)
            {
                DkPanel(box);
                float k = 1f - Seg(deskT, DeskUnzoomEnd, DeskOutAt);
                Ui.Label(new Rect(box.x + 30f, box.y + 14f, 600f, 26f), "> EJECTING " + deskDiskName, 20, CrtStyle.Body, TextAnchor.MiddleLeft, true);
                for (int i = 0; i < 14; i++)
                    Ui.Fill(new Rect(box.x + 30f + i * 42f, box.y + 50f, 34f, 22f), i < k * 14f ? DriveAmber : DriveAmber.WithAlpha(0.12f));
                if (deskT > DeskOutAt && blink)
                    Ui.Label(new Rect(box.x, box.y + 84f, box.width, 30f), "TAKE DISK", 24, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
                return;
            }
            var mid = WhoAt(CarMiddle);
            string insert = whoEdit == "new" ? "FORMAT NEW DISK" : mid != null ? "INSERT DISK:  " + mid.Name.ToUpperInvariant() : "INSERT DISK";
            Ui.Label(new Rect(0f, H - 150f, W, 40f), insert + (blink ? " _" : "  "), 30, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(0f, H - 108f, W, 24f), "PICK A DISK BELOW", 16, dim, TextAnchor.MiddleCenter, true);
        }

        /// Every key face and the two badges into the key atlas, each in its cell: the cap, the small legend top left, the action.
        void DrawDeskKeyAtlas()
        {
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
            var badge = new Color(0.49f, 0.54f, 0.66f);
            Ui.Fill(deskCrtBadge, new Color(0.085f, 0.09f, 0.11f));
            Ui.Label(deskCrtBadge, "ARENA CRT-14", 22, badge, TextAnchor.MiddleLeft, true);
            Ui.Fill(deskHdBadge, new Color(0.085f, 0.09f, 0.11f));
            Ui.Label(deskHdBadge, "ARENA HD-1  ·  DRIVE A:", 22, badge, TextAnchor.MiddleLeft, true);
        }

        // --- Building it --------------------------------------------------------------------------------------------------------

        Material DeskMat(Color c, float gloss, float metal)
        {
            var m = Instantiate(deskLit);
            m.color = c;
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metal);
            m.SetColor("_EmissionColor", Color.black);
            return m;
        }

        GameObject DeskPart(string name, Mesh mesh, Material m, GameObject parent = null)
        {
            var go = new GameObject(name) { layer = DeskLayer };
            go.transform.SetParent((parent ?? deskBuildRoot).transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        void BuildDesk()
        {
            deskBuilt = true;
            // the materials: copies of the ones in Resources, so a build keeps their shaders (Docs/DeskMenu3D.md)
            var lit = Resources.Load<Material>("Desk/DeskLit");
            deskLit = lit != null ? Instantiate(lit) : new Material(Shader.Find("Standard"));
            deskLit.EnableKeyword("_EMISSION");
            var glass = Resources.Load<Material>("Desk/DeskGlass");
            deskGlassBase = glass != null ? Instantiate(glass) : new Material(Shader.Find("Unlit/Texture"));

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
            deskCam.nearClipPlane = 0.05f;
            deskCam.farClipPlane = 60f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;  // (the default, the skybox's light, would wash it out)
            RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.12f);

            deskPlainRoot = new GameObject("Desk built in code") { layer = DeskLayer };
            deskPlainRoot.transform.SetParent(deskRoot.transform, false);
            deskBuildRoot = deskRoot;  // (shared with the cream desk, DeskCream.cs: these lights, the glass, the disks, the phone's screen)
            deskKeyLight = DeskLight(LightType.Spot, new D3(-4.5f, 6f, -5f), new D3(0.8f, 0.3f, -2.2f), new Color(1f, 0.84f, 0.63f), 2.2f, 20f, 50f, true);
            DeskLight(LightType.Directional, new D3(5f, 4f, 3f), new D3(0f, 0f, 0f), new Color(0.44f, 0.49f, 1f), 0.25f, 0f, 0f, false);
            deskScreenLight = DeskLight(LightType.Point, new D3(DeskMon.x, DeskMon.y - 0.4f, DeskMonFront - 1.5f), default, new Color(0.31f, 0.53f, 1f), 1.4f, 7f, 0f, false);

            deskBuildRoot = deskPlainRoot;
            var graphite = DeskMat(new Color(0.105f, 0.12f, 0.155f), 0.5f, 0.25f);
            var dark = DeskMat(new Color(0.012f, 0.014f, 0.02f), 0.1f, 0f);
            deskTopMat = DeskMat(new Color(0.05f, 0.058f, 0.078f), 0.2f, 0.1f);
            DeskPart("Desk top", DeskBox(new D3(0f, -0.1f, -2.2f), new D3(3.4f, 0.1f, 1.7f)), deskTopMat);  // (3.4 either side, from just in front of the mat to the drive: a stand, owner Nov 29)
            BuildDeskLegs();      // its frame and legs  // (on toward the camera, under the disks; its back edge at the drive's front, about the middle of the view: owner, Nov 29)
            BuildDeskBackdrop();  // the scene behind: the Server room (DeskBackdrops.cs)
            DressDeskTop();       // the desk's gunmetal top with glowing circuit traces (DeskBackdrops.cs)
            deskBadgeMat = DeskMat(Color.white, 0.6f, 0.5f);
            BuildDeskDrive(dark);
            BuildDeskMonitor(graphite, dark);
            BuildDeskMat();       // the dark mat under the computer and keyboard
            BuildDeskRack();      // the disk rack left of the PC and the light bar right of it (DeskRack.cs)
            BuildDeskPhone();     // the phone with the LED colour picker (DeskPhone.cs)
            BuildDeskLightCone(); // a spot light above shining down in a cone (DeskLightCone.cs)
            BuildDeskKeyboard();  // back on the desk (owner, Nov 29; the neon sign stays off: BuildDeskNeonSign is kept, unused)
            BuildDeskTrackpad();  // the keyboard's trackpad (DeskTrackpad.cs)
            BuildDeskDisks();
            deskRoot.SetActive(false);
            deskCam.enabled = false;
        }

        /// The stand under its top (owner, Nov 29: "a solid cabinet"): the top and its layered apron overhang a solid graphite cabinet set
        /// back beneath them, so the neon under the lip (DeskUnderglow.cs) washes down its face; the front is three doors with slim
        /// handles, the sides plain panels, running down out of view.
        void BuildDeskLegs()
        {
            var metal = DeskMat(new Color(0.07f, 0.08f, 0.1f), 0.55f, 0.75f);
            const float x0 = 3.4f, zf = -3.9f, zb = -0.5f, top = -0.2f;
            float cz = (zf + zb) / 2f, hz = (zb - zf) / 2f;
            // the layered edge: the top's apron, then the neon under it
            DeskPart("Desk apron", DeskBox(new D3(0f, top - 0.14f, zf + 0.06f), new D3(x0 - 0.1f, 0.14f, 0.05f)), metal);
            DeskPart("Desk apron", DeskBox(new D3(-x0 + 0.06f, top - 0.14f, cz), new D3(0.05f, 0.14f, hz - 0.1f)), metal);
            DeskPart("Desk apron", DeskBox(new D3(x0 - 0.06f, top - 0.14f, cz), new D3(0.05f, 0.14f, hz - 0.1f)), metal);
            // the cabinet, set back 0.3 under the lip
            const float inset = 0.3f, cabTop = top - 0.28f, cabH = cabTop - DeskFloorY;  // (down to the floor, DressDeskFloor)
            float cx = x0 - inset, cf = zf + inset, cabCz = (cf + zb) / 2f, cabHz = (zb - cf) / 2f;
            var body = DeskMat(new Color(0.05f, 0.058f, 0.075f), 0.45f, 0.6f);
            DeskPart("Cabinet", DeskBox(new D3(0f, cabTop - cabH / 2f, cabCz), new D3(cx, cabH / 2f, cabHz)), body);
            var seam = DeskMat(new Color(0.012f, 0.014f, 0.02f), 0.1f, 0f);
            var handle = DeskMat(new Color(0.3f, 0.36f, 0.45f), 0.85f, 0.9f);
            float doorW = cx * 2f / 3f;
            for (int i = 1; i < 3; i++)
                DeskPart("Cabinet seam", DeskBox(new D3(-cx + i * doorW, cabTop - cabH / 2f, cf - 0.004f), new D3(0.012f, cabH / 2f, 0.004f)), seam);
            DeskPart("Cabinet seam", DeskBox(new D3(0f, cabTop - 0.08f, cf - 0.004f), new D3(cx, 0.01f, 0.004f)), seam);
            for (int i = 0; i < 3; i++)
            {
                float hx = -cx + (i + 0.5f) * doorW + (i == 0 ? 0.42f : i == 2 ? -0.42f : 0f);  // the outer doors' handles by the middle one
                DeskPart("Cabinet handle", DeskBox(new D3(hx, cabTop - 0.75f, cf - 0.03f), new D3(0.025f, 0.32f, 0.025f)), handle);
            }
            DeskPart("Cabinet plinth", DeskBox(new D3(0f, DeskFloorY + 0.05f, cabCz - 0.03f), new D3(cx - 0.06f, 0.05f, cabHz - 0.03f)), seam);  // a dark kick strip at its foot
            DressDeskFloor();
            BuildDeskUnderglow(cx, cf, zb, cabTop, cabH, new Color(0.05f, 0.058f, 0.075f));  // the hidden strip's light washing down the cabinet (DeskUnderglow.cs)
        }

        /// A dark placemat on the desk under the drive and the keyboard (owner, Nov 29): a soft near-black pad from just in front of the
        /// keyboard back to the desk's edge at the drive, with a faint stitched rim round it.
        void BuildDeskMat()
        {
            const float hx = 2.55f, z0 = -3.85f, z1 = -0.5f, top = 0.012f;
            float cz = (z0 + z1) / 2f, hz = (z1 - z0) / 2f;
            DeskPart("Desk mat", DeskBox(new D3(0f, top / 2f, cz), new D3(hx, top / 2f, hz)), DeskMat(new Color(0.018f, 0.02f, 0.026f), 0.08f, 0f));
            var rim = DeskMat(new Color(0.09f, 0.1f, 0.13f), 0.15f, 0f);
            const float w = 0.025f, inset = 0.07f, ry = top + 0.001f;
            DeskPart("Mat rim", DeskBox(new D3(0f, ry, z0 + inset), new D3(hx - inset, 0.001f, w / 2f)), rim);
            DeskPart("Mat rim", DeskBox(new D3(0f, ry, z1 - inset), new D3(hx - inset, 0.001f, w / 2f)), rim);
            DeskPart("Mat rim", DeskBox(new D3(-hx + inset, ry, cz), new D3(w / 2f, 0.001f, hz - inset)), rim);
            DeskPart("Mat rim", DeskBox(new D3(hx - inset, ry, cz), new D3(w / 2f, 0.001f, hz - inset)), rim);
        }

        Light DeskLight(LightType type, D3 pos, D3 at, Color c, float intensity, float range, float angle, bool shadows)
        {
            var go = new GameObject("Desk light") { layer = DeskLayer };
            go.transform.SetParent(deskBuildRoot.transform, false);
            go.transform.position = pos.V;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = c;
            l.intensity = intensity;
            l.cullingMask = 1 << DeskLayer;
            if (type != LightType.Point)
                go.transform.rotation = Quaternion.LookRotation((at - pos).Norm.V);
            if (type == LightType.Spot)
                l.spotAngle = angle;
            if (type != LightType.Directional)
                l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        /// The hard drive unit the monitor sits on: a graphite box with the floppy slot in its front, the read and ready lights, an
        /// eject button, a badge, vents and a power light.
        void BuildDeskDrive(Material dark)
        {
            float f = DeskDriveFront, top = DeskDriveTop;
            DeskPart("Drive unit", DeskBox(new D3(0f, top / 2f, f + 1f), new D3(1.9f, top / 2f, 1f)), DeskMat(new Color(0.09f, 0.1f, 0.13f), 0.45f, 0.3f));
            DeskPart("Drive trim", DeskBox(new D3(0f, top - 0.02f, f - 0.004f), new D3(1.85f, 0.006f, 0.004f)), DeskMat(new Color(0.3f, 0.42f, 0.7f), 0.8f, 0.6f));
            var s = DeskSlot;
            DeskPart("Slot bezel", DeskBox(new D3(s.x, s.y, f - 0.01f), new D3(0.72f, 0.09f, 0.01f)), DeskMat(new Color(0.05f, 0.055f, 0.07f), 0.5f, 0.5f));
            DeskPart("Slot", DeskBox(new D3(s.x, s.y + 0.015f, f - 0.022f), new D3(0.64f, 0.025f, 0.004f)), BuildDeskSlotGlow());  // lit in the LED colour (DeskLedGlow.cs)
            DeskPart("Slot lip", DeskBox(new D3(s.x, s.y - 0.016f, f - 0.024f), new D3(0.65f, 0.006f, 0.004f)), DeskMat(new Color(0.24f, 0.26f, 0.3f), 0.8f, 0.8f));
            deskReadLed = DeskMat(new Color(0.16f, 0.11f, 0.04f), 0.3f, 0f);
            deskReadyLed = DeskMat(new Color(0.05f, 0.1f, 0.07f), 0.3f, 0f);
            DeskPart("Read light", DeskBox(new D3(s.x + 0.95f, s.y + 0.03f, f - 0.012f), new D3(0.04f, 0.015f, 0.008f)), deskReadLed);
            DeskPart("Ready light", DeskBox(new D3(s.x + 1.07f, s.y + 0.03f, f - 0.012f), new D3(0.04f, 0.015f, 0.008f)), deskReadyLed);
            DeskPart("Eject button", DeskBox(new D3(s.x + 1.01f, s.y - 0.05f, f - 0.015f), new D3(0.1f, 0.03f, 0.015f)), DeskMat(new Color(0.16f, 0.18f, 0.22f), 0.6f, 0.6f));
            deskHdBadgeMesh = DeskQuad(new D3(-1.25f, s.y + 0.06f, f - 0.006f), 0.5f, 0.06f);
            DeskPart("Drive badge", deskHdBadgeMesh, deskBadgeMat);
            var vent = DeskMat(new Color(0.02f, 0.022f, 0.03f), 0.1f, 0f);
            for (int i = 0; i < 4; i++)
                DeskPart("Drive vent", DeskBox(new D3(-1.25f, s.y - 0.07f - i * 0.035f, f - 0.004f), new D3(0.45f, 0.007f, 0.006f)), vent);
            var power = DeskMat(LampGreen, 0.3f, 0f);
            power.SetColor("_EmissionColor", LampGreen * 1.5f);
            DeskPart("Power light", DeskBox(new D3(1.65f, s.y + 0.03f, f - 0.01f), new D3(0.025f, 0.025f, 0.01f)), power);
        }

        void BuildDeskMonitor(Material graphite, Material dark)
        {
            float gx = DeskMon.x, gy = DeskMon.y, f = DeskMonFront;
            float bw = DeskBezelW, top = gy + DeskGlassH / 2f, bot = gy - DeskGlassH / 2f;
            float yTop = top + 0.25f, yBot = DeskDriveTop, sideW = (bw - DeskGlassW) / 4f;
            // the bezel round the glass: the top bar, the chin, the two sides
            DeskPart("Bezel top", DeskBox(new D3(gx, (top + yTop) / 2f, f + 0.15f), new D3(bw / 2f, (yTop - top) / 2f, 0.15f)), graphite);
            DeskPart("Bezel chin", DeskBox(new D3(gx, (bot + yBot) / 2f, f + 0.15f), new D3(bw / 2f, (bot - yBot) / 2f, 0.15f)), graphite);
            DeskPart("Bezel left", DeskBox(new D3(gx - DeskGlassW / 2f - sideW, gy, f + 0.15f), new D3(sideW, DeskGlassH / 2f, 0.15f)), graphite);
            DeskPart("Bezel right", DeskBox(new D3(gx + DeskGlassW / 2f + sideW, gy, f + 0.15f), new D3(sideW, DeskGlassH / 2f, 0.15f)), graphite);
            DeskPart("Bezel rim", DeskBox(new D3(gx, yTop - 0.05f, f - 0.004f), new D3(bw / 2f - 0.12f, 0.006f, 0.004f)), DeskMat(new Color(0.3f, 0.42f, 0.7f), 0.8f, 0.6f));
            DeskPart("Housing", DeskBox(new D3(gx, (yTop + yBot) / 2f, f + 0.9f), new D3(bw / 2f - 0.15f, (yTop - yBot) / 2f - 0.1f, 0.6f)), DeskMat(new Color(0.085f, 0.095f, 0.12f), 0.4f, 0.2f));
            DeskPart("Housing back", DeskBox(new D3(gx, (yTop + yBot) / 2f + 0.1f, f + 1.9f), new D3(bw / 2f - 0.7f, (yTop - yBot) / 2f - 0.5f, 0.5f)), DeskMat(new Color(0.075f, 0.085f, 0.11f), 0.4f, 0.2f));
            DeskPart("Glass well", DeskBox(new D3(gx, gy, f + 0.2f), new D3(DeskGlassW / 2f + 0.02f, DeskGlassH / 2f + 0.02f, 0.05f)), dark);
            // the glass: a gently curved sheet (it flattens as the camera zooms in)
            deskGlassMat = Instantiate(deskGlassBase);
            deskGlass = DeskPart("Glass", DeskCurvedGlass(24, 14), deskGlassMat, deskRoot);
            deskGlass.transform.position = new D3(gx, gy, DeskGlassZ).V;
            // the chin: the badge, a grille, the power light
            float cy = (bot + yBot) / 2f, cz = f - 0.005f;
            deskCrtBadgeMesh = DeskQuad(new D3(gx - 1.6f, cy, cz - 0.002f), 0.55f, 0.07f);
            DeskPart("Badge", deskCrtBadgeMesh, deskBadgeMat);
            var vent = DeskMat(new Color(0.02f, 0.022f, 0.03f), 0.1f, 0f);
            for (int i = 0; i < 4; i++)
                DeskPart("Grille", DeskBox(new D3(gx + 0.9f, cy + 0.05f - i * 0.035f, cz), new D3(0.45f, 0.007f, 0.006f)), vent);
            var power = DeskMat(LampGreen, 0.3f, 0f);
            power.SetColor("_EmissionColor", LampGreen * 1.5f);
            DeskPart("Monitor light", DeskBox(new D3(gx + DeskGlassW / 2f - 0.05f, cy, cz - 0.01f), new D3(0.025f, 0.025f, 0.01f)), power);
        }

        void BuildDeskDisks()
        {
            var side = DeskMat(new Color(0.12f, 0.13f, 0.16f), 0.5f, 0.1f);
            deskDisks.Clear();
            for (int i = 0; i < DeskDiskSlots; i++)
            {
                var d = new DeskDisk { cell = new Rect(8f + (i % 5) * 250f, 8f + (i / 5) * 250f, 240f, 240f) };
                d.go = new GameObject("Disk") { layer = DeskLayer };
                d.go.transform.SetParent(deskRoot.transform, false);
                DeskPart("Disk body", DeskBox(new D3(0f, 0f, 0f), new D3(DeskDiskHalf, DeskDiskHalf, DeskDiskT / 2f)), side, d.go);
                d.face = DeskQuad(new D3(0f, 0f, -DeskDiskT / 2f - 0.002f), DeskDiskHalf, DeskDiskHalf);
                d.faceMat = Instantiate(deskGlassBase);  // unlit, as the glass: the label art as the 2D carousel draws it, not washed out by the lamp's shine
                DeskPart("Disk face", d.face, d.faceMat, d.go);
                d.go.SetActive(false);
                deskDisks.Add(d);
            }
        }

        void BuildDeskKeyboard()
        {
            float tw = 18.5f * DeskU, kd = (5f + 1.35f) * DeskU;
            BuildDeskKbGlow(tw / 2f + 0.17f, kd / 2f + 0.17f);  // the backlight and lip strip (DeskLedGlow.cs)
            var skirt = deskKbSkirtMat;
            DeskPart("Keyboard case", DeskBox(new D3(DeskKb.x, DeskKb.y + 0.07f, DeskKb.z), new D3(tw / 2f + 0.17f, 0.075f, kd / 2f + 0.17f)), DeskMat(new Color(0.1f, 0.11f, 0.145f), 0.55f, 0.35f));
            DeskPart("Keyboard well", DeskBox(new D3(DeskKb.x, DeskKb.y + 0.15f, DeskKb.z), new D3(tw / 2f + 0.04f, 0.01f, kd / 2f + 0.04f)), deskKbWellMat);  // glowing through the gaps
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
                    c += DeskParseKey(f, r, c).w;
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
            deskCrtBadge = new Rect(4f, y + rowH + 8f, 300f, 44f);
            deskHdBadge = new Rect(312f, y + rowH + 8f, 400f, 44f);
            foreach (var k in deskKeys)
            {
                float w = k.w * DeskU - 0.022f, d = DeskU - 0.022f;
                k.half = new D3(w / 2f, 0.05f, d / 2f);
                var go = new GameObject("Key " + k.legend) { layer = DeskLayer };
                go.transform.SetParent(deskBuildRoot.transform, false);
                DeskPart("Cap", DeskBox(new D3(0f, 0.05f, 0f), new D3(w / 2f, 0.05f, d / 2f)), skirt, go);
                k.top = DeskTopQuad(new D3(0f, 0.102f, 0f), w / 2f - 0.015f, d / 2f - 0.015f);
                k.topMat = DeskMat(Color.white, 0.45f, 0.1f);
                k.topMat.EnableKeyword("_EMISSION");
                DeskPart("Face", k.top, k.topMat, go);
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
            k.rest = new D3(DeskKb.x - tw / 2f + (col + k.w / 2f) * DeskU, DeskKb.y + 0.21f, DeskKb.z + kd / 2f - z - DeskU / 2f);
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
                DeskFace(v, uv, t, cc, new D3(u.x * h.x, u.y * h.y, u.z * h.z), new D3(w.x * h.x, w.y * h.y, w.z * h.z));
            }
            return DeskMesh(v, uv, t);
        }

        /// A face round c spanning ±u and ±w, facing Cross(w, u) (Unity's front faces wind clockwise).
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

        /// The glass, round its own centre: a grid bulging toward you (−z) in the middle, its texture the whole canvas.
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
                    v.Add(new Vector3(-DeskGlassW / 2f + u * DeskGlassW, -DeskGlassH / 2f + w * DeskGlassH, -bulge));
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
