using System;
using UnityEngine;

namespace Arena
{
    /// First-person view (Docs/Views.md; ViewMode.FirstPerson, F8): the camera in your body, FpvEye arena units up, turned by
    /// the mouse (fpvYaw, fpvPitch, at Settings > Gameplay > First-person mouse: SetFpvSens; the cursor is locked while nothing
    /// wants the pointer). W walks where you look (FpvMove) and you aim at the crosshair: MouseArena is the floor point under
    /// it (FpvAimPoint), or far ahead when you look up. The drawing goes through the projection (Projection/Projection.cs);
    /// on top: your weapon (FirstPersonWeapon.cs) and what's behind you (FirstPersonThreats.cs). The aim line and the
    /// weapon pips round you are left out; the crosshair stays in the middle of the screen.
    public partial class ArenaApp
    {
        const float FpvEye = 26f, FpvFovDefault = 74f, FpvFovMin = 60f, FpvFovMax = 100f;
        const float FpvMinAim = 70f, FpvMaxAim = 900f, FpvSens = 0.035f;

        bool fpvLoaded;
        float fpvSensV = 0.5f;   // Settings > Gameplay > First-person mouse, 0.05..1 (PlayerPrefs "fp_sens"): 0.5 is the default speed, each end 4x slower / faster
        float fpvYaw, fpvPitch = -0.12f;
        float fpvEyeNow = FpvEye;  // the eye's height this frame: FpvEye, sinking to FpvDownEye while you're downed
        const float FpvDownEye = 9f;
        float fpvFovV = FpvFovDefault;  // Settings > Gameplay > First-person FOV, degrees up and down the screen (PlayerPrefs "fp_fov")
        bool fpvInvertV;                // Settings > Gameplay > Invert mouse Y (PlayerPrefs "fp_invert")

        /// The First-person FOV setting (degrees, FpvFovMin..FpvFovMax), loaded the first time it's asked for.
        float FpvFovSetting
        {
            get
            {
                FpvLoad();
                return fpvFovV;
            }
        }

        void SetFpvFov(float deg)
        {
            FpvLoad();
            fpvFovV = Mathf.Clamp(Mathf.Round(deg), FpvFovMin, FpvFovMax);
            PlayerPrefs.SetFloat("fp_fov", fpvFovV);
            SavePrefsSoon();  // (a slider)
        }

        /// Invert mouse Y in first person (mouse forward looks down).
        bool FpvInvertSetting
        {
            get
            {
                FpvLoad();
                return fpvInvertV;
            }
        }

