using System;
using System.Collections.Generic;

namespace Arena
{
    /// Heartbeat: the Defib Cannon's rework (Docs/CallingWeaponsRework.md, `defib-a`).
    ///   - Fire: a beat runs along the floor through everything (Defs.DefibBolt): every enemy it meets is hurt and stunned, every ally healed once, and it goes on. Every DefibEveryOf'th is a
    ///     full charge (Bullet.Full): twice as hard, and a downed ally it reaches stands up.
    ///   - Alt, CLEAR! (CallingAlts.cs): the gun on your back, both paddles out, rubbed together and into the floor (ClearSlam): a dome of lightning ClearR wide throws enemies out and stuns
    ///     them, heals everyone in it and stands up the downed. You stay put for it (ClearStill).
    /// Its look: Game/Views/Models/BeatMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierCallingWeapons, SoldierCallings.cs): its numbers and its text.
        static WeaponDef DefibCannonDef() => new WeaponDef
        {
            Damage = 26f, FireInterval = 0.9f, Speed = BeatSpeed, Life = BeatReach / BeatSpeed, BotRange = 360f,
            Id = WeaponId.DefibCannon, Calling = CallingId.DefibCannon, Kit = Kit.Soldier, Role = Role.Healer, Sound = Sfx.DefibShot,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireDefib(p, dir, muzzle, dmg, extra),
            BotAlt = DefibBotAlt,
            Name = "Defib Cannon",
            Desc = "Primary Fire: Heartbeat. A beat runs through everyone in line: it hurts and stuns enemies and heals allies. Every 5th is a full charge: twice as hard, and it stands up a downed ally it reaches.\n\nAlternative Fire: CLEAR! Both paddles into the floor: a dome of lightning throws enemies out, heals everyone in it and stands up the downed.",
            ExtraDesc = "The beat hits 15% harder",
        };

        /// Its cards (SoldierCallingCards, SoldierCallings.cs): the Calling, its two cards, the capstone.
        static UpgradeDef[] DefibCannonCards() => new[]
        {
            Call(Role.Healer, CallingId.DefibCannon, "Call the Defib Cannon", "Calling: a Defib Cannon replaces your weapon for the rest of the run: a heartbeat runs through everyone in line, hurting enemies and healing allies; every 5th stands up a downed ally"),
            CallCard(Role.Healer, CallingId.DefibCannon, "Overvolt", "Defib shocks hit and heal 25% more", s => s.DefibMult += 0.25f),
            CallCard(Role.Healer, CallingId.DefibCannon, "Quick Paddles", "Defib full charges come 1 shock sooner", s => s.DefibCut += 1),
            Capstone(Role.Healer, CallingId.DefibCannon, "Crash Cart", "A full charge arcs to 3 more enemies and heals every ally near where it hits for 20", s => s.DefibClear = true),
        };

        // Healer
        public const float DefibStun = 0.6f, DefibHeal = 10f, DefibFullStun = 1.2f, DefibRevive = 0.3f, DefibClearHeal = 20f, DefibClearReach = 140f, DefibFullSize = 1.6f;
        public const int DefibEvery = 5, DefibChain = 3;

        public const float BeatReach = 540f, BeatSpeed = 900f;
        public const float ClearCd = 10f, ClearR = 150f, ClearDmg = 50f, ClearHeal = 30f, ClearShove = 90f, ClearAir = 0.5f, ClearStun = 0.8f;
        public const float ClearDraw = 0.13f, ClearRub = 0.34f, ClearSlam = 0.82f, ClearBack = 1.28f, ClearDone = 1.44f, ClearStill = 1.15f;  // s after the press

        void FireDefib(Player p, V2 dir, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            p.CallingN++;
            bool full = p.CallingN >= DefibEveryOf(p);
            if (full)
                p.CallingN = 0;
            var b = SpawnBullet(Defs.DefibBolt, muzzle, dir * w.Speed, 0f, w.Life, w.Damage * dmg * p.Stats.DefibMult * (full ? 2f : 1f) * (1f + 0.15f * extra), p.Id);
            b.Pierce = 99;
            b.CallShot = (byte)CallingId.DefibCannon;
            if (!full)
                return;
            b.Radius *= DefibFullSize;  // (guests redo it from Msg.Spawn's Full bit, Game.cs)
            MarkFull(b);
            if (p.Stats.DefibClear)
                b.Chain = DefibChain;
            BroadcastSound(Sfx.DefibFull);  // (on top of the shot's DefibShot)
        }

