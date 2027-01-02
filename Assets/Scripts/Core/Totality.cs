using System;
using System.Collections.Generic;

namespace Arena
{
    /// Totality (the Eclipse's legendary ability, a 2nd, 3rd or 4th key): the dark falls round you, enemies lose you and your hits land harder.
    /// Mastered: it lasts longer.
    public partial class Game
    {
        /// Its entry (LateBossAbilities, LateLoot.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef TotalityDef() => new AbilityDef
        {
            Id = AbilityId.Totality,
            Name = "Totality", Cooldown = 25f,
            Desc = "The dark falls round you: enemies lose you, and your hits deal +50%.",
            Capstone = "It lasts 6 s.",
            Bot = b => b.BotDanger > 2.5f || b.HaveTarget && b.TargetD < 300f,
        };

        public const float DarkTime = 4f, DarkMastered = 6f, DarkMult = 1.5f, DarkReach = 420f;

        readonly Dictionary<int, Zone> totality = new Dictionary<int, Zone>();  // host: each player's dark, while it lasts

        /// Cast (CastAbility): the dark falls round you (a zone on you, so every game draws it).
        void StartTotality(Player p, bool mastered)
        {
            Zone z;
            if (totality.TryGetValue(p.Id, out z))
                z.T = 0f;
            z = AddZone(ZoneKind.Totality, p, p.Pos, DarkReach, mastered ? DarkMastered : DarkTime);
            z.Follow = true;
            totality[p.Id] = z;
            p.VanishT = Math.Max(p.VanishT, 0.2f);
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(1f, 0.3f, 0.26f), 90f, 0.5f, Sfx.BossWarp);
        }

        /// Host, from TickLateLoot: while it lasts, enemies can't see you (as the Cloak: Vanish).
        void TickTotality()
        {
            if (totality.Count == 0)
                return;
            List<int> done = null;
            foreach (var kv in totality)
            {
                Player p;
                if (kv.Value.T <= 0f || !Zones.ContainsKey(kv.Value.Id) || !Players.TryGetValue(kv.Key, out p))
                {
                    (done ?? (done = new List<int>())).Add(kv.Key);
                    continue;
                }
                p.VanishT = Math.Max(p.VanishT, 0.2f);
            }
            if (done != null)
                foreach (int id in done)
                    totality.Remove(id);
        }

        /// HurtEnemy: your hits in your Totality land harder.
        float TotalityHit(Player p)
        {
            Zone z;
            return totality.Count > 0 && totality.TryGetValue(p.Id, out z) && z.T > 0f ? DarkMult : 1f;
        }
    }
}
