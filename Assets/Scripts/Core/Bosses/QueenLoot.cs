using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Hive Queen's legendaries, each one of her own tricks turned yours (like the Warden's in Stun.cs):
    /// Hive Drones (drones circle you, blocking bullets; after your kills they fly out to sting and come home to heal
    /// you), Royal Dive (RoyalDive.cs: a 2nd, 3rd or 4th ability: her dive, landing in a honey pool that slows enemies and heals
    /// allies) and Bomber Escort (her bombers fly from you at the toughest enemy near you and burst on it).
    /// Plan and numbers: Docs/QueenLoot.md.
    public partial class Game
    {
        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef HiveDroneMinion() => new MinionDef { Name = "Hive Drone", Radius = 7f, Sides = 3, Color = Rgba.Gold, Move = MinionMove.Orbit, Speed = 2.6f, OrbitRadius = 45f,
            BlockRadius = 16f, BlockCapacity = 60f };  // moved and stings by QueenLoot.cs

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef HiveBomberMinion() => new MinionDef { Name = "Hive Bomber", Radius = 9f, Sides = 3, Color = new Rgba(1f, 0.5f, 0.18f), Move = MinionMove.Static,
            Damage = 55f, Range = 70f };  // flown by QueenLoot.cs; bursts for Damage within Range

        /// Royal Dive, from the Hive Queen's legendary card (2nd, 3rd or 4th only). (Upgrades.Abilities gathers it.)
        internal static readonly AbilityDef[] QueenAbilities =
        {
            RoyalDiveDef(),
        };

        // --- Hive Drones -------------------------------------------------------------------

        public const float DroneSting = 20f, DroneStingEvery = 0.3f, DroneSpeed = 520f, DroneReach = 300f, HiveDroneHeal = 4f, DroneBossEvery = 3f, DroneGiveUp = 4f;
        public const int DroneStings = 3;

        /// Host, from TickMinions (before the minions move): keep a player's drones up, one more coming every 0.4 s.
        void TickHiveDrones(Player p, float dt)
        {
            p.DroneBossCd -= dt;
            int want = DroneCount(p), have = 0;  // (Hive Swarm: BossPerks2.cs)
            Minion surplus = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.HiveDrone)
                {
                    have++;
                    surplus = m;
                }
            if (have > want && surplus != null)
                Minions.Remove(surplus.Id);  // a dev tool took the card away
            if (have >= want)
                return;
            p.DroneCd -= dt;
            if (p.DroneCd > 0f)
                return;
            var d = SpawnMinion(MinionKind.HiveDrone, p, p.Pos + RandDir() * 20f, -1f, true);  // a companion: it stays between waves, and is dazed (not broken) when worn out
            d.Ang = MathX.Tau * have / Math.Max(1, want);
            p.DroneCd = 0.4f;
        }

        /// Drones sent at once: one a stack (the first stack brings two drones, so one stays on guard).
        static int DronesPerSend(Player p) => Math.Max(1, DroneCount(p) - 1);

        /// Send the idle drones nearest the target out to sting it, one a stack (field changes only: safe inside any loop).
        void SendDrone(Player p, Enemy target)
        {
            for (int i = 0; i < DronesPerSend(p); i++)
                SendOneDrone(p, target);
        }

        void SendOneDrone(Player p, Enemy target)
        {
            Minion pick = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.HiveDrone && !m.Sent && m.StaggerT <= 0f
                    && (pick == null || m.Pos.DistanceSq(target.Pos) < pick.Pos.DistanceSq(target.Pos)))
                    pick = m;
            if (pick == null)
                return;
            pick.Sent = true;
            pick.Returning = false;
            pick.GoalEnemy = target.Id;
            pick.Stings = DroneStings;
            pick.Cd = 0f;
            pick.SentT = 0f;
        }

        /// KillEffects: a kill sends a drone at the nearest enemy within DroneReach of it.
        void DroneOnKill(Player p, Enemy dead)
        {
            if (DroneCount(p) <= 0)
                return;
            var next = BounceTarget(dead.Pos, dead.Id, DroneReach);
            if (next != null)
                SendDrone(p, next);
        }

        /// HurtEnemy: hitting a boss sends a drone at it every DroneBossEvery seconds (bosses are rarely killed).
        void DroneOnBossHit(Player p, Enemy e)
        {
            if (p.DroneBossCd > 0f)
                return;
            p.DroneBossCd = DroneBossEvery;
            SendDrone(p, e);
        }

        /// Host, each tick for a drone (instead of its usual moves): circle the owner; or fly out, sting, fly home.
        void MoveDrone(Minion m, Player owner, float dt)
        {
            V2 slot = owner.Pos + V2.FromAngle(m.Ang) * m.Def.OrbitRadius;
            float step = DroneSpeed * dt;
            if (!m.Sent)
            {
                m.Ang += m.Def.Speed * dt;
                m.Pos += (owner.Pos + V2.FromAngle(m.Ang) * m.Def.OrbitRadius - m.Pos).LimitLength(step);
                m.Aim = m.Ang + MathX.Pi / 2f;  // facing along its circle
                return;
            }
            if (m.Returning)
            {
                m.Ang += m.Def.Speed * dt;
                V2 back = slot - m.Pos;
                if (back.Length <= step + 4f)
                {
                    m.Pos = slot;
                    m.Sent = m.Returning = false;
                    if (!owner.Downed)
                        Heal(owner, HiveDroneHeal, owner);  // home: it heals you, as her drones heal her
                    return;
                }
                m.Pos += back.Normalized() * step;
                m.Aim = back.Angle;
                return;
            }
            m.SentT += dt;
            Enemy e;
            if (!TryFoe(m.GoalEnemy, out e) || !Targetable(e))
            {
                e = m.SentT < DroneGiveUp ? BounceTarget(m.Pos, m.GoalEnemy, 200f) : null;  // its target died: the next one near, if any
                if (e == null)
                {
                    m.Returning = true;
                    return;
                }
                m.GoalEnemy = e.Id;
            }
            V2 to = e.Pos - m.Pos;
            float reach = e.Radius + m.Def.Radius + 4f;
            if (to.Length > reach + 2f)
            {
                m.Pos += to.Normalized() * Math.Min(step, to.Length - reach);
                m.Aim = to.Angle;
                if (m.SentT > DroneGiveUp)
                    m.Returning = true;
                return;
            }
            m.Ang += 7f * dt;  // buzzing round it while it stings
            m.Pos = e.Pos + V2.FromAngle(m.Ang) * reach;
            m.Aim = (e.Pos - m.Pos).Angle;
            m.Cd -= dt;
            if (m.Cd > 0f)
                return;
            m.Cd = DroneStingEvery;
            HurtEnemy(e, DroneSting * owner.Stats.DmgMult, owner.Id);
            BroadcastFx(FxKind.Spark, e.Pos + (m.Pos - e.Pos) * 0.5f, m.Def.Color, 10f, 0.15f, Sfx.None);
            if (--m.Stings <= 0)
                m.Returning = true;
        }

        // --- Bomber Escort -----------------------------------------------------------------

        public const float BomberEvery = 5f, BomberReach = 400f, BomberSpeed = 430f, BomberTurn = 7f, BomberLife = 2.5f;

        /// Host, from TickMinions: every BomberEvery seconds, while something is near, a bomber per stack sets off
        /// from you at the toughest enemy within BomberReach.
        void TickBombers(Player p, float dt)
        {
            if (p.Stats.Bombers <= 0 || p.Downed || !Battle)
                return;
            p.BomberCd -= dt;
            if (p.BomberCd > 0f)
                return;
            Enemy best = null;
            foreach (var e in Enemies.Values)
                if (Targetable(e) && (e.Def.Xp > 0 || e.Def.IsBoss) && e.Pos.CloserThan(p.Pos, BomberReach + e.Radius)
                    && (best == null || e.Hp > best.Hp))
                    best = e;
            if (best == null)
            {
                p.BomberCd = 0.5f;  // nothing near: look again shortly
                return;
            }
            p.BomberCd = BomberEvery;
            float at = (best.Pos - p.Pos).Angle;
            for (int i = 0; i < p.Stats.Bombers; i++)
            {
                float a = at + (i - (p.Stats.Bombers - 1) / 2f) * 0.6f;  // more stacks: they fan out, then curve in
                var b = SpawnMinion(MinionKind.HiveBomber, p, p.Pos + V2.FromAngle(a) * (p.Def.BodyR + 6f), BomberLife);
                b.GoalEnemy = best.Id;
                b.Aim = a;
            }
            Sounds.Add(new SoundCue { Sfx = Sfx.Summon, Ally = p.Id != MyId });
        }

        /// Host, each tick for a bomber: steer at its target (the next one near if it died); true when it bursts
        /// (it got there, or its fuse ran out).
        bool MoveBomber(Minion m, float dt)
        {
            Enemy e;
            if (!TryFoe(m.GoalEnemy, out e) || !Targetable(e))
            {
                e = NearestEnemy(m.Pos, 300f, by: m.Owner);
                if (e != null)
                    m.GoalEnemy = e.Id;
            }
            if (e != null)
            {
                float want = (e.Pos - m.Pos).Angle;
                float diff = MathX.WrapPi(want - m.Aim);
                m.Aim += Math.Max(-BomberTurn * dt, Math.Min(BomberTurn * dt, diff));
            }
            m.Pos += V2.FromAngle(m.Aim) * BomberSpeed * dt;
            return e != null && e.Pos.CloserThan(m.Pos, e.Radius + m.Def.Radius + 4f) || m.T >= 0f && m.T < 0.05f;
        }
    }
}
