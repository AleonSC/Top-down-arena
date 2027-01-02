using System;
using System.Collections.Generic;

namespace Arena
{
    /// Kinetic Grasp (Tank Arcanist): up to GraspMax enemies near the cursor packed into one knot in front of you. The knot blocks enemy
    /// shots until you throw it or everything in it dies; thrown, it bursts where it lands (mockup: look A of
    /// Docs/Mockups/kinetic-grasp-rework.html).
    public partial class Game
    {
        /// Its entry (ArcanistAbilities, Arcanist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef KineticGraspDef() => new AbilityDef
        {
            Id = AbilityId.KineticGrasp, Kit = Kit.Arcanist, Role = Role.Tank, Choice = 0, FillsGaps = true,
            Name = "Kinetic Grasp", Cooldown = 12f,
            Desc = "Lift up to 4 enemies at your cursor into a knot that shields you until they die or you throw it; it bursts where it lands.",
            Capstone = "Lifts 5, and the burst reaches 90 px.",
            Bot = b => b.HaveTarget && b.TargetD < GraspRange,
        };

        /// Its upgrade card (ArcanistCards, Arcanist.cs).
        static UpgradeDef KineticGraspCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.KineticGrasp, MaxStacks = 2, Name = "Heavy Knot", Desc = "Kinetic Grasp's thrown knot hits 30% harder and bursts 25% wider",
            Apply = s => { s.GraspHitMult += 0.3f; s.GraspBurstMult += 0.25f; } };

        public const float GraspPick = 70f, GraspRange = 450f, GraspCarry = 700f, GraspSoak = 10f, GraspShell = 6f, GraspSpin = 1.3f, GraspSpinThrown = 6f;
        public const float GraspThrow = 700f, GraspThrowRange = 380f, GraspHit = 35f, GraspKnock = 140f, GraspStun = 0.6f;
        public const float GraspBurst = 60f, GraspBurstMastered = 90f, GraspBurstFx = 0.55f;
        public const int GraspMax = 4, GraspMaxMastered = 5;

        class GraspRun { public int Owner; public readonly List<int> Held = new List<int>(); public float Power = 1f, Flown, Spin; public bool Mastered, Flying; public V2 Dir, At; }
        readonly List<GraspRun> graspRuns = new List<GraspRun>();
        readonly List<Enemy> graspPick = new List<Enemy>();

        /// Kinetic Grasp pressed again while it holds a knot: throw it (no cooldown spent).
        public bool GraspRelease(Player p, int slot) => p.KgHeld.Count > 0 && !p.KgThrown && p.Slots[slot].Id == AbilityId.KineticGrasp;

        /// How far a held enemy sits from the knot's middle, with n held, the biggest of radius maxR.
        public static float KnotSpread(int n, float maxR) => n <= 1 ? 0f : maxR * 0.85f / (float)Math.Sin(MathX.Pi / n);  // (neighbours just touching)
        /// The knot's shell: enemy shots that reach it are stopped.
        public static float KnotRadius(int n, float maxR) => KnotSpread(n, maxR) + maxR + GraspShell;
        /// Where the knot hangs: in front of you along your aim, clear of your body.
        public static V2 GraspHoldPoint(Player p, float knotR) => p.Pos + V2.FromAngle(p.Aim) * (p.Def.BodyR + knotR + 10f);
        /// Where held enemy k of n sits round the knot's middle.
        public static V2 KnotSlot(V2 at, int k, int n, float spin, float spread) => n <= 1 ? at : at + V2.FromAngle(spin + MathX.Tau * k / n) * spread;

        /// A held foe by id: an enemy, or in PvP a player's stand-in (TryFoe, Pvp.cs). Only call for ids still in the knot.
        Enemy KnotFoe(int id)
        {
            Enemy e;
            TryFoe(id, out e);
            return e;
        }

