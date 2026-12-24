using UnityEngine;

namespace Arena
{
    /// Camera rotation: the Rotate camera left / right keys ([ and ] by default, Keybinds) turn the view anticlockwise / clockwise,
    /// so you can look at what sits above or below you. In the 3D view the view turns for as long as a key is held and stays at any
    /// angle; Top-down turns a quarter at a time. Settings > Gameplay > Middle click to rotate: in the 3D view, hold the middle button
    /// and drag. Purely local drawing like the zoom: ZoomPoint/UnzoomPoint (CameraZoom.cs) turn the screen about its centre, so Px,
    /// ToUi and MouseArena (aiming) follow it.
    ///   camAng   the drawn angle in radians clockwise
    ///   3D       held keys bring camSpin (radians a second) up to CamTurnRate and back to rest (CamTurnEase), a drag turns it straight
    ///            under your hand (CamDragTurn); camRot keeps to the quarter turn nearest, where Top-down settles when you change view
    ///   Top-down camRot is the wanted quarter turns clockwise (counts past 3 and below 0, so left and right swing the short way);
    ///            camAng swings to it (RotateEase, snaps when close, so a settled view is exact)
    ///   view     a turned view is a following camera (CamZoomed); HoldInView keeps the focus in the world and you on the screen at any angle
    ///   moving   the move keys are screen directions (W is up the screen): FixedUpdate turns them back by UnrotateView, so they
    ///            swing with the camera; the mouse aim already does through MouseArena
    ///   lean     the camera lean's target is an arena direction; it is turned with the view (LeanTurn) so it still leans toward your aim
    public partial class ArenaApp
    {
        const float RotateEase = 9f;
        const float CamTurnRate = 2.4f, CamTurnEase = 11f;  // 3D: a quarter turn in about 0.7 s
        const float CamDragTurn = 240f * Mathf.Deg2Rad;     // 3D: a drag as long as the screen is high
        const float CamDragSlop = 4f;                       // pixels the middle button may move and still be a click (at 1080 lines)

        int camRot;       // wanted quarter turns clockwise
        float camAng;     // drawn angle, radians clockwise
        float camSpin;    // 3D: how fast the keys turn it now, radians a second
        bool camDragOn, camDragLoaded;  // the setting (PlayerPrefs "cam_drag", off by default)
        bool camDragHeld, camDragging;  // the middle button went down in the fight; it has moved since: turning
        float camDragX, camDragFrom;    // the pointer's x last frame and where the button went down

        /// Middle click to rotate (3D view).
        bool CamDragOn
        {
            get
            {
                if (!camDragLoaded)
                {
                    camDragLoaded = true;
                    camDragOn = PlayerPrefs.GetInt("cam_drag", 0) == 1;
                }
                return camDragOn;
            }
        }

        void SetCamDrag(bool on)
        {
            camDragLoaded = true;
            camDragOn = on;
            PlayerPrefs.SetInt("cam_drag", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// The middle button is the camera's now: a Ping on it is a tap only (its wheel opens on a hold), and none once you drag (PingLooks.cs).
        bool CamDragTakes => CamDragOn && viewNow == ViewMode.ThreeD && Input.GetKey(KeyCode.Mouse2);

        /// Once a frame (UpdateCameraZoom): the keys and the drag turn the view; leaving the run resets it.
        void UpdateCameraRotate(float dt)
        {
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
            if (!CamDragOn || !allowed || Keybinds.Busy || !Input.GetKey(KeyCode.Mouse2))
            {
                camDragHeld = camDragging = false;
                return 0f;
            }
            if (Input.GetKeyDown(KeyCode.Mouse2))
            {
                camDragHeld = true;
                camDragging = false;
                camDragX = camDragFrom = x;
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
            }
            float moved = x - camDragX;
            camDragX = x;
            return -moved / high * CamDragTurn;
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

        /// Half the arena the screen covers on each axis at this zoom, the turned screen's bounding box.
        V2 ViewHalf()
        {
            float c = Mathf.Abs(Mathf.Cos(camAng)), s = Mathf.Abs(Mathf.Sin(camAng));
            return new V2((c * AW + s * AH) / (2f * camZoom), (s * AW + c * AH) / (2f * camZoom));
        }

        /// The focus nearest `want` that keeps the turned screen in the box lo..hi, held along the screen's own axes: at a quarter turn no
        /// further than the box's edges, in between no further than its corners, so whatever stands in the box can be on the screen.
        /// Along an axis the screen covers whole, the box is centred.
        V2 HoldInView(V2 want, V2 lo, V2 hi)
        {
            V2 mid = (lo + hi) * 0.5f, size = hi - lo;
            float c = Mathf.Abs(Mathf.Cos(camAng)), s = Mathf.Abs(Mathf.Sin(camAng));
            float across = Mathf.Max(0f, (c * size.X + s * size.Y - AW / camZoom) * 0.5f), down = Mathf.Max(0f, (s * size.X + c * size.Y - AH / camZoom) * 0.5f);
            V2 d = RotateView(want - mid);
            return mid + UnrotateView(new V2(Mathf.Clamp(d.X, -across, across), Mathf.Clamp(d.Y, -down, down)));
        }
    }
}
