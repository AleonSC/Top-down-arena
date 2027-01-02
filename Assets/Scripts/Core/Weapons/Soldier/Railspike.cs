using System;
using System.Collections.Generic;

namespace Arena
{
    /// Nailed Down: the Railspike's rework (Docs/CallingWeaponsRework.md, `spike-a`).
    ///   - Fire: hold to charge, SpikeMin to SpikeMax damage. The spike stays in the enemy it hits (Player.Nails, at most NailMax); a full charge pins them. Who has one in them and dies leaves it
    ///     on the floor for NailLie s. Skewer: a full charge goes on through everyone, and leaves one in each.
    ///   - Alt, Magnet (CallingAlts.cs): at NailRip every one of them tears out and flies home, hurting who it was in and who stands in its way, and dragging them along; at NailFan they all go out
    ///     again in a fan at the cursor, through everyone.
    /// Player.CallingN: how many are out (replicated). Each screen keeps its own list of where they stick, from the Calling effects: Game/Views/Models/NailMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierCallingWeapons, SoldierCallings.cs): its numbers and its text.
        static WeaponDef RailspikeDef() => new WeaponDef
        {
            Damage = SpikeMax, FireInterval = 0.6f, Speed = 1800f, Life = 0.8f, BotRange = 520f,
            Id = WeaponId.Railspike, Calling = CallingId.Railspike, Kit = Kit.Soldier, Role = Role.Dps, Charge = true, Sound = Sfx.RailspikeShot,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireSpike(p, dir, muzzle, dmg, extra),
            Range = (g, p, w, x) => p.Def.BodyR + w.Speed * w.Life * p.Stats.ShotSpeedMult,
            BotAlt = SpikeBotAlt,
            Name = "Railspike",
            Desc = "Primary Fire: Nailed Down. Hold to charge a steel spike that stays in the enemy it hits; a full charge pins them where they stand.\n\nAlternative Fire: Magnet. Every spike tears out and flies back to you, dragging enemies through each other, then they all go out again in a fan.",
            ExtraDesc = "+15% damage",
        };

        /// Its cards (SoldierCallingCards, SoldierCallings.cs): the Calling, its two cards, the capstone.
        static UpgradeDef[] RailspikeCards() => new[]
        {
            Call(Role.Dps, CallingId.Railspike, "Call the Railspike", "Calling: a Railspike replaces your weapon for the rest of the run: hold to charge a spike that stays in who it hits. Its Alternative Fire pulls them all back out, dragging enemies with them"),
            CallCard(Role.Dps, CallingId.Railspike, "Capacitors", "The Railspike charges 25% faster", s => s.SpikeChargeMult *= 0.8f),
            CallCard(Role.Dps, CallingId.Railspike, "Tungsten Core", "Railspikes hit 25% harder", s => s.SpikeDmgMult += 0.25f),
            Capstone(Role.Dps, CallingId.Railspike, "Skewer", "A full charge goes on through everyone, leaves a spike in each and pins them for 1 s", s => s.Skewer = true),
        };

        public const float SpikeMin = 50f, SpikeMax = 140f, SpikePin = 0.5f, SkewerPin = 1f;

        public const int NailMax = 8;
        public const float SpikeFull = 0.8f, NailLie = 12f;
        public const float NailCd = 6f, NailRip = 0.3f, NailHome = 0.66f, NailFan = 1.05f, NailDone = 1.35f;  // s after the press
        public const float NailDmg = 35f, NailWide = 12f, NailDrag = 34f, NailDragFar = 0.14f, NailAir = 0.45f, NailFanWide = 0.72f, NailFanStep = 0.16f, NailFanSpeed = 1500f, NailFanLife = 0.28f, NailFanShove = 60f;

        readonly HashSet<int> magHit = new HashSet<int>();

        void FireSpike(Player p, V2 dir, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            float c = BowCharge(p, p.BowShotDraw);
            bool full = c >= 0.999f;
            var b = SpawnBullet(Defs.RailSpikeShot, muzzle, dir * w.Speed, 0f, w.Life, MathX.Lerp(SpikeMin, SpikeMax, c) * dmg * p.Stats.SpikeDmgMult * (1f + 0.15f * extra), p.Id);
            b.CallShot = (byte)CallingId.Railspike;
            b.Nails = true;
            if (!full)
                return;
            if (p.Stats.Skewer)
                b.Pierce = 99;
            MarkFull(b);
            BroadcastFx(FxKind.Ring, muzzle, Defs.BulletColor(Defs.RailSpikeShot), 18f, 0.2f, Sfx.None);
        }

        /// From CallShotHit.
        void SpikeHits(Player p, Bullet b, Enemy e)
        {
            V2 way = b.Vel.Normalized();
            if (!b.Nails)  // (one of the Magnet's fan)
            {
                BlowAway(e, e.Pos - way * 10f, NailFanShove, NailAir, way);
                return;
            }
            if (b.Full)
                StunFor(e, p.Stats.Skewer ? SkewerPin : SpikePin);
            if (p.Nails.Count >= NailMax)
                p.Nails.RemoveAt(0);
            p.Nails.Add(new Nail { In = e.Id, At = e.Pos });
            p.CallingN = p.Nails.Count;
            CallFx(p, CallNail, e.Pos - way * e.Radius, e.Id, Sfx.SpikeStick);
        }

