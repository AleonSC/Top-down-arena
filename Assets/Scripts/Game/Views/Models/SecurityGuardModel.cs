using UnityEngine;

namespace Arena
{
    /// The Security Guard in the 3D view: navy, a silver badge, dark glasses, SECURITY across his back and a silver pistol in both hands, modelled,
    /// rigged and animated in Blender (Tools/Blender/SecurityGuard.blend; FigureMesh.cs draws it). Here: which clip it is in and its colours. His
    /// pistol is low while he walks round you, comes up level as he locks on, kicks with each shot and is lowered again; the reload drops the empty
    /// magazine, draws a full one from his belt, drives it home and racks the slide, over the reload's own time.
    public partial class ArenaApp
    {
        static readonly Vector3 SecMuzzle = new Vector3(12.77f, 46.37f, -4.59f), SecSight = new Vector3(14.42f, 42.32f, -0.91f);  // his pistol's, at rest (security_guard.py prints them)
        const float SecStride = 47.8f, SecFireTime = 0.62f;  // the ground a cycle of his walk covers (officers.py walked: 2 * half / stance); how long the kick and lowering it take

        void MsSecurity(Enemy e, Rgba col, float t)
        {
            var m = PrisonBlender ? FigureMesh.Get("SecurityGuard") : null;
            if (m == null)
            {
                MsSecuritySolid(e, col, t);
                return;
            }
            bool reloading = e.Phase == 0, fired = !reloading && !e.Winding && e.Phase < Game.SecurityMag && e.SeenT < SecFireTime;
            float going = FigureStep(e, out var step), rk = reloading ? Mathf.Clamp01(e.SeenT / Game.SecurityReload) : 0f, rate = 18f;
            FigurePose(m, "Idle", t * 0.24f + e.Id * 0.37f);
            FigureGait(m, step, SecStride, going);
            if (reloading || fired || e.Winding)
            {
                string clip = reloading ? "Reload" : fired ? "Fire" : "Aim";
                float at = reloading ? rk : fired ? e.SeenT / SecFireTime : secWindSince.TryGetValue(e.Id, out float since) ? (t - since) / Game.SecurityWindUp : 1f;
                FigurePose(m, clip, at, 1f - going);  // (on his feet his whole body is in it; walking, his legs walk on)
                FigurePose(m, clip, at, 1f, "spine");
                rate = fired ? 80f : 40f;
            }
            FigureEase(step, t, rate);

            Rgba silver = new Rgba(0.85f, 0.88f, 0.93f), ink = MsBoot;
            FigurePaint(m);
            msGloss = 0.12f;
            FigureCol(m, "Shirt", MsNavy);
            FigureCol(m, "Trim", MsNavy.Mix(Rgba.White, 0.14f), 1.4f);
            FigureCol(m, "Strap", MsNavy.Mix(ink, 0.55f), 1.8f);
            FigureCol(m, "Slacks", MsSlacks);
            FigureCol(m, "Stripe", MsSlacks.Mix(silver, 0.45f), 1.2f);
            FigureCol(m, "Sash", new Rgba(0.93f, 0.94f, 0.95f), 1.4f);
            FigureCol(m, "Print", new Rgba(0.1f, 0.12f, 0.24f), 2f);
            FigureCol(m, "Tie", ink, 2.2f);
            FigureCol(m, "Cap", new Rgba(0.13f, 0.17f, 0.3f), 0.6f);
            OfficerPaint(m, silver, SecurityHair);
            FigureCol(m, "Holster", ink, 1.2f);
            msGloss = 1f;
            FigureCol(m, "Glass", new Rgba(0.06f, 0.07f, 0.1f), 1.4f);
            FigureCol(m, "Wire", MsSteel, 2f);
            FigureCol(m, "Slide", silver.Mix(MsGun, 0.3f), 0.6f);
            msGloss = 0.6f;
            FigureCol(m, "Gun", MsGun.Mix(ink, 0.4f), 0.4f);
            FigureCol(m, "Sight", Hex(0xffb02e), 1f, false);
            if (!reloading || rk < SecMagGone || rk > SecMagDrawn)  // (the empty one is gone by the time a full one's drawn)
            {
                FigureCol(m, "Mag", silver.Mix(MsGun, 0.35f), 0.8f);
                if (!reloading || rk > SecMagDrawn)
                    FigureCol(m, "Brass", KeyBrass, 1f);
            }
            FigureDraw(m);

            float kick = fired ? Mathf.Clamp01(1f - e.SeenT * 11f) : 0f;
            if (e.Winding)
            {
                Vector3 at = FigureSpot(m, "slide", SecSight);
                MsGlow(at.x, at.y, at.z, 1.1f, 1.1f, 1.1f, Hex(0xffb02e));
            }
            if (kick > 0f)  // the flash off the muzzle
            {
                Vector3 at = FigureSpot(m, "fistL", SecMuzzle), on = at + V3(6f + 18f * kick, 0f, 1.5f);
                MsSpike(at, on, 4.4f * kick, Hex(0xfff4c8), 6);
                MsGlow(at.x + 2f, at.y, at.z, 8f * kick, 8f * kick, 8f * kick, Hex(0xffc866).WithAlpha(0.5f));
            }
        }

