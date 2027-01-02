using System;

namespace Arena
{
    public partial class Player
    {
        public float DodgeWinT;      // host: seconds left in which a hit landing makes this dodge a perfect one
        public V2 DodgeSpot;         // host: where the dodge started
        public int PerfectDodges;    // your own game (and the host's copy): perfect dodges made, counted up
    }

    public partial class Enemy
    {
        public float OpenT;          // host: seconds left open after a perfect parry (ParryOpenMult damage)
        public float OpenGapT;       // host: a boss can't be opened again until this runs out
        public bool Open;            // replicated: OpenT > 0 (the cracked ring round it: Game/SkillLook.cs)
    }

    /// Timing payoffs (Docs/SkillRewards.md).
    /// Perfect dodge: a Dodge started no more than PerfectDodgeTime before a hit lands. The host watches the first moments of
    /// every dodge: an enemy shot, a leap, a rush or a swing that reaches the player, or the spot they just left, makes it a
    /// perfect one (once a dodge). It gives the dodge back at once (the same free dodge a wall kick gives) and takes
    /// PerfectDodgeUlt seconds off the ultimate. The free dodge can't be a perfect one, so they don't chain; nor can
    /// Phase Shift or the Grapple.
    /// Perfect parry: the attacker is left open: it takes ParryOpenMult damage from everyone for ParryOpenTime (a boss at most once every
    /// ParryOpenTime + BossOpenGap). It doesn't stack with a boss's or an enemy's own open window.
    public partial class Game
    {
        public const float PerfectDodgeTime = 0.12f, PerfectDodgeUlt = 2f, PerfectDodgeFxTime = 0.45f;
        public const float ParryOpenTime = 2f, ParryOpenMult = 1.5f, BossOpenGap = 4f;

        // --- Perfect dodge ---------------------------------------------------------------------------------------------

        /// Host: a dodge started at `from`. `free`: the one a wall kick or a perfect dodge gave back.
        static void OpenDodgeWindow(Player p, V2 from, bool free)
        {
            p.DodgeWinT = free ? 0f : PerfectDodgeTime;
            p.DodgeSpot = from;
        }

        /// Host, from the enemy-bullet loop: shot b passes the player, or crosses the spot they just left. `r`: the hit distance.
        void DodgedShot(Player p, Bullet b, float r)
        {
            if (p.DodgeWinT > 0f && (b.Pos.DistanceSq(p.Pos) < r * r || b.Pos.DistanceSq(p.DodgeSpot) < r * r))
                LandPerfectDodge(p);
        }

        /// Host: a leap, rush or blast within `reach` of `at` lands this tick.
        void DodgedStrike(Player p, V2 at, float reach)
        {
            if (p.DodgeWinT > 0f && (p.Pos.CloserThan(at, reach) || p.DodgeSpot.CloserThan(at, reach)))
                LandPerfectDodge(p);
        }

        /// Host: a swing or bite lands this tick on everyone in a cone `half` either side of `face`.
        void DodgedCone(V2 from, float face, float half, float reach)
        {
            foreach (var p in Players.Values)
                if (p.DodgeWinT > 0f && !p.Downed && (InCone(from, face, half, reach, p.Pos, p.Def.HitR) || InCone(from, face, half, reach, p.DodgeSpot, p.Def.HitR)))
                    LandPerfectDodge(p);
        }

        void LandPerfectDodge(Player p)
        {
            p.DodgeWinT = 0f;
            if (p.Downed || !Battle)
                return;
            p.Run.PerfectDodges++;
            AddFlow(p, FlowPerfect);
            if (p.Id != MyId)
                RewardDodge(p);  // (the host's copy; a guest's own game does its own when the effect arrives: GameNet.cs)
            // Pos: the spot they left (the afterimage stands there); Pos2: whose it is.
            BroadcastFx(FxKind.PerfectDodge, p.DodgeSpot, new V2(p.Id, p.Aim), p.Def.Color, 0f, PerfectDodgeFxTime, Sfx.PerfectDodge);
            if (p.Id == MyId)
                RewardDodge(p);
        }

        /// The dodge back and the ultimate's share: on that player's own game, and the host's copy of them.
        void RewardDodge(Player p)
        {
            p.PerfectDodges++;
            CutUlt(p, PerfectDodgeUlt);
            if (p.Id != MyId)
                return;
            dodgeCd = 0f;
            kickFreeT = Defs.KitDodgeCd(p.Kit);
        }

        /// Takes `seconds` off a player's ultimate recharge (Graze, a perfect dodge).
        static void CutUlt(Player p, float seconds)
        {
            var s = p.Slots[Upgrades.UltSlot];
            if (s.Id != AbilityId.None && s.Charges < s.MaxCharges && s.Timer > 0f)
                s.Timer = Math.Max(0f, s.Timer - seconds);
        }

        // --- Open after a perfect parry --------------------------------------------------------------------------------

        /// Host: a perfect parry caught this enemy's attack.
        void OpenUp(Enemy e)
        {
            if (e == null || e.Hp <= 0f || e.Stand != null)
                return;
            if (e.Def.IsBoss)
            {
                if (e.OpenGapT > 0f)
                    return;
                e.OpenGapT = ParryOpenTime + BossOpenGap;
            }
            e.OpenT = ParryOpenTime;
        }

        /// Host: the enemy that fired this shot, if it's still up.
        Enemy ShooterOf(Bullet b)
        {
            Enemy e;
            return b.ShooterId != 0 && Enemies.TryGetValue(b.ShooterId, out e) ? e : null;
        }

        /// Is it in an open window of its own (a boss's, a Hook Thrower's, a broken shield)? Those count 1.5x already.
        bool OwnWindow(Enemy e) => ColossusDazed(e) || DuelOpen(e) || EclipseExposed(e) || HookIsOpen(e) || RiotShieldBroken(e)
            || WardenExposed(e) || WardenShieldBroken(e) || e.Type == EnemyType.RiotCaptain && e.Phase == CapDazed;

        float OpenedMult(Enemy e) => e.OpenT > 0f && !OwnWindow(e) ? ParryOpenMult : 1f;

        /// Host, each tick, for each enemy.
        static void TickOpen(Enemy e, float dt)
        {
            e.OpenT = Math.Max(0f, e.OpenT - dt);
            e.OpenGapT = Math.Max(0f, e.OpenGapT - dt);
        }
    }
}
