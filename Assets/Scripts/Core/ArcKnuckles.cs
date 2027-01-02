using System;
using System.Collections.Generic;

namespace Arena
{
    /// What an Arc Knuckles player is doing (Player.KnuckleMove), and what a hit of theirs was (FxKind.KnuckleHit). Sent as a byte.
    public enum KnuckleMove : byte
    {
        None, Jab, Cross, Hook, Uppercut, Flurry, Hammer,  // Sky Breaker, in order
        ChainFist, Reel, Drag, Return,               // Chain Fist: flying out, pulling them in, pulling you to them, coming back empty
        Haymaker, Counter,
        FlurryEnd, Thrown,                           // (hits only: the Flurry's last punch; an enemy a Haymaker threw landing on something)
    }

    /// The Arc Knuckles (DPS Knight, the fourth weapon: Choice 3; Docs/ArcKnuckles.md).
    ///   - Fire: Sky Breaker, a move a click, or held: Jab, Cross, Hook, Rising Uppercut (the group goes up in the air and you with them),
    ///     Air Flurry (five punches up there), Meteor Hammer (both fists into the floor). KnuckleIdle without a move and it starts over;
    ///     the last two need you in the air (Player.KnuckleAir), so landing starts it over too. Up there you stay over the same spot (KnuckleHangs).
    ///   - Alt: Chain Fist and its Haymaker (ArcKnucklesChain.cs), at any point in the combo, up there too; the combo keeps its place.
    ///   - Parry: raising it takes back a punch still winding up and starts the combo over (ResetAttackChains). A perfect parry with the
    ///     Counter Hammer card arms it (Player.KnuckleArmed): the next click is a gold ground slam. It fades after KnuckleArmTime unused.
    /// The host lands the blows (pendingSwings); every screen moves the body from KnuckleMove and KnuckleCount (Game/Views/Models/KnuckleMoves.cs).
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef ArcKnucklesDef() => new WeaponDef
        {
            Damage = 22f, FireInterval = 0.24f, Reach = 80f,
            Id = WeaponId.ArcKnuckles, Kit = Kit.Knight, Role = Role.Dps, Choice = 3, Melee = true,
            BotAlt = ArcKnucklesBotAlt,
            Name = "Arc Knuckles",
            Desc = "Primary Fire: Sky Breaker: jab, cross, hook, an uppercut that takes the group up in the air with you, a flurry up there, then both fists down like a meteor.\n\nAlternative Fire: Chain Fist, any time, even in mid-air: your gauntlet flies out on its chain and reels an enemy in (or you, to a heavy one). Your next punch throws it through the others. Kill what you caught and half the cooldown comes back.",
            ExtraDesc = "+1 aftershock: the Meteor Hammer and the Counter Hammer slam again 0.2 s later, 40 px farther out (60% damage)",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef ArcKnucklesCard() => new UpgradeDef { Kind = CardKind.WeaponMod, ShieldCard = true, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.ArcKnuckles }, MaxStacks = 1, Name = "Counter Hammer", Desc = "A perfect parry arms the Arc Knuckles' Counter Hammer: your next click is a gold slam that knocks back and stuns",
            Apply = s => s.CounterHammer = true };

