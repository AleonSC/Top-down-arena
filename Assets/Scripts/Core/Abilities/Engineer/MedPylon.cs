using System;

namespace Arena
{
    /// Med Pylon (Healer Engineer): a pylon that holds a heal laser on one teammate in its line of sight, at any distance (planted by CastPylon,
    /// DragPylon.cs). Mastered: it heals half as much again.
    public partial class Game
    {
        /// Its entry (EngineerAbilities, Engineer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef MedPylonDef() => new AbilityDef
        {
            Id = AbilityId.MedPylon, Kit = Kit.Engineer, Role = Role.Healer, Choice = 0, FillsGaps = true,
            Name = "Med Pylon", Cooldown = 6f,
            Desc = "Plant a pylon that holds a heal laser on a hurt teammate it can see.",
            Capstone = "Its laser heals 50% more.",
            Bot = b => b.Danger,
        };

        public const float MedBeamHeal = 6f, MedBeamCapMult = 1.5f;  // the Med Pylon's laser: HP/s, and its mastered boost

        /// A Med Pylon's laser (host, every tick): it keeps its teammate (Zone.Rider, replicated) until they're full, downed or out of
        /// its line of sight, then locks onto the most hurt teammate it can see, at any distance. Never its own Engineer.
        void TickMedBeam(Zone z, float dt)
        {
            Player cur = z.T > 0.3f && z.Rider != 0 ? PlayerOrNull(z.Rider) : null;
            if (cur != null && !MedBeamCanHeal(z, cur))
                cur = null;
            if (cur == null && z.T > 0.3f)
            {
                float best = 1f;
                foreach (var q in Players.Values)
                {
                    float frac = q.Hp / Math.Max(1f, q.MaxHp);
                    if (frac < best && MedBeamCanHeal(z, q))
                    {
                        best = frac;
                        cur = q;
                    }
                }
            }
            if (cur != null && cur.Id != z.Rider)
                BroadcastSound(Sfx.MedPylonLock);  // the beam locks onto a new teammate
            z.Rider = cur != null ? cur.Id : 0;
            if (cur != null)
                Heal(cur, MedBeamHeal * z.HealMult * dt, PlayerOrNull(z.Owner));
        }

        bool MedBeamCanHeal(Zone z, Player q) => q.Id != z.Owner && !q.Downed && q.Hp < q.MaxHp && MedBeamSees(z.Pos, q.Pos);

        /// A clear line from a to b: no pillar on it and no wall (the line never leaves the floor). Enemies don't block it.
        bool MedBeamSees(V2 a, V2 b)
        {
            float d = a.DistanceTo(b);
            for (float t = 12f; t < d; t += 12f)
            {
                V2 at = a + (b - a) * (t / d);
                if (NearSolid(at, 2f) || !OnFloor(at))
                    return false;
            }
            return true;
        }
    }
}
