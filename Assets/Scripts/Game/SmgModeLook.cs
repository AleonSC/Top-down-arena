using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Burst SMG's fire mode on screen (Core/BurstSmg.cs). Drawing only. A strip on the floor behind the gunner, for everyone:
    /// automatic is one unbroken bar; burst is a tick a round, each going dark as it fires and all back once the next burst is ready.
    /// Your own switch also names the new mode over your head for a moment.
    public partial class ArenaApp
    {
        const float SmgStripSweep = 1.5f, SmgModeName = 0.8f;

        internal class SmgSeen { public bool Burst; public float T = -99f; }
        internal readonly Dictionary<int, SmgSeen> smgSeen = new Dictionary<int, SmgSeen>();

        void DrawSmgMode(Player p)
        {
            if (p.Downed)
                return;
            SmgSeen s;
            if (!smgSeen.TryGetValue(p.Id, out s))
                smgSeen[p.Id] = s = new SmgSeen { Burst = p.SmgBurst };
            if (s.Burst != p.SmgBurst)
            {
                s.Burst = p.SmgBurst;
                s.T = Time.unscaledTime;
            }
            float age = Time.unscaledTime - s.T, pop = fxOn && age < 0.18f ? 1f - age / 0.18f : 0f;
            float r = p.Def.BodyR + 13f + 5f * pop, start = p.Aim + MathX.Pi - SmgStripSweep / 2f;
            Arc(p.Disp, r, 6f, new Rgba(0f, 0f, 0f, 0.4f), 20, start - 0.04f, SmgStripSweep + 0.08f);
            if (Ef3D)  // (a strip standing on it, a block a round: Views/Models/Indicators.cs)
                IndStrip(p.Disp, r, start, SmgStripSweep, p.SmgBurst ? Game.SmgRoundsOf(p) : 1, p.SmgBurst ? p.SmgShot : 0, pop, SmgWhite, Game.SmgHeat);
            else if (!p.SmgBurst)
                Arc(p.Disp, r, 3f + 2f * pop, Game.SmgHeat.Mix(SmgWhite, pop).WithAlpha(0.8f), 20, start, SmgStripSweep);
            else
            {
                int n = Game.SmgRoundsOf(p);
                float step = SmgStripSweep / n;
                for (int i = 0; i < n; i++)
                {
                    bool on = i >= p.SmgShot;
                    Arc(p.Disp, r, on ? 4.5f + 2f * pop : 2f, on ? SmgWhite.Mix(Game.SmgHeat, 0.35f * (1f - pop)) : Game.SmgHeat.WithAlpha(0.25f), 4, start + step * (i + 0.16f), step * 0.68f);
                }
            }
        }

        /// HUD: your own switch, the new mode's name over your head.
        void DrawSmgModeName()
        {
            var me = game.Me;
            SmgSeen s;
            if (me == null || me.Downed || me.Weapon.Id != WeaponId.BurstSmg || !smgSeen.TryGetValue(me.Id, out s))
                return;
            float age = Time.unscaledTime - s.T;
            if (age < SmgModeName)
                FloatText(ToUi(me.Disp) + new V2(0f, -62f - 10f * age), s.Burst ? "BURST" : "AUTO", 16, 1f - Sq(age / SmgModeName));
        }
    }
}
