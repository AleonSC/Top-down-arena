using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What moves an enemy's body in the 3D view when it isn't a swing (Bodies.cs draws it: Flinch and ThrowKill): a shot tips it the way it was
    /// flying and a kill drops it that way, a blast throws bodies out from its middle, and a beam, a stream or a minion pushes them away from
    /// itself. How hard goes by the damage: a rifle round nudges, a railgun's bowls it over. This screen only, from what it sees: nothing is sent.
    public partial class ArenaApp
    {
        struct Blow
        {
            public V2 Way;
            public float Hard;   // 0-1: a big weapon's swing is 1
            public float High;   // how high it throws one it kills
            public Player By;    // whose swing it was (null: not a swing)
            public Player Shot;  // whose shot it was (null: not a shot)
            public bool Blast;
        }

        const float BlowWhole = 55f;    // a shot of this much damage (before the shooter's cards) knocks a body as hard as a big weapon's swing
        const float BlowLeast = 0.22f;   // and the smallest one this much of that
        const float BlowKept = 0.12f;   // s: a blast or a landed shot still counts this long (a client hears of the damage a little apart from it)

        struct BlastSeen { public V2 At; public float R, T; }
        readonly List<BlastSeen> blasts = new List<BlastSeen>();
        struct ShotEnd { public V2 At, Vel; public float R, T; public int Owner; }
        readonly List<ShotEnd> shotEnds = new List<ShotEnd>();

        /// A new effect (JuiceNewEffects): a blast that throws what it hits?
        void SeeBlast(Effect fx)
        {
            if (!In3D)
                return;
            float r = fx.Radius;
            switch (fx.Kind)
            {
                case FxKind.Boom:
                    if (IsDeathPop(fx))
                        return;
                    break;
                case FxKind.TitanSlam:
                    if (fx.Pos2.X != 0f && fx.Pos2.X != Game.TitanEarth && fx.Pos2.X != Game.ColFxStomp)
                        return;  // (one standing up or crumbling)
                    break;
                case FxKind.CardMove:  // Royal Dive's landing (CardMoves.cs)
                    if (Game.CardPartOf(fx) != CardPart.DiveHit)
                        return;
                    r = fx.Pos2.X;
                    break;
                case FxKind.FrostBurst:  // the Frost Lance: Winterfall landing and bursting, a crystal bursting
                    if (r < 1.5f || r > 3.5f && r < 4.5f)
                        return;
                    r = fx.Pos2.X;
                    break;
                case FxKind.ArcBurst: case FxKind.BallBurst: case FxKind.BallLobBurst: case FxKind.BoneSlam: case FxKind.BumbleBurst: case FxKind.ChainCrack: case FxKind.ClaymoreBlast: case FxKind.EmbolusBlast: case FxKind.FanDownburst:
                case FxKind.FtBurst: case FxKind.GraspBurst: case FxKind.GrimoireNova: case FxKind.HammerSlam: case FxKind.HeartBurst: case FxKind.KatanaBurst: case FxKind.LiveBlast: case FxKind.Meteor: case FxKind.NadeBlast:
                case FxKind.OrbSpike: case FxKind.RocketBlast: case FxKind.Shockwave: case FxKind.StaticBurst: case FxKind.SupernovaBlast: case FxKind.LockUpBlast: case FxKind.VolleyBurst: case FxKind.WispTear:
                    break;
                default:
                    return;
            }
            if (r > 24f)
                blasts.Add(new BlastSeen { At = fx.Pos, R = r, T = juiceClock });
        }

        /// The puff an enemy leaves as it dies (Combat.cs DeathFx) is a Boom as well, and pushes nothing.
        bool IsDeathPop(Effect fx)
        {
            foreach (var s in seenEnemies.Values)
                if (s.E != null && s.Pos.DistanceTo(fx.Pos) < s.R + 24f && Mathf.Abs(fx.Radius - s.R * 2.2f) < 1f && SameRgb(fx.Color, s.Col))
                    return true;
            return false;
        }

        /// A shot gone (ShotsGone), maybe into somebody.
        void SeeShotEnd(ShotSeen s)
        {
            if (In3D && s.Owner > 0 && !Defs.IsEnemyShot(s.Kind))
                shotEnds.Add(new ShotEnd { At = s.Pos, Vel = s.Vel, R = s.Radius, T = juiceClock, Owner = s.Owner });
        }

        /// Once a frame, after the bodies: the old ones forgotten.
        void BlowsAge()
        {
            blasts.RemoveAll(b => juiceClock - b.T > BlowKept);
            shotEnds.RemoveAll(b => juiceClock - b.T > BlowKept);
        }

        /// What just hit something `r` wide at `at` for `lost` health (0: not known, it's dead). False: nothing that pushes (fire, a bleed, a poison).
        bool BlowOn(V2 at, float r, float lost, out Blow b)
        {
            b = default(Blow);
            float near = 0f;
            foreach (var q in blasts)
            {
                float d = at.DistanceTo(q.At) - r;
                if (d > q.R + 8f)
                    continue;
                float k = 1f - Mathf.Clamp01(d / q.R);  // (1 at its middle)
                if (b.Blast && k <= near)
                    continue;
                near = k;
                V2 way = at - q.At;
                b = new Blow { Blast = true, Way = way.Length > 1f ? way.Normalized() : V2.FromAngle(Rnd(0f, MathX.Tau)), Hard = 0.5f + 0.5f * k, High = 34f + 26f * k };
            }
            if (b.Blast)
                return true;
            var by = BlowBy(at, r);
            if (by != null)
            {
                b = new Blow { By = by, Way = BlowWay(by, at), Hard = Heft(by), High = ThrownHigh };
                return true;
            }
            if (!In3D)
                return false;
            // the shots in it now, or that ended there
            V2 along = V2.Zero;
            float each = 0f;
            Player from = null;
            foreach (var s in seenShots.Values)
                if (s.Owner > 0 && !Defs.IsEnemyShot(s.Kind))
                    ShotBlow(at, r, s.Pos, s.Vel, s.Radius, s.Owner, ref along, ref each, ref from);
            foreach (var s in shotEnds)
                ShotBlow(at, r, s.At, s.Vel, s.R, s.Owner, ref along, ref each, ref from);
            if (along.IsZero)
                from = AimedAt(at, r, out along);
            if (along.IsZero)
                MinionBlow(at, r, ref along);
            if (along.IsZero)
                return false;
            float dealt = lost > 0f ? lost / Mathf.Max(0.01f, from != null ? from.Stats.DmgMult : 1f) : each;
            float hard = Mathf.Lerp(BlowLeast, 1f, dealt / BlowWhole);
            b = new Blow { Shot = from, Way = along.Normalized(), Hard = hard, High = 6f + 18f * hard };
            return true;
        }

        void ShotBlow(V2 at, float r, V2 pos, V2 vel, float size, int owner, ref V2 along, ref float each, ref Player from)
        {
            if (vel.LengthSq < 1f || at.DistanceToSegment(pos - vel * 0.02f, pos + vel * 0.034f) > r + size + 5f)
                return;
            along += vel.Normalized();
            if (game.Players.TryGetValue(owner, out var p))
            {
                from = p;
                each += p.Weapon != null ? p.Weapon.Damage : 0f;
            }
        }

        /// Shoved (Core/Knock.cs) and stopped by a wall with some of its slide left: which way it was going.
        bool KnockedIntoWall(Enemy e, out V2 into)
        {
            into = V2.Zero;
            foreach (var fx in FxOf(FxKind.Knock))
            {
                V2 d = fx.Pos2 - fx.Pos;
                if (fx.Kind != FxKind.Knock || fx.T < 0.04f || fx.T > 0.3f || d.Length < 1f || e.Disp.DistanceToSegment(fx.Pos, fx.Pos2) > e.Radius)
                    continue;
                into = d.Normalized();
                if ((fx.Pos2 - e.Disp).Dot(into) > 8f && ThrownStops(e.Disp, e.Disp + into * (e.Radius + 10f)))
                    return true;
            }
            return false;
        }

        /// No shot to see (a beam, a stream): whoever points at it.
        Player AimedAt(V2 at, float r, out V2 along)
        {
            Player by = null;
            float near = 900f;
            along = V2.Zero;
            foreach (var p in game.Players.Values)
            {
                if (p.Downed || p.Weapon == null || p.Weapon.Melee || p.Weapon.Companion != MinionKind.None)
                    continue;
                V2 to = at - p.Disp, f = V2.FromAngle(p.Aim);
                float d = to.Length;
                if (d < 1f || d > near || to.Dot(f) < 0f || Mathf.Abs(to.X * f.Y - to.Y * f.X) > r + 12f)
                    continue;
                near = d;
                by = p;
                along = to / d;
            }
            return by;
        }

        /// A minion at its side.
        void MinionBlow(V2 at, float r, ref V2 along)
        {
            float near = 1e9f;
            foreach (var m in game.Minions.Values)
            {
                float d = m.Disp.DistanceTo(at);
                if (d < near && d > 1f && d < m.Def.Radius * m.Scale + r + 30f)
                {
                    near = d;
                    along = (at - m.Disp) / d;
                }
            }
        }
    }
}
