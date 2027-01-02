namespace Arena
{
    /// Sanctum Sigil (Healer Arcanist's ultimate): a healing circle that follows you, six runes on its rim each bursting on the first enemy that
    /// touches it (what it heals a second is the zone's, SanctumSigilZone below). Mastered: it lasts longer.
    public partial class Game
    {
        /// Its entry (ArcanistAbilities, Arcanist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef SanctumSigilDef() => new AbilityDef
        {
            Id = AbilityId.SanctumSigil, Kit = Kit.Arcanist, Role = Role.Healer, Choice = AbilityDef.Ult, FillsGaps = true,
            Name = "Sanctum Sigil", Cooldown = 80f,
            Desc = "A healing circle follows you and its runes burst on enemies.",
            Capstone = "It lasts 12 s.",
        };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef SanctumSigilZone() => new ZoneDef { Name = "Sanctum Sigil", Color = new Rgba(1f, 0.85f, 0.45f), HealRate = 25f };  // the Healer Arcanist's ultimate (Arcanist.cs): follows its caster; Aim = the six runes left (a bit mask)

        const float SanctumTimeMastered = 12f;
        public const float SanctumRadius = 170f, SanctumTime = 8f, SanctumRuneR = 22f, SanctumBurst = 70f, SanctumBurstDmg = 50f, SanctumSpin = 0.9f;
        public const int SanctumRunes = 6;

        void CastSanctumSigil(Player p)
        {
            var z = AddZone(ZoneKind.SanctumSigil, p, p.Pos, SanctumRadius, castMastered ? SanctumTimeMastered : SanctumTime);
            z.Follow = true;
            z.Aim = (1 << SanctumRunes) - 1;  // every rune up
            BroadcastFx(FxKind.Ring, p.Pos, z.Def.Color, SanctumRadius, 0.5f, Sfx.SanctumSigilCast);
        }

        /// Where the k-th of a Sanctum Sigil's runes is (the look draws them here too).
        public static V2 SanctumRune(Zone z, int k) => z.Pos + V2.FromAngle((z.Duration - z.T) * SanctumSpin + MathX.Tau * k / SanctumRunes) * z.Radius;

        void TickSanctumRunes(Zone z)
        {
            int left = (int)z.Aim;
            for (int k = 0; k < SanctumRunes; k++)
            {
                if ((left & (1 << k)) == 0)
                    continue;
                V2 at = SanctumRune(z, k);
                Enemy touch = null;
                foreach (var e in AllFoes(by: z.Owner))
                    if (Targetable(e) && e.Pos.CloserThan(at, e.Radius + SanctumRuneR))
                    {
                        touch = e;
                        break;
                    }
                if (touch == null)
                    continue;
                left &= ~(1 << k);
                foreach (var e in FoesInCircle(at, SanctumBurst, by: z.Owner))
                {
                    HurtEnemy(e, SanctumBurstDmg * z.DmgMult, z.Owner);
                    V2 away = e.Pos - at;
                    PushFoe(e, (away.Length > 1f ? away.Normalized() : (at - z.Pos).Normalized()) * 60f);
                }
                BroadcastFx(FxKind.Boom, at, z.Def.Color, SanctumBurst, 0.35f, Sfx.SanctumSigilBurst);
            }
            z.Aim = left;
        }
    }
}
