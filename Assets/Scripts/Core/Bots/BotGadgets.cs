using System;

namespace Arena
{
    /// The smart bot's gadgets (Docs/BotAi.md step 10; Gadgets.cs): it uses the one in its hand the way a person would.
    /// Timed ones are switched on while they help and off after, so their time isn't wasted: the Magnet between waves,
    /// the Energy Drink to get out of trouble or close a long way, the Shield Generator under a hail of shots, the Cloak
    /// when hurt and in danger, the Overclock Chip on a boss. The Medkit when hurt, the EMP under a hail or a crowd, and
    /// the throwables (Grenade, Smoke Bomb, Gas, Incendiary, Land Mine) lobbed at a crowd or the boss in throwing range.
    /// (Abilities that place things already land where they help: cover along the aim, turrets at the feet, mines and
    /// totems on the target.)
    public partial class Game
    {
        float botGadgetT;  // the bot's clock at its last gadget tap

        /// From the bot block in Game.cs, every tick.
        void BotGadget(Player me)
        {
            if (me.Downed || botT - botGadgetT < 0.6f)
                return;
            if (CanHoldGadget(me) && MyGadgetInReach != null)  // standing by a floor gadget with room for it: Interact (Scrap.cs)
            {
                PickUpGadget();
                botGadgetT = botT;
                return;
            }
            if (me.Gadget == GadgetId.None)
                return;
            var g = me.Gadget;
            var e = botRoleTarget;
            int incoming = IncomingShots(me, 0.5f);
            bool danger = BotDanger > 2f;
            bool hurt = me.Hp < me.MaxHp * 0.45f;
            if (GadgetTimed(g))
            {
                bool want;
                switch (g)
                {
                    case GadgetId.Magnet: want = State == MatchState.Intermission; break;
                    case GadgetId.EnergyDrink: want = danger || e != null && e.Pos.FartherThan(me.Pos, 500f); break;
                    case GadgetId.ShieldGenerator: want = incoming >= 4 || danger || me.GadgetOn && incoming > 0; break;
                    case GadgetId.Cloak: want = me.Hp < me.MaxHp * 0.35f && (danger || incoming > 0); break;
                    default: want = e != null && e.Def.IsBoss && e.Pos.CloserThan(me.Pos, 650f); break;  // the Overclock Chip
                }
                if (want != me.GadgetOn)
                    TapGadget(me.Pos);
                return;
            }
            if (g == GadgetId.Medkit)
            {
                if (hurt)
                    TapGadget(me.Pos);
                return;
            }
            if (g == GadgetId.Emp)
            {
                if (incoming >= 6 || EnemiesNear(me.Pos, 150f) >= 3)
                    TapGadget(me.Pos);
                return;
            }
            if (Throwable(g) && e != null && e.Pos.CloserThan(me.Pos, GadgetThrowRange) && e.Pos.FartherThan(me.Pos, 80f)
                && (e.Def.IsBoss || EnemiesNear(e.Pos, 120f) >= 3 || g == GadgetId.SmokeBomb && danger))
                TapGadget(e.Pos);
        }

        void TapGadget(V2 at)
        {
            botGadgetT = botT;
            BotGadgetUses++;
            UseGadget(at);
        }

        public int BotGadgetUses;  // taps (tests)
    }
}
