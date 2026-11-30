using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Security Camera's look (Core/SecurityCamera.cs; Docs/Mockups/security-camera.html, design A, the Dome): a
    /// triangular plate in the corner, a black dome on it, a glowing lens pointing along the light, and a soft cone of
    /// light: gold while it sweeps, warming to red as it locks on (a gold ring round it fills), red with a pulse while the
    /// alarm sounds, dim while it rests. Shot down: a smoking wreck (FxKind.CameraWreck).
    public partial class ArenaApp
    {
        static readonly Rgba CamGold = new Rgba(1f, 0.76f, 0.32f), CamRed = new Rgba(1f, 0.28f, 0.26f), CamDome = new Rgba(0.07f, 0.08f, 0.1f),
            CamPlate = new Rgba(0.3f, 0.32f, 0.36f);

        readonly Dictionary<int, float> camLockSeen = new Dictionary<int, float>();  // this screen's clock when each camera locked on (the ring fills from it)

        /// How far the lock has come, 0-1 (the host's T2; a guest times it from when it saw the lock begin).
        float CamLock(Enemy e, float t)
        {
            if (e.Phase != Game.CamLock)
            {
                camLockSeen.Remove(e.Id);
                return e.Phase == Game.CamAlarm ? 1f : 0f;
            }
            if (session != null && session.IsHost)
                return Mathf.Clamp01(e.T2);
            if (!camLockSeen.TryGetValue(e.Id, out float at))
                camLockSeen[e.Id] = at = t;
            return Mathf.Clamp01((t - at) / Game.CamLockTime);
        }

        /// Under everything: the light's cone across the floor.
        void DrawCameraCone(Enemy e, V2 pos, float t)
        {
            if (e.Phase == Game.CamRest)
                return;
            float lockF = CamLock(e, t);
            var col = e.Phase == Game.CamAlarm ? CamRed : CamMix(CamGold, CamRed, lockF);
            float a = e.Phase == Game.CamAlarm ? 0.2f + 0.08f * Mathf.Sin(t * 18f) : 0.1f + 0.08f * lockF;
            const int steps = 14;
            float r = Game.CamReach, h = Game.CamHalf;
            V2 prev = pos + V2.FromAngle(e.Facing - h) * r;
            SetColor(col.WithAlpha(a));
            for (int i = 1; i <= steps; i++)
            {
                V2 next = pos + V2.FromAngle(e.Facing - h + 2f * h * i / steps) * r;
                Tri(pos, prev, next);
                prev = next;
            }
            Arc(pos, r, 1.5f, col.WithAlpha(a * 2.4f), 24, e.Facing - h, 2f * h);  // the light's soft edge
            Line(pos, pos + V2.FromAngle(e.Facing - h) * r, 1f, col.WithAlpha(a * 1.6f));
            Line(pos, pos + V2.FromAngle(e.Facing + h) * r, 1f, col.WithAlpha(a * 1.6f));
        }

        /// The camera itself: the corner plate, the dome, the lens, the lock ring and the alarm's pulse.
        void DrawSecurityCamera(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            V2 back = V2.FromAngle(e.Ang + Mathf.PI);  // into the corner
            V2 side = new V2(-back.Y, back.X);
            V2 tip = pos + back * (r * 1.9f);
            SetColor(CamPlate);
            Tri(tip, tip - back * (r * 2.3f) + side * (r * 1.5f), tip - back * (r * 2.3f) - side * (r * 1.5f));  // the plate, its point in the corner
            Circle(pos, r, CamDome, 20);
            Arc(pos, r, 1.5f, new Rgba(0.5f, 0.52f, 0.56f, 0.9f), 20);
            float lockF = CamLock(e, t);
            bool alarm = e.Phase == Game.CamAlarm, rest = e.Phase == Game.CamRest;
            var lens = alarm ? CamRed : rest ? new Rgba(0.4f, 0.32f, 0.2f) : CamMix(CamGold, CamRed, lockF);
            V2 lp = pos + V2.FromAngle(e.Facing) * (r * 0.55f);
            Circle(lp, r * 0.42f, lens.WithAlpha(0.35f), 14);
            Circle(lp, r * 0.24f, lens, 12);
            if (lockF > 0f && !alarm)
                Arc(pos, r + 6f, 2.5f, CamGold, 28, e.Facing - Mathf.PI * lockF, MathX.Tau * lockF);  // the lock filling
            if (alarm)
            {
                float u = (t * 2.2f) % 1f;
                Arc(pos, r + 6f + u * 26f, 2f, CamRed.WithAlpha(1f - u), 28);  // the alarm's pulse
            }
        }

        /// A shot-down camera: a cracked dark dome on its plate, smoke curling up.
        void DrawCameraWreck(Effect fx, float t)
        {
            V2 pos = fx.Pos;
            float r = fx.Radius * 0.8f;
            Circle(pos, r, new Rgba(0.12f, 0.12f, 0.13f), 16);
            Line(pos - new V2(r * 0.7f, r * 0.2f), pos + new V2(r * 0.5f, r * 0.4f), 1.5f, new Rgba(0.45f, 0.42f, 0.38f));
            for (int k = 0; k < 3; k++)
            {
                float u = (t * 0.45f + k / 3f) % 1f;
                Circle(pos + new V2(Mathf.Sin(t * 1.3f + k * 2f) * 6f * u, -u * 34f), 4f + u * 8f, new Rgba(0.55f, 0.55f, 0.58f, 0.22f * (1f - u)), 12);
            }
        }

        static Rgba CamMix(Rgba a, Rgba b, float u) => new Rgba(a.R + (b.R - a.R) * u, a.G + (b.G - a.G) * u, a.B + (b.B - a.B) * u, a.A + (b.A - a.A) * u);
    }
}
