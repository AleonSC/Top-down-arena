using UnityEngine;

namespace Arena
{
    /// The Taser Guard in the 3D view: a slate shirt under a hi-vis vest, an electric-blue badge, both hands on a pale taser with a yellow band and
    /// two long prongs, modelled, rigged and animated in Blender (Tools/Blender/TaserGuard.blend; FigureMesh.cs draws it). Here: which clip it is in,
    /// its colours and the sparks. He brings it up and plants himself behind it as it charges, shaking harder and harder; it throws him back as it fires.
    public partial class ArenaApp
    {
        static readonly Vector3 TaserTipL = new Vector3(9.08f, 49.81f, -4.64f), TaserTipR = new Vector3(9.08f, 46.1f, -8.72f);  // the ends of the prongs, at rest (taser_guard.py prints them)
        const float TaserStride = 54.5f, TaserFireTime = 0.6f;  // the ground a cycle of his walk covers (taser_guard.py walk: 2 * half / stance); how long the kick and lowering it take

        void MsTaserGuard(Enemy e, Rgba col, float t)
        {
            var m = PrisonBlender ? FigureMesh.Get("TaserGuard") : null;
            if (m == null)
            {
                MsTaserGuardSolid(e, col, t);
                return;
            }
            float going = FigureStep(e, out var step), charge = CultWind(e, t), rate = 18f;
            int was = step.Phase, now = e.Winding ? 1 : was == 1 || was == 2 ? 2 : 0;  // (charging; let go: only its end says that it fired)
            if (now != was)
            {
                step.Phase = now;
                step.PhaseT = t;
            }
            float since = now == 2 ? t - step.PhaseT : 9f, beat = t * 0.29f + e.Id * 0.37f;
            FigurePose(m, "Idle", beat);
            FigureGait(m, step, TaserStride, going);
            if (e.Winding || since < TaserFireTime)
            {
                string clip = e.Winding ? "Charge" : "Fire";
                float at = e.Winding ? charge : since / TaserFireTime;
                FigurePose(m, clip, at, 1f - going);
                FigurePose(m, clip, at, 1f, "spine");
                rate = 60f;
            }
            FigureEase(step, t, rate);

            Rgba ink = MsBoot, volt = TaserCharge.Mix(Rgba.White, 0.3f * charge);
            FigurePaint(m);
            msGloss = 0.12f;
            FigureCol(m, "Shirt", TaserShirt);
            FigureCol(m, "Trim", TaserShirt.Mix(Rgba.White, 0.18f), 1.4f);
            FigureCol(m, "Strap", ink, 1.8f);
            FigureCol(m, "Slacks", MsSlacks);
            FigureCol(m, "Stripe", MsSlacks.Mix(MsHiVis, 0.7f), 1.2f);
            FigureCol(m, "Tie", ink, 2.2f);
            FigureCol(m, "Vest", MsHiVis, 0.8f);
            FigureCol(m, "Print", new Rgba(0.13f, 0.15f, 0.22f), 2.4f);
            FigureCol(m, "Cap", new Rgba(0.17f, 0.2f, 0.29f), 0.6f);
            OfficerPaint(m, TaserCharge.Mix(new Rgba(0.3f, 0.65f, 1f), 0.35f), new Rgba(0.42f, 0.26f, 0.15f));
            msGloss = 0.7f;
            FigureCol(m, "Tape", new Rgba(0.84f, 0.87f, 0.9f), 1.8f);
            FigureCol(m, "Shell", new Rgba(0.8f, 0.84f, 0.92f), 0.4f);
            FigureCol(m, "Mark", MsHiVis, 0.8f);
            FigureCol(m, "Gun", MsGun.Mix(ink, 0.4f), 0.4f);
            msGloss = 1f;
            FigureCol(m, "Steel", MsSteel, 0.4f);
            FigureCol(m, "Volt", volt, 1f, false);
            FigureDraw(m);

            float shot = since < 0.16f ? 1f - since / 0.16f : 0f, itch = MathX.Fmod(beat, 1f), k = Mathf.Max(charge, shot);
            itch = itch > 0.5f && itch < 0.68f ? 1f : 0f;  // (shaken, it spits a spark: taser_guard.py idle)
            Vector3 l = FigureSpot(m, "fistL", TaserTipL), r = FigureSpot(m, "fistL", TaserTipR), mid = (l + r) * 0.5f;
            float tip = 1.3f + 1.5f * k;
            MsGlow(l.x, l.y, l.z, tip, tip, tip, volt);
            MsGlow(r.x, r.y, r.z, tip, tip, tip, volt);
            if (k > 0f)
                MsGlow(mid.x + 1f, mid.y, mid.z, 5f + 8f * k + 8f * shot, 5f + 8f * k + 8f * shot, 5f + 8f * k + 8f * shot, TaserCharge.WithAlpha(0.32f * k));
            if (k <= 0f && itch <= 0f)
                return;
            int seed = (int)(t * 30f) + e.Id;
            for (int arc = 0, arcs = charge > 0.55f || shot > 0f ? 2 : 1; arc < arcs; arc++)  // zigzags across the prongs, wilder as it charges
            {
                Vector3 p = l;
                for (int j = 1; j <= 4; j++)
                {
                    Vector3 q = j == 4 ? r : Vector3.Lerp(l, r, j / 4f) + V3(OrbHash(seed + j + arc * 31) * (1.5f + 9f * k), (OrbHash(seed + j * 3 + arc * 17) - 0.5f) * 3f, (OrbHash(seed + j * 7 + arc * 13) - 0.5f) * (3f + 9f * k));
                    MsLimb(p, q, 0.75f, 0.75f, arc == 0 ? Rgba.White : TaserCharge, 5);
                    p = q;
                }
            }
        }
    }
}
