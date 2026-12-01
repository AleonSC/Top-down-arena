using System;

namespace Arena
{
    /// The smart bot with a move swap card (Docs/MoveSwaps.md step 6; BotDodge.cs and BotParry.cs hand over to these):
    /// - Phase Shift: when a hit it can't walk out of is about to land (its best step over its nerve, a hit within the ghost's
    ///   time), it turns to a ghost where it stands, kept to its skill's gap like the Dodge.
    /// - Grapple: not an escape. Calm enough (danger under its nerve), it hooks a light enemy 120 px to the hook's reach away,
    ///   to yank it in and stun it; never a heavy one or a boss (that would reel it into them).
    /// - Bubble: raised when a hit is coming and it's in some danger, held while shots are inside the dome, dropped when worn thin.
    /// - Maelstrom: raised when shots are coming near; held while it catches them; with the ring full, or nothing more coming,
    ///   it turns to the nearest enemy and lets go.
    public partial class Game
    {
        float botGrappleAim = float.NaN;  // the angle a bot's next Grapple flies along (LocalGrapple)
        float botMaelLetGo = -1f;         // botParryHeld when a Maelstrom bot decided to let go (-1: not yet)

        bool BotPhase(Player me, float nerve, float gap)
        {
            if (botWalkDanger < nerve || botClock - botLastDodge < gap || !FirstHit(me, PhaseTime * 0.7f, out _, out _, out _))
                return false;
            botLastDodge = botClock;
            BotDodges++;
            return true;
        }

        void BotGrapple(Player me, float nerve, float gap, ref bool dodge)
        {
            if (BotDanger >= nerve || botClock - botLastDodge < gap * 1.5f)
                return;
            var e = NearestEnemy(me.Pos, x => !x.Dormant && !Heavy(x) && x.Pos.FartherThan(me.Pos, 120f), GrappleRange - 30f, me.Id);
            if (e == null || NearSolid((me.Pos + e.Pos) * 0.5f, 6f))
                return;
            botGrappleAim = (e.Pos - me.Pos).Angle;
            dodge = true;
            botLastDodge = botClock;
            BotDodges++;
        }

        bool ThreatWithin(Player me, float r)
        {
            foreach (var b in botThreats)
                if (Bullets.ContainsKey(b.Id) && b.Pos.CloserThan(me.Pos, r))
                    return true;
            return false;
        }

        bool WantBubble(Player me, float nerve, bool wasUp)
        {
            bool hit = FirstHit(me, wasUp ? BotParryLook : 0.3f, out _, out _, out _);
            if (wasUp)
                return me.ParryHp >= ParryMax(me) * BotParryLetGo && (hit || ThreatWithin(me, BubbleRadius + 10f) || botParryHeld < 0.2f);
            return hit && BotDanger >= nerve * 0.5f && me.ParryHp >= ParryMax(me) * 0.4f;
        }

        bool WantMaelstrom(Player me, bool wasUp)
        {
            bool coming = ThreatWithin(me, MaelstromPull + 80f);
            if (!wasUp)
            {
                botMaelLetGo = -1f;
                return coming;
            }
            bool full = me.MaelstromN >= MaelstromCap, idle = !coming && botParryHeld > 0.3f;
            if (!full && !idle)
                return true;
            if (me.MaelstromN == 0)
                return false;
            var e = NearestEnemy(me.Pos, by: me.Id);
            if (e != null)
                botParryFace = (e.Pos - me.Pos).Angle;  // turn to it, then let go
            if (botMaelLetGo < 0f)
                botMaelLetGo = botParryHeld;
            return botParryHeld - botMaelLetGo < 0.2f;
        }
    }
}
