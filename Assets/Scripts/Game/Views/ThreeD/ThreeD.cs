using UnityEngine;

namespace Arena
{
    /// The 3D view (Docs/Views.md; ViewMode.ThreeD, F8): the same framing as Top-down, the camera tipped back TdTilt degrees
    /// from straight down (Settings > Gameplay > 3D tilt, 35 to 70) so walls, props and bodies stand up through the
    /// projection (Projection/Projection.cs). It looks at the middle of what the flat view would show this frame (its follow,
    /// zoom, rotation and lean: ScreenToArena), from as far back as keeps things there the flat view's size. Controls are Top-down's: the move keys turn with the camera (UnrotateView) and you aim at the floor
    /// point under the pointer (TdAimPoint). The aim line and the weapon pips lie on the floor (drawn inside the projection).
    public partial class ArenaApp
    {
        const float TdFov = 34f, TdTiltMin = 35f, TdTiltMax = 70f, TdTiltDefault = 50f;

        bool tdLoaded;
        float tdTiltV = TdTiltDefault;  // degrees from straight down (PlayerPrefs "view3d_tilt")

        /// The 3D tilt setting in degrees, loaded the first time it's asked for.
        float TdTiltSetting
        {
            get
            {
                TdLoad();
                return tdTiltV;
            }
        }

        void SetTdTilt(float deg)
        {
            TdLoad();
            tdTiltV = Mathf.Clamp(deg, TdTiltMin, TdTiltMax);
            PlayerPrefs.SetFloat("view3d_tilt", tdTiltV);
            SavePrefsSoon();  // (a slider)
        }

        /// The tilt as a settings bar's 0..1 and back.
        static float TdTiltToBar(float deg) => (deg - TdTiltMin) / (TdTiltMax - TdTiltMin);
        static float TdTiltFromBar(float v) => Mathf.Round(TdTiltMin + Mathf.Clamp01(v) * (TdTiltMax - TdTiltMin));
        static string TdTiltText(float v) => TdTiltFromBar(v).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "°";

        void TdLoad()
        {
            if (tdLoaded)
                return;
            tdLoaded = true;
            tdTiltV = Mathf.Clamp(PlayerPrefs.GetFloat("view3d_tilt", TdTiltDefault), TdTiltMin, TdTiltMax);
        }

        /// The camera for this frame (ViewBeginWorld): over what the flat view shows, tipped back.
        void TdBeginWorld()
        {
            TdLoad();
            float sw = UnityEngine.Screen.width, sh = UnityEngine.Screen.height;
            V2 mid = new V2(sw / 2f, sh / 2f);
            V2 look = ScreenToArena(mid);
            V2 upA = ScreenToArena(mid + new V2(0f, sh / 2f)) - look;   // the flat view's top edge (screen y runs up)
            V2 rightA = ScreenToArena(mid + new V2(sw / 2f, 0f)) - look;
            float hh = upA.Length, hw = rightA.Length;
            if (hh < 1f || hw < 1f)
                return;
            V2 f = upA / hh, r = rightA / hw;

            // Looking "up the screen", pitched down by 90 - tilt degrees.
            float pitch = -(90f - tdTiltV) * Mathf.Deg2Rad, cp = Mathf.Cos(pitch), sp = Mathf.Sin(pitch);
            var fwd = new Vector3(f.X * cp, f.Y * cp, sp);
            var right = new Vector3(r.X, r.Y, 0f);
            var up = new Vector3(-f.X * sp, -f.Y * sp, cp);
            float focal = sh / 2f / Mathf.Tan(TdFov * 0.5f * Mathf.Deg2Rad);

            // Back far enough that things round the middle of the screen are the size the flat view draws them (its
            // width across the middle fills the screen): further off the far side shows more, the near side a little less.
            float d = hw * focal / (sw * 0.5f);
            var cam = new Vector3(look.X - fwd.x * d, look.Y - fwd.y * d, -fwd.z * d);
            PvBegin(cam, fwd, right, up, TdFov, false, d * 1.4f, d * 2f);
            // The walls along the bottom of the screen (over the HUD, in front of the fight) see-through: from the depth of
            // the floor at the screen's bottom edge, fading in over the next 45% of the way to the middle.
            float down = (90f - tdTiltV + TdFov * 0.5f) * Mathf.Deg2Rad, near = cam.z / Mathf.Sin(down) * Mathf.Cos(TdFov * 0.5f * Mathf.Deg2Rad);
            float off = cam.z * fwd.z;  // (runs sort by their depth along the floor: a floor point's true depth plus this)
            pvWallFadeFrom = near + off;
            pvWallFadeTo = near + (d - near) * 0.45f + off;
        }

        /// The floor point under the pointer, through the last frame's camera.
        bool TdAimPoint(out V2 at) => PvScreenToFloor(MouseScreen, 0f, out at);
    }
}
