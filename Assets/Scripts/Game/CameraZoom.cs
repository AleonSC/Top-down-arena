using UnityEngine;

namespace Arena
{
    /// Scroll-wheel zoom: scroll up to zoom in on yourself (up to ZoomMost), down to zoom back out to the whole arena.
    /// Purely local drawing, like the camera lean: the arena, the game and the network are unchanged.
    ///   zoom     each notch multiplies the wanted zoom by ZoomStep; the drawn zoom eases toward it (dt * ZoomEase).
    ///   focus    the view centres on you, eased (dt * FocusEase), and is held inside the arena so the zoomed view never
    ///            shows past its edge; a wrap round the edge or a teleport snaps it instead of sweeping across.
    ///   screen   Px (WorldRenderer.cs) maps an arena point p to (p - focus) * zoom + centre before the ending's zoom and the
    ///            lean; ToUi and MouseArena follow it, and UiWorldScale sizes HUD rings around world things. The mood tint,
    ///            the ending's vignette and the game-over dim are screen overlays and skip it (camZoomOn off).
    ///   reset    zoom 1 means the focus sits on the centre and everything draws exactly as without it. The view eases back
    ///            out during a run's ending, and snaps back between matches.
    ///   rooms    with the Rooms arena's side rooms up (Rooms.cs) the camera follows you even at zoom 1: it holds inside the
    ///            area you're in (the hub, a room or a hallway; an area smaller than the view is centred) and inside the
    ///            world, and slides (dt * RoomEase) when you step through a door. At zoom 1 in the hub it shows the whole
    ///            hub, as without the rooms.
    ///   3D       the 3D view sits TdCloser times closer than Top-down (ViewZoom: its own normal zoom, the rooms' start on top of it) and the
    ///            wheel goes in further (TdZoomMax); F8 mid-run keeps your zoom, closer or back by as much.
    ///   apart    a Holding Cell and a pocket arena have a zoom of their own (ApartView): the wheel works there too, the view is held round the
    ///            cell's bars or the pocket's walls, and your zoom in the fight is as you left it when you're back.
    ///   auto     with the auto camera on (AutoCameraView.cs) it sets the zoom between your turns of the wheel, and the view looks past you
    ///            toward a boss (its Slide, added to what the camera follows).
    /// Setting: Settings → Gameplay → Scroll-wheel zoom (PlayerPrefs "cam_zoom", on by default). Off keeps zoom 1.
    public partial class ArenaApp
    {
        const float ZoomMax = 2.5f, TdZoomMax = 4f, ZoomStep = 1.12f, ZoomEase = 10f, FocusEase = 8f, RoomEase = 6f;

        bool scrollZoom = true;
        float camZoom = 1f;      // the drawn zoom (1: the whole arena)
        float zoomWant = 1f;     // where the scroll wheel put it
        float camZoomBase = 1f;  // your own zoom, eased toward the wheel's; camZoom is this unless a room tour zooms out (FitZoom)
        float camViewZoom = 1f;  // the ViewZoom the zoom above was set under
        V2 camFocusRaw;          // eased toward you, not yet held inside the arena
        V2 camFocus = new V2(AW / 2f, AH / 2f);  // the arena point at the centre of the screen
        bool camZoomOn;          // while the world is drawn and zoomed (set in BeginLeanFrame, cleared in EndLeanFrame)
        bool camFollow;          // the Rooms world is up: the camera follows you at any zoom (Rooms.cs)
        float zoomHintT;         // the "scroll to zoom out" prompt, while it shows (the open Rooms map; gone once you zoom out)
        const float ZoomHintTime = 14f;

        /// Any zoom at all this frame, or the rooms' following camera (false keeps every transform exactly as before).
        bool CamZoomed => camZoom > 1.0001f || camFollow || camCell || camAng != 0f;  // (camCell: locked in a Holding Cell, HoldingCellLook.cs)

        /// The view's normal zoom: Top-down shows the whole arena, the 3D view starts closer.
        float ViewZoom => viewNow == ViewMode.ThreeD ? TdCloser : 1f;
        float ZoomMost => viewNow == ViewMode.ThreeD ? TdZoomMax : ZoomMax;

