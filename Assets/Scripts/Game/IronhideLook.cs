using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Tank passive Ironhide (Ironhide.cs): a steel bar of five plates right over the health bar (or an ally's, given
    /// Shared Plating's shield), each plate a fifth of the shield, in the overhead stack (OverheadStack.cs).
    /// Full plates are bright with a lit top, the one refilling grows along its slot, spent ones are faint; while the
    /// refill waits the bar dims, and when the last plate goes the bar flashes white and its plates jump off.
    public partial class ArenaApp
    {
        static readonly Rgba IronSteel = new Rgba(0.62f, 0.85f, 1f);  // CrtStyle.Steel
        const int IronPlates = 5;
        readonly Dictionary<int, float> ironSeen = new Dictionary<int, float>();   // each Tank's shield last frame
        readonly Dictionary<int, float> ironBroke = new Dictionary<int, float>();  // when it last emptied (AnimT)

        void DrawIronBar(Player p, float t)
        {
            float now = Game.Ironhide(p);
            ironSeen.TryGetValue(p.Id, out float before);
            if (before > 0.5f && now <= 0.01f)
                ironBroke[p.Id] = t;
            ironSeen[p.Id] = now;
            if (p.IronCap <= 0f || p.Downed)
                return;
            float cap = Mathf.Max(1f, p.IronCap), frac = Mathf.Clamp01(now / cap);
            bool waiting = p.IronWait > 0f && now < cap;
            float w = 40f, h = 3f, gap = 1f, sw = (w - gap * (IronPlates - 1)) / IronPlates;
            V2 at = p.Disp + new V2(-w / 2f, OverheadRow(h));  // (OverheadStack.cs: the row right over the health bar)
            FillRect(at.X - 1f, at.Y - 1f, w + 2f, h + 2f, new Rgba(0.02f, 0.04f, 0.09f, 0.65f));
            for (int i = 0; i < IronPlates; i++)
            {
                float x = at.X + i * (sw + gap), fill = Mathf.Clamp01(frac * IronPlates - i);  // this plate's share: 1 full, 0 spent
                FillRect(x, at.Y, sw, h, IronSteel.WithAlpha(0.18f));
                if (fill <= 0f)
                    continue;
                FillRect(x, at.Y, sw * fill, h, IronSteel.WithAlpha(fill >= 1f ? (waiting ? 0.6f : 0.95f) : 0.5f));
                if (fill >= 1f)  // a lit top on full plates
                    FillRect(x, at.Y, sw, 1f, new Rgba(1f, 1f, 1f, waiting ? 0.25f : 0.55f));
            }
            if (ironBroke.TryGetValue(p.Id, out float bt) && t < bt)
                ironBroke.Remove(p.Id);  // a time from another game's clock (Practice's, seen by the lobby preview): forget it
            else if (ironBroke.ContainsKey(p.Id) && t - bt < 0.45f)  // broken: a white flash and the plates jumping off
            {
                float f = (t - bt) / 0.45f;
                FillRect(at.X - 1f, at.Y - 1f, w + 2f, h + 2f, new Rgba(1f, 1f, 1f, 0.7f * (1f - f)));
                for (int i = 0; i < IronPlates; i++)
                {
                    float x = at.X + i * (sw + gap) + (i - 2f) * 6f * f;
                    FillRect(x, at.Y - 10f * f, sw, h, IronSteel.WithAlpha(0.7f * (1f - f)));
                }
            }
        }
    }
}