        /// A beat hurts each enemy once, however packed they stand (the bullet loop).
        static bool BeatPasses(Bullet b, Enemy e) => b.Kind == Defs.DefibBolt && b.Struck != null && b.Struck.Contains(e.Id);

        /// From CallShotHit.
        void BeatHits(Player p, Bullet b, Enemy e)
        {
            if (b.Struck == null)
                b.Struck = new HashSet<int>();
            b.Struck.Add(e.Id);
            StunFor(e, b.Full ? DefibFullStun : DefibStun);
            if (b.Full && p.Stats.DefibClear)
                foreach (var q in Players.Values)
                    if (!q.Downed && q.Pos.CloserThan(e.Pos, DefibClearReach))
                        Heal(q, DefibClearHeal * p.Stats.DefibMult, p, "Crash Cart");
        }

        /// Host, every tick, from TickSoldierCallings: who its beats have reached.
        void TickBeats(Player p)
        {
            foreach (var b in Bullets.Values)
            {
                if (b.Owner != p.Id || b.CallShot != (byte)CallingId.DefibCannon)
                    continue;
                foreach (var q in Players.Values)
                {
                    int bit = 1 << (q.Id & 31);
                    if (q == p || (b.Beaten & bit) != 0 || !q.Pos.CloserThan(b.Pos, q.Def.HitR + b.Radius + 10f))
                        continue;
                    if (!q.Downed)
                        Heal(q, DefibHeal * p.Stats.DefibMult * (b.Full ? 2f : 1f), p, "Defib Cannon");
                    else if (b.Full)
                        RevivePlayer(q, DefibRevive, p);
                    else
                        continue;
                    b.Beaten |= bit;
                    CallFx(p, CallBeatHeal, q.Pos, 30f, q.Downed ? Sfx.Revive : Sfx.LightHeal);
                }
            }
        }

        void TickClear(Player p, float was)
        {
            if (was < ClearRub && p.CallT >= ClearRub)
                BroadcastSound(Sfx.PaddleRub);
            if (was >= ClearSlam || p.CallT < ClearSlam)
                return;
            float r = ClearR * AreaMult(p), dmg = ClearDmg * p.Stats.DmgMult * p.Stats.DefibMult;
            CallFx(p, CallClear, p.Pos, r, Sfx.PaddleSlam);
            string src = CreditTo("weapon");
            bool any = false;
            foreach (var e in FoesInCircle(p.Pos, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                any = true;
                HurtEnemy(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.DefibBolt, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)));
                BlowAway(e, p.Pos, ClearShove, ClearAir, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)));
                if (e.Hp > 0f)
                    StunFor(e, ClearStun);
            }
            if (any)
                p.Run.ShotsHit++;
            dmgSrc = src;
            foreach (var q in Players.Values)
            {
                if (q != p && !q.Pos.CloserThan(p.Pos, r + q.Def.HitR))
                    continue;
                if (q.Downed)
                    RevivePlayer(q, DefibRevive, p);
                else
                    Heal(q, ClearHeal * p.Stats.DefibMult, p, "Defib Cannon");
            }
            PropBlast(p.Pos, r, p.Id);
        }

        /// WeaponDef.BotAlt: a crowd on top of it, or somebody hurt or down beside it.
        static bool DefibBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late || g.callLocalCd > 0f || !g.CallMoveReady(v.Me))
                return false;
            bool help = false;
            foreach (var q in g.Players.Values)
                help |= q != v.Me && (q.Downed || q.Hp < q.MaxHp * 0.5f) && q.Pos.CloserThan(v.Me.Pos, ClearR * 0.8f);
            return g.Tap(help || g.EnemiesNear(v.Me.Pos, ClearR * 0.8f) >= 3, 1f);
        }

        /// Shocks to a full charge (Quick Paddles: sooner).
        public static int DefibEveryOf(Player p) => Math.Max(2, DefibEvery - p.Stats.DefibCut);
    }
}