        /// Arena units -> HUD canvas units for sizes around world things (rings, label offsets), with the zoom.
        float UiWorldScale => CamZoomed ? WorldToUi * camZoom : WorldToUi;

        void LoadCamZoom() => scrollZoom = PlayerPrefs.GetInt("cam_zoom", 1) == 1;

        void SetCamZoom(bool on)
        {
            scrollZoom = on;
            if (!on)
                zoomWant = ViewZoom;
            PlayerPrefs.SetInt("cam_zoom", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// What the camera follows: you, or your spirit while it's out (Astral Projection, AstralProjection.cs); not along with a Swallow Dance (TwinTessenLook.cs); behind Living Bolt's hops at its own pace (BallLightning.cs).
        V2 CamSubject(Player me) => Game.ApAway(me) ? me.ApPos : BoltHides(me) ? ZpCamAt(me) : TtCamAt(me);

        /// This frame's turn of the wheel for the zoom (0: none, or something else has the wheel).
        float ZoomWheel(Player me)
        {
            float wheel = Input.mouseScrollDelta.y;
            if (wheel > -0.01f && wheel < 0.01f)
                return 0f;
            bool free = GUIUtility.keyboardControl == 0 && !devMenuOpen && !InventoryUp;
            int pad = game.SpawnerNear(me.Pos);
            if (pad >= 0 && free)
                game.UseSpawner(pad, wheel > 0f ? -1 : 1);  // on a Hangout spawner the wheel changes its enemy instead of zooming (HangoutSpawners.cs)
            else if (scrollZoom && !EndingOn && !devMenuOpen && !ShopScreenUp(me) && !InventoryUp)  // (the Tab screen's Inventory page: the wheel scrolls its lists, InventoryUi.cs)  // (the shop and Black Market cover the screen: no zoom behind them)
                return wheel;
            return 0f;
        }

        float WheelZoom(float zoom, float wheel) => Mathf.Clamp(zoom * Mathf.Pow(ZoomStep, Mathf.Clamp(wheel, -3f, 3f)), 1f, ZoomMost);

        float apartWant, apartZoom;  // the zoom of a view apart from the arena (0: not set yet): where the wheel put it, and as drawn
        bool apartCell;              // it's the cell block's, not a pocket arena's
        ViewMode apartView;

        /// The view on a place apart from the arena: the cell block (locked in a Holding Cell, HoldingCellLook.cs) or a challenge's pocket arena
        /// (through a Data Gate, Challenges.cs). A cut there; the wheel's zoom is this place's own, kept for the next time in the run.
        void ApartView(Player me, bool cell, float dt)
        {
            bool cut = !camCell || apartCell != cell || apartView != viewNow;
            float normal = cell ? CellZoom : ViewZoom;
            if (apartWant <= 0f || apartCell != cell || apartView != viewNow)
                apartWant = normal;
            camCell = true;
            apartCell = cell;
            apartView = viewNow;
            float wheel = ZoomWheel(me);
            if (wheel != 0f)
                apartWant = WheelZoom(apartWant, wheel);
            float want = scrollZoom ? apartWant : normal;
            apartZoom = cut ? want : apartZoom + (want - apartZoom) * Mathf.Min(1f, dt * ZoomEase);
            camZoom = apartZoom;
            if (cut)
                camOff = V2.Zero;
            if (!cell)
                camFocus = FocusTurned(camFocus, CamSubject(me));
            V2 to = cell ? CellViewFocus(me) : HoldTurned(CamSubject(me), Challenges.PocketMin, Challenges.PocketMax, dt);
            camFocus = cut || (to - camFocus).Length > 600f ? to : camFocus + (to - camFocus) * Mathf.Min(1f, dt * RoomEase);
            camFocusRaw = camFocus;
            autoCam.Reset(camZoomBase);
        }

        /// Once a frame (from UpdateCameraLean): read the wheel, ease the zoom and the focus.
        void UpdateCameraZoom(float dt)
        {
            UpdateCameraRotate(dt);  // CameraRotate.cs
            var me = game.Me;
            if (!(session.Screen == AppScreen.Game && game.Running) || me == null)
            {
                camZoom = camZoomBase = zoomWant = camViewZoom = 1f;
                apartWant = 0f;
                autoCam.Closer = 1f;
                camFocus = camFocusRaw = new V2(AW / 2f, AH / 2f);
                camFollow = false;
                camCell = false;
                autoCam.Reset(1f);
                return;
            }
            if (game.Paused)
                return;  // (the picture holds still behind a pause menu, and the wheel is the menu's)
            if (ViewZoom != camViewZoom)
            {
                float k = ViewZoom / camViewZoom;  // a run just began, or F8: as much closer (or further off) as the views' normal zooms are
                camViewZoom = ViewZoom;
                zoomWant = Mathf.Clamp(zoomWant * k, 1f, ZoomMost);
                camZoom = camZoomBase = Mathf.Clamp(camZoomBase * k, 1f, ZoomMost);
                autoCam.Closer = ViewZoom;
                autoCam.Reset(camZoomBase);
            }
            bool pocket = Game.InPocket(me.Pos);
            if (pocket || Game.InCellZone(me.Pos) && !me.Downed)
            {
                ApartView(me, !pocket, dt);
                return;
            }
            bool back = camCell;
            if (back)
            {
                camCell = false;  // back in the fight: a cut back to the arena
                camOff = V2.Zero;
                camFocusRaw = CamSubject(me);
                camFocus = new V2(AW / 2f, AH / 2f);
            }
            bool auto = CamAutoOn && !EndingOn;
            float wheel = ZoomWheel(me);
            if (wheel != 0f)
            {
                zoomWant = WheelZoom(zoomWant, wheel);
                if (auto)
                    autoCam.Hand(zoomWant);  // (from where the auto camera had it: it keeps zoomWant, below)
            }
            V2 subject = CamSubject(me);
            if (auto)
            {
                StepAutoCam(subject, dt);  // AutoCameraView.cs
                zoomWant = autoCam.Zoom;
            }
            else
                autoCam.Home(dt);
            float want = EndingOn ? 1f : scrollZoom || auto ? zoomWant : ViewZoom;
            camZoomBase += (want - camZoomBase) * Mathf.Min(1f, dt * ZoomEase);
            if (Mathf.Abs(camZoomBase - want) < 0.0005f)
                camZoomBase = want;
            if (camZoomBase < 1f)
                camZoomBase = 1f;
            camZoom = camZoomBase;

            V2 to = subject - camFocusRaw;
            if (!CamZoomed || to.Length > 200f)
                camFocusRaw = subject;  // (zoomed out it already follows you; a wrap or a teleport is a cut, not a pan)
            else
                camFocusRaw += to * Mathf.Min(1f, dt * FocusEase);
            if (game.RoomsOn)
            {
                bool fresh = !camFollow;
                camFollow = true;
                if (fresh && (scrollZoom || auto) && !game.SurvivalOn)  // (Survival's big room starts at the normal zoom)
                {
                    zoomWant = camZoom = camZoomBase = Rooms.StartZoom * ViewZoom;  // room rounds start zoomed in, with a prompt to zoom out (DrawZoomHint)
                    if (auto)
                        autoCam.Reset(camZoomBase);  // (it zooms out by itself: no prompt)
                    else
                        zoomHintT = ZoomHintTime;
                }
                if (zoomHintT > 0f)
                    zoomHintT = zoomWant <= ViewZoom * 1.02f ? 0f : zoomHintT - dt;
                if (CedBuildCam(dt))
                    return;  // the Cell Editor mode's BUILD view: its own pan and zoom (CellEditorBuildUi.cs)
                V2 want2 = subject + autoCam.Slide;
                if (fresh || back || (want2 - camFocus).Length > 1600f)
                    camFocus = want2;  // (the rooms just came up, or a teleport: a cut)
                else
                    camFocus += (want2 - camFocus) * Mathf.Min(1f, dt * RoomEase);
                V2 tour;
                float tourZoom;
                if (BreachTourFocus(want2, out tour))
                    camFocus = tour;  // a breach wave's start: the camera tours the breaches (BreachTour.cs)
                else if (ArrivalTourFocus(want2, camZoomBase, out tour, out tourZoom) || MysteryRevealFocus(want2, camZoomBase, out tour, out tourZoom))
                {
                    camFocus = tour;  // the build map closed: the camera tours the rooms you placed, zoomed out to fit (ArrivalTour.cs)
                    camZoom = tourZoom;
                }
                return;
            }
            if (game.BossArenaOn && game.ArenaBeyondHub)
            {
                // A boss's arena bigger than the hub (BossArenaGame.cs): the camera follows you, held inside its box.
                bool fresh = !camFollow;
                camFollow = true;
                if (fresh)
                    camOff = V2.Zero;
                camFocus = FocusTurned(camFocus, subject);
                V2 want2 = HoldTurned(subject + autoCam.Slide, game.ArenaMin, game.ArenaMax, dt);  // (at any turn of the camera, CameraRotate.cs)
                if (fresh || back || (want2 - camFocus).Length > 1600f)
                    camFocus = want2;  // (just beamed in, or let out of a cell: a cut)
                else
                    camFocus += (want2 - camFocus) * Mathf.Min(1f, dt * RoomEase);
                return;
            }
            if (camFollow)
            {
                camFollow = false;  // the rooms went (a boss wave): back to the hub view at once
                camFocusRaw = subject;
            }
            if (!CamZoomed)
            {
                camOff = V2.Zero;
                camFocus = new V2(AW / 2f, AH / 2f);
                return;
            }
            camFocus = HoldTurned(camFocusRaw + autoCam.Slide, V2.Zero, new V2(AW, AH), dt);  // (at any turn of the camera, CameraRotate.cs)
        }

        /// The zoom that fits the box (world) on screen with a margin, the camera's turn included (below 1: further out than the arena);
        /// `cover`: arena units of the screen's height kept clear (a band over it).
        float FitZoom(V2 lo, V2 hi, float cover = 0f)
        {
            float c = Mathf.Abs(Mathf.Cos(camAng)), s = Mathf.Abs(Mathf.Sin(camAng)), w = hi.X - lo.X, h = hi.Y - lo.Y;
            return Mathf.Min(AW / ((c * w + s * h) * 1.12f + 120f), (AH - cover) / ((s * w + c * h) * 1.12f + 120f));
        }

        /// The focus that puts `mid` `down` arena units below the middle of the screen, at zoom `z` (the camera's turn included).
        V2 FitFocus(V2 mid, float z, float down) => mid - UnrotateView(new V2(0f, down / 2f)) * (1f / z);

        /// DrawHud: the open Rooms map starts zoomed in; this asks you to zoom out, low in the middle, until you do (or a while).
        void DrawZoomHint()
        {
            if (zoomHintT <= 0f || !game.RoomsOn || !game.Running)
                return;
            float a = Mathf.Clamp01(zoomHintT / 1.5f) * Mathf.Clamp01((ZoomHintTime - zoomHintT) / 0.6f);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
            var r = new Rect(W / 2f - 150f, H - 200f, 300f, 34f);
            var old = GUI.color;
            GUI.color = old.ScaleAlpha(a);
            Ui.Pill(r, new Color(0f, 0f, 0f, 0.6f));
            Ui.Label(r, "SCROLL ▼  TO ZOOM OUT", 15, new Color(0.55f, 0.94f, 1f, pulse), TextAnchor.MiddleCenter, true);
            GUI.color = old;
        }

        /// An arena point through the zoom (arena units on the unzoomed screen). Only while CamZoomed.
        V2 ZoomPoint(V2 p) => RotateView((p - camFocus) * camZoom) + new V2(AW / 2f, AH / 2f);

        /// A point on the unzoomed screen (arena units) back to the arena. Only while CamZoomed.
        V2 UnzoomPoint(V2 s) => UnrotateView(s - new V2(AW / 2f, AH / 2f)) * (1f / camZoom) + camFocus;
    }
}
