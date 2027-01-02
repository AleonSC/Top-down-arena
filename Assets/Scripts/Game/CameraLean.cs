using UnityEngine;

namespace Arena
{
    /// Camera lean: the picture eases a few percent toward where you aim and move, so the far side of the screen shows a
    /// little more. The arena itself is unchanged (still 1600x900, players still wrap); only the drawing slides.
    ///   target   65% the crosshair's direction (scaled by how far out it is) + 55% your movement, per axis up to
    ///            LeanMaxX x LeanMaxY arena units (5% of the arena) x LeanStrength (50%), eased at dt * 4.
    ///   position the lean ignores where you are, so wrapping round an edge never makes the camera jump.
    ///   screen   world drawing is shifted in Px (WorldRenderer.cs); labels placed from a world position go through ToUi, and
    ///            MouseArena adds the lean back, so aiming stays exact. The strip the shift uncovers is dimmed like the backdrop.
    /// Setting: Settings → Gameplay → Camera lean (PlayerPrefs "cam_lean", on by default). Off draws exactly as before.
    public partial class ArenaApp
    {
        const float LeanStrength = 0.5f, LeanMaxX = 80f, LeanMaxY = 45f, LeanReach = 450f, LeanEase = 4f;

        bool camLean = true;
        V2 lean;                 // how far the picture is shifted, in arena units (the world is drawn at position - lean)
        V2 leanLast;             // your drawn position last frame, for your speed
        bool leanHasLast;
        float leanAnimT = -1f;   // game.AnimT at leanLast (speeds over game steps: MoveFeel.cs's GameStepDt)
        V2 leanVel;              // your speed, held between game steps
        float leanPxX, leanPxY;  // lean in screen pixels while the world is drawn (set in DrawWorld, cleared in EndJuiceFrame)

        void LoadCamLean() => camLean = PlayerPrefs.GetInt("cam_lean", 1) == 1;

        void SetCamLean(bool on)
        {
            camLean = on;
            PlayerPrefs.SetInt("cam_lean", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// An arena position as a point on the HUD canvas, with the lean applied (name tags, damage numbers, labels).
        V2 ToUi(V2 p) => pvView && pvCamReady ? PvToUi(p) : ((CamZoomed ? ZoomPoint(p) : p) - lean) * WorldToUi;  // (and the scroll-wheel zoom, CameraZoom.cs)

        /// Once a frame from Update: ease the lean toward where you're looking and heading.
        void UpdateCameraLean(float dt)
        {
            UpdateCameraZoom(dt);  // the scroll-wheel zoom (CameraZoom.cs)
            var me = game.Me;
            bool live = camLean && session.Screen == AppScreen.Game && game.Running && me != null && !me.Downed && !EndingOn;
            if (!(session.Screen == AppScreen.Game && game.Running) || me == null)
            {
                lean = V2.Zero;
                leanHasLast = false;
                leanAnimT = -1f;
                leanVel = V2.Zero;
                return;
            }
            if (game.Paused)
                return;  // (the picture holds still behind a pause menu)
            V2 target = V2.Zero;
            if (live)
            {
                float stepDt = GameStepDt(game.AnimT, ref leanAnimT);
                if (!leanHasLast || stepDt < 0f)
                    leanVel = V2.Zero;
                else if (stepDt > 0f)  // (no game step this frame: the last speed holds)
                {
                    V2 d = me.Disp - leanLast;
                    leanVel = d.Length < 120f ? d * (1f / stepDt) : V2.Zero;  // (a wrap round the edge or a teleport is a jump, not speed)
                }
                V2 vel = leanVel;
                V2 toAim = MouseFloor() - me.Disp;  // (the floor under the pointer: no jump as an enemy passes under it)
                float reach = Mathf.Clamp01(toAim.Length / LeanReach);
                V2 aim = toAim.Length > 1f ? toAim.Normalized() : V2.Zero;
                float speed = Mathf.Clamp01(vel.Length / 300f);
                V2 move = vel.Length > 1f ? vel.Normalized() : V2.Zero;
                V2 want = LeanAim(aim * (reach * 0.65f)) + LeanTurn(move * (speed * 0.55f));  // (along the screen: turned with the camera, CameraRotate.cs)
                target = new V2(Mathf.Clamp(want.X * LeanMaxX * LeanStrength, -LeanMaxX, LeanMaxX), Mathf.Clamp(want.Y * LeanMaxY * LeanStrength, -LeanMaxY, LeanMaxY));
            }
            leanLast = me.Disp;
            leanHasLast = true;
            float k = Mathf.Min(1f, dt * LeanEase);
            lean += (target - lean) * k;
            if (!live && lean.LengthSq < 0.0004f)
                lean = V2.Zero;
        }

        /// DrawWorld: the shift in screen pixels, for Px. Called once the drawing scale is the world's.
        void BeginLeanFrame()
        {
            leanPxX = lean.X * drawScale;
            leanPxY = lean.Y * drawScale;
            camZoomOn = CamZoomed;  // CameraZoom.cs
        }

        void EndLeanFrame()
        {
            leanPxX = leanPxY = 0f;
            camZoomOn = false;
        }

        /// The dim layer over the menu background behind the arena: the arena itself, or (while leaning) the strip it uncovers too.
        void FillArenaBackdrop(Rgba c)
        {
            // A shake or a charge camera's zoom out (ChargeCameraFx.cs) moves the arena's edges in from the screen's: the
            // backdrop reaches past them by that much, so the screen's edge never shows the background undimmed.
            float more = (punchK < 0f ? -punchK * Mathf.Max(AW, AH) : 0f) + (shakeX != 0f || shakeY != 0f ? Mathf.Max(24f, (Mathf.Abs(shakeX) + Mathf.Abs(shakeY)) / drawScale + 4f) : 0f);
            if (game.RoomsOn || game.BossArenaOn)  // the Rooms world (Rooms.cs) or a boss's arena: dimmed inside its box, solid past its walls for a whole
            {                  // screen round it, so a camera at its edge never shows the background outside the world
                V2 lo = game.RoomsOn ? game.CurrentWorld.Min : game.ArenaMin, hi = game.RoomsOn ? game.CurrentWorld.Max : game.ArenaMax;
                float view = Mathf.Max(AW, AH);  // (the zoom is never under 1: a view, turned any way, is under this from its centre to a corner)
                float mx = view + LeanMaxX + 2f + more, my = view + LeanMaxY + 2f + more;
                float w = hi.X - lo.X, h = hi.Y - lo.Y;
                FillRect(lo.X, lo.Y, w, h, c);
                var outside = new Rgba(c.R, c.G, c.B, 1f);
                FillRect(lo.X - mx, lo.Y - my, w + 2f * mx, my, outside);  // above
                FillRect(lo.X - mx, hi.Y, w + 2f * mx, my, outside);       // below
                FillRect(lo.X - mx, lo.Y, mx, h, outside);                 // left
                FillRect(hi.X, lo.Y, mx, h, outside);                      // right
                return;
            }
            if (lean.LengthSq < 0.0001f && more <= 0f)
                FillRect(0, 0, AW, AH, c);
            else
                FillRect(-LeanMaxX - 2f - more, -LeanMaxY - 2f - more, AW + 2f * (LeanMaxX + 2f + more), AH + 2f * (LeanMaxY + 2f + more), c);
        }
    }
}
