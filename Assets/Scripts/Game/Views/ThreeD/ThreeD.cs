using UnityEngine;

namespace Arena
{
    /// The 3D view (Docs/Views.md; ViewMode.ThreeD, F8): Top-down's framing a step closer (TdCloser), the camera tipped back TdTilt degrees
    /// from straight down (Settings > Gameplay > 3D tilt, 35 to 70) so walls, props and bodies stand up through the
    /// projection (Projection/Projection.cs). It looks at the middle of what the flat view would show this frame (its follow,
    /// zoom, rotation and lean: ScreenToArena) leaned toward your aim, through a long lens from as far back as keeps things there
    /// the flat view's size, so the view is as wide as Top-down's at the same zoom. Controls are Top-down's: the move keys turn with the camera (UnrotateView) and you aim at the floor
    /// point under the pointer (TdAimPoint). The aim line runs from the gun's end, and weapons' meters, charges and pips stand round you (Models/Indicators.cs).
    public partial class ArenaApp
    {
        // A long lens (near isometric): the near side of the screen nearly as wide as the middle, so the view keeps Top-down's width.
        const float TdFov = 12f, TdTiltMin = 35f, TdTiltMax = 70f, TdTiltDefault = 50f;
        const float TdCloser = 1.35f;  // the view's normal zoom: this much closer than Top-down's, which shows the whole arena (CameraZoom.cs)
        const float TdFadeUp = 0.3f;  // the walls and props over the HUD fade up to this much of the screen's height
        // Looking toward your aim: the camera leans this much of the way to the pointer, at most TdLeanMax of the screen's
        // height, easing there at TdLeanRate a second.
        const float TdLeanK = 0.35f, TdLeanMax = 0.33f, TdLeanRate = 6f;
        V2 tdLean;  // the lean now, across and up the screen (arena units): it turns with the camera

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

            float focal = sh / 2f / Mathf.Tan(TdFov * 0.5f * Mathf.Deg2Rad);

            // From as far back as keeps the middle of the screen the flat view's size (Top-down's width across it), looking at
            // the flat view's middle leaned toward the pointer (eased, so the camera glides).
            float d = hw * focal / (sw * 0.5f);
            V2 toAim = ScreenToArena(MouseScreen) - look;
            V2 want = new V2(toAim.X * r.X + toAim.Y * r.Y, toAim.X * f.X + toAim.Y * f.Y) * TdLeanK;
            float most = hh * 2f * TdLeanMax;
            if (want.Length > most)
                want = want.Normalized() * most;
            tdLean = tdLean + (want - tdLean) * Mathf.Clamp01(Time.deltaTime * TdLeanRate);
            if (!(tdLean.Length < most * 2f))
                tdLean = want;  // (a jump: a new run, a teleport of the follow)
            look = look + r * tdLean.X + f * tdLean.Y;
            d /= FinisherAim(ref look, ref f, ref r, hw, hh);  // pushed in on a finishing blow (FinisherCam.cs)

            // Looking "up the screen", pitched down by 90 - tilt degrees.
            float pitch = -(90f - tdTiltV) * Mathf.Deg2Rad, cp = Mathf.Cos(pitch), sp = Mathf.Sin(pitch);
            var fwd = new Vector3(f.X * cp, f.Y * cp, sp);
            var right = new Vector3(r.X, r.Y, 0f);
            var up = new Vector3(-f.X * sp, -f.Y * sp, cp);
            var cam = new Vector3(look.X - fwd.x * d, look.Y - fwd.y * d, -fwd.z * d);
            PvBegin(cam, fwd, right, up, TdFov, false, d * 1.4f, d * 2f);
            if (punchK != camZoomK && game.Me != null)
                PvPunch(game.Me.Disp, 1f + punchK - camZoomK);  // (the charge camera's share is in `look` and `hw` already: ChargeCamUnpunch)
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
            else if (TdPointerOnWall(MouseScreen, out V2 onWall))
                at = onWall;
            return true;
        }

        /// The floor point under the pointer, never an enemy or a wall (the build cursor, the Cell Editor, dev tools: they
        /// place on the lattice). Top-down and first person: MouseArena.
        V2 MouseFloor()
        {
            if (viewNow == ViewMode.ThreeD && PvScreenToFloor(MouseScreen, 0f, out V2 at))
                return at;
            return MouseArena();
        }

        /// The pointer on a wall's face or lid (a solid one, behind you: the walls in front of you are see-through): the
        /// point of the wall it's on, at the floor. Without it, the floor behind the wall's face (up to PvWallH x tan(tilt):
        /// 86 units at 50°), so a click on a wall missed it (Mending Web's anchors snap within 44).
        bool TdPointerOnWall(V2 px, out V2 at)
        {
            at = default(V2);
            if (!pvCamReady || pvBoxes.Count == 0)
                return false;
            float a = (px.X - pvCx) / pvFocal, b = (px.Y - pvCy) / pvFocal;
            Vector3 d = pvRight * a + pvUp * b + pvFwd;
            if (d.z > -1e-4f)
                return false;
            float tFloor = -pvCam.z / d.z, best = tFloor;
            var me = game.Me;
            float myDepth = me != null ? (me.Disp.X - pvCam.x) * pvFwd.x + (me.Disp.Y - pvCam.y) * pvFwd.y : float.MinValue;
            foreach (var r in pvBoxes)
            {
                // The ray through the box (x0..x1, y0..y1, 0..PvWallH): slabs.
                float t0 = 0f, t1 = best;
                if (!TdSlab(pvCam.x, d.x, r.X0, r.X1, ref t0, ref t1) || !TdSlab(pvCam.y, d.y, r.Y0, r.Y1, ref t0, ref t1)
                    || !TdSlab(pvCam.z, d.z, 0f, PvWallH, ref t0, ref t1))
                    continue;
                float hx = pvCam.x + d.x * t0, hy = pvCam.y + d.y * t0;
                if ((hx - pvCam.x) * pvFwd.x + (hy - pvCam.y) * pvFwd.y < myDepth)
                    continue;  // (in front of you: see-through)
                best = t0;
            }
            if (best >= tFloor)
                return false;
            at = new V2(pvCam.x + d.x * best, pvCam.y + d.y * best);
            return true;
        }

        /// One slab of a ray-box test: narrow t0..t1 to where o + d t is within lo..hi (false: it never is).
        static bool TdSlab(float o, float d, float lo, float hi, ref float t0, ref float t1)
        {
            if (Mathf.Abs(d) < 1e-6f)
                return o >= lo && o <= hi;
            float ta = (lo - o) / d, tb = (hi - o) / d;
            if (ta > tb)
            {
                float s = ta;
                ta = tb;
                tb = s;
            }
            t0 = Mathf.Max(t0, ta);
            t1 = Mathf.Min(t1, tb);
            return t0 <= t1;
        }
    }
}