        const float SecMagGone = 0.44f, SecMagDrawn = 0.46f;  // when, in the reload, the empty magazine is out of sight and the full one is out of its pouch (security_guard.py reload)
        static readonly Rgba SecurityHair = new Rgba(0.14f, 0.1f, 0.1f);

        /// What the three officers' uniforms have alike (Tools/Blender/officers.py).
        void OfficerPaint(FigureMesh m, Rgba badge, Rgba hair)
        {
            Rgba ink = MsBoot;
            FigureCol(m, "Skin", OfficerSkin);
            FigureCol(m, "Hair", hair, 0.8f);
            FigureCol(m, "Eye", new Rgba(0.96f, 0.94f, 0.9f), 0.8f, false);
            FigureCol(m, "Pupil", ink, 1.6f, false);
            FigureCol(m, "Pouch", MsLeather, 1.6f);
            FigureCol(m, "Radio", MsGun, 1.8f);
            FigureCol(m, "Lamp", new Rgba(1f, 0.25f, 0.2f), 2.6f, false);
            FigureCol(m, "Sole", ink.Mix(MsSteel, 0.12f));
            msGloss = 0.35f;
            FigureCol(m, "Glove", OfficerGlove);
            FigureCol(m, "Cuff", OfficerGlove.Mix(Rgba.White, 0.12f), 0.6f);
            msGloss = 0.6f;
            FigureCol(m, "Band", ink, 0.8f);
            FigureCol(m, "Peak", ink, 1.4f);
            FigureCol(m, "Belt", ink, 0.8f);
            FigureCol(m, "Boot", ink, 0.4f);
            FigureCol(m, "Badge", badge, 2.4f);
            msGloss = 0.12f;
        }

        /// Walking one way and facing another: the clip (Walk), its hips and legs turned toward where it's going while the rest faces you; going
        /// back it steps backward. `stride`: the ground a cycle covers.
        void FigureGait(FigureMesh m, MsStep step, float stride, float going, string clip = "Walk")
        {
            if (going <= 0f)
                return;
            float ahead = step.Dir.X * mDir.X + step.Dir.Y * mDir.Y, side = step.Dir.X * mSide.X + step.Dir.Y * mSide.Y;
            bool back = ahead < -0.3f;
            FigurePose(m, clip, (back ? -step.Way : step.Way) / stride, going);
            float turn = Mathf.Clamp(back ? Mathf.Atan2(-side, -ahead) : Mathf.Atan2(side, ahead), -1.15f, 1.15f) * going * 0.5f, s = Mathf.Sin(turn), c = Mathf.Cos(turn);
            bool[] low = m.From("pelvis"), high = m.From("spine");
            for (int b = 0; b < m.Bones; b++)
                if (low[b] && !high[b])
                {
                    int o = b * 4;
                    float x = fgRot[o], y = fgRot[o + 1], z = fgRot[o + 2], w = fgRot[o + 3];
                    fgRot[o] = c * x - s * y; fgRot[o + 1] = c * y + s * x; fgRot[o + 2] = c * z + s * w; fgRot[o + 3] = c * w - s * z;  // (turned about the upright)
                }
        }
    }
}
