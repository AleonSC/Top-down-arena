using System;

namespace Arena
{
    /// Lifeline (Healer Soldier's ultimate): every player gets up, heals in full and can't be hurt for a moment. Mastered: they fire faster too.
    /// Look: Game/LifelineLook.cs.
    public partial class Game
    {
        /// Its entry (UltimateAbilities, Ultimates.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef LifelineDef() => new AbilityDef
        {
            Id = AbilityId.Lifeline, Kit = Kit.Soldier, Role = Role.Healer, Choice = AbilityDef.Ult, Instant = true,
            Name = "Lifeline", Cooldown = 90f, Desc = "Revive and fully heal the whole party, with brief invulnerability.",
            Capstone = "Everyone also gets 4 s of Overdrive.",
            Bot = b => b.AllyDown || b.Me.Hp < b.Me.MaxHp * 0.3f,
        };

        const float LifelineOverdrive = 4f;  // mastered
        /// Seconds of invulnerability, how long its look runs (the 3 s plus a 0.7 s fade, Game/LifelineLook.cs), and the
        /// plain ring and beam it also sends, which that look replaces when Visual effects are on (their durations mark them).
        public const float LifelineInvuln = 3f, LifelineFxTime = 3.7f, LifelinePlainRing = 0.62f, LifelinePlainLink = 0.56f;

        void CastLifeline(Player p, bool cap)
        {
            foreach (var q in Players.Values)
            {
                if (q.Downed)
                    RevivePlayer(q, 1f, p);
                Heal(q, q.MaxHp, p);
                q.InvulnT = Math.Max(q.InvulnT, LifelineInvuln);
                if (cap)
                    q.OverdriveT = Math.Max(q.OverdriveT, LifelineOverdrive);
                if (q != p)
                    BroadcastFx(FxKind.Link, p.Pos, q.Pos, new Rgba(0.4f, 1f, 0.55f), 0f, LifelinePlainLink, Sfx.None);
                BroadcastFx(FxKind.Ring, q.Pos, new Rgba(0.4f, 1f, 0.55f), 90f, LifelinePlainRing, Sfx.None);
                BroadcastFx(FxKind.Lifeline, p.Pos, new V2(q.Id, p.Id), new Rgba(0.35f, 1f, 0.55f), q.Pos.DistanceTo(p.Pos), LifelineFxTime, Sfx.None);
            }
            Sounds.Add(Sfx.LifelineSurge);  // (SoldierAbilitySoundBank.cs)
        }
    }
}
