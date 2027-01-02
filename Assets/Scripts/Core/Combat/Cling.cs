using System;

namespace Arena
{
    /// A move that carries somebody off, on somebody too heavy to carry (a boss, a Heavy, anything planted: Anchors): they stay, and the move takes you to them instead.
    ///   - Mag Dump (MagDump.cs): you hang on it while you unload, then flip off it.
    ///   - Skewer and Hurl (GreatswordSkewer.cs): the sword sticks fast in it; you brace against it, wrench the blade out and leap off.
    ///   - Hook & Haul (Lance.cs): the lance holds and hauls you to it, shield first.
    /// Here is what they share, in your own game: going where it goes (Hanging: nothing shoves you off, no pit takes you) and the leap backward off it (LeapingOff).
    public partial class Game
    {
        /// Too heavy to carry, so whoever grabs it goes to it (never a player's stand-in). The same on every screen.
        public static bool Anchors(Enemy e) => e.Stand == null && StaysDown(e);

        /// Is your own player holding on to somebody too heavy to move?
        public bool Hanging => MagRiding || GreatHanging || HookFlying;

        float offT = -1f, offFar, offTime;  // s into the leap off one, under 0: not in it
        V2 offDir;
        public bool LeapingOff => offT >= 0f;

        /// Every tick, before you're moved (Game.cs).
        void LocalCling(Player me, ref V2 move, float dt)
        {
            if (LeapingOff)
            {
                TickLeapOff(me, dt);
                return;
            }
            LocalMagRide(me, ref move, dt);
            LocalGreatHold(me, ref move, dt);
            LocalHookFly(me, ref move, dt);
        }

        /// Off it, backward (the way `side` points): to one side if that is a pit or a wall. Nothing hits you till you land.
        void LeapOff(Player me, V2 side, float far, float time)
        {
            V2 way = side;
            for (int i = 0; i < 7; i++)
            {
                V2 dir = side.Rotated(0.5f * ((i + 1) / 2) * (i % 2 == 0 ? -1f : 1f));
                V2 to = ClampToArena(me.Pos + dir * far, me.Def.BodyR);
                if (VoidAt(to) < 0 && to.DistanceTo(me.Pos) > far * 0.7f && !WallBetween(ActiveLayout, ShiftWallsNow, me.Pos, to))
                {
                    way = dir;
                    break;
                }
            }
            DashDir = offDir = way;
            offFar = far; offTime = time; offT = 0f;
            dashSpeed = far / time * 1.8f;
            DashT = time;
            kickDash = false;
            me.InvulnT = Math.Max(me.InvulnT, time);
        }

        void TickLeapOff(Player me, float dt)
        {
            offT += dt;
            float f = offT / offTime;
            bool mine = DashDir.DistanceTo(offDir) < 0.01f;
            if (!mine || DashT <= 0f || me.Downed || me.StunT > 0f)  // (landed, cut short, or another dash has taken over)
            {
                if (mine)
                    DashT = 0f;
                offT = -1f;
            }
            else
                dashSpeed = offFar / offTime * (0.6f + 1.2f * (1f - f) * (1f - f));  // (off it fast)
        }
    }
}
