using System.Runtime.InteropServices;
using UnityEngine;

namespace Arena
{
    /// Camera rotation: the Rotate camera left / right keys ([ and ] by default, Keybinds) turn the view anticlockwise / clockwise,
    /// so you can look at what sits above or below you. In the 3D view the view turns for as long as a key is held and stays at any
    /// angle; Top-down turns a quarter at a time. In the 3D view, holding the middle button and dragging turns it too (Settings >
    /// Gameplay > Middle click to rotate, on by default; the menus' 3D previews as well: Views/ThreeD/PreviewTurn.cs). Purely local drawing like the zoom: ZoomPoint/UnzoomPoint (CameraZoom.cs) turn the screen about its centre, so Px,
    /// ToUi and MouseArena (aiming) follow it.
    ///   camAng   the drawn angle in radians clockwise
    ///   3D       held keys bring camSpin (radians a second) up to CamTurnRate and back to rest (CamTurnEase), a drag turns it straight
    ///            under your hand (CamDragTurn); camRot keeps to the quarter turn nearest, where Top-down settles when you change view
    ///   Top-down camRot is the wanted quarter turns clockwise (counts past 3 and below 0, so left and right swing the short way);
    ///            camAng swings to it (RotateEase, snaps when close, so a settled view is exact)
    ///   drag     the pointer stands still while it turns (MouseScreen holds it at camDragAt, and on Windows the real one is put back there each
    ///            frame: DesktopPointer): your aim stays on one spot of the screen and the lean with it, so the view turns round you, and
    ///            no edge of the screen stops the turn
    ///   view     a turned view is a following camera (CamZoomed); HoldInView keeps the focus in the world and you on the screen at any angle
    ///   walls    by a wall the view is held off you, each angle another way: in the 3D view that waits until the turn is over (HoldTurned), so
    ///            you stay put on the screen while it turns, then the view glides to where it is held (camOff to nothing)
    ///   moving   the move keys are screen directions (W is up the screen): FixedUpdate turns them back by UnrotateView, so they
    ///            swing with the camera; the mouse aim already does through MouseArena
    ///   lean     the camera lean's target is an arena direction; it is turned with the view (LeanTurn, LeanAim), then scaled along the screen's axes, so it still leans toward your aim
    public partial class ArenaApp
    {
        const float RotateEase = 9f;
        const float CamTurnRate = 2.4f, CamTurnEase = 11f;  // 3D: a quarter turn in about 0.7 s
        const float CamOffEase = 5f;                        // 3D: the glide to where the view is held, once the turn is over
        const float CamDragTurn = 240f * Mathf.Deg2Rad;     // 3D: a drag as long as the screen is high
        const float CamDragSlop = 4f;                       // pixels the middle button may move and still be a click (at 1080 lines)

        int camRot;       // wanted quarter turns clockwise
        float camAng;     // drawn angle, radians clockwise
        float camAngWas;  // last frame's: the 3D view's pointer is still read through that frame's camera
        V2 camOff;        // 3D: how far the view still is from where it's held, along the screen's axes (arena units)
        float camOffT;    // seconds since the turn ended
        float camSpin;    // 3D: how fast the keys turn it now, radians a second
        bool camDragOn, camDragLoaded;  // the setting (PlayerPrefs "cam_drag_on", on by default; its old name, "cam_drag", was off by default)
        bool camDragHeld, camDragging;  // the middle button went down in the fight; it has moved since: turning
        float camDragX, camDragFrom;    // the pointer's x last frame and where the button went down
        V2 camDragAt;                   // where the pointer stands while it turns (screen pixels)
        int camDragHold = -1;           // the last frame it stands there: one past the drag, until Unity has seen the real pointer put back
        DesktopPointer.Spot camDragDesk;  // the same on the desktop
        bool camDragPut;                // the real pointer can be put back

        /// Middle click to rotate (the 3D view, and the menus' previews in it).
        bool CamDragOn
        {
            get
            {
                if (!camDragLoaded)
                {
                    camDragLoaded = true;
                    camDragOn = PlayerPrefs.GetInt("cam_drag_on", 1) == 1;
                }
                return camDragOn;
            }
        }

