using System;

namespace Arena
{
    /// Legion (DPS Summoner's ultimate), Blood Moon: a pack of wolves and bats circles you, then is let loose, faster than normal; your other
    /// minions frenzy. Mastered: a bigger pack.
    public partial class Game
    {
        /// Its entry (UltimateAbilities, Ultimates.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef LegionDef() => new AbilityDef
        {
            Id = AbilityId.Legion, Kit = Kit.Summoner, Role = Role.Dps, Choice = AbilityDef.Ult,
            Name = "Legion", Cooldown = 70f, Desc = "A blood moon: wolves and bats circle you, you run faster and your minions frenzy.",
            Capstone = "Summons 7 wolves and 7 bats.",
        };

        const int LegionPack = 4, LegionPackMastered = 7;  // of each
        const float LegionTime = 10f;
        public const float LegionRing = 46f, LegionHold = 1.1f, LegionSpeed = 1.4f;  // the pack circles you, then runs 40% faster

        void CastLegion(Player p, bool cap)
        {
            int pack = cap ? LegionPackMastered : LegionPack;
            for (int i = 0; i < pack; i++)
            {
                float a = MathX.Tau * i / pack;
                var w = SpawnMinion(MinionKind.Wolf, p, p.Pos + V2.FromAngle(a) * LegionRing, LegionTime);
                var b = SpawnMinion(MinionKind.Bat, p, p.Pos + V2.FromAngle(a + 0.5f) * (LegionRing * 0.65f), LegionTime);
                w.NoFrenzy = b.NoFrenzy = true;  // the pack has its own speed-up
                w.Hold = b.Hold = LegionHold;
                w.Ang = a;
                b.Ang = a + 0.5f;
            }
            p.LegionT = LegionTime;
            p.FrenzyT = Math.Max(p.FrenzyT, LegionTime);  // your other minions frenzy
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(1f, 0.3f, 0.3f), 140f, 0.5f, Sfx.LegionHowl);
        }
    }
}
