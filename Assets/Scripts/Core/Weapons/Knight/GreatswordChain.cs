using System;

namespace Arena
{
    /// The Greatsword's chain, Runaway: a sword too heavy to stop drags you along (its Alt, Skewer and Hurl, is GreatswordSkewer.cs).
    ///   - Chain (FireGreatsword): Heave, Topple, Rebound, Mill, Whirl, Skyrip, Cartwheel, Crater, then round again. A press counts once the
    ///     step before has played (GreatMoves[..].Dur); GreatChainWindow after a step ends without one, the chain starts over.
    ///   - Fire rate plays the whole step faster (GreatRate): its length, its hits and its pose.
    ///   - Player.GreatStep (replicated) is the step that played last, a GreatMove; Player.Combo counts the swings above its low three bits (as
    ///     the Twin Blades' do), so every screen sees a new step and your own game moves you with it (LocalGreatStep).
    ///   - Skyrip throws them up (Launch.cs) long enough for the Cartwheel and the Crater to catch them there.
    /// The look is Game/Views/Models/GreatswordMoves.cs (the moves) and Game/GreatswordLook.cs.
    public partial class Game
    {
        /// A step of the chain, in the order they play; then the Alt, and its sword stuck in somebody too heavy to lift.
        public enum GreatMove : byte { None, Heave, Topple, Rebound, Mill, Whirl, Skyrip, Cartwheel, Crater, Skewer, Wrench }

        public struct GreatHit
        {
            public float T;                   // seconds from the press until it lands
            public float Arc, Reach;          // a sweep: degrees, px
            public float Circle, At;          // or a ring: its radius, how far ahead of you
            public float Mult;                // damage against the weapon's Damage
            public float Knock, Launch;
        }

        public struct GreatMoveDef
        {
            public string Name;
            public float Dur;                 // seconds before the next press counts
            public float Fwd, MoveTime;       // px your own game carries you along the aim, over this long
            public float Aloft;               // seconds you're off the floor, where nothing can hit you
            public GreatHit[] Hits;
        }

        static GreatHit GreatArc(float t, float arc, float reach, float mult, float knock, float launch = 0f) =>
            new GreatHit { T = t, Arc = arc, Reach = reach, Mult = mult, Knock = knock, Launch = launch };

        public const int GreatSteps = 8;
        public const float GreatReach = 155f, GreatChainWindow = 0.7f, GreatRateMax = 2.5f;
        public const float GreatWaveDmg = 45f;  // a sword wave off the Crater (an extra projectile each)

        /// Every move, by its GreatMove.
        public static readonly GreatMoveDef[] GreatMoves =
        {
            default(GreatMoveDef),
            new GreatMoveDef { Name = "Heave", Dur = 0.42f, Fwd = 26f, MoveTime = 0.12f, Hits = new[] { GreatArc(0.17f, 200f, GreatReach, 0.7f, 10f) } },
            new GreatMoveDef { Name = "Topple", Dur = 0.33f, Fwd = 22f, MoveTime = 0.1f, Hits = new[] { GreatArc(0.17f, 150f, GreatReach, 0.7f, 10f) } },
            new GreatMoveDef { Name = "Rebound", Dur = 0.27f, Fwd = 14f, MoveTime = 0.07f, Hits = new[] { GreatArc(0.1f, 180f, GreatReach, 0.6f, 8f) } },
            new GreatMoveDef { Name = "Mill", Dur = 0.46f, Fwd = 34f, MoveTime = 0.16f, Hits = new[] { GreatArc(0.12f, 140f, 150f, 0.55f, 6f), GreatArc(0.34f, 140f, 150f, 0.55f, 6f) } },
            new GreatMoveDef { Name = "Whirl", Dur = 0.6f, Fwd = 60f, MoveTime = 0.25f, Hits = new[] { GreatArc(0.14f, 360f, 158f, 0.45f, 4f), GreatArc(0.29f, 360f, 158f, 0.45f, 4f), GreatArc(0.43f, 360f, 158f, 0.45f, 4f) } },
            new GreatMoveDef { Name = "Skyrip", Dur = 0.32f, Fwd = 16f, MoveTime = 0.08f, Hits = new[] { GreatArc(0.14f, 120f, GreatReach, 0.8f, 1f, 1f) } },
            new GreatMoveDef { Name = "Cartwheel", Dur = 0.4f, Fwd = 50f, MoveTime = 0.2f, Aloft = 0.35f, Hits = new[] { GreatArc(0.24f, 110f, GreatReach, 0.9f, 1f) } },
            new GreatMoveDef { Name = "Crater", Dur = 0.9f, Hits = new[] { new GreatHit { T = 0.12f, Circle = 125f, At = 115f, Mult = 2.3f, Knock = 45f } } },
            new GreatMoveDef { Name = "Skewer and Hurl", Dur = SkewerDur, Fwd = 55f, MoveTime = 0.15f, Hits = new GreatHit[0] },
            new GreatMoveDef { Name = "Wrench", Dur = WrenchDur, Hits = new GreatHit[0] },
        };

