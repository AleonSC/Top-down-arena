using System;

namespace Arena
{
    /// The smart bot using the ground (Docs/BotAi.md steps 11-12): pits are danger (a fall takes it out of the fight),
    /// and a hurt bot takes cover from what it's fighting: behind a wall in the rooms (BotSees), or behind the Colossus's
    /// plates and pillars, which stop shots from both sides (Colossus.cs ColossusCoverStops). It still has to find a spot
    /// worth the walk: the cost is small, so it only wins where the danger map is otherwise even.
    public partial class Game
    {
        const float CoverHurt = 0.5f;   // below this share of its health a bot wants cover
        const float CoverCost = 0.35f;  // what being in the open costs it then

        /// A step into a pit (unless the bot floats over them).
        float PitDanger(V2 p, float hitR)
        {
            if (ActivePits.Length == 0)
                return 0f;
            return PitAt(p, hitR * 0.5f) >= 0 ? 3f : 0f;
        }

        /// Hurt: being in the open to the target costs a little, so it steps behind cover when there's some near.
        float CoverPlace(Player me, V2 p)
        {
            var e = botRoleTarget;
            if (e == null || me.Hp >= me.MaxHp * StyleCoverHurt || !(e.Def.IsBoss || e.Def.Heavy))
                return 0f;  // (from a boss or a heavy: in a crowd, a wall to hide behind is a corner to be caught in)
            var c = e.Type == EnemyType.Colossus ? e.Colossus : null;
            if (c != null && (c.Slabs.Count > 0 || c.Pillars.Count > 0))
                return ColCovered(c, e.Pos, p) ? 0f : CoverCost;
            if (RoomsOn && e.Pos.CloserThan(p, 700f))
                return BotSees(e.Pos, p) ? CoverCost : 0f;
            return 0f;
        }

        /// Is there a Colossus plate or pillar on the line from `from` to `p`?
        bool ColCovered(ColossusState c, V2 from, V2 p)
        {
            float d = from.DistanceTo(p);
            for (float t = 30f; t < d - 10f; t += 15f)
            {
                V2 q = from + (p - from) * (t / d);
                foreach (var s in c.Slabs)
                    if (InSlab(s, q, 4f))
                        return true;
                foreach (var pl in c.Pillars)
                    if (q.CloserThan(pl.Pos, PillarR))
                        return true;
            }
            return false;
        }

        /// Tests.
        public float BotCoverPlace(Player me, Enemy target, V2 p) { botRoleTarget = target; return CoverPlace(me, p); }
        public float BotPitDanger(V2 p, float hitR) => PitDanger(p, hitR);
    }
}