        float KnotMaxR(GraspRun r)
        {
            float m = 0f;
            foreach (int id in r.Held)
            {
                Enemy e;
                if (TryFoe(id, out e))
                    m = Math.Max(m, e.Radius);
            }
            return m;
        }

        void CastGrasp(Player p, V2 target)
        {
            graspPick.Clear();
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && !e.Def.IsBoss && !e.Elite && e.Pos.CloserThan(target, GraspPick + e.Radius) && e.Pos.CloserThan(p.Pos, GraspRange + e.Radius)
                    && !graspRuns.Exists(r => r.Held.Contains(e.Id)))
                    graspPick.Add(e);
            if (graspPick.Count == 0)
            {
                CutCooldown(p, AbilityId.KineticGrasp, 0.8f);  // nothing to lift: most of it back
                BroadcastFx(FxKind.Ring, target, Kits.Get(MinionKind.OrbitShard).Color, 30f, 0.3f, Sfx.None);
                return;
            }
            graspPick.Sort((x, y) => x.Pos.DistanceSq(target).CompareTo(y.Pos.DistanceSq(target)));  // nearest the cursor first
            int max = castMastered ? GraspMaxMastered : GraspMax;
            graspRuns.RemoveAll(r => r.Owner == p.Id && !r.Flying);
            var run = new GraspRun { Owner = p.Id, Power = castPower, Mastered = castMastered, At = GraspHoldPoint(p, 0f) };
            p.KgHeld.Clear();
            for (int k = 0; k < graspPick.Count && k < max; k++)
            {
                run.Held.Add(graspPick[k].Id);
                p.KgHeld.Add(graspPick[k].Id);
            }
            graspRuns.Add(run);
            p.KgT = 0f;
            p.KgThrown = false;
            BroadcastFx(FxKind.Ring, target, Kits.Get(MinionKind.OrbitShard).Color, GraspPick, 0.35f, Sfx.KineticGraspLift);  // the pick ring snaps shut
            foreach (int id in run.Held)
                BroadcastFx(FxKind.Link, p.Pos, KnotFoe(id).Pos, Kits.Get(MinionKind.OrbitShard).Color, 0f, 0.35f, Sfx.None);
        }

        /// Throw the knot Kinetic Grasp holds, along your aim. The cooldown starts now (TickSlots waited while it was held).
        void ThrowGrasp(Player p)
        {
            foreach (var r in graspRuns)
                if (r.Owner == p.Id && !r.Flying)
                {
                    r.Flying = true;
                    r.Dir = V2.FromAngle(p.Aim);
                    p.KgThrown = true;
                    BroadcastSound(Sfx.KineticGraspThrow);
                }
        }

        /// The knot is gone (it burst, emptied or was dropped): nothing held, and the cooldown runs.
        void EndGrasp(GraspRun r, Player p)
        {
            graspRuns.Remove(r);
            if (p != null && !graspRuns.Exists(o => o.Owner == p.Id))
            {
                p.KgHeld.Clear();
                p.KgThrown = false;
            }
        }

        void TickGrasps(float dt)
        {
            for (int i = graspRuns.Count - 1; i >= 0; i--)
            {
                var r = graspRuns[i];
                Player p;
                bool ownerOk = Players.TryGetValue(r.Owner, out p);
                r.Held.RemoveAll(id => { Enemy x; return !TryFoe(id, out x) || x.Hp <= 0f; });  // the dead drop out; the rest close up
                if (ownerOk)
                    p.KgHeld.RemoveAll(id => !r.Held.Contains(id));
                if (!ownerOk || r.Held.Count == 0 || (!r.Flying && p.Downed))
                {
                    EndGrasp(r, ownerOk ? p : null);
                    continue;
                }
                int n = r.Held.Count;
                float maxR = KnotMaxR(r), spread = KnotSpread(n, maxR), knotR = KnotRadius(n, maxR);
                r.Spin += dt * (r.Flying ? GraspSpinThrown : GraspSpin);
                bool wall = false;
                if (!r.Flying)
                {
                    p.KgT += dt;
                    r.At = GraspHoldPoint(p, knotR);
                }
                else
                {
                    float step = GraspThrow * dt;
                    r.Flown += step;
                    V2 want = r.At + r.Dir * step, kept = ClampToArena(want, knotR * 0.6f);
                    wall = kept.DistanceTo(want) > 0.5f;
                    r.At = kept;
                }
                for (int k = 0; k < n; k++)
                {
                    var e = KnotFoe(r.Held[k]);
                    Stun(e, 0.2f);  // held or flying: it can't move or shoot
                    e.KnockLeft = V2.Zero;
                    V2 slot = KnotSlot(r.At, k, n, r.Spin, spread);
                    if (KnuckleCarry(e, e.Pos + (slot - e.Pos).LimitLength((r.Flying ? GraspThrow * 1.5f : GraspCarry) * dt)) && r.Flying)
                        wall = true;
                }
                if (!r.Flying)
                {
                    graspCut.Clear();
                    foreach (var b in Bullets.Values)  // the knot's shell stops the shots that reach it
                        if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.CloserThan(r.At, knotR + b.Radius))
                            graspCut.Add(b.Id);
                    foreach (int id in graspCut)
                    {
                        V2 at = Bullets[id].Pos;
                        KillBullet(id);
                        Enemy near = null;
                        foreach (int h in r.Held)  // the held enemy nearest the shot takes it
                        {
                            var he = KnotFoe(h);
                            if (near == null || he.Pos.DistanceSq(at) < near.Pos.DistanceSq(at))
                                near = he;
                        }
                        HurtEnemy(near, GraspSoak * p.Stats.DmgMult, p.Id);
                        BroadcastFx(FxKind.Spark, r.At + (at - r.At).Normalized() * knotR, Kits.Get(MinionKind.OrbitShard).Color, 14f, 0.2f, Sfx.None);
                    }
                    continue;
                }
                Enemy into = null;
                foreach (var o in AllFoes(by: p.Id))
                    if (!r.Held.Contains(o.Id) && Targetable(o) && o.Pos.WithinReach(r.At, o.Radius + knotR * 0.8f))
                    {
                        into = o;
                        break;
                    }
                if (into == null && !wall && r.Flown < GraspThrowRange)
                    continue;
                BurstGrasp(r, p, knotR);
                EndGrasp(r, p);
            }
        }

        /// The thrown knot lands: each held enemy and everything within the burst is hurt, knocked out from the middle and stunned.
        void BurstGrasp(GraspRun r, Player p, float knotR)
        {
            float dmg = GraspHit * p.Stats.DmgMult * p.Stats.GraspHitMult * r.Power, reach = (r.Mastered ? GraspBurstMastered : GraspBurst) * p.Stats.GraspBurstMult;  // (Heavy Knot: harder, wider)
            foreach (var e in AllFoes(by: p.Id))
            {
                bool held = r.Held.Contains(e.Id);
                if (!held && (!Targetable(e) || !e.Pos.WithinReach(r.At, reach + e.Radius)))
                    continue;
                HurtEnemy(e, dmg, p.Id);
                if (held)
                {
                    e.FrozenT = 0f;
                    e.StunT = 0f;
                }
                V2 out_ = e.Pos - r.At;
                out_ = (out_.LengthSq > 1f ? out_.Normalized() : r.Dir) * GraspKnock;
                if (!held)
                    RockBack(e, out_);  // (only the ones too heavy to throw)
                if (!e.Def.IsBoss)
                {
                    if (!Heavy(e) || held)
                        KnockEnemy(e, out_);
                    Stun(e, GraspStun);
                }
            }
            BroadcastFx(FxKind.GraspBurst, r.At, Kits.Get(MinionKind.OrbitShard).Color, reach, GraspBurstFx, Sfx.KineticGraspBurst);
        }
    }
}
