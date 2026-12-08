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
        const float TdMaxZoom = 1.5f, TdTopRoom = 0.07f;  // framing: at most this much nearer than the flat view's size; the screen's top kept for the far walls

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

            // The flat view's floor fills the screen: its far edge near the top (room left for the walls standing there), its
            // near edge at the bottom, from as far back as does that (solved for d), the picture moved up or down to centre it
            // (a lens shift). No further back than keeps the middle the flat view's size, and no more than TdMaxZoom nearer.
            float a = -sp, c = cp, span = sh * (1f - TdTopRoom);
            float d = hh * (focal * a + Mathf.Sqrt(focal * focal * a * a + span * span * c * c)) / span;
            float dFlat = hw * focal / (sw * 0.5f);
            d = Mathf.Clamp(d, dFlat / TdMaxZoom, dFlat);
            float yTop = focal * a * hh / (d + c * hh), yBot = -focal * a * hh / (d - c * hh);  // the far and near edges, from the middle
            float shift = -sh * TdTopRoom * 0.5f - (yTop + yBot) * 0.5f;  // (their middle onto the middle of the room left)
            var cam = new Vector3(look.X - fwd.x * d, look.Y - fwd.y * d, -fwd.z * d);
            PvBegin(cam, fwd, right, up, TdFov, false, d * 1.4f, d * 2f, shift);
            pvXray = true;
            // The walls and props along the bottom of the screen (over the HUD, in front of the fight) see-through: from the
            // floor at the screen's bottom edge, fading in over the next 45% of the way to the floor at the middle.
            if (PvScreenToFloor(new V2(sw * 0.5f, 0f), 0f, out V2 bottom) && PvScreenToFloor(new V2(sw * 0.5f, sh * 0.5f), 0f, out V2 middle))
            {
                float near = (bottom.X - cam.x) * fwd.x + (bottom.Y - cam.y) * fwd.y, half = (middle.X - cam.x) * fwd.x + (middle.Y - cam.y) * fwd.y;
                pvWallFadeFrom = near;
                pvWallFadeTo = near + (half - near) * 0.45f;
            }
        }

        /// Where you aim: the enemy standing under the pointer (the front one), else the floor point under it, through the
        /// last frame's camera. (Bodies and shots stand at chest height: the floor under a body's upper half is behind it.)
        bool TdAimPoint(out V2 at)
        {
            if (!PvScreenToFloor(MouseScreen, 0f, out at))
                return false;
            Enemy best = null;
            float bestDepth = float.MaxValue;
            foreach (var e in game.Enemies.Values)
            {
                if (e.Hp <= 0f || Game.IsHidden(e) || game.IsSpawning(e) || game.FogHidesEnemy(e))
                    continue;
                if (!ViewPointerOff(e.Disp, e.Radius, out float off) || off > 0f)
                    continue;
                float depth = (e.Disp.X - pvCam.x) * pvFwd.x + (e.Disp.Y - pvCam.y) * pvFwd.y;
                if (depth < bestDepth)
                {
                    best = e;
                    bestDepth = depth;
                }
            }
            if (best != null)
                at = best.Disp;
            return true;
        }
    }
}
