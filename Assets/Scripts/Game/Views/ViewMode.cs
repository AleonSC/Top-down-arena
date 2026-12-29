using UnityEngine;

namespace Arena
{
    /// The views (Docs/Views.md): how the arena is seen, drawing and input only (Core, the network and snapshots never
    /// know). This file is the seam: the rest of the game calls only the View* members here and the projection's Pv*
    /// (Projection/Projection.cs), and only these switches name a view's folder. `Tools/Views/hooks.sh` lists every hook line.
    ///   TopDown      from straight above (no folder: the plain drawing): retired for now, to come back later (the owner, Dec 29: `Flat2D` below).
    ///                Its drawing stays: the 3D view lays it on the floor, and it's what shows with you off the field
    ///   FirstPerson  through your eyes (FirstPerson/): retired (the owner, Dec 24): its code stays, nothing opens it, no new work for it
    ///   ThreeD       the default: Top-down's framing seen from a tilted camera, with height (ThreeD/). The menus' previews follow it (ThreeD/PreviewPane.cs)
    /// Retiring a view: delete its folder, its enum value and its cases below.
    public enum ViewMode
    {
        TopDown,
        FirstPerson,
        ThreeD,
    }

    public partial class ArenaApp
    {
        /// The 2D game, retired for now (the owner, Dec 29): the Top-down view (F8) and the flat machine as the main menu (the menus' 3D DESK
        /// switch, DeskScene.cs), and Profile > Look > Reactive floor design, which only shows there (ProfileHangar.cs). True brings them all
        /// back, each player's old choices with them. (A property: other files' static fields read it, in any order.)
        static bool Flat2D => false;

        static readonly ViewMode[] ViewCycle = Flat2D ? new[] { ViewMode.TopDown, ViewMode.ThreeD } : new[] { ViewMode.ThreeD };  // F8 steps through these (first person is retired)

        ViewMode viewWant = ViewMode.ThreeD;  // the player's choice (F8, PlayerPrefs ViewPref); 3D until they pick
        const string ViewPref = "view_choice";  // (it was "view_mode" while Top-down was the default: everyone starts in 3D once)
        bool viewLoaded;
        ViewMode viewAsk;     // RequestView: a view an ability asked for, for viewAskT more seconds
        float viewAskT;
        ViewMode viewNow;     // this frame: the view drawn (TopDown outside a run or with you off the field)

        /// A projected view this frame (anything but Top-down): the arena goes through the projection's camera.
        bool pvView => viewNow != ViewMode.TopDown;

        void ViewLoad()
        {
            if (viewLoaded)
                return;
            viewLoaded = true;
            string s = PlayerPrefs.GetString(ViewPref, "");
            if (!System.Enum.TryParse(s, out viewWant) || System.Array.IndexOf(ViewCycle, viewWant) < 0)
                viewWant = ViewMode.ThreeD;  // (none saved, or a retired view's name)
        }

        void SetView(ViewMode v)
        {
            viewWant = v;
            PlayerPrefs.SetString(ViewPref, v.ToString());
            PlayerPrefs.Save();
        }

        /// Show `v` for `seconds` on this screen only (no caller yet), then back to the chosen view.
        void RequestView(ViewMode v, float seconds)
        {
            viewAsk = v;
            viewAskT = Mathf.Max(viewAskT, seconds);
        }

        /// Every frame (end of Update): F8, the asked-for view's clock, then each view's own input.
        void UpdateViews()
        {
            ViewLoad();
            if (ViewCycle.Length > 1 && Input.GetKeyDown(KeyCode.F8) && !Keybinds.Busy && GUIUtility.keyboardControl == 0)
                SetView(ViewCycle[(System.Array.IndexOf(ViewCycle, viewWant) + 1) % ViewCycle.Length]);
            if (viewAskT > 0f)
                viewAskT = Mathf.Max(0f, viewAskT - Time.deltaTime);
            var was = viewNow;
            bool live = session.Screen == AppScreen.Game && game.Running && game.Me != null;
            viewNow = !live ? ViewMode.TopDown : viewAskT > 0f ? viewAsk : viewWant;
            if (!pvView)
            {
                pvCamReady = false;
                pvEye = false;
            }
            UpdateFirstPerson(viewNow == ViewMode.FirstPerson && was != ViewMode.FirstPerson);
        }

        // --- Hooks (called from the shared drawing and input) ---------------------------------------------------------

        /// DrawWorld, before the arena: the view's camera; from here Px draws through it.
        void ViewBeginWorld()
        {
            pvProject = false;
            if (viewNow == ViewMode.FirstPerson)
                FpvBeginWorld();
            else if (viewNow == ViewMode.ThreeD)
                TdBeginWorld();
        }