        void SetFpvInvert(bool on)
        {
            FpvLoad();
            fpvInvertV = on;
            PlayerPrefs.SetInt("fp_invert", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// The FOV as a settings bar's 0..1 and back, and its text.
        static float FpvFovToBar(float deg) => (deg - FpvFovMin) / (FpvFovMax - FpvFovMin);
        static float FpvFovFromBar(float v) => Mathf.Round(FpvFovMin + Mathf.Clamp01(v) * (FpvFovMax - FpvFovMin));
        static string FpvFovText(float v) => FpvFovFromBar(v).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "°";

        /// A wheel steered by the mouse is open (ping, gadget, emote bar, Arc Knuckles): the look waits and the pointer is
        /// free, so the mouse steers the wheel from the middle of the screen.
        bool FpvWheelOpen => pingWheelOpen || gadgetWheelOpen || emoteBarOpen || knWheelOpen;

        /// This frame: first person on (in a run, with you on the field).
        bool fpvOn => viewNow == ViewMode.FirstPerson;

        /// The First-person mouse setting (0.05..1), loaded the first time it's asked for.
        float FpvSensSetting
        {
            get
            {
                FpvLoad();
                return fpvSensV;
            }
        }

        void SetFpvSens(float v)
        {
            FpvLoad();
            fpvSensV = Mathf.Clamp(v, 0.05f, 1f);
            PlayerPrefs.SetFloat("fp_sens", fpvSensV);
            SavePrefsSoon();  // (a slider: Menus.cs)
        }

        /// The drawer's compact First-person mouse bar (MenuDrawer.cs): − and + keys, twenty cells, the speed as a multiplier.
        /// The setting (0.05 to 1) as the turn speed it gives, e.g. "0.29x" or "1.0x".
        static string FpvSensText(float v)
        {
            float mult = Mathf.Pow(4f, v * 2f - 1f);
            return mult.ToString(mult < 0.995f ? "0.00" : "0.0", System.Globalization.CultureInfo.InvariantCulture) + "x";
        }

        float FpvSensSlider(Rect r, float v)
        {
            float cy = r.center.y;
            var minus = new Rect(r.x, cy - 13f, 26f, 26f);
            var plus = new Rect(r.xMax - 26f, cy - 13f, 26f, 26f);
            var val = new Rect(plus.x - 50f, r.y, 46f, r.height);
            var cells = new Rect(minus.xMax + 8f, cy - 9f, val.x - 6f - (minus.xMax + 8f), 18f);
            if (DkKey(minus, "-", false, FxCalm, size: 18, accent: null))
                v = Mathf.Round(v * 20f - 1f) / 20f;
            if (DkKey(plus, "+", false, FxCalm, size: 18, accent: null))
                v = Mathf.Round(v * 20f + 1f) / 20f;
            var e = Event.current;
            var hit = new Rect(cells.x - 2f, cells.y - 8f, cells.width + 4f, cells.height + 16f);
            Ui.NoteHover(hit);
            if (GUI.enabled && e.button == 0 && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && hit.Contains(e.mousePosition))
            {
                v = Mathf.Round(Mathf.Clamp01((e.mousePosition.x - cells.x) / cells.width) * 20f) / 20f;
                e.Use();
            }
            v = Mathf.Clamp(v, 0.05f, 1f);
            int lit = Mathf.RoundToInt(v * 20f);
            float cw = cells.width / 20f;
            for (int i = 0; i < 20; i++)
                Ui.Fill(new Rect(cells.x + i * cw, cells.y, cw - 2f, cells.height), i < lit ? CrtStyle.Ink : CrtStyle.Ink.WithAlpha(0.14f));
            Ui.Label(val, FpvSensText(v), 16, CrtStyle.Ink, TextAnchor.MiddleRight, true);
            return v;
        }

        void FpvLoad()
        {
            if (fpvLoaded)
                return;
            fpvLoaded = true;
            fpvSensV = Mathf.Clamp(PlayerPrefs.GetFloat("fp_sens", 0.5f), 0.05f, 1f);
            fpvFovV = Mathf.Clamp(PlayerPrefs.GetFloat("fp_fov", FpvFovDefault), FpvFovMin, FpvFovMax);
            fpvInvertV = PlayerPrefs.GetInt("fp_invert", 0) == 1;
        }

        /// Every frame (ViewMode.cs UpdateViews): the mouse look and the cursor lock; `entered`: first person just came on.
        void UpdateFirstPerson(bool entered)
        {
            FpvLoad();
            var me = game.Me;
            if (entered && me != null)
            {
                fpvYaw = me.Aim;  // start looking where you were aiming
                fpvPitch = -0.12f;
            }
            bool look = fpvOn && !cursorWantPointer && !game.Paused && !chatOpen && !FpvWheelOpen;
            Cursor.lockState = look ? CursorLockMode.Locked : CursorLockMode.None;
            if (!look)
                return;
            float mx = 0f, my = 0f, k = FpvSens * Mathf.Pow(4f, fpvSensV * 2f - 1f);  // (the setting: 4x slower to 4x faster)
            try
            {
                mx = Input.GetAxisRaw("Mouse X");
                my = Input.GetAxisRaw("Mouse Y");
            }
            catch (ArgumentException) { }  // (no mouse axes in the Input Manager: no turning)
            fpvYaw = MathX.Fmod(fpvYaw + mx * k + MathX.Pi, MathX.Tau) - MathX.Pi;
            fpvPitch = Mathf.Clamp(fpvPitch + (fpvInvertV ? -my : my) * k, -1.25f, 0.6f);
        }

        /// The move keys (screen directions, W up) as an arena direction: turned with the camera, or with your look.
        V2 FpvMove(V2 keys)
        {
            if (!fpvOn)
                return UnrotateView(keys);
            V2 fwd = V2.FromAngle(fpvYaw), right = V2.FromAngle(fpvYaw + MathX.Pi / 2f);
            return fwd * -keys.Y + right * keys.X;
        }

        /// Where the crosshair points: the floor under it, held between FpvMinAim and FpvMaxAim ahead of you.
        V2 FpvAimPoint()
        {
            var me = game.Me;
            if (me == null)
                return new V2(AW / 2f, AH / 2f);
            float sp = Mathf.Sin(fpvPitch), cp = Mathf.Cos(fpvPitch);
            float dist = sp < -0.01f ? fpvEyeNow / -sp * cp : FpvMaxAim;
            return me.Pos + V2.FromAngle(fpvYaw) * Mathf.Clamp(dist, FpvMinAim, FpvMaxAim);
        }

        /// The arena point the flat drawing puts in the middle of the screen (where the crosshair is drawn).
        V2 FpvScreenMid() => ScreenToArena(new V2(UnityEngine.Screen.width / 2f, UnityEngine.Screen.height / 2f));

        /// The camera for this frame (ViewBeginWorld): in your body, turned by your look.
        void FpvBeginWorld()
        {
            var me = game.Me;
            if (me == null)
                return;
            float cy = Mathf.Cos(fpvYaw), sy = Mathf.Sin(fpvYaw), cp = Mathf.Cos(fpvPitch), sp = Mathf.Sin(fpvPitch);
            fpvEyeNow = Mathf.MoveTowards(fpvEyeNow, me.Downed ? FpvDownEye : FpvEye, Mathf.Min(0.1f, Time.deltaTime) * 60f);
            PvBegin(new Vector3(me.Disp.X, me.Disp.Y, fpvEyeNow), new Vector3(cy * cp, sy * cp, sp),
                new Vector3(-sy, cy, 0f),  // (arena y runs down: a quarter turn clockwise is your right)
                new Vector3(-cy * sp, -sy * sp, cp), fpvFovV, true, 600f, 1600f);
        }

        /// Before the projected frame is drawn (ViewEndWorld): a small ring on the floor where you aim (FpvAimPoint), so a
        /// ground-targeted ability or a leap shows where it lands; brighter when the crosshair is off the floor (looking up, or
        /// at your feet) and the aim is held at the nearest or furthest point.
        void FpvAimMarker()
        {
            var me = game.Me;
            if (me == null || me.Downed)
                return;
            V2 at = FpvAimPoint();
            float sp = Mathf.Sin(fpvPitch), floor = sp < -0.01f ? fpvEyeNow / -sp * Mathf.Cos(fpvPitch) : float.MaxValue;
            bool held = floor < FpvMinAim || floor > FpvMaxAim;
            pvMode = 0;
            PvGroupAt(float.MaxValue);
            var ink = CrtStyle.Ink;
            Arc(at, 9f, 1.6f, new Rgba(ink.r, ink.g, ink.b, held ? 0.75f : 0.35f), 20);
            Circle(at, 1.8f, new Rgba(ink.r, ink.g, ink.b, held ? 0.9f : 0.5f), 8);
        }

        /// After the arena (ViewEndWorld): your weapon in front of you, then what's behind you.
        void FpvEndWorld()
        {
            FpvDrawWeapon();  // (FirstPersonWeapon.cs)
            FpvDrawThreats();  // what's coming from behind and beside you, and where hits came from (FirstPersonThreats.cs)
        }
    }
}
