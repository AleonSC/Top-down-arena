using UnityEngine;

namespace Arena
{
    /// Scroll-wheel zoom: scroll up to zoom in on yourself (up to ZoomMax), down to zoom back out to the whole arena.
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
    ///   auto     with the auto camera on (AutoCameraView.cs) it sets the zoom between your turns of the wheel, and the view looks past you
    ///            toward a boss (its Slide, added to what the camera follows).
    /// Setting: Settings → Gameplay → Scroll-wheel zoom (PlayerPrefs "cam_zoom", on by default). Off keeps zoom 1.
    public partial class ArenaApp
    {
        const float ZoomMax = 2.5f, ZoomStep = 1.12f, ZoomEase = 10f, FocusEase = 8f, RoomEase = 6f;

        bool scrollZoom = true;
        float camZoom = 1f;      // the drawn zoom (1: the whole arena)
        float zoomWant = 1f;     // where the scroll wheel put it
        float camZoomBase = 1f;  // your own zoom, eased toward the wheel's; camZoom is this unless a room tour zooms out (FitZoom)
        V2 camFocusRaw;          // eased toward you, not yet held inside the arena
        V2 camFocus = new V2(AW / 2f, AH / 2f);  // the arena point at the centre of the screen
        bool camZoomOn;          // while the world is drawn and zoomed (set in BeginLeanFrame, cleared in EndLeanFrame)
        bool camFollow;          // the Rooms world is up: the camera follows you at any zoom (Rooms.cs)
        float zoomHintT;         // the "scroll to zoom out" prompt, while it shows (the open Rooms map; gone once you zoom out)
        const float ZoomHintTime = 14f;

        /// Any zoom at all this frame, or the rooms' following camera (false keeps every transform exactly as before).
        bool CamZoomed => camZoom > 1.0001f || camFollow || camCell || camAng != 0f;  // (camCell: locked in a Holding Cell, HoldingCellLook.cs)

        /// Arena units -> HUD canvas units for sizes around world things (rings, label offsets), with the zoom.
        float UiWorldScale => CamZoomed ? WorldToUi * camZoom : WorldToUi;

        void LoadCamZoom() => scrollZoom = PlayerPrefs.GetInt("cam_zoom", 1) == 1;

        void SetCamZoom(bool on)
        {
            scrollZoom = on;
            if (!on)
                zoomWant = 1f;
            PlayerPrefs.SetInt("cam_zoom", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// What the camera follows: you, or your spirit while it's out (Astral Projection, AstralProjection.cs).
        static V2 CamSubject(Player me) => Game.ApAway(me) ? me.ApPos : me.Disp;

        /// Once a frame (from UpdateCameraLean): read the wheel, ease the zoom and the focus.
        void UpdateCameraZoom(float dt)
        {
            UpdateCameraRotate(dt);  // CameraRotate.cs
            var me = game.Me;
            if (!(session.Screen == AppScreen.Game && game.Running) || me == null)
            {
                camZoom = camZoomBase = zoomWant = 1f;
                camFocus = camFocusRaw = new V2(AW / 2f, AH / 2f);
                camFollow = false;
                camCell = false;
                autoCam.Reset(1f);
                return;
            }
            if (game.Paused)
                return;  // (the picture holds still behind a pause menu, and the wheel is the menu's)
            if (Game.InPocket(me.Pos))
            {
                camCell = true;  // through a Data Gate: the view moves to the pocket arena, whole, at the normal zoom (Challenges.cs)
                camZoom = 1f;
                camFocus = camFocusRaw = Challenges.PocketMid;
                autoCam.Reset(camZoomBase);
                return;
            }
            if (Game.InCellZone(me.Pos) && !me.Downed)
            {
                camCell = true;  // locked in a Holding Cell: the view moves to the cell block, at the normal zoom (HoldingCellLook.cs)
                camZoom = 1f;
                camFocus = camFocusRaw = CellViewFocus(me);
                autoCam.Reset(camZoomBase);
                return;
            }
            if (camCell)
            {
                camCell = false;  // back in the fight: a cut back to the arena
                camFocusRaw = CamSubject(me);
                camFocus = new V2(AW / 2f, AH / 2f);
            }
            bool auto = CamAutoOn && !EndingOn;
            int pad = game.SpawnerNear(me.Pos);
            float padWheel = Input.mouseScrollDelta.y;
            if (game.CoverPickSlot >= 0 && (padWheel > 0.01f || padWheel < -0.01f) && GUIUtility.keyboardControl == 0 && !devMenuOpen && !InventoryUp)
                game.CoverTurn(padWheel > 0f ? -1 : 1);  // placing a Deployable Cover: the wheel turns the ghost instead of zooming (DeployableCover.cs)
            else if (pad >= 0 && (padWheel > 0.01f || padWheel < -0.01f) && GUIUtility.keyboardControl == 0 && !devMenuOpen && !InventoryUp)
                game.UseSpawner(pad, padWheel > 0f ? -1 : 1);  // on a Hangout spawner the wheel changes its enemy instead of zooming (HangoutSpawners.cs)
            else if (scrollZoom && !EndingOn && !devMenuOpen && !ShopScreenUp(me) && !InventoryUp)  // (the Tab screen's Inventory page: the wheel scrolls its lists, InventoryUi.cs)  // (the shop and Black Market cover the screen: no zoom behind them)
            {
                float wheel = Input.mouseScrollDelta.y;
                if (wheel > 0.01f || wheel < -0.01f)
                {
                    zoomWant = Mathf.Clamp(zoomWant * Mathf.Pow(ZoomStep, Mathf.Clamp(wheel, -3f, 3f)), 1f, ZoomMax);
                    if (auto)
                        autoCam.Hand(zoomWant);  // (from where the auto camera had it: it keeps zoomWant, below)
                }
            }
            V2 subject = CamSubject(me);
            if (auto)
            {
                StepAutoCam(subject, dt);  // AutoCameraView.cs
                zoomWant = autoCam.Zoom;
            }
            else
                autoCam.Home(dt);
            float want = (scrollZoom || auto) && !EndingOn ? zoomWant : 1f;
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
                    zoomWant = camZoom = camZoomBase = Rooms.StartZoom;  // room rounds start zoomed in, with a prompt to zoom out (DrawZoomHint)
                    if (auto)
                        autoCam.Reset(Rooms.StartZoom);  // (it zooms out by itself: no prompt)
                    else
                        zoomHintT = ZoomHintTime;
                }
                if (zoomHintT > 0f)
                    zoomHintT = zoomWant <= 1.02f ? 0f : zoomHintT - dt;
                if (CedBuildCam(dt))
                    return;  // the Cell Editor mode's BUILD view: its own pan and zoom (CellEditorBuildUi.cs)
                V2 want2 = subject + autoCam.Slide;
                if (fresh || (want2 - camFocus).Length > 1600f)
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
                V2 want2 = HoldInView(subject + autoCam.Slide, game.ArenaMin, game.ArenaMax);  // (at any turn of the camera, CameraRotate.cs)
                if (fresh || (want2 - camFocus).Length > 1600f)
                    camFocus = want2;  // (just beamed in: a cut)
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
                camFocus = new V2(AW / 2f, AH / 2f);
                return;
            }
            camFocus = HoldInView(camFocusRaw + autoCam.Slide, V2.Zero, new V2(AW, AH));  // (at any turn of the camera, CameraRotate.cs)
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