        /// Another (KnightCards, Knight.cs).
        static UpgradeDef ArcKnucklesCard2() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.ArcKnuckles }, MaxStacks = 2, Name = "Live Wire", Desc = "Chain Fist reaches 25% farther, and the Meteor Hammer and Counter Hammer stun 0.3 s longer",
            Apply = s => { s.KnuckleChainMult += 0.25f; s.KnuckleStunBonus += 0.3f; } };

        public static readonly Rgba ArcBlue = new Rgba(0.48f, 0.83f, 1f), ArcGold = new Rgba(1f, 0.82f, 0.29f);
        public const int KnuckleSteps = 6, FlurryPunches = 5;
        /// Each step of the combo: how long until the next, and when its blow lands (the Flurry: its first punch, then every FlurryGap).
        public static readonly float[] KnuckleDur = { 0.2f, 0.24f, 0.26f, 0.42f, 0.4f, 0.55f };
        public static readonly float[] KnuckleLand = { 0.06f, 0.08f, 0.09f, 0.15f, 0.04f, 0.2f };
        public const float FlurryGap = 0.08f;
        /// Their shares of the weapon's damage (the Flurry's: a punch, its last).
        public const float KnuckleJabMult = 0.7f, KnuckleCrossMult = 0.9f, KnuckleHookMult = 1f, KnuckleUpperMult = 1.3f, FlurryMult = 0.36f, FlurryEndMult = 0.9f, KnuckleHammerMult = 2.4f;
        /// Where they land: a jab's, a cross's and a hook's arc; how far ahead the others are centred, and how far round that they reach.
        public const float KnuckleArc = 80f, KnuckleAhead = 44f, KnuckleUpperR = 62f, FlurryR = 58f, KnuckleHammerR = 118f;
        public const float KnuckleHammerKnock = 40f, KnuckleHammerStun = 0.4f;
        /// In the air: how long the Uppercut throws them up, how long you hang there after a move, when a Flurry punch keeps one up that's coming down, and for how long.
        public const float KnuckleUpperAir = 0.7f, KnuckleHang = 0.6f, FlurryFalling = 0.32f, FlurryKeepUp = 0.5f;
        public const float KnuckleClickBuffer = 0.3f, KnuckleIdle = 1.2f;
        /// The Counter Hammer: its share of the weapon's damage, its wait, when and how far ahead it slams, its shockwave, shove and stun.
        public const float KnuckleArmTime = 3f, KnuckleCounterMult = 38f / 12f, KnuckleCounterNext = 0.62f, KnuckleCounterLand = 0.26f;
        public const float KnuckleCounterR = 165f, KnuckleCounterKnock = 48f, KnuckleCounterStun = 0.8f;
        /// An extra projectile: the hammers' aftershock, each later, farther out and weaker.
        public const float KnuckleAftershock = 0.2f, KnuckleAftershockOut = 40f, KnuckleAftershockMult = 0.6f;

        /// How fast an Arc Knuckles player's moves run (their fire rate), for the ones who draw them too.
        public float KnucklePace(Player p) => Math.Max(0.5f, FireRate(p));

        // --- Fire (host) ----------------------------------------------------------------------------------------------------

        /// Every tick with the Arc Knuckles out (from the fire loop, Game.cs): a click is one move (one clicked during a move waits
        /// KnuckleClickBuffer for it), held Fire runs on.
        void TickKnuckleFire(Player p, float dt)
        {
            bool click = p.Firing && !p.KnuckleFireWas;
            p.KnuckleFireWas = p.Firing;
            bool chain = ChainOut(p);  // (nothing else until the Chain Fist has caught one or come back: a click waits for it)
            p.KnuckleBufT = click ? KnuckleClickBuffer : Math.Max(0f, p.KnuckleBufT - (chain ? 0f : dt));
            if (p.KnuckleStep != 0 && !chain && p.FireCd <= 0f && ((p.KnuckleIdleT += dt) > KnuckleIdle || p.KnuckleStep >= KnuckleMove.Flurry - KnuckleMove.Jab && !p.KnuckleAir))
                p.KnuckleStep = 0;  // too long without a move, or back on the floor with the rest of it up there
            if (p.ParryActive || p.StunT > 0f || State == MatchState.GameOver || InGreatStar(p) || p.RepelPull)
                return;
            if (chain || p.FireCd > 0f || !(p.Firing || p.KnuckleBufT > 0f) || !ImplodeReady(p))
                return;
            p.KnuckleBufT = 0f;
            FirePlayer(p);
        }

        /// One click (from FireKnightWeapon): the Haymaker with a Chain Fist's catch in front of you, the Counter Hammer if it's armed, else
        /// the combo's next step.
        void FireArcKnuckles(Player p, float aim, float dmg, int extra)
        {
            if (p.KnuckleHooked)
                FireHaymaker(p, aim, dmg);  // ArcKnucklesChain.cs
            else if (p.KnuckleArmed)
                FireCounterHammer(p, aim, dmg, extra);
            else
                FireSkyBreaker(p, aim, dmg, extra);
        }

        void FireSkyBreaker(Player p, float aim, float dmg, int extra)
        {
            int step = p.KnuckleStep;
            float pace = KnucklePace(p), hit = p.Weapon.Damage * dmg, land = KnuckleLand[step] / pace;
            var move = (KnuckleMove)((int)KnuckleMove.Jab + step);
            KnuckleMoved(p, move);
            p.KnuckleStep = (byte)((step + 1) % KnuckleSteps);
            p.FireCd = KnuckleDur[step] / pace;
            switch (move)
            {
                case KnuckleMove.Jab:
                case KnuckleMove.Cross:
                case KnuckleMove.Hook:
                    KnuckleSwing(p, aim, p.Weapon.Reach, KnuckleArc, hit * (move == KnuckleMove.Jab ? KnuckleJabMult : move == KnuckleMove.Cross ? KnuckleCrossMult : KnuckleHookMult), land, move);
                    BroadcastSound(Sfx.KnuckleJab);
                    break;
                case KnuckleMove.Uppercut:
                {
                    var s = KnuckleBlast(p, aim, KnuckleUpperR, hit * KnuckleUpperMult, land, move);
                    s.NoKnock = true;
                    s.Heavy = true;
                    s.Launch = KnuckleUpperAir;  // (Launch.cs)
                    BroadcastSound(Sfx.KnuckleUpper);
                    break;
                }
                case KnuckleMove.Flurry:
                    KnuckleStayUp(p, p.FireCd);
                    for (int i = 0; i < FlurryPunches; i++)
                    {
                        bool last = i == FlurryPunches - 1;
                        var s = KnuckleBlast(p, aim, FlurryR, hit * (last ? FlurryEndMult : FlurryMult), land + FlurryGap * i / pace, last ? KnuckleMove.FlurryEnd : move);
                        s.NoKnock = true;
                        s.Sound = Sfx.KnuckleJab;
                    }
                    break;
                default:  // the Meteor Hammer
                    KnuckleStayUp(p, 0f);  // (until it lands: KnuckleLands)
                    KnuckleHammer(p, aim, KnuckleHammerR, hit * KnuckleHammerMult, land, extra, move, KnuckleHammerKnock, KnuckleHammerStun, Sfx.KnuckleSlam);
                    BroadcastSound(Sfx.KnuckleHook);
                    break;
            }
        }

        /// The Counter Hammer: both fists slam the floor ahead of you, a gold shockwave that shoves and stuns.
        void FireCounterHammer(Player p, float aim, float dmg, int extra)
        {
            float pace = KnucklePace(p);
            p.KnuckleArmed = false;
            p.KnuckleArmedT = 0f;
            KnuckleMoved(p, KnuckleMove.Counter);
            p.FireCd = KnuckleCounterNext / pace;
            KnuckleHammer(p, aim, KnuckleCounterR, p.Weapon.Damage * dmg * KnuckleCounterMult, KnuckleCounterLand / pace, extra, KnuckleMove.Counter, KnuckleCounterKnock, KnuckleCounterStun, Sfx.KnuckleCounter);
        }

        /// Both fists into the floor; each extra projectile adds an aftershock.
        void KnuckleHammer(Player p, float aim, float radius, float dmg, float land, int extra, KnuckleMove move, float knock, float stun, Sfx sound)
        {
            for (int k = 0; k <= extra; k++)
            {
                var s = KnuckleBlast(p, aim, radius, dmg * (k == 0 ? 1f : KnuckleAftershockMult), land + KnuckleAftershock * k, move);
                s.CircleAt += KnuckleAftershockOut * k;
                s.Knock = knock;
                s.Stun = stun + p.Stats.KnuckleStunBonus;  // (Live Wire: longer)
                s.Power = 1f;
                s.Heavy = true;
                s.Sound = k == 0 ? sound : Sfx.KnuckleSlam;
            }
        }

        /// A move begins: every screen sees which.
        static void KnuckleMoved(Player p, KnuckleMove move)
        {
            p.KnuckleMove = move;
            p.KnuckleCount++;
            p.KnuckleIdleT = 0f;
            p.KnuckleLanded = false;
        }

        /// Up in the air off an Uppercut: hanging over the one spot, no walking, sprinting or Dodge until you're down (your own game asks, Game.cs).
        /// The Chain Fist still pulls you to a heavy one, and raising the parry brings you down.
        public static bool KnuckleHangs(Player p) => p.KnuckleAir && p.Weapon.Id == WeaponId.ArcKnuckles && !p.Downed;

        /// In the air: hanging there for this move and a moment more.
        static void KnuckleStayUp(Player p, float move)
        {
            if (p.KnuckleAir)
                p.KnuckleAirT = Math.Max(p.KnuckleAirT, move + KnuckleHang);
        }

        /// How much Reach upgrades widen the blows.
        float KnuckleReachMult(Player p) => MeleeReach(p, p.Weapon.Reach) / Math.Max(1f, p.Weapon.Reach);

        /// One blow landing `delay` after the press.
        Swing KnuckleSwing(Player p, float aim, float reach, float arcDeg, float dmg, float delay, KnuckleMove move)
        {
            var s = NewSwing(p, aim, reach, arcDeg, dmg);
            s.Delay = delay;
            s.NoFx = true;  // (the body's own move is its look)
            s.Knuckle = (byte)move;
            s.StarStun = true;  // its stuns are stuns, not freezes (Daze.cs)
            QueueSwing(s);
            return s;
        }

        /// One that hits all round a spot KnuckleAhead of you.
        Swing KnuckleBlast(Player p, float aim, float radius, float dmg, float delay, KnuckleMove move)
        {
            var s = KnuckleSwing(p, aim, KnuckleAhead, 0f, dmg, delay, move);
            s.Circle = radius * KnuckleReachMult(p);
            s.CircleAt = KnuckleAhead;
            return s;
        }

        /// A blow lands (from LandSwing), on something or not: up you go, or down; the floor breaks; and the hit cue.
        void KnuckleLands(Player p, Swing s, List<Enemy> hits)
        {
            var move = (KnuckleMove)s.Knuckle;
            p.KnuckleLanded = true;
            if (move == KnuckleMove.Uppercut)
            {
                p.KnuckleAir = true;
                KnuckleStayUp(p, KnuckleDur[KnuckleMove.Uppercut - KnuckleMove.Jab]);
            }
            else if (move == KnuckleMove.Hammer || move == KnuckleMove.Counter)
            {
                p.KnuckleAir = false;
                p.KnuckleAirT = 0f;
                BroadcastFx(FxKind.KnuckleSlam, p.Pos + V2.FromAngle(s.Aim) * s.CircleAt, ArcGold, s.Circle, 1.3f, Sfx.None);
            }
            if (hits.Count > 0)
                KnuckleHitCue(p, move, hits.Count, hits[0].Pos);
        }

        /// What a blow does to each enemy it hits beyond the damage (from LandSwing).
        void KnuckleHitExtra(Player p, Swing s, Enemy e)
        {
            Charge(e, p.Id);  // Charged.cs
            switch ((KnuckleMove)s.Knuckle)
            {
                case KnuckleMove.Flurry:
                case KnuckleMove.FlurryEnd:
                    if (Airborne(e) && e.AirT < FlurryFalling)
                    {
                        SetAir(e, FlurryKeepUp, FlurryKeepUp);  // the punches keep it up there
                        Stun(e, FlurryKeepUp);
                    }
                    break;
                case KnuckleMove.Hammer:
                    if (Airborne(e))
                        SetAir(e, 0.08f, 0.08f);  // driven into the floor
                    break;
                case KnuckleMove.Haymaker:
                    if (e.Id == p.KnuckleTarget)
                        KnuckleThrow(p, e, s);  // ArcKnucklesChain.cs
                    break;
            }
        }

        /// A blow connected with `hits` enemies, the first at `at` (FxKind.KnuckleHit; Pos2: whose, and its KnuckleMove, + 100 from
        /// the air): every screen draws it, the puncher's own holds the picture and shakes (Game/Juice.cs, KnuckleHitFeel). It carries the
        /// contact's sound (the hammers have their own).
        void KnuckleHitCue(Player p, KnuckleMove move, int hits, V2 at)
        {
            bool hammer = move == KnuckleMove.Hammer || move == KnuckleMove.Counter;
            Sfx sound = hammer ? Sfx.None : move == KnuckleMove.Haymaker ? Sfx.KnuckleRocketHit : KnuckleHeavyHit(move) ? Sfx.KnuckleImpactHeavy : Sfx.KnuckleImpact;
            BroadcastFx(FxKind.KnuckleHit, at, new V2(p.Id, (int)move + (p.KnuckleAir ? 100 : 0)), hammer || move == KnuckleMove.Haymaker ? ArcGold : ArcBlue, hits, 0.4f, sound);
        }

        /// The blows that hit hard (a heavy knock, more sparks, a longer hold).
        public static bool KnuckleHeavyHit(KnuckleMove move) => move >= KnuckleMove.Uppercut && move != KnuckleMove.Flurry && move != KnuckleMove.ChainFist;

        // --- The rest of the host's clock -----------------------------------------------------------------------------------------

        /// A perfect parry with the Arc Knuckles out arms the Counter Hammer (from ParryHit, Parry.cs).
        void ArmKnuckleCounter(Player p)
        {
            if (p.Weapon.Id != WeaponId.ArcKnuckles || p.Downed || !p.Stats.CounterHammer)
                return;  // (only with the Counter Hammer card: Docs/MoveSwaps.md)
            if (!p.KnuckleArmed)
                BroadcastSound(Sfx.KnuckleArm);
            p.KnuckleArmed = true;
            p.KnuckleArmedT = KnuckleArmTime;
        }

        /// Every tick: coming down out of the air, a Chain Fist's catch and an armed Counter Hammer fading, the chains (ArcKnucklesChain.cs).
        void TickArcKnuckles(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.KnuckleChainCd = Math.Max(0f, p.KnuckleChainCd - dt);
                if (p.Weapon.Id != WeaponId.ArcKnuckles || p.Downed)
                {
                    if (p.KnuckleMove != KnuckleMove.None)
                        ResetKnuckleChain(p);  // (put away mid-combo)
                    p.KnuckleArmed = false;
                    continue;
                }
                if (p.KnuckleAir && (p.KnuckleAirT -= dt) <= 0f)
                    p.KnuckleAir = false;
                if (p.KnuckleHooked && (p.KnuckleHookT -= dt) <= 0f)
                {
                    p.KnuckleHooked = false;
                    p.KnuckleGrab = 0;  // (let go)
                }
                if (p.KnuckleArmed && (p.KnuckleArmedT -= dt) <= 0f)
                    p.KnuckleArmed = false;
            }
            TickChainRuns(dt);
        }

        /// Raising the parry or putting the weapon away: the combo starts over, a punch still winding up never lands, a chain lets go, you
        /// come down. An armed Counter Hammer stays armed.
        void ResetKnuckleChain(Player p)
        {
            p.KnuckleMove = KnuckleMove.None;
            p.KnuckleStep = 0;
            p.KnuckleIdleT = p.KnuckleBufT = p.KnuckleAirT = p.KnuckleHookT = 0f;
            p.KnuckleAir = p.KnuckleHooked = false;
            p.FireCd = 0f;
            KnuckleTakeBack(p, true);
            chainRuns.RemoveAll(r => r.Owner == p.Id && !r.Thrown);
            if (!KnuckleThrowing(p))
                p.KnuckleGrab = 0;
        }

        /// The blows of the move in progress that haven't landed never do (`all`: a landed hammer's aftershocks too).
        void KnuckleTakeBack(Player p, bool all) =>
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Knuckle != 0 && s.Delay > 0f && (all || !p.KnuckleLanded || s.Knuckle != (byte)KnuckleMove.Hammer && s.Knuckle != (byte)KnuckleMove.Counter));

        // --- Network: the player's Arc Knuckles fields (SyncPlayer) ---

        void SyncArcKnuckles(NetSync s, Player p)
        {
            byte move = (byte)p.KnuckleMove;
            s.Byte(ref move);             // the last move, and a count of them
            p.KnuckleMove = (KnuckleMove)move;
            s.Byte(ref p.KnuckleCount);
            s.Byte(ref p.KnuckleStep);    // where the combo is (the pips)
            s.Bool(ref p.KnuckleAir);
            s.Bool(ref p.KnuckleHooked);  // the next click is the Haymaker
            s.Bool(ref p.KnuckleArmed);   // ...or the Counter Hammer
            s.Int(ref p.KnuckleTarget);   // what the Chain Fist flies at or holds
            s.Byte(ref p.KnuckleDashes);  // the chain pulling you: your own game flies you there when the count changes
            s.Vec(ref p.KnuckleDashTo);
            s.Byte(ref p.KnuckleGrabKills);  // your catch died: your own game takes half the Chain Fist's cooldown off when the count changes
        }
    }
}
