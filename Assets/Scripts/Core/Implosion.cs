using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Hemomancer's Implosion: Blood Moons (picked from Docs/ImplosionRework.md; look Game/ImplosionLook.cs, body Views/Models/HemoClips.cs).
    /// Fire needs the cursor on an enemy within the weapon's Reach (ImplodeTarget, ImplodeReady) and is a chain of four presses on it:
    ///   - The first three each hook a moon of blood out of it, BloodMoonHook s after the press (BloodMoonHooked: the weapon's Damage). The moons circle it
    ///     (BloodMoonAt, the same on every screen) and each cuts every other enemy it meets once (BloodMoonCut). Left alone for BloodMoonHold s they go one
    ///     by one, every BloodMoonDrop s; a press on another enemy starts over there.
    ///   - The fourth brings all three down into it, at BloodMoonLands (BloodMoonFall each), while it's held and enemies within ImplodePullR are pulled in
    ///     (ImplodePull px, never inside it). At ImplodeFall it goes off: BloodMoonBlast to it, BloodMoonArea to everyone within ImplodeAreaR, all thrown up and
    ///     away. Event Horizon: the falls and the blast harder, the pull and the area wider. Each extra projectile: the nearest other enemy within
    ///     ImplodeChain takes the blast too, at ImplodeChainMult.
    /// Heavies, bosses and what never moves take the damage but aren't pulled or thrown. What every screen knows of it: Player.MoonFoe, Moons and MoonSince
    /// (replicated), and FxKind.BloodMoons for the fourth press. The Alt: DeadWeight.cs.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef ImplosionDef() => new WeaponDef
        {
            Damage = 22f, FireInterval = 0.42f, Reach = 480f,
            Id = WeaponId.Implosion, Kit = Kit.Hemomancer, Role = Role.Dps, Choice = 1, Sound = Sfx.MoonHook,
            Range = (g, p, w, x) => p.Def.BodyR + w.Reach * p.Stats.ShotSpeedMult,
            BotAlt = ImplosionBotAlt,
            Name = "Implosion",
            Desc = "Primary Fire: Blood Moons, a chain of four on one enemy: three presses each hook a moon of blood out of it that circles and cuts the enemies round it, and the fourth brings all three down: it implodes, pulling enemies in and blasting them away.\n\nAlternative Fire: Dead Weight: everything in a circle at your cursor floats up, you too, then your fists bring it all crashing down (9 s cooldown).",
            ExtraDesc = "+1 implosion: the blast also hits the next enemy nearest the target (80% damage)",
            AreaDesc = "the implosion's blast and Dead Weight's circle reach 25% farther",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef ImplosionCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Implosion }, MaxStacks = 2, Name = "Event Horizon", Desc = "Implosion pulls enemies in from 30% farther, and its falling moons and blast hit 40% harder",
            Apply = s => { s.ImplodeReachMult += 0.3f; s.ImplodeDmgMult += 0.4f; } };

        public const float ImplodeGrab = 26f;  // how near an enemy the click must land (how far away you can click, and the damage, are the weapon's Reach and Damage)

        public const int BloodMoonCount = 3;
        public const float BloodMoonHook = 0.14f, BloodMoonHold = 1.5f, BloodMoonDrop = 0.4f;
        public const float BloodMoonCut = 12f / 22f, BloodMoonFall = 18f / 22f, BloodMoonBlast = 90f / 22f, BloodMoonArea = 55f / 22f;  // of the weapon's Damage (a moon hooked: 22)
        public static readonly float[] BloodMoonLands = { 0.34f, 0.395f, 0.45f };  // s after the fourth press
        static readonly float[] bloodMoonFar = { 28f, 42f, 50f };                  // how far out of its edge each circles
        public const float ImplodeFall = 0.46f, ImplodeFxTime = 2.4f, ImplodeRest = 0.78f;  // the blast, s after the fourth press; the effect's life, the puddle with it; until you can hook again
        public const float ImplodeAreaR = 135f, ImplodePullR = 200f, ImplodePull = 60f, ImplodeThrow = 50f;
        public const float ImplodeChain = 180f, ImplodeChainMult = 0.8f;
        const float ImplodeAir = 0.6f, BloodMoonNudge = 7f;
        static readonly Rgba ClRed = new Rgba(0.9f, 0.12f, 0.2f);

        class MoonHooking { public int Owner, Target; public float T, Power; }
        class Falling { public int Owner, Target, Extra, Landed; public V2 At; public float T, Power; }

        readonly List<MoonHooking> hookings = new List<MoonHooking>();
        readonly List<Falling> fallings = new List<Falling>();

        /// How big moon `i` is, px.
        public static float BloodMoonSize(int i) => 8.5f + 1.8f * i;

        /// Where moon `i` is off the middle of the enemy it came out of (`bodyR` its radius): `t` s since the first of them was pressed for, `age` s since this one came out.
        public static V2 BloodMoonAt(int i, float t, float age, float bodyR)
        {
            float u = 1f - MathX.Clamp01(age / 0.16f);
            return V2.FromAngle(2.6f + i * MathX.Tau / BloodMoonCount + 7.5f * t) * ((bodyR + bloodMoonFar[i]) * (1f - u * u * u));
        }

        /// Is this enemy already imploding?
        bool IsFalling(int enemyId)
        {
            foreach (var f in fallings)
                if (f.Target == enemyId)
                    return true;
            return false;
        }

        /// Host: one press (from FireBloodWeapon): the next moon out of the enemy under the cursor, or all of them down.
        void FireImplosion(Player p, float power, int extra)
        {
            var e = ImplodeTarget(p, p.AimAt);
            if (e == null || IsFalling(e.Id))
                return;
            int n = e.Id == p.MoonFoe ? p.Moons : 0;
            p.Run.ShotsFired++;
            p.Run.ShotsHit++;
            if (n < BloodMoonCount)
            {
                if (n == 0)
                    p.MoonRun.Clear();
                p.MoonFoe = e.Id;
                p.Moons = n + 1;
                p.MoonSince = 0f;
                p.MoonRun.Born[n] = p.MoonRun.T + BloodMoonHook;
                hookings.Add(new MoonHooking { Owner = p.Id, Target = e.Id, Power = power });
                p.MoonRun.Power = power;
                BroadcastSound(Sfx.MoonHook);
                return;
            }
            ClearMoons(p);
            p.FireCd = Math.Max(p.FireCd, Math.Max(ImplodeFall, ImplodeRest / FireRate(p)));
            fallings.Add(new Falling { Owner = p.Id, Target = e.Id, Extra = extra, At = e.Pos, Power = power });
            if (!StaysDown(e))
                Stun(e, ImplodeFall + 0.15f);
            BroadcastFx(FxKind.BloodMoons, e.Pos, new V2(p.Id, e.Id), ClRed, ImplodeAreaR * AreaMult(p) * p.Stats.ImplodeReachMult, ImplodeFxTime, Sfx.MoonsFall);
        }

        static void ClearMoons(Player p)
        {
            p.MoonFoe = p.Moons = 0;
            p.MoonSince = 0f;
            p.MoonRun.Clear();
        }

        /// Host, every tick: the moons out, hooked, circling and dropping; what they fall on, pulling the others in; the blasts.
        void TickImplosion(float dt)
        {
            foreach (var p in Players.Values)
                TickMoons(p, dt);
            for (int i = hookings.Count - 1; i >= 0; i--)
            {
                var h = hookings[i];
                if ((h.T += dt) < BloodMoonHook)
                    continue;
                hookings.RemoveAt(i);
                Player p;
                Enemy e;
                if (Players.TryGetValue(h.Owner, out p) && !p.Downed && TryFoe(h.Target, out e) && e.Hp > 0f)
                    HitImplode(p, e, p.Weapon.Damage * h.Power);
            }
            for (int i = fallings.Count - 1; i >= 0; i--)
                if (Falls(fallings[i], dt))
                    fallings.RemoveAt(i);
            TickDeadWeights(dt);  // DeadWeight.cs
        }

        void TickMoons(Player p, float dt)
        {
            if (p.Moons <= 0)
                return;
            Enemy t;
            if (p.Weapon.Id != WeaponId.Implosion || p.Downed || !TryFoe(p.MoonFoe, out t) || t.Hp <= 0f)
            {
                ClearMoons(p);
                return;
            }
            var o = p.MoonRun;
            o.T += dt;
            for (int i = 0; i < p.Moons; i++)
                if (o.T >= o.Born[i])
                    MoonCuts(p, t, i);
            if (InDeadWeight(p) || (p.MoonSince += dt) <= BloodMoonHold)
                return;  // (they wait while you're up in the air: DeadWeight.cs)
            p.MoonSince = BloodMoonHold - BloodMoonDrop;
            if (--p.Moons <= 0)
                ClearMoons(p);
        }

        /// Moon `i` of `p`'s round `t`: who it meets, once each.
        void MoonCuts(Player p, Enemy t, int i)
        {
            var o = p.MoonRun;
            V2 at = t.Pos + BloodMoonAt(i, o.T, o.T - o.Born[i], t.Radius);
            foreach (var e in FoesInCircle(at, BloodMoonSize(i) + 3f, by: p.Id))
            {
                if (e == t || !Targetable(e) || !o.Cut[i].Add(e.Id))
                    continue;
                HitImplode(p, e, p.Weapon.Damage * BloodMoonCut * o.Power);
                if (e.Hp > 0f && (Heavy(e) || !StaysDown(e)))
                    PushFoeFrom(e, t.Pos, BloodMoonNudge, V2.FromAngle(p.Aim));
            }
        }

        /// The moons coming down on one enemy; true once it has gone off.
        bool Falls(Falling f, float dt)
        {
            Player p;
            if (!Players.TryGetValue(f.Owner, out p))
                return true;
            Enemy e;
            bool alive = TryFoe(f.Target, out e) && e.Hp > 0f;
            if (alive)
                f.At = e.Pos;
            float pullR = ImplodePullR * p.Stats.ImplodeReachMult, speed = ImplodePull / ImplodeFall;
            foreach (var o in AllFoes(by: p.Id))  // the others drawn in, never inside it
            {
                if (o.Id == f.Target || IsSpawning(o) || o.Hp <= 0f || o.Pos.FartherOrAt(f.At, pullR + o.Radius))
                    continue;
                V2 toward = f.At - o.Pos;
                if (StaysDown(o))
                {
                    RockBack(o, toward.Normalized() * (speed * dt));
                    continue;
                }
                float d = toward.Length, stop = (alive ? e.Radius : 10f) + o.Radius;
                if (d > stop + 0.5f)
                    o.Pos = ClampToArena(o.Pos + toward / d * Math.Min(speed * dt, d - stop), o.Radius);
            }
            f.T += dt;
            while (f.Landed < BloodMoonCount && f.T >= BloodMoonLands[f.Landed])
            {
                f.Landed++;
                if (alive && !p.Downed)
                    HitImplode(p, e, p.Weapon.Damage * f.Power * BloodMoonFall * p.Stats.ImplodeDmgMult);
            }
            if (f.T < ImplodeFall)
                return false;
            if (!p.Downed)
                Detonate(p, f, alive && e.Hp > 0f ? e : null);
            return true;
        }

        /// The blast: the target, everything round it (thrown up and away), and one more enemy near it per extra projectile.
        void Detonate(Player p, Falling f, Enemy target)
        {
            float dmg = p.Weapon.Damage * f.Power, areaR = ImplodeAreaR * AreaMult(p) * p.Stats.ImplodeReachMult;
            V2 ahead = AwayFrom(f.At, p.Pos, V2.FromAngle(p.Aim));
            var hit = new List<Enemy>();
            if (target != null)
            {
                hit.Add(target);
                HitImplode(p, target, dmg * BloodMoonBlast * p.Stats.ImplodeDmgMult);
                ThrownOff(target, ahead);
            }
            foreach (var o in AllFoes(by: p.Id))
            {
                if (hit.Contains(o) || IsSpawning(o) || o.Hp <= 0f || o.Pos.FartherOrAt(f.At, areaR + o.Radius))
                    continue;
                hit.Add(o);
                HitImplode(p, o, dmg * BloodMoonArea);
                ThrownOff(o, AwayFrom(o.Pos, f.At, ahead));
            }
            PropBlast(f.At, areaR, p.Id);
            var chained = new List<Enemy>();
            for (int k = 0; k < f.Extra; k++)
            {
                Enemy next = null;
                foreach (var o in AllFoes(by: p.Id))
                    if (o.Id != f.Target && !chained.Contains(o) && !IsSpawning(o) && o.Hp > 0f && o.Pos.CloserThan(f.At, ImplodeChain + o.Radius)
                        && (next == null || o.Pos.DistanceSq(f.At) < next.Pos.DistanceSq(f.At)))
                        next = o;
                if (next == null)
                    break;
                chained.Add(next);
                HitImplode(p, next, dmg * BloodMoonBlast * ImplodeChainMult * p.Stats.ImplodeDmgMult);
                BroadcastFx(FxKind.Implode, next.Pos, ClRed, next.Radius + 30f, 0.35f, Sfx.None);
            }
        }

        void ThrownOff(Enemy e, V2 way)
        {
            if (e.Hp <= 0f)
                return;
            if (StaysDown(e))
            {
                RockBack(e, way * ImplodeThrow);
                return;
            }
            KnockEnemy(e, way * ImplodeThrow);
            Launch(e, ImplodeAir);  // Launch.cs
        }

        // --- Network: the player's Implosion fields (SyncPlayer) ---

        void SyncImplosion(NetSync s, Player p)
        {
            s.Int(ref p.MoonFoe);  // the enemy its moons are round, how many, the time since the last was pressed for
            s.Byte(ref p.Moons);
            s.Float(ref p.MoonSince);
        }

        /// The enemy an Implosion would hit: the one nearest `at` whose body is within ImplodeGrab of it, and in
        /// reach of the player. Screens pass `drawn` to use where enemies are drawn (the target marker).
        public Enemy ImplodeTarget(Player p, V2 at, bool drawn = false)
        {
            float reach = WeaponRange(p);
            Enemy best = null;
            float bestGap = ImplodeGrab;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (IsSpawning(e) || e.Hp <= 0f)
                    continue;
                V2 pos = drawn ? e.Disp : e.Pos;
                float gap = pos.DistanceTo(at) - e.Radius;
                if (gap <= bestGap && pos.DistanceTo(p.Pos) - e.Radius <= reach)
                {
                    best = e;
                    bestGap = gap;
                }
            }
            return best;
        }

        void HitImplode(Player p, Enemy e, float dmg)
        {
            float hit = dmg * HomingCost(p) * NinjaHitMult(p.Id, Defs.ImplodeShot, e);
            HurtEnemy(e, hit, p.Id);
            var pseudo = new Bullet { Pos = e.Pos, Vel = (e.Pos - p.Pos).Normalized(), Owner = p.Id, Dmg = hit, Kind = Defs.ImplodeShot };
            BloodShotHit(pseudo, e, hit);
            OnBulletHit(pseudo, e);
        }
    }

    /// Host: one player's moons (Implosion.cs).
    public class MoonPlay
    {
        public float T, Power = 1f;                                  // since the first press
        public readonly float[] Born = new float[Game.BloodMoonCount];  // ...that each came out at
        internal readonly HashSet<int>[] Cut = { new HashSet<int>(), new HashSet<int>(), new HashSet<int>() };  // who each has cut

        public void Clear()
        {
            T = 0f;
            foreach (var c in Cut)
                c.Clear();
        }
    }

    public partial class Player
    {
        public int MoonFoe, Moons;  // Implosion: the enemy its moons of blood are round, and how many, 0-3 (replicated)
        public float MoonSince;     // ...and the seconds since the last press (replicated)
        public readonly MoonPlay MoonRun = new MoonPlay();
    }
}
