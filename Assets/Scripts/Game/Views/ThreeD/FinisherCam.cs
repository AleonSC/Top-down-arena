using UnityEngine;

namespace Arena
{
    /// The finisher camera (the 3D view, on this screen only): the view pushes in on a finishing blow and swings a little round it.
    ///   last kill   the wave's last enemy (LastKill, JuiceMoments.cs): in, a short hold, out again, about 1.2 s
    ///   boss        its last boss falling (StartFall, BossShow.cs): in as time drags, held until it goes up (FallClimax), then out.
    ///               With other enemies still up it's as short as a last kill's, so the fight isn't seen askew for long
    /// You stay on the screen however far off the blow was. TdBeginWorld aims the camera with it (FinisherAim), so all that's drawn
    /// and aimed goes along; only the move keys keep to the view's own turn. Off with Screen shake off or Reduced effects.
    public partial class ArenaApp
    {
        const float FinIn = 0.22f, FinHold = 0.3f, FinOut = 0.7f, FinBossIn = 0.45f, FinBossMost = 5f, FinAfter = 0.35f, FinBossOut = 1f;
        const float FinZoom = 1.16f, FinBossZoom = 1.35f, FinTurn = 7f * Mathf.Deg2Rad, FinBossTurn = 14f * Mathf.Deg2Rad;
        const float FinShift = 0.4f, FinBossShift = 0.7f;   // how far it goes from what it looked at to the blow
        const float FinNear = 620f, FinBossNear = 1100f;    // no further from you than this
        const float FinKeepX = 0.72f, FinKeepY = 1.1f;      // you stay inside this much of the flat view's half (the tilt shows half as much floor again up and down)
        const float FinTall = 1.5f, FinBig = 45f;           // a boss's middle stands this many of its radii up the screen; past this radius the push is gentler

        float finT = -1f, finLeave;  // seconds into it (below 0: none), and when it goes out again
        bool finBoss, finLong;
        float finSide = 1f;          // which way it swings
        V2 finAt;
        float finR;                  // how big it was

        void StartFinisher(V2 at, bool boss, float radius = 0f)
        {
            var me = game.Me;
            if (!fxOn || fxReduced || fxShake == 0 || viewNow != ViewMode.ThreeD || me == null || me.Downed || endT > 0f || camCell
                || at.FartherThan(me.Disp, boss ? FinBossNear : FinNear) || finT >= 0f && finBoss && !boss)
                return;
            finLong = boss;
            if (boss)
                foreach (var e in game.Enemies.Values)
                    if (e.Hp > 0f && !e.Dormant && !Game.IsHidden(e) && !e.Disp.FartherThan(me.Disp, FinBossNear))
                        finLong = false;
            finBoss = boss;
            finAt = at;
            finR = radius;
            finSide = (at.X - me.Disp.X) * pvRight.x + (at.Y - me.Disp.Y) * pvRight.y < 0f ? -1f : 1f;
            finT = 0f;
            finLeave = finLong ? FinBossMost : FinIn + FinHold;
        }

        /// The boss has gone up: a last look, then back to you.
        void FinisherClimax()
        {
            if (finT >= 0f && finLong)
                finLeave = Mathf.Min(finLeave, finT + FinAfter);
        }

        /// Update, on real time: it carries on through the slow motion.
        void TickFinisher(float realDt)
        {
            if (finT < 0f || game.Paused)
                return;
            finT += realDt;
            if (endT > 0f || camCell)
                finLeave = Mathf.Min(finLeave, finT);  // (the run's ending has the camera, or a cut to a place of its own)
            if (camCell || finT > finLeave + (finLong ? FinBossOut : FinOut))
                finT = -1f;
        }

        /// TdBeginWorld: where the camera looks, which way (`f` up the screen, `r` across it) and how much closer; hw, hh: half of what it shows.
        float FinisherAim(ref V2 look, ref V2 f, ref V2 r, float hw, float hh)
        {
            var me = game.Me;
            if (finT < 0f || me == null)
                return 1f;
            float gone = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((finT - finLeave) / (finLong ? FinBossOut : FinOut)));
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(finT / (finLong ? FinBossIn : FinIn))) * gone;
            float zoom = 1f + ((finLong ? FinBossZoom : FinZoom) - 1f) * (finLong ? Mathf.Clamp01(FinBig / Mathf.Max(1f, finR)) : 1f) * k;
            look = look + (finAt + f * (finR * FinTall) - look) * ((finLong ? FinBossShift : FinShift) * k);
            V2 off = me.Disp - look;  // (you, on the screen: not past its edge)
            float x = off.X * r.X + off.Y * r.Y, y = off.X * f.X + off.Y * f.Y, mx = hw * FinKeepX / zoom, my = hh * FinKeepY / zoom;
            look = look + (r * (x - Mathf.Clamp(x, -mx, mx)) + f * (y - Mathf.Clamp(y, -my, my))) * k;
            // It swings on for as long as it holds.
            float turn = finSide * (finLong ? FinBossTurn : FinTurn) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(finT / (finLong ? 3f : FinIn + FinHold))) * gone;
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            f = new V2(f.X * c - f.Y * s, f.X * s + f.Y * c);
            r = new V2(r.X * c - r.Y * s, r.X * s + r.Y * c);
            return zoom;
        }
    }
}
