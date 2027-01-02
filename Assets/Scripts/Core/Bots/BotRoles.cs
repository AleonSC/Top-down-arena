using System;

namespace Arena
{
    /// The smart bot playing its role in a team (Docs/BotAi.md step 5): a Tank stands between what it's fighting and
    /// the team, so it's the one in the way; the others stay behind the Tank rather than in front of it; and the team
    /// focuses: a bot prefers the enemy a teammate is already aiming at, and the one closest to dying. (Healers
    /// already heal the most hurt first: BotAllies, MoreHurt.) One bot goes to a downed ally, not all of them (ReviverFor).
    /// Around people (step 8): out of their line of fire, with them between fights, their healing orbs left to them.
    public partial class Game
    {
        const float FocusPull = 120f;  // px nearer an enemy counts for each teammate aiming at it
        const float LaunchFocus = 400f;  // ...and for one up in the air, in reach
        Enemy botRoleTarget;           // what the bot's fighting this tick (BotTargets), for RolePlace

        /// Teammates aiming at e (their aim point on it), so the team piles onto one enemy.
        int TeamFocusOn(Player me, Enemy e)
        {
            int n = 0;
            foreach (var q in Players.Values)
                if (q.Id != me.Id && !q.Downed && q.AimAt.CloserThan(e.Pos, e.Radius + 30f))
                    n++;
            return n;
        }

        /// How a bot rates a regular enemy as its target (lower is better): its distance, nearer for one that's hurt
        /// and for one the team is already on (among those in reach).
        float FocusScore(Player me, Enemy e, float d)
        {
            float hp = e.MaxHp > 0f ? Math.Max(0f, Math.Min(1f, e.Hp / e.MaxHp)) : 1f;
            if (d > WeaponRange(me) + e.Radius + 40f)
                return d;  // out of reach: just as far as it is (the bot doesn't walk off after a focused one through a crowd)
            return d * (0.7f + 0.3f * hp) - FocusPull * TeamFocusOn(me, e) - (Airborne(e) ? LaunchFocus : 0f);  // (thrown in the air: every hit counts for more, Launch.cs)
        }

        /// Where the bot stands for its role: a Tank on the team's side of its target (between the two), the others
        /// not in front of the Tank. Added to PlaceCost.
        float RolePlace(Player me, V2 p)
        {
            var e = botRoleTarget;
            if (e == null || !(e.Def.IsBoss || e.Def.Heavy))
                return 0f;  // a line to hold against a boss or a heavy, not round every enemy in a crowd
            V2 team = V2.Zero;
            int n = 0;
            Player tank = null;
            foreach (var q in Players.Values)
            {
                if (q.Id == me.Id || q.Downed)
                    continue;
                team += q.Pos;
                n++;
                if (q.Role == Role.Tank && (tank == null || q.Pos.DistanceSq(e.Pos) < tank.Pos.DistanceSq(e.Pos)))
                    tank = q;
            }
            if (n == 0)
                return 0f;
            if (me.Role == Role.Tank)
            {
                V2 toTeam = team / n - e.Pos;
                if (toTeam.LengthSq < 100f)
                    return 0f;
                float off = Math.Abs(MathX.WrapPi((p - e.Pos).Angle - toTeam.Angle));
                return 0.3f * off / MathX.Pi;  // round the far side of the target costs up to 0.3
            }
            if (tank != null && p.CloserThan(e.Pos, tank.Pos.DistanceTo(e.Pos) - 30f))
                return 0.2f;  // in front of the Tank
            return 0f;
        }

        /// Revives (Docs/BotAi.md step 6): a downed ally doesn't bleed out, so the whole team needn't drop the fight for
        /// them. The bot nearest them goes; another bot that's nearer leaves it to that one (a person nearer doesn't
        /// count: they may not be going). Null when someone else has it.
        Player ReviverFor(Player me, Player downed)
        {
            if (downed == null)
                return null;
            if (BotStyle == BotStyle.Support)
                return downed;  // a Support bot always goes (BotPersonality.cs)
            float mine = downed.Pos.DistanceTo(me.Pos);
            foreach (var q in Players.Values)
                if (q.Id != me.Id && q.Id != downed.Id && q.IsBot && !q.Downed && downed.Pos.DistanceTo(q.Pos) < mine - 40f)
                    return null;
            return downed;
        }

        // --- Playing around people (Docs/BotAi.md step 8) ---------------------------------------------------------------

        /// A teammate played by a person (IsBot comes with every snapshot).
        static bool Human(Player q) => !q.IsBot;

        /// Standing in the line of fire of a person who's shooting (from them to where they aim, out to 520 px) costs, so the
        /// bot steps out of it.
        float HumanPlace(Player me, V2 p)
        {
            float c = 0f;
            foreach (var q in Players.Values)
            {
                if (q.Id == me.Id || q.Downed || !(q.Firing || q.FiringSeen) || !Human(q) || q.Pos.FartherThan(p, 560f))
                    continue;
                V2 aim = q.AimAt - q.Pos;
                if (aim.LengthSq < 400f)
                    continue;
                V2 end = q.Pos + aim.Normalized() * 520f;
                if (p.DistanceToSegment(q.Pos + aim.Normalized() * 30f, end) < me.Def.HitR + 22f)
                    c += 0.4f;
            }
            return c;
        }

        /// Between waves, with nothing to fight or scout: stay with the nearest person rather than the arena's middle.
        bool FollowHuman(Player me, ref V2 anchor, ref float pref)
        {
            if (State != MatchState.Intermission || me.Hp < me.MaxHp * 0.7f)
                return false;  // only in the break between waves, and not while it wants healing (orbs, zones)
            Player lead = null;
            foreach (var q in Players.Values)
                if (q.Id != me.Id && !q.Downed && Human(q) && (lead == null || q.Pos.DistanceSq(me.Pos) < lead.Pos.DistanceSq(me.Pos)))
                    lead = q;
            if (lead == null)
                return false;
            anchor = lead.Pos;
            pref = 150f;
            return true;
        }

        /// A healing orb a person nearer to it needs more (lower health share) is left for them.
        bool OrbForSomeoneElse(Player me, V2 orb)
        {
            float mine = me.Hp / Math.Max(1f, me.MaxHp), d = orb.DistanceTo(me.Pos);
            foreach (var q in Players.Values)
                if (q.Id != me.Id && !q.Downed && Human(q) && q.Hp / Math.Max(1f, q.MaxHp) < mine && orb.DistanceTo(q.Pos) < d)
                    return true;
            return false;
        }

        public float BotHumanPlace(Player me, V2 p) => HumanPlace(me, p);
        public bool BotLeavesOrb(Player me, V2 orb) => OrbForSomeoneElse(me, orb);

        /// The nearest teammate still standing, or null.
        Player NearestTeammate(Player me)
        {
            Player near = null;
            foreach (var q in Players.Values)
                if (q.Id != me.Id && !q.Downed && (near == null || q.Pos.DistanceSq(me.Pos) < near.Pos.DistanceSq(me.Pos)))
                    near = q;
            return near;
        }

        /// Tests: the same answers the bot uses.
        public float BotFocusScore(Player me, Enemy e) => FocusScore(me, e, e.Pos.DistanceTo(me.Pos));
        public float BotRolePlace(Player me, Enemy target, V2 p) { botRoleTarget = target; return RolePlace(me, p); }
        public bool BotRevives(Player me, Player downed) => ReviverFor(me, downed) != null;
    }
}
