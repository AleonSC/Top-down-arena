using System;

namespace Arena
{
    /// Bone Prison (the Lich's legendary ability, a 2nd, 3rd or 4th key): a ring of rib bones at your cursor holds the enemies inside and fires
    /// inward. Mastered: longer, and the bones hit harder.
    public partial class Game
    {
        /// Its entry (LateBossAbilities, LateLoot.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BonePrisonDef() => new AbilityDef
        {
            Id = AbilityId.BonePrison,
            Name = "Bone Prison", Cooldown = 14f,
            Desc = "A ring of bones at your cursor: enemies inside are held and stabbed.",
            Capstone = "Lasts 6 s, and the bones hit 50% harder.",
            Bot = b => b.HaveTarget && b.TargetD < BoneCastRange,
        };

        public const float BoneCastRange = 420f, BoneTime = 4f, BoneTimeMastered = 6f, BoneRise = 0.6f, BoneEvery = 0.5f, BoneSpike = 15f, BoneMasteredMult = 1.5f;
        public const float BoneGapHalf = MathX.Tau / (PrisonSpikes + 1f);  // the gap between the gateposts (the Lich's: PrisonSpikeAngle)

        /// Cast (CastAbility): the prison rises round the cursor (Pos; Radius the Lich's PrisonR), its gap facing you (Aim).
        void CastBonePrison(Player p, V2 target, bool mastered)
        {
            V2 at = ClampToArena(p.Pos + (target - p.Pos).LimitLength(BoneCastRange), PrisonR * 0.5f);
            var z = AddZone(ZoneKind.BonePrison, p, at, PrisonR, mastered ? BoneTimeMastered : BoneTime);
            z.Aim = (p.Pos - at).IsZero ? 0f : (p.Pos - at).Angle;
            z.Cap = mastered;
            z.TickT = BoneRise;
            BroadcastFx(FxKind.Ring, at, BonePrisonCol, PrisonR, 0.4f, Sfx.None);
        }

        static readonly Rgba BonePrisonCol = new Rgba(0.91f, 0.89f, 0.8f);

        /// Host, from TickLateZone: regular enemies inside can't get out past the bones (only through the gap), and once
        /// the bones are up they fire inward every BoneEvery s at everything inside.
        void TickBonePrison(Zone z, float dt)
        {
            float inner = z.Radius - 6f;
            foreach (var e in Enemies.Values)
            {
                if (e.Hp <= 0f || Heavy(e) || IsSpawning(e))
                    continue;
                V2 off = e.Pos - z.Pos;
                float d = off.Length;
                if (d >= z.Radius + e.Radius || d <= inner - e.Radius)
                    continue;
                if (Math.Abs(MathX.WrapPi(off.Angle - z.Aim)) < BoneGapHalf)
                    continue;  // in the gap: free to go
                if (d < z.Radius)  // inside, at the bones: held in
                    e.Pos = z.Pos + (off.IsZero ? V2.FromAngle(z.Aim + MathX.Pi) : off / d) * (inner - e.Radius);
            }
            z.TickT -= dt;
            if (z.TickT > 0f)
                return;
            z.TickT = BoneEvery;
            float dmg = BoneSpike * z.DmgMult * (z.Cap ? BoneMasteredMult : 1f);
            foreach (var e in FoesInCircle(z.Pos, z.Radius, by: z.Owner))
            {
                HurtEnemy(e, dmg, z.Owner);
                BroadcastFx(FxKind.Spark, e.Pos, BonePrisonCol, e.Radius + 6f, 0.15f, Sfx.None);
            }
        }
    }
}
