namespace Arena
{
    /// Rod Cage (the Storm Herald's legendary ability, a 2nd, 3rd or 4th key): its lightning rods, planted by you, arcing to each other.
    /// Mastered: a rod also zaps what is near it.
    public partial class Game
    {
        /// Its entry (LateBossAbilities, LateLoot.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef RodCageDef() => new AbilityDef
        {
            Id = AbilityId.RodCage,
            Name = "Rod Cage", Cooldown = 5f, ExtraCharges = 2,
            Desc = "Plant a lightning rod; your rods arc to each other, hurting what's between.",
            Capstone = "Rods also zap enemies within 80 px of them.",
            Bot = b => b.HaveTarget && b.TargetD < RodRange,
        };

        public const float RodRange = 400f, RodLife = 12f, RodR = 14f, RodLink = 360f, FenceHalfW = 12f, FenceEvery = 0.4f, FenceDamage = 25f, RodZapReach = 80f;
        public const int RodCap = 3;

        /// Cast (CastAbility): a rod at the cursor (the oldest of yours goes past RodCap).
        void PlantRod(Player p, V2 target, bool mastered)
        {
            V2 at = ClampToArena(p.Pos + (target - p.Pos).LimitLength(RodRange), RodR);
            Zone oldest = null;
            int have = 0;
            foreach (var z in Zones.Values)
                if (z.Owner == p.Id && z.Kind == ZoneKind.LightningRod && z.T > 0f)
                {
                    have++;
                    if (oldest == null || z.Id < oldest.Id)
                        oldest = z;
                }
            if (have >= RodCap && oldest != null)
                oldest.T = 0f;
            var rod = AddZone(ZoneKind.LightningRod, p, at, RodR, RodLife);
            rod.Cap = mastered;
            rod.TickT = FenceEvery;
            BroadcastFx(FxKind.LootStreak, at - new V2(0f, 300f), at, OrbBlue, 5f, 0.25f, Sfx.StaticCrackle);
        }

        /// Is `b` a rod `a` fences with? (Both are their owner's, up, and within RodLink.) Every game asks it alike.
        public static bool RodsLinked(Zone a, Zone b) => a != b && a.Kind == ZoneKind.LightningRod && b.Kind == ZoneKind.LightningRod && a.Owner == b.Owner
            && a.T > 0f && b.T > 0f && a.Pos.CloserThan(b.Pos, RodLink);

        /// Host, from TickLateZone: every FenceEvery s a rod hurts what touches its fences to the rods after it (each
        /// fence is the older rod's), and, mastered, what is near it.
        void TickRod(Zone z, float dt)
        {
            z.TickT -= dt;
            if (z.TickT > 0f)
                return;
            z.TickT = FenceEvery;
            float dmg = FenceDamage * z.DmgMult;
            foreach (var o in Zones.Values)
            {
                if (o.Id <= z.Id || !RodsLinked(z, o))
                    continue;
                foreach (var e in AllFoes(by: z.Owner))
                    if (e.Pos.DistanceToSegment(z.Pos, o.Pos) <= FenceHalfW + e.Radius)
                        HurtEnemy(e, dmg, z.Owner);
            }
            if (z.Cap)
                foreach (var e in FoesInCircle(z.Pos, RodZapReach, by: z.Owner))
                {
                    HurtEnemy(e, dmg, z.Owner);
                    BroadcastFx(FxKind.LootStreak, z.Pos - new V2(0f, 30f), e.Pos, OrbBlue, 2.5f, 0.15f, Sfx.None);
                }
        }
    }
}