        /// Host, every tick, from TickCallingAlts.
        void TickNails(Player p, float dt)
        {
            if (p.Weapon.Id != WeaponId.Railspike)
            {
                p.Nails.Clear();
                p.NailsHome = 0;
                return;
            }
            for (int i = p.Nails.Count - 1; i >= 0; i--)
            {
                var n = p.Nails[i];
                Enemy e;
                if (n.In != 0 && Enemies.TryGetValue(n.In, out e) && e.Hp > 0f)
                    n.At = e.Pos;
                else
                {
                    n.In = 0;
                    if ((n.Lain += dt) > NailLie)
                        p.Nails.RemoveAt(i);
                }
            }
            if (p.CallT <= 0f)
                p.NailsHome = 0;
            p.CallingN = Math.Max(p.Nails.Count, p.NailsHome);
        }

        void TickMagnet(Player p, float was)
        {
            if (was < NailRip && p.CallT >= NailRip)
                NailsRip(p);
            if (was >= NailFan || p.CallT < NailFan || p.NailsHome == 0)
                return;
            int n = p.NailsHome;
            p.NailsHome = p.CallingN = 0;
            V2 from = p.Pos + V2.FromAngle(p.Aim) * (p.Def.BodyR + 14f);
            CallFx(p, CallNailFan, from, p.Aim, Sfx.SpikeFan);
            shotSfx = Sfx.None;  // (one volley, one sound)
            float step = Math.Min(NailFanStep, NailFanWide / Math.Max(1, n - 1));
            for (int i = 0; i < n; i++)
            {
                var b = SpawnBullet(Defs.RailSpikeShot, from, V2.FromAngle(p.Aim + (i - (n - 1) * 0.5f) * step) * (NailFanSpeed * p.Stats.ShotSpeedMult), 0f, NailFanLife, NailDmg * p.Stats.DmgMult * p.Stats.SpikeDmgMult, p.Id);
                b.Pierce = 99;
                b.CallShot = (byte)CallingId.Railspike;
            }
            shotSfx = null;
        }

        void NailsRip(Player p)
        {
            p.NailsHome = p.Nails.Count;
            CallFx(p, CallNailRip, p.Pos, p.NailsHome, Sfx.SpikeRip);
            float dmg = NailDmg * p.Stats.DmgMult * p.Stats.SpikeDmgMult;
            string src = CreditTo("weapon");
            magHit.Clear();
            bool any = false;
            foreach (var n in p.Nails)
            {
                Enemy e;
                if (n.In == 0 || !Enemies.TryGetValue(n.In, out e) || e.Hp <= 0f)
                    continue;
                any = true;
                HurtEnemy(e, dmg, p.Id);
                if (magHit.Add(e.Id))
                    NailDrags(p, e, dmg);
            }
            foreach (var n in p.Nails)  // (who stands in its way home: once each)
            {
                V2 line = p.Pos - n.At;
                float long2 = Math.Max(1f, line.Dot(line));
                foreach (var e in FoesInCircle((p.Pos + n.At) * 0.5f, line.Length * 0.5f + NailWide, by: p.Id))
                {
                    V2 on = n.At + line * MathX.Clamp01((e.Pos - n.At).Dot(line) / long2);
                    if (magHit.Contains(e.Id) || !Targetable(e) || on.DistanceTo(e.Pos) > e.Radius + NailWide)
                        continue;
                    magHit.Add(e.Id);
                    any = true;
                    HurtEnemy(e, dmg, p.Id);
                    NailDrags(p, e, dmg);
                }
            }
            dmgSrc = src;
            if (any)
                p.Run.ShotsHit++;
            p.Nails.Clear();
        }

        /// Dragged along towards you, farther from farther off (never past you).
        void NailDrags(Player p, Enemy e, float dmg)
        {
            V2 home = AwayFrom(p.Pos, e.Pos, V2.FromAngle(p.Aim + MathX.Pi));
            float d = e.Pos.DistanceTo(p.Pos);
            ModHit(e, p.Id, dmg, Defs.RailSpikeShot, home);
            BlowAway(e, e.Pos - home * 10f, Math.Max(0f, Math.Min(d - p.Def.BodyR - e.Radius - 24f, NailDrag + NailDragFar * d)), NailAir, home);
        }

        /// WeaponDef.BotAlt: with four or more out, or three in one big one.
        static bool SpikeBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late || g.callLocalCd > 0f || v.ShootAt == null || !g.CallMoveReady(v.Me))
                return false;
            return g.Tap(v.Me.CallingN >= (Heavy(v.ShootAt) ? 3 : 4), 1f);
        }
    }

    /// Host: one of the Railspike's spikes, stuck in an enemy (or lying where they died: In 0).
    public sealed class Nail
    {
        public int In;
        public V2 At;
        public float Lain;
    }

    public partial class Player
    {
        public readonly List<Nail> Nails = new List<Nail>();  // host: its Railspike's spikes that are out (Railspike.cs)
        public int NailsHome;                                 // host: how many its Magnet has called home
    }

}
