using UnityEngine;

namespace Arena
{
    /// The 3D view (Docs/Views.md; ViewMode.ThreeD, F8): the same framing as Top-down, the camera tipped back TdTilt degrees
    /// from straight down (Settings > Gameplay > 3D tilt, 35 to 70) so walls, props and bodies stand up through the
    /// projection (Projection/Projection.cs). It looks at the middle of what the flat view would show this frame (its follow,
    /// zoom, rotation and lean: ScreenToArena) leaned toward your aim, through a long lens from as far back as keeps things there
    /// the flat view's size, so the view is as wide as Top-down's. Controls are Top-down's: the move keys turn with the camera (UnrotateView) and you aim at the floor
    /// point under the pointer (TdAimPoint). The aim line and the weapon pips lie on the floor (drawn inside the projection).
    public partial class ArenaApp
    {
        // A long lens (near isometric): the near side of the screen nearly as wide as the middle, so the view keeps Top-down's width.
        const float TdFov = 12f, TdTiltMin = 35f, TdTiltMax = 70f, TdTiltDefault = 50f;
        const float TdFadeUp = 0.3f;  // the walls and props over the HUD fade up to this much of the screen's height
        // Looking toward your aim: the camera leans this much of the way to the pointer, at most TdLeanMax of the screen's
        // height, easing there at TdLeanRate a second.
        const float TdLeanK = 0.35f, TdLeanMax = 0.33f, TdLeanRate = 6f;
        V2 tdLean;  // the lean now (arena units)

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

            // From as far back as keeps the middle of the screen the flat view's size (Top-down's width across it), looking at
            // the flat view's middle leaned toward the pointer (eased, so the camera glides).
            float d = hw * focal / (sw * 0.5f);
            V2 toAim = ScreenToArena(MouseScreen) - look;
            V2 want = toAim * TdLeanK;
            float most = hh * 2f * TdLeanMax;
            if (want.Length > most)
                want = want.Normalized() * most;
            tdLean = tdLean + (want - tdLean) * Mathf.Clamp01(Time.deltaTime * TdLeanRate);
            if (!(tdLean.Length < most * 2f))
                tdLean = want;  // (a jump: a new run, a teleport of the follow)
            look = look + tdLean;
            var cam = new Vector3(look.X - fwd.x * d, look.Y - fwd.y * d, -fwd.z * d);
            PvBegin(cam, fwd, right, up, TdFov, false, d * 1.4f, d * 2f);
            pvXray = true;
            // The walls and props along the bottom of the screen (over the HUD, in front of the fight) see-through, fading
            // in smoothly up to TdFadeUp of the screen's height.
            pvFadeY = sh * TdFadeUp;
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
