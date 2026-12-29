using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Tank Soldier's Alt fires, animated with Visual effects on (Juice.cs runs this; TankAltLook.cs draws the shapes):
    ///   Skeet           from above, a blast with a shockwave, sparks and rolling smoke, the gun kicked hard (TankAltPose; the 3D view's is
    ///                   ScatterMoves.cs), a shake on your own screen; a grenade loading pops into its pip.
    ///   Proximity Shell a mortar puff at the cannon, a smoke trail on the way in, a thump of dust and sparks on landing, shrapnel
    ///                   and a kick when it goes off.
    public partial class ArenaApp
    {
        class AltSeen { public float DumpT = -99f, LoadT = -99f; public int Shells; }
        class AltZone { public ZoneKind Kind; public V2 Pos; public float T, Duration, Aim, Radius; public bool Landed; public int Owner; }

        readonly Dictionary<int, AltSeen> altSeen = new Dictionary<int, AltSeen>();
        readonly Dictionary<int, AltZone> altZones = new Dictionary<int, AltZone>();
        readonly List<int> altGone = new List<int>();

        public const float DumpKick = 0.2f, DumpBreak = 0.55f, ShellPop = 0.35f;

        void ClearTankAltLooks()
        {
            altSeen.Clear();
            altZones.Clear();
        }

        AltSeen AltOf(int id)
        {
            AltSeen s;
            if (!altSeen.TryGetValue(id, out s))
                altSeen[id] = s = new AltSeen();
            return s;
        }

        /// Seconds since this player's Skeet shot and since a shell last loaded (large when never).
        float DumpAge(Player p) { AltSeen s; return altSeen.TryGetValue(p.Id, out s) ? juiceClock - s.DumpT : 99f; }
        float ShellLoadAge(Player p) { AltSeen s; return altSeen.TryGetValue(p.Id, out s) ? juiceClock - s.LoadT : 99f; }

        /// The Scattergun after a Skeet shot, from above: kicked well back, then pumped (`pump` slides the fore-end).
        void TankAltPose(Player p, ref float kick, ref float pump)
        {
            if (p.Weapon.Id != WeaponId.Scattergun)
                return;
            float age = DumpAge(p);
            if (age < DumpKick)
                kick = Mathf.Max(kick, 15f * Sq(1f - age / DumpKick));
            float tb = (age - DumpKick) / (DumpBreak - DumpKick);
            if (tb > 0f && tb < 1f)
                pump = Mathf.Max(pump, 14f * Mathf.Sin(MathX.Pi * tb));
        }

        /// Juice's effects pass: a grenade shot out of the air (FxKind.Skeet).
        void SkeetFeel(Effect fx)
        {
            int owner = (int)(fx.Radius / 10f);
            if (In3D)
            {
                if (game.Players.TryGetValue(owner, out var by))
                    ScSkeetShot(by, fx);  // (ScatterMoves.cs)
                if (owner == game.MyId)
                {
                    Hold(0.05f, 0.15f);
                    TankGunPan((fx.Pos2 - fx.Pos).Normalized(), ScatterPushPx, 0.24f);
                }
                return;
            }
            AltOf(owner).DumpT = juiceClock;
            V2 dir = (fx.Pos2 - fx.Pos).Normalized(), at = fx.Pos;
            AddPart(new Part { Kind = PMuzzle, Pos = at, Rot = dir.Angle, Life = 0.08f, Max = 0.08f, Size = 30f, Col = new Rgba(0.6f, 0.9f, 1f) });
            AddPart(new Part { Kind = PFlash, Pos = at + dir * 8f, Life = 0.1f, Max = 0.1f, Size = 22f, Col = Rgba.White });
            Ring(at + dir * 14f, 40f, 0.25f, new Rgba(0.45f, 0.85f, 1f, 0.8f));
            for (int i = 0; i < 8; i++)
            {
                float a = dir.Angle + Rnd(-0.5f, 0.5f), sp = Rnd(150f, 380f);
                AddPart(new Part { Kind = PSpark, Pos = at, Vel = V2.FromAngle(a) * sp, Life = Rnd(0.1f, 0.22f), Max = 0.22f, Size = Rnd(1.4f, 2.2f), Col = new Rgba(0.5f, 0.9f, 1f) });
            }
            for (int i = 0; i < 6; i++)
            {
                float life = Rnd(0.5f, 0.9f);
                AddPart(new Part { Kind = PDust, Pos = at + dir * Rnd(0f, 14f), Vel = dir * Rnd(40f, 140f) + new V2(0f, -Rnd(10f, 30f)), Life = life, Max = life, Size = Rnd(5f, 9f), Col = SmokeCol });
            }
            if (owner == game.MyId)
                Shake(0.12f);
        }

        /// Each frame: shells popping into their pips, and the mines' flight, landing and bursting.
        void UpdateTankAltLooks(float dt)
        {
            foreach (var p in game.Players.Values)
            {
                var s = AltOf(p.Id);
                if (p.ScatShells > s.Shells && p.Weapon.Id == WeaponId.Scattergun)
                {
                    s.LoadT = juiceClock;
                    V2 c = ShellPipAt(p, p.ScatShells - 1);
                    Sparks(c, ShockBlue, 6, 90f, 0.25f, 1.4f);
                    Ring(c, 14f, 0.25f, ShockBlue.WithAlpha(0.8f));
                }
                s.Shells = p.ScatShells;
            }
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.ProximityShell)
                    continue;
                AltZone a;
                if (!altZones.TryGetValue(z.Id, out a))
                {
                    float seenAge = z.Duration - z.T;
                    altZones[z.Id] = a = new AltZone { Kind = z.Kind, Owner = z.Owner, Landed = seenAge > Game.MineArm + 0.15f };  // (already down when first seen: no thump)
                    Player owner;
                    if (seenAge < 0.15f && game.Players.TryGetValue(z.Owner, out owner))  // the launch: a puff and a flash at the gun
                    {
                        V2 m = owner.Disp + V2.FromAngle(z.Aim) * (owner.Def.BodyR + 16f);
                        AddPart(new Part { Kind = PMuzzle, Pos = m, Rot = z.Aim, Life = 0.07f, Max = 0.07f, Size = 30f, Col = MineAmber });
                        for (int i = 0; i < 5; i++)
                        {
                            float life = Rnd(0.4f, 0.7f);
                            AddPart(new Part { Kind = PDust, Pos = m, Vel = V2.FromAngle(z.Aim + Rnd(-0.6f, 0.6f)) * Rnd(30f, 100f), Life = life, Max = life, Size = Rnd(5f, 8f), Col = SmokeCol });
                        }
                    }
                }
                a.Pos = z.Pos; a.T = z.T; a.Duration = z.Duration; a.Aim = z.Aim; a.Radius = z.Radius;
                float age = z.Duration - z.T;
                if (age < Game.MineArm)
                {
                    float lift;
                    V2 at = LobbedAt(z, age / Game.MineArm, out lift) + new V2(0f, -lift);
                    if (Rnd(0f, 1f) < 0.7f)  // the trail: smoke behind the shell
                    {
                        float life = Rnd(0.3f, 0.55f);
                        AddPart(new Part { Kind = PDust, Pos = at, Vel = new V2(Rnd(-12f, 12f), Rnd(-20f, 0f)), Life = life, Max = life, Size = Rnd(3f, 5.5f), Col = SmokeCol });
                    }
                    continue;
                }
                if (!a.Landed)
                {
                    a.Landed = true;
                    Ring(z.Pos, 30f, 0.3f, new Rgba(0.75f, 0.7f, 0.6f, 0.6f));
                    Sparks(z.Pos, MineAmber, 8, 140f, 0.2f, 1.5f);
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = MathX.Tau * i / 8f, life = Rnd(0.35f, 0.6f);
                        AddPart(new Part { Kind = PDust, Pos = z.Pos, Vel = V2.FromAngle(ang) * Rnd(50f, 90f), Life = life, Max = life, Size = Rnd(4f, 7f), Col = DustColor });
                    }
                }
            }
            // Gone: an armed mine that went before its time burst under an enemy.
            altGone.Clear();
            foreach (var kv in altZones)
                if (!game.Zones.ContainsKey(kv.Key))
                    altGone.Add(kv.Key);
            foreach (int id in altGone)
            {
                var a = altZones[id];
                altZones.Remove(id);
                if (a.Kind != ZoneKind.ProximityShell || !a.Landed || a.T < 0.2f)
                    continue;
                for (int i = 0; i < 14; i++)  // shrapnel: the fins and casing torn apart
                {
                    float ang = Rnd(0f, MathX.Tau), sp = Rnd(200f, 420f);
                    AddPart(new Part { Kind = PSpark, Pos = a.Pos, Vel = V2.FromAngle(ang) * sp, Life = Rnd(0.18f, 0.32f), Max = 0.32f, Size = Rnd(1.6f, 2.6f), Col = i % 3 == 0 ? Rgba.White : MineAmber });
                }
                for (int i = 0; i < 3; i++)
                    AddPart(new Part { Kind = PCasing, Pos = a.Pos, Vel = V2.FromAngle(Rnd(0f, MathX.Tau)) * Rnd(120f, 200f), Rot = Rnd(0f, MathX.Tau), Spin = Rnd(-20f, 20f), Life = 0.7f, Max = 0.7f, Size = 4f, Col = MineSteel.Mix(Rgba.White, 0.3f) });
                Ring(a.Pos, a.Radius * 1.1f, 0.3f, MineAmber.WithAlpha(0.9f));
                Player mine;
                if (game.Players.TryGetValue(game.MyId, out mine) && mine.Pos.DistanceTo(a.Pos) < 420f)
                    Shake(a.Owner == game.MyId ? 0.16f : 0.08f);
            }
        }
    }
}
