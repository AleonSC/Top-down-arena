using UnityEngine;

namespace Arena
{
    /// The auto camera on your screen (Core/AutoCamera.cs works out the framing): it drives the zoom in the wheel's place and moves the
    /// follow off you toward a boss, in the 3D view and Top-down. UpdateCameraZoom (CameraZoom.cs) runs it each frame.
    ///   counts   every living enemy you could see: not one in room fog, asleep or standing in for a room turret; with the rooms up, one
    ///            with a wall between only within AutoNear of you. The Duelist's decoys count as him, so the view doesn't tell you which he is.
    ///   leaves   the wheel (your zoom for AutoCamera.HandHold seconds, and while it's calm), the turn, and the views of their own (a pocket
    ///            arena, a Holding Cell, a tour, the run's ending).
    /// Setting: Settings → Gameplay → Auto camera (PlayerPrefs "cam_auto", off by default). Off is exactly as without it.
    public partial class ArenaApp
    {
        const float AutoNear = 380f, AutoFar = 1300f;  // seen through walls this near; not looked at past this (a boss is, at any distance)

        readonly AutoCamera autoCam = new AutoCamera();
        bool camAutoV, camAutoLoaded;

        bool CamAutoOn
        {
            get
            {
                if (!camAutoLoaded)
                {
                    camAutoLoaded = true;
                    camAutoV = PlayerPrefs.GetInt("cam_auto", 0) == 1;
                }
                return camAutoV;
            }
        }

        void SetCamAuto(bool on)
        {
            camAutoLoaded = true;
            camAutoV = on;
            if (on)
                autoCam.Reset(camZoomBase);  // (off: the view glides back to you, AutoCamera.Home)
            PlayerPrefs.SetInt("cam_auto", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// One frame of it: `subject` is what the camera follows (you, or your spirit).
        void StepAutoCam(V2 subject, float dt)
        {
            bool tilted = viewNow == ViewMode.ThreeD;
            bool arena = !game.RoomsOn && game.BossArenaOn && game.ArenaBeyondHub;
            V2 lo = arena ? game.ArenaMin : V2.Zero, hi = arena ? game.ArenaMax : new V2(AW, AH);  // (the boxes UpdateCameraZoom holds the view in)
            V2 leaning = tilted ? lean + new V2(tdLean.X, -tdLean.Y) * camZoom : lean;
            autoCam.Begin(subject, camAng, tilted ? Mathf.Cos(TdTiltSetting * Mathf.Deg2Rad) : 1f, !game.RoomsOn, lo, hi, leaning);
            foreach (var e in game.Enemies.Values)
            {
                if (e.Hp <= 0f || e.Dormant || Game.IsHidden(e))
                    continue;
                bool boss = e.Def.IsBoss || e.Type == EnemyType.Decoy;
                if (!boss && e.Disp.FartherThan(subject, AutoFar) || game.FogHidesEnemy(e))
                    continue;
                if (!boss && game.RoomsOn && e.Disp.FartherThan(subject, AutoNear) && !game.TurretSees(subject, e.Disp))
                    continue;
                autoCam.Add(e.Disp, e.Radius, boss);
            }
            autoCam.Step(dt);
        }
    }
}