        void SetCamDrag(bool on)
        {
            camDragLoaded = true;
            camDragOn = on;
            PlayerPrefs.SetInt("cam_drag_on", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// The middle button is the camera's now: a Ping bound to it is a tap only (its wheel opens on a hold), and none once you drag (PingLooks.cs).
        bool CamDragTakes => CamDragOn && viewNow == ViewMode.ThreeD && Input.GetKey(KeyCode.Mouse2);

        /// Once a frame (UpdateCameraZoom): the keys and the drag turn the view; leaving the run resets it.
        void UpdateCameraRotate(float dt)
        {
            camAngWas = camAng;
            if (!(session.Screen == AppScreen.Game && game.Running) || game.Me == null)
            {
                camRot = 0;
                camAng = camSpin = 0f;
                camDragHeld = camDragging = false;
                return;
            }
            bool keys = !game.Paused && !devMenuOpen && GUIUtility.keyboardControl == 0;
            if (viewNow == ViewMode.ThreeD)
            {
                float turn = 0f;
                if (keys && Keybinds.Held(KeyAction.RotateRight))
                    turn += CamTurnRate;
                if (keys && Keybinds.Held(KeyAction.RotateLeft))
                    turn -= CamTurnRate;
                CamTurnFree(turn, CamDragStep(keys && !cursorWantPointer), dt);  // (a screen with a pointer has the middle button for itself)
                return;
            }
            camSpin = 0f;
            camDragHeld = camDragging = false;
            if (keys)
            {
                if (Keybinds.Down(KeyAction.RotateRight))
                    camRot++;
                if (Keybinds.Down(KeyAction.RotateLeft))
                    camRot--;
            }
            float want = camRot * (Mathf.PI / 2f);
            camAng += (want - camAng) * Mathf.Min(1f, dt * RotateEase);
            if (Mathf.Abs(want - camAng) < 0.002f)
                camAng = want;
            if (camAng == 0f)
                camRot = 0;  // (settled back at the start: forget the laps)
        }

        /// The 3D view's turn for one frame: toward `turn` radians a second (the keys), and `drag` radians at once.
        void CamTurnFree(float turn, float drag, float dt)
        {
            camSpin += (turn - camSpin) * (1f - Mathf.Exp(-CamTurnEase * dt));
            if (turn == 0f && Mathf.Abs(camSpin) < 0.01f)
                camSpin = 0f;
            camAng += camSpin * dt + drag;
            const float lap = Mathf.PI * 2f;
            if (camAng > Mathf.PI)
                camAng -= lap;
            else if (camAng < -Mathf.PI)
                camAng += lap;
            camRot = Mathf.RoundToInt(camAng / (Mathf.PI / 2f));
        }

        /// How far the middle button's drag turns the view this frame: the near floor follows your hand, so a drag to the right turns it anticlockwise.
        float CamDragStep(bool allowed)
        {
            float x = Input.mousePosition.x, high = Mathf.Max(1f, UnityEngine.Screen.height);
            if (!CamDragOn || !allowed || Keybinds.Busy || !Application.isFocused || !Input.GetKey(KeyCode.Mouse2))
            {
                if (camDragging && Application.isFocused)
                    CamDragHoldPointer();  // (let go: the pointer is where it was when you began)
                camDragHeld = camDragging = false;
                return 0f;
            }
            if (Input.GetKeyDown(KeyCode.Mouse2))
            {
                camDragHeld = true;
                camDragging = false;
                camDragFrom = x;
            }
            if (!camDragHeld)
                return 0f;  // (it went down over a menu)
            if (!camDragging)
            {
                if (Mathf.Abs(x - camDragFrom) < CamDragSlop * high / 1080f)
                    return 0f;
                camDragging = true;
                pingHeld = false;  // (a drag is no ping)
                camDragX = x;      // (from here, so it doesn't jump)
                camDragAt = new V2(x, Input.mousePosition.y);
                camDragPut = DesktopPointer.Get(out camDragDesk);
            }
            float moved;
            if (camDragPut && DesktopPointer.Get(out var now))
                moved = (now.X - camDragDesk.X) / DesktopPointer.DeskHigh;
            else
            {
                moved = (x - camDragX) / high;
                camDragX = x;
            }
            CamDragHoldPointer();
            return -moved * CamDragTurn;
        }

        /// The pointer stays at camDragAt, this frame and the next.
        void CamDragHoldPointer()
        {
            camDragHold = Time.frameCount + 1;
            if (camDragPut)
                DesktopPointer.Put(camDragDesk);
        }

        /// A view offset (arena units, y down) turned by the drawn angle clockwise.
        V2 RotateView(V2 d)
        {
            if (camAng == 0f)
                return d;
            float c = Mathf.Cos(camAng), s = Mathf.Sin(camAng);
            return new V2(d.X * c - d.Y * s, d.X * s + d.Y * c);
        }

        /// The inverse of RotateView.
        V2 UnrotateView(V2 d)
        {
            if (camAng == 0f)
                return d;
            float c = Mathf.Cos(camAng), s = Mathf.Sin(camAng);
            return new V2(d.X * c + d.Y * s, -d.X * s + d.Y * c);
        }

        bool levelOn;
        V2 levelAt;

        /// What's drawn next round `at` (a bar over a head, a mark at the feet) stands level on the screen however the camera is turned;
        /// LevelEnd puts it back. (Px, WorldRenderer.cs.)
        void LevelRound(V2 at)
        {
            levelOn = camAng != 0f;
            levelAt = at;
        }

        void LevelEnd() => levelOn = false;

        /// A lean (a screen shift) from an arena direction: turned with the view.
        V2 LeanTurn(V2 d) => RotateView(d);

        /// The way to what you point at (MouseFloor), along the screen's axes.
        V2 LeanAim(V2 d) => d.Rotated(viewNow == ViewMode.ThreeD ? camAngWas : camAng);

        /// Half the arena the screen covers on each axis at this zoom, the turned screen's bounding box.
        V2 ViewHalf()
        {
            float c = Mathf.Abs(Mathf.Cos(camAng)), s = Mathf.Abs(Mathf.Sin(camAng));
            return new V2((c * AW + s * AH) / (2f * camZoom), (s * AW + c * AH) / (2f * camZoom));
        }

        /// The focus nearest `want` that keeps the turned screen in the box lo..hi (AutoCamera.Hold).
        V2 HoldInView(V2 want, V2 lo, V2 hi) => AutoCamera.Hold(want, lo, hi, camAng, camZoom);

        /// The same for a view that turns freely (3D): while it turns, what's at `want` stays where it is on the screen; then it glides to
        /// HoldInView's, starting softly.
        V2 HoldTurned(V2 want, V2 lo, V2 hi, float dt)
        {
            V2 held = HoldInView(want, lo, hi);
            if (viewNow != ViewMode.ThreeD || EndingOn)
            {
                camOff = V2.Zero;
                return held;
            }
            if (camAng != camAngWas)
                camOff += (AutoCamera.Hold(want, lo, hi, camAngWas, camZoom) - want).Rotated(camAngWas) - (held - want).Rotated(camAng);
            if (camDragging || camSpin != 0f)
                camOffT = 0f;
            else
            {
                camOffT += dt;
                float k = Mathf.Min(1f, camOffT / 0.3f);
                camOff *= Mathf.Exp(-CamOffEase * k * k * dt);
                if (camOff.LengthSq < 0.01f)
                    camOff = V2.Zero;
            }
            return held + camOff.Rotated(-camAng);
        }

        /// A focus that eases along is taken round `you` with this frame's turn first, so the ease has nothing of the turn to catch up with.
        V2 FocusTurned(V2 focus, V2 you) => viewNow == ViewMode.ThreeD && camAng != camAngWas ? you + (focus - you).Rotated(camAngWas - camAng) : focus;
    }

    /// The desktop's own pointer, which Unity can't move: read and put back while a drag turns the camera. Windows only (the built game and
    /// the editor); elsewhere Get says no, and the pointer comes back wherever the drag left it.
    static class DesktopPointer
    {
        public struct Spot
        {
            public int X, Y;
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out Spot at);
        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int which);

        public static bool Get(out Spot at) => GetCursorPos(out at);
        public static void Put(Spot at) => SetCursorPos(at.X, at.Y);
        /// The main screen's height in the pointer's pixels (SM_CYSCREEN).
        public static float DeskHigh => Mathf.Max(1, GetSystemMetrics(1));
#else
        public static bool Get(out Spot at)
        {
            at = default(Spot);
            return false;
        }

        public static void Put(Spot at) { }
        public static float DeskHigh => 1f;
#endif
    }
}
