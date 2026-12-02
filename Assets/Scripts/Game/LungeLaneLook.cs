using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The shared lunge telegraph (Docs/EnemyReadability.md section 2, option A "Lane" of Docs/Mockups/lunge-telegraph.html):
    /// the Lunger (and its kin) and the Riot Shield show the same thing while they wind up to lunge. A strip on the
    /// floor, a body wide and as long as the lunge reaches, in the Hunter red; it fills out from the enemy over the wind-up
    /// and flashes white for the last 0.1 s.
    /// The wind-up timer isn't sent, so each client times the fill from the moment it first sees the wind-up. Front end only.
    public partial class ArenaApp
    {
        const float LaneFlash = 0.1f;
        readonly Dictionary<int, float> laneSince = new Dictionary<int, float>();

        /// Is this one of the lungers; if so its wind-up in seconds, how far it lunges, and whether it is winding up now.
        static bool LungeInfo(Enemy e, out float windUp, out float reach, out bool winding)
        {
            windUp = reach = 0f;
            winding = false;
            switch (Game.SharesWith(e.Type))
            {
                case EnemyType.Lunger: case EnemyType.Shiv: windUp = 0.6f; reach = 230f; winding = e.Phase == 1; return true;
                case EnemyType.ScytheWraith: windUp = Game.ScytheMark; reach = Game.ScytheSpeed * Game.ScytheDash + 20f; winding = e.Phase == 1; return true;  // its mark (ReaperFaction.cs)
                case EnemyType.RiotShield:
                    windUp = Game.RiotWindup; reach = Game.RiotLungeSpeed * Game.RiotLunge + 20f;
                    winding = Game.RiotState(e) == Game.RiotWinding;
                    return true;
            }
            return false;
        }

        /// DrawEnemyUnderlay: the lane, while the enemy winds up. Returns true if this enemy is one of the lungers.
        /// How far a lunger's wind-up has got, 0 to 1 on the lane's clock (eased out: quick to start, settling as it's
        /// cocked), or -1 while it isn't winding up; for the bodies to draw back over the same time the lane fills.
        float LungeWindT(Enemy e, float t)
        {
            if (!LungeInfo(e, out float windUp, out _, out bool winding) || !winding)
                return -1f;
            float p = laneSince.TryGetValue(e.Id, out float since) ? MathX.Clamp01((t - since) / windUp) : 0f;
            return 1f - (1f - p) * (1f - p);
        }

        /// The lungers' body tell over the wind-up (the Lunger and its kin, the Scythe Wraith; the Shiv and Riot Shield pose
        /// their own): drawn back along its facing and swelling a little, trembling once it's cocked. Moves `pos` and `r`
        /// for the body drawn after; returns how far the wind-up has got, or -1.
        float LungeCoil(Enemy e, ref V2 pos, ref float r, float t)
        {
            if (e.Type == EnemyType.Shiv || e.Type == EnemyType.RiotShield)
                return -1f;
            float w = LungeWindT(e, t);
            if (w <= 0f)
                return w;
            V2 f = V2.FromAngle(e.Facing);
            float shake = w > 0.7f ? 1.4f * Mathf.Sin(t * 60f + e.Id) * (w - 0.7f) / 0.3f : 0f;
            pos -= f * (r * 0.3f * w) + f.Orthogonal() * shake;
            r *= 1f + 0.1f * w;
            return w;
        }

        /// A glint at a lunger's front as it's cocked: a ring closing in and a four-point star.
        void DrawLungeGlint(Enemy e, V2 pos, float r, float w)
        {
            float g = (w - 0.45f) / 0.55f;
            V2 at = pos + V2.FromAngle(e.Facing) * (r + 5f);
            Arc(at, 4f + 12f * (1f - g), 1.8f, Rgba.White.WithAlpha(0.3f + 0.6f * g), 16, 0f, MathX.Tau);
            Circle(at, 1.6f + 1.8f * g, Rgba.White.WithAlpha(0.5f + 0.45f * g), 10);
            float l = 6f * g;
            Line(at - new V2(l, 0f), at + new V2(l, 0f), 1.4f, Rgba.White.WithAlpha(0.85f * g));
            Line(at - new V2(0f, l), at + new V2(0f, l), 1.4f, Rgba.White.WithAlpha(0.85f * g));
        }

        bool DrawLungeLane(Enemy e, V2 pos, float r, float t)
        {
            if (!LungeInfo(e, out float windUp, out float reach, out bool winding))
                return false;
            if (!winding)
            {
                laneSince.Remove(e.Id);
                return true;
            }
            if (!laneSince.TryGetValue(e.Id, out float since))
            {
                if (laneSince.Count > 128)
                    laneSince.Clear();  // dead enemies leave entries behind
                since = laneSince[e.Id] = t;
            }
            float p = MathX.Clamp01((t - since) / windUp);
            V2.Axes(e.Facing, out V2 dir, out V2 side);
            float half = r * 0.9f;
            Rgba red = JobColors[(int)EnemyJob.Hunter];
            V2 a = pos + dir * r, b = pos + dir * (r + reach);
            // The strip, faint, with a brighter edge; then the part that has filled so far.
            SetColor(red.WithAlpha(0.08f));
            Quad(a + side * half, b + side * half, b - side * half, a - side * half);
            Line(a + side * half, b + side * half, 1.5f, red.WithAlpha(0.45f));
            Line(a - side * half, b - side * half, 1.5f, red.WithAlpha(0.45f));
            bool flash = (1f - p) * windUp < LaneFlash;
            V2 f = pos + dir * (r + reach * p);
            SetColor(flash ? new Rgba(1f, 1f, 1f, 0.85f) : red.WithAlpha(0.45f));
            Quad(a + side * half, f + side * half, f - side * half, a - side * half);
            return true;
        }
    }
}
