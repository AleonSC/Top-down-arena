using System;
using System.Collections.Generic;

namespace Arena
{
    /// What your Dodge key does (Docs/MoveSwaps.md): the plain Dodge, or a Very Rare card's swap.
    public enum DodgeKind : byte { Dodge, PhaseShift, Grapple }

    /// What your Parry key does: the plain shield, or a Very Rare card's swap.
    public enum ParryKind : byte { Shield, Bubble, Maelstrom }

    /// Move swaps (Docs/MoveSwaps.md): Very Rare cards that replace the Dodge or the Parry on the same key. One swap per move
    /// (Upgrades.Available); the cards for the old move leave the pool (UpgradeDef.ShieldCard). Every machine knows a
    /// player's swaps from their cards (Stats.Dodge, Stats.Parry).
    ///   Phase Shift (Dodge): no dash; you turn ghostly where you stand for PhaseTime: shots and blows pass through you
    ///   (InvulnT), you walk at PhaseSlow and can't shoot. PhaseCd cooldown (a Ninja's shorter, like the Dodge). No wall kick;
    ///   holding the key still starts a sprint. Player.PhaseShiftT (replicated) draws it.
    ///   Bubble (Parry): a dome all round you instead of the arc. Enemy shots inside it fly at BubbleSlow (every game,
    ///   MoveBullets); one that still reaches you hits the dome instead (BubbleSoak, then it breaks); melee enemies are
    ///   pushed out of it. No perfect parry, full move speed, no shooting. Red aimed shots go straight through.
    public partial class Game
    {
        public const float PhaseTime = 0.6f, PhaseCd = 1.6f, PhaseSlow = 0.5f;
        public const float BubbleRadius = 70f, BubbleSoak = 60f, BubbleSlow = 0.25f;

        public static bool Phased(Player p) => p.PhaseShiftT > 0f && !p.Downed;

        /// This player's Dodge cooldown (the class's, longer for Phase Shift).
        public static float DodgeCdOf(Player p) => Defs.KitDodgeCd(p.Kit) * (p.Stats.Dodge == DodgeKind.PhaseShift ? PhaseCd / DodgeCd : p.Stats.Dodge == DodgeKind.Grapple ? GrappleCd / DodgeCd : 1f);

        public static bool Bubbled(Player p) => p.Stats.Parry == ParryKind.Bubble;

        /// The Bubble is up: its dome slows shots and stops blows.
        public static bool BubbleOn(Player p) => p.ParryActive && Bubbled(p);

        /// Your own game: the Phase Shift instead of the Dodge's dash (Dodge.cs, LocalDodge).
        void StartPhase(Player me)
        {
            me.PhaseShiftT = PhaseTime;
            me.InvulnT = Math.Max(me.InvulnT, PhaseTime);
            me.HitGraceT = 0f;
            AddFx(FxKind.Ring, me.Pos, PhaseInk, 30f, 0.3f);
            Sounds.Add(Sfx.PhaseShift);  // your own screen only, like the Dodge's swish
        }

        /// Can this card join an offer, given the cards taken? One Dodge swap and one Parry swap a run; the shield's own
        /// cards (Wide Guard, Riposte, Counterstance, Light Guard) leave once you hold a Parry swap.
        public static bool SwapAvailable(UpgradeDef u, List<int> taken)
        {
            bool dodgeSwap = u.Name == "Phase Shift" || u.Name == "Grapple", parrySwap = u.Name == "Bubble" || u.Name == "Maelstrom";
            if (!dodgeSwap && !parrySwap && !u.ShieldCard)
                return true;
            var s = new Stats();
            foreach (int t in taken)
                if (Upgrades.All[t].Apply != null && (Upgrades.All[t].Name == "Phase Shift" || Upgrades.All[t].Name == "Grapple" || Upgrades.All[t].Name == "Bubble" || Upgrades.All[t].Name == "Maelstrom"))
                    Upgrades.All[t].Apply(s);
            if (dodgeSwap)
                return s.Dodge == DodgeKind.Dodge;
            return s.Parry == ParryKind.Shield;
        }

        public static readonly Rgba PhaseInk = new Rgba(0.72f, 0.55f, 1f);
        public static readonly Rgba BubbleInk = new Rgba(0.5f, 0.9f, 1f);

        readonly List<Player> bubbles = new List<Player>();

        /// Every game, before moving shots: the Bubbles up now.
        void PrepareBubbles()
        {
            PrepareMaelstroms();  // (Maelstrom.cs)
            bubbles.Clear();
            foreach (var p in Players.Values)
                if (BubbleOn(p))
                    bubbles.Add(p);
        }

        /// An enemy shot's speed share from the Bubbles: BubbleSlow inside one, else 1. Red aimed shots aren't slowed.
        float BubbleShotSpeed(Bullet b)
        {
            if (bubbles.Count == 0 || !Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind))
                return 1f;
            foreach (var p in bubbles)
                if (b.Pos.CloserThan(p.Pos, BubbleRadius))
                    return BubbleSlow;
            return 1f;
        }

        /// Host: a shot reaching the body of someone in a Bubble hits the dome instead (ShieldsStop, Combat.cs).
        bool BubbleStops(Player p, Bullet b)
        {
            if (!BubbleOn(p) || Defs.Unblockable(b.Kind) || !Enters(b, p.Pos, p.Def.HitR + 4f))
                return false;
            scratchIds.Add(b.Id);
            ParryHit(p, b.Dmg, b.Pos);
            return true;
        }
    }
}