        /// How fast this player's Greatsword moves play (1: as in GreatMoves).
        public float GreatRate(Player p) => Math.Max(0.5f, Math.Min(GreatRateMax, FireRate(p)));

        /// A new move: every screen sees the count go up.
        void StartGreatMove(Player p, GreatMove m)
        {
            p.GreatStep = (byte)m;
            p.GreatGap = 0f;
            p.Combo = (((p.Combo >> 3) + 1) & 31) << 3;  // (low bits 0: the Twin Blades' chain step stays clear)
        }

        /// Host: one press of the primary with the Greatsword (from FireKnightWeapon): the next step of the chain.
        void FireGreatsword(Player p, float aim, float dmg, int extra)
        {
            var m = (GreatMove)(p.GreatStep >= 1 && p.GreatStep < GreatSteps ? p.GreatStep + 1 : 1);
            var d = GreatMoves[(int)m];
            float rate = GreatRate(p);
            StartGreatMove(p, m);
            p.FireCd = d.Dur / rate;
            if (d.Aloft > 0f)
                p.InvulnT = Math.Max(p.InvulnT, d.Aloft / rate);
            foreach (var h in d.Hits)
            {
                bool ring = h.Circle > 0f;
                var s = GreatSwing(p, aim, h.Reach, h.Arc, p.Weapon.Damage * dmg * h.Mult, h.T / rate, m);
                s.Knock = h.Knock;
                s.Launch = h.Launch;
                s.NoFx = !ring;  // (the look draws the blade's own way through the air)
                s.Sound = Sfx.GreatSwing;
                if (!ring)
                    continue;
                s.Circle = MeleeReach(p, h.Circle);
                s.CircleAt = h.At;
                s.Waves = extra;
                s.WaveDmg = GreatWaveDmg * dmg;
            }
        }

        /// One hit of a move, landing `delay` seconds from the press.
        Swing GreatSwing(Player p, float aim, float reach, float arcDeg, float dmg, float delay, GreatMove m)
        {
            var s = NewSwing(p, aim, reach, arcDeg, dmg);
            s.Delay = delay;
            s.Great = (byte)m;
            QueueSwing(s);
            return s;
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int greatCountSeen = -1;

        /// Each move carries you as it plays (the host counts them in Combo; a change in the count is a new one).
        void LocalGreatStep(Player me)
        {
            int count = me.Combo >> 3;
            if (greatCountSeen < 0 || me.Weapon.Id != WeaponId.Greatsword)
            {
                greatCountSeen = count;
                return;
            }
            if (count == greatCountSeen)
                return;
            greatCountSeen = count;
            var d = GreatMoves[Math.Min((int)me.GreatStep, GreatMoves.Length - 1)];
            if (d.Fwd == 0f || me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying || KatanaStriking)
                return;
            V2 dir = V2.FromAngle(me.Aim), to = ClampToArena(me.Pos + dir * d.Fwd, me.Def.BodyR);
            DashDir = dir;
            dashSpeed = d.Fwd / d.MoveTime;
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
        }
    }
}
