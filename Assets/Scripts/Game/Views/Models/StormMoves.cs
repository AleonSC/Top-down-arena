using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Storm Hammer on the figure (Docs/StormHammerRework.md). Each move's poses are Core/StormHammerMotion.cs's, the ones the host times the throws from, laid on
    /// from wherever the last move left off (KnightMoves.cs KmLay): the hammer is the right hand's, the left one balances and is on it only for the Slam. While it's out
    /// of the hand the clip moves the hands alone (ShBare). The hammer in the air and what it does: Game/StormFxLook.cs.
    ///   - ShHand, ShHead: where the hammer in hand is now, which a flight leaves from and comes home to.
    ///   - ShBlow, ShLanded: your own hits' hit-stop and shake (ClipFeel.cs, Juice.cs).
    public partial class ArenaApp
    {
        const float ShHeld = 1.7f, ShGrip = 14f;  // the hammer in the hand: px a unit of its own; how far its middle is ahead of the hand (its units)

        static KmSet ShSet()
        {
            var clips = new string[1 + StormHammerMotion.Count];
            clips[0] = StormHammerMotion.Guard;
            for (int i = 1; i < clips.Length; i++)
                clips[i] = ShTurned(StormHammerMotion.Of(i).Body);
            return new KmSet(clips) { Laid = true, OneHand = true, Slip = 4f, Wide = 46f, Light = new Rgba(0.72f, 0.88f, 1f), Deep = new Rgba(0.16f, 0.36f, 0.95f), Rare = HammerHot };
        }

        /// The left hand goes round with the body: its bearing is the body's turn.
        static string ShTurned(string body)
        {
            foreach (var part in body.Split('|'))
                if (part[0] == 'y')
                    return body + "|B" + part.Substring(1).Replace(",", " 0,") + " 0";
            return body;
        }

        static int ShMoveOf(Effect fx) => Mathf.RoundToInt(fx.Radius) % 10;
        static int ShOwnerOf(Effect fx) => Mathf.RoundToInt(fx.Radius) / 10;

        /// How far into its own line a move is (s: StormHammerMotion's times, at any fire rate), and past its end on real time.
        static float ShShown(Effect fx, StormHammerMotion.Move m)
        {
            float dur = Mathf.Max(0.05f, fx.Dur - Game.HammerFxTail);
            return fx.T < dur ? fx.T / dur * m.Len : m.Len + fx.T - dur;
        }

        /// The move `p` is in (or has just been in), its newest; null: none, or the parry took it back (a Slam comes down all the same).
        Effect ShPlaying(Player p, out StormHammerMotion.Move move)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.HammerThrow))
                if (fx.Kind == FxKind.HammerThrow && fx.T < fx.Dur && ShOwnerOf(fx) == p.Id && (best == null || fx.T <= best.T))
                    best = fx;
            move = best == null ? null : StormHammerMotion.Of(ShMoveOf(best));
            if (move == null || p.Parrying && move.Id != HammerMove.Slam)
                return null;
            return best;
        }

        void KmStorm(Player p, ref KmMove o)
        {
            var fx = ShPlaying(p, out var m);
            if (fx == null)
                return;
            o.Clip = (int)m.Id; o.T = ShShown(fx, m); o.By = fx;
        }

        /// The hammer is out of `p`'s hand.
        bool ShBare(Player p)
        {
            var fx = ShPlaying(p, out var m);
            if (fx != null && m.Catch > 0f)
            {
                float s = ShShown(fx, m);
                if (s >= m.Leave && s < m.Catch)
                    return true;
            }
            foreach (var fly in FxOf(FxKind.HammerFly))
                if (fly.Kind == FxKind.HammerFly && ShOwnerOf(fly) == p.Id && fly.T < fly.Dur - Game.HammerFlyTail)
                    return true;
            return false;
        }

        /// A point `far` (px) up the hammer from the right hand, in the arena, as the clip has it now.
        Vector3 ShAlong(Player p, float far)
        {
            float u = HammerUnit(p);
            V2 dir = V2.FromAngle(p.Aim), right = new V2(-dir.Y, dir.X);
            if (!KmOn(p) || ExkOn(p))
                return new Vector3(p.Disp.X + dir.X * (13f + far * 0.5f) + right.X * 6f, p.Disp.Y + dir.Y * (13f + far * 0.5f) + right.Y * 6f, 34f);
            var b = KmOf(p);
            float y = b.K.Now[KtYaw] * Mathf.Deg2Rad, g = b.Held[KtBlade] * Mathf.Deg2Rad + y, up = b.Held[KtBlade + 1] * Mathf.Deg2Rad, hx = b.Held[KtHand] * u, hy = b.Held[KtHand + 1] * u, c = Mathf.Cos(up) * far;
            float ahead = hx * Mathf.Cos(y) - hy * Mathf.Sin(y) + c * Mathf.Cos(g), side = hx * Mathf.Sin(y) + hy * Mathf.Cos(y) + c * Mathf.Sin(g);
            return new Vector3(p.Disp.X + dir.X * ahead + right.X * side, p.Disp.Y + dir.Y * ahead + right.Y * side, (b.Held[KtHand + 2] + b.K.Now[KtUp]) * u + Mathf.Sin(up) * far);
        }

        Vector3 ShHand(Player p) => ShAlong(p, ShGrip * ShHeld);
        Vector3 ShHead(Player p) => ShAlong(p, (ShGrip + 16f) * ShHeld);

        /// DrawHeld: the hammer flat ahead, a hand on it and one by its side: the clip has the rest. Only the hands while it's in the air.
        void DrawStormHammerIdle(Player p)
        {
            if (p.Weapon.Id != WeaponId.StormHammer || p.Downed || !KmOn(p) || !WpPose(p.Disp, 1f, "StormHammer", p))
                return;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X), right = p.Disp + dir * 14f + side * 6f, left = p.Disp + dir * 9f - side * 10f, at = right + dir * (ShGrip * ShHeld);
            float size = ShBare(p) ? 0.001f : ShHeld;  // (still there for the clip to be laid on)
            WpAdd("StormHammer", at, dir, size);
            wpHot = HammerRunes(0.5f);
            WpAdd("StormRunes", at, dir, size);
            wpHot = default(Rgba);
            WpArm(1, right, dir);
            WpArm(-1, left, dir);
            WpDone();
        }

        // --- Your own, felt ------------------------------------------------------------------------------------------------------

        /// FxKind.HammerHit, your own: the first of a throw harder than the rest.
        void ShBlow(int code)
        {
            bool first = code < Game.HammerHitMore;
            switch (code % Game.HammerHitMore)
            {
                case (int)HammerMove.Hurl: ClipBlow(0.07f, 6f); break;
                case (int)HammerMove.Crescent: ClipBlow(first ? 0.025f : 0.012f, first ? 3.5f : 2f); break;
                case (int)HammerMove.Ricochet: ClipBlow(0.024f, 3f); break;
                case Game.HammerHitBolt: Rattle(first ? 5f : 3f); break;
                default: break;  // (Skyfall and the Slam: with the blow itself, ShLanded)
            }
        }

        /// FxKind.HammerSlam, your own.
        void ShLanded(Effect fx) => ClipBlow(Game.HammerFell(fx) ? 0.13f : 0.18f, Game.HammerFell(fx) ? 14f : 18f);

        // --- Its holder's spells -------------------------------------------------------------------------------------------------

        static readonly Dictionary<AbilityId, KtClip> shCasts = new Dictionary<AbilityId, KtClip>();

        /// An Elementalist's ability (SpellClips.cs) as a clip laid over the hammer's pose (KnightCasts.cs): its left hand and its body, the right one keeps the hammer.
        static KtClip ShCast(AbilityId id)
        {
            if (shCasts.TryGetValue(id, out var c))
                return c;
            if (CmCasts.TryGetValue(id, out var spell))
            {
                var from = spell.Clip;
                c = new KtClip("") { End = from.End };
                for (int i = KtLeft; i < KtCut; i++)
                {
                    c.T[i] = from.T[i]; c.V[i] = from.V[i];
                }
                c.T[KtGrip] = new List<float> { 0f, 0.05f, Mathf.Max(0.06f, c.End - 0.15f), c.End };
                c.V[KtGrip] = new List<float> { 0f, 1f, 1f, 0f };
            }
            return shCasts[id] = c;
        }
    }
}
