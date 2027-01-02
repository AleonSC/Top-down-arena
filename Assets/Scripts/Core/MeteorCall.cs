namespace Arena
{
    /// Meteor Call (the Colossus's legendary ability, a 2nd, 3rd or 4th key): stone fists punch up at your cursor, each leaving a pillar that
    /// blocks enemy bullets. Mastered: five fists.
    public partial class Game
    {
        /// Its entry (LateBossAbilities, LateLoot.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef MeteorCallDef() => new AbilityDef
        {
            Id = AbilityId.MeteorCall,
            Name = "Meteor Call", Cooldown = 16f,
            Desc = "Punch the floor: three stone fists punch up at your cursor and stay, blocking bullets.",
            Capstone = "Five fists.",
            Bot = b => b.HaveTarget && b.TargetD < MeteorCallRange,
        };

        public const float MeteorCallRange = 420f, MeteorCallR = 70f, MeteorCallDamage = 70f, MeteorFirstFall = 0.62f, MeteorNextFall = 0.45f, MeteorNextMastered = 0.3f;
        public const float MeteorSpread = 95f, CaveInR = 24f, CaveInTime = 6f;
        public const int MeteorCount = 3, MeteorCountMastered = 5;

        /// Cast (CastAbility): you punch the floor, and stone fists punch up out of it, the first at the cursor and the rest round it; the floor
        /// shows where at once (the zone), and each comes up as its time runs out (MeteorLands). Zone Aim = the fist's turn.
        void CastMeteorCall(Player p, V2 target, bool mastered)
        {
            V2 mid = ClampToArena(p.Pos + (target - p.Pos).LimitLength(MeteorCallRange), MeteorCallR * 0.5f);
            int n = mastered ? MeteorCountMastered : MeteorCount;
            float turn = (float)rng.NextDouble() * MathX.Tau;
            for (int i = 0; i < n; i++)
            {
                V2 at = i == 0 ? mid : ClampToArena(mid + V2.FromAngle(turn + MathX.Tau * i / (n - 1)) * MeteorSpread * (0.8f + 0.3f * (float)rng.NextDouble()), MeteorCallR * 0.5f);
                var z = AddZone(ZoneKind.MeteorCall, p, at, MeteorCallR, MeteorFirstFall + (mastered ? MeteorNextMastered : MeteorNextFall) * i);
                z.Aim = ((float)rng.NextDouble() - 0.5f);
            }
        }

        /// TickZones, as its time runs out: the fist punches up through everyone over it and stays as a pillar.
        void MeteorLands(Zone z)
        {
            foreach (var e in FoesInCircle(z.Pos, z.Radius, by: z.Owner))
                HurtEnemy(e, MeteorCallDamage * z.DmgMult, z.Owner);
            BroadcastFx(FxKind.Boom, z.Pos, new Rgba(1f, 0.6f, 0.3f), z.Radius, 0.45f, Sfx.MeteorImpact);
            Player p;
            if (Players.TryGetValue(z.Owner, out p))
            {
                var pillar = AddZone(ZoneKind.CaveInPillar, p, z.Pos, CaveInR, CaveInTime);
                pillar.Aim = z.Pos.X * 0.1f;  // its turn (the look)
            }
        }
    }
}