        /// DrawWorld, after the arena: the projected frame drawn, then the view's own overlay.
        void ViewEndWorld()
        {
            if (!pvProject)
                return;
            if (viewNow == ViewMode.FirstPerson)
                FpvAimMarker();  // (on the floor, inside the frame)
            PvEnd();
            if (viewNow == ViewMode.FirstPerson)
                FpvEndWorld();
        }

        /// The move keys (screen directions, W up) as an arena direction.
        V2 ViewMove(V2 keys) => viewNow == ViewMode.FirstPerson ? FpvMove(keys) : UnrotateView(keys);

        /// Where the view aims instead of the mouse pointer (false: aim at the pointer).
        bool ViewAim(out V2 at)
        {
            at = default(V2);
            if (viewNow == ViewMode.ThreeD)
                return TdAimPoint(out at);
            if (viewNow != ViewMode.FirstPerson)
                return false;
            at = FpvAimPoint();
            return true;
        }

        /// The view draws its own aim (the aim line and the weapon pips round you are left out).
        bool ViewOwnsAim => viewNow == ViewMode.FirstPerson;

        /// The aim line and the weapon pips are drawn inside the projection (on its floor), before ViewEndWorld.
        bool ViewOverlaysInWorld => viewNow == ViewMode.ThreeD;

        /// The floor grid holds still: no bend, ripples, glow round bodies or reactive pattern, just the plain lines (3D).
        bool ViewFloorStill => viewNow == ViewMode.ThreeD;

        /// Where the crosshair is drawn (an arena point, drawn the flat way after the world).
        V2 ViewCrosshair() => viewNow == ViewMode.FirstPerson ? FpvScreenMid()
            : viewNow == ViewMode.ThreeD ? ScreenToArena(MouseScreen) : MouseArena();  // (3D: right under the pointer)

        /// The floor on the screen as an arena box: its middle, and half its size on each axis. World drawings outside it (and
        /// their own reach) can be skipped. Top-down: the turned screen's box (ViewHalf). 3D: the screen's four corners on the
        /// floor, since the tipped camera sees further up the ground than the flat view, and wider there. (Something that stands
        /// up can show with its foot outside it: test its box with PvOffScreen, as PropInView does.)
        V2 ViewFloor(out V2 mid)
        {
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
            if (Pv3D && PvScreenToFloor(new V2(0f, 0f), 0f, out V2 a) && PvScreenToFloor(new V2(w, 0f), 0f, out V2 b)
                && PvScreenToFloor(new V2(0f, h), 0f, out V2 c) && PvScreenToFloor(new V2(w, h), 0f, out V2 d))
            {
                V2 lo = new V2(Mathf.Min(Mathf.Min(a.X, b.X), Mathf.Min(c.X, d.X)), Mathf.Min(Mathf.Min(a.Y, b.Y), Mathf.Min(c.Y, d.Y)));
                V2 hi = new V2(Mathf.Max(Mathf.Max(a.X, b.X), Mathf.Max(c.X, d.X)), Mathf.Max(Mathf.Max(a.Y, b.Y), Mathf.Max(c.Y, d.Y)));
                mid = (lo + hi) * 0.5f;
                return (hi - lo) * 0.5f;
            }
            mid = camFocus;
            return ViewHalf();
        }

        /// Where the pointer aims on the screen in a camera view (GL pixels, y up): first person's crosshair in the middle,
        /// the 3D view's pointer.
        V2 ViewPointerPx => viewNow == ViewMode.FirstPerson ? new V2(UnityEngine.Screen.width / 2f, UnityEngine.Screen.height / 2f) : MouseScreen;

        /// In a camera view: how far the pointer is from a standing body (round `at`, radius r) as the camera shows it, in arena
        /// units at the body's distance (0 or less: on it); false in Top-down (measure on the floor). Hover names (EnemyTagLook.cs).
        bool ViewPointerOff(V2 at, float r, out float off)
        {
            off = 0f;
            if (!pvView || !pvCamReady)
                return false;
            var c = PvToCam(at.X, at.Y, r + 2f);
            if (c.z < PvNear + r)
            {
                off = float.MaxValue;
                return true;
            }
            float k = pvFocal / c.z;
            V2 px = new V2(pvCx + c.x * k, pvCy + c.y * k);
            off = (px - ViewPointerPx).Length / k - r;
            return true;
        }

        /// DrawHud, over the arena: the view's own HUD labels (first person: out-of-view teammates' names).
        void ViewHud()
        {
            if (viewNow == ViewMode.FirstPerson)
                FpvDrawMateNames();
        }

        /// An enemy shot ended (ShotsGone, Juice.cs).
        void ViewFoeShotGone(V2 pos, V2 vel, float radius, byte kind)
        {
            if (viewNow == ViewMode.FirstPerson)
                FpvFoeShotGone(pos, vel, radius, kind);
        }

        /// You were hurt (JuiceMe, Juice.cs).
        void ViewHurt(Player me)
        {
            if (viewNow == ViewMode.FirstPerson)
                FpvHurt(me);
        }
    }
}
