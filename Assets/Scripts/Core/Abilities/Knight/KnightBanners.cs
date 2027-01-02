using System;

namespace Arena
{
    /// The Knight Banners: one planted standard per role, each an ultimate (Docs/Mockups/knight-banners.html):
    /// Aegis Standard (Tank, key 3 of the Ultimate row: AegisStandard.cs), Pilgrim's Standard (Healer, key 1: PilgrimsStandard.cs) and War
    /// Standard (DPS, key 2: WarStandard.cs). Here is what they share.
    /// The knight throws the standard up to BannerThrowReach px toward the cursor; it lands after BannerThrow s and its ring grows
    /// over BannerGrow s. It stands BannerTime s, or until the ultimate is pressed again (`BannerPress`, no cooldown spent for the
    /// press), its owner goes down or the wave ends; then it folds over BannerFold s (`Zone.Aim` 1, replicated) and the cooldown
    /// starts (`LiftBanner`, like Last Stand). A zone of its own kind per banner (ZoneKind.AegisStandard, PilgrimsStandard,
    /// WarStandard): Pos the pole's foot, Radius the ring, `Zone.Cap` mastered; its age sets the phase. Look: Game/KnightBannersLook.cs.
    public partial class Game
    {
        public const float BannerTime = 60f, BannerFold = 0.6f, BannerThrow = 0.35f, BannerGrow = 0.3f, BannerThrowReach = 160f;

        /// The three banner ultimates' entries. Upgrades.Abilities gathers them. Each is in its ability's own file, with its numbers and code.
        internal static readonly AbilityDef[] BannerUltimates =
        {
            AegisStandardDef(),
            PilgrimsStandardDef(),
            WarStandardDef(),
        };

        public static bool IsBanner(ZoneKind k) => k == ZoneKind.AegisStandard || k == ZoneKind.PilgrimsStandard || k == ZoneKind.WarStandard;
        public static bool IsBanner(AbilityId id) => id == AbilityId.AegisStandard || id == AbilityId.PilgrimsStandard || id == AbilityId.WarStandard;

        public static ZoneKind BannerKind(AbilityId id) =>
            id == AbilityId.AegisStandard ? ZoneKind.AegisStandard : id == AbilityId.PilgrimsStandard ? ZoneKind.PilgrimsStandard : ZoneKind.WarStandard;

        public static AbilityId BannerId(ZoneKind k) =>
            k == ZoneKind.AegisStandard ? AbilityId.AegisStandard : k == ZoneKind.PilgrimsStandard ? AbilityId.PilgrimsStandard : AbilityId.WarStandard;

        /// Seconds since the standard was thrown.
        public static float BannerAge(Zone z) => z.Duration - z.T;

        /// Planted (or still in the air) and not folding.
        public static bool BannerOn(Zone z) => IsBanner(z.Kind) && z.Aim <= 0f && z.T > 0f;

        /// How far its ring reaches: nothing in the air, then growing out over BannerGrow s (easing out).
        public static float BannerReach(Zone z)
        {
            float x = Math.Max(0f, Math.Min(1f, (BannerAge(z) - BannerThrow) / BannerGrow));
            return z.Radius * (1f - (1f - x) * (1f - x) * (1f - x));
        }

        /// Is a standing ally at pos inside this banner's ring (and is it working)?
        public static bool InBanner(Zone z, V2 pos) => BannerOn(z) && BannerAge(z) >= BannerThrow && pos.WithinReach(z.Pos, BannerReach(z));

        /// The banner this player has up, if any.
        public Zone ActiveBanner(Player p)
        {
            foreach (var z in Zones.Values)
                if (z.Owner == p.Id && BannerOn(z))
                    return z;
            return null;
        }

        /// True if this slot is a banner already up: pressing it lifts the banner instead of casting again.
        public bool BannerPress(Player p, int slot) => IsBanner(p.Slots[slot].Id) && ActiveBanner(p) != null;

        void CastBanner(Player p, AbilityId id, V2 target, bool cap)
        {
            var old = ActiveBanner(p);
            if (old != null)
                LiftBanner(old);
            V2 at = ClampToArena(p.Pos + (target - p.Pos).LimitLength(BannerThrowReach), 20f);
            float r = id == AbilityId.AegisStandard ? StdShieldRadius : id == AbilityId.PilgrimsStandard ? PilgrimRadius : WarRadius;
            var z = AddZone(BannerKind(id), p, at, r, BannerTime + BannerFold);
            z.Cap = cap;
            Sounds.Add(id == AbilityId.AegisStandard ? Sfx.AegisStandardPlant : id == AbilityId.PilgrimsStandard ? Sfx.PilgrimsStandardPlant : Sfx.WarStandardPlant);
        }

        /// The banner comes down: it stops working at once, folds over BannerFold s, and its owner's cooldown starts now.
        void LiftBanner(Zone z)
        {
            if (!BannerOn(z))
                return;
            z.Aim = 1f;
            Sounds.Add(Sfx.StandardFold);
            z.Duration = BannerAge(z) + BannerFold;  // (keeps the age, so the ring stays where it got to)
            z.T = BannerFold;
            Player p;
            int slot = Upgrades.UltSlot;
            if (Players.TryGetValue(z.Owner, out p) && p.Slots[slot].Id == BannerId(z.Kind) && p.Slots[slot].Charges <= 0)
            {
                p.Slots[slot].Timer = Cooldown(p, slot);
                SendSlot(p, slot);  // the cooldown starts at the lift, on that player's own game too
            }
        }

        /// Every banner comes down (the wave is over: its zones are about to be cleared).
        void LiftAllBanners()
        {
            foreach (var z in Zones.Values)
                LiftBanner(z);
        }

        /// Host, every tick, for each banner (TickZones): it comes down at its time, or when its owner goes down or changes
        /// ultimate; Pilgrim's Standard heals and helps revives. (The Aegis shield is TickStdShield, the War Standard's buff is read live.)
        void TickBanner(Zone z, float dt)
        {
            if (!BannerOn(z))
                return;
            Player o;
            if (!Players.TryGetValue(z.Owner, out o) || o.Downed || o.Slots[Upgrades.UltSlot].Id != BannerId(z.Kind) || BannerAge(z) >= BannerTime)
            {
                LiftBanner(z);
                return;
            }
            if (z.Kind == ZoneKind.PilgrimsStandard)
                TickPilgrim(z, o, dt);  // PilgrimsStandard.cs
        }

        void SyncKnightBanners(NetSync s, Player p)
        {
            s.Float(ref p.StdShieldHp);
            s.Float(ref p.StdShieldMax);
        }
    }
}
