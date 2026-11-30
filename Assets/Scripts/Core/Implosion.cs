using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Hemomancer's Implosion (reworked: look Game/ImplosionLook.cs, preview `IMPLOSION=<s>` Tools/Preview/ShotImplosion.cs):
    ///   - Fire needs the cursor on an enemy within the weapon's Reach (ImplodeTarget, ImplodeReady). Each click on the same enemy
    ///     lands the next stage of Collapse (`Player.ClTarget`, `ClStage` 1-4, `ClT` seconds since the click, all replicated),
    ///     for ClStageMult of the weapon's Damage (12, 18, 26, 36); another enemy starts over at stage 1. Stages hold ClHold s,
    ///     then drop one every ClDecay s.
    ///   - The 5th click implodes it: it's held (stunned) for ImplodeFall s while enemies within ImplodePullR are pulled in
    ///     (ImplodePull px, never inside it; not Heavies), then it takes ImplodeBlastMult (110) and every enemy within ImplodeAreaR
    ///     takes ImplodeAreaMult (50) and is thrown back. Event Horizon: the blast harder, the pull and area wider. Each extra
    ///     projectile: the nearest other enemy within ImplodeChain takes the blast too, at ImplodeChainMult.
    ///   - Alt (Msg.WeaponDash, WeaponAlt.Hemorrhage), Hemorrhage: the enemy under the cursor bursts into thorns of its own blood,
    ///     taking HemoHitMult (25) and a bleed stack; HemoSpikes + HemoPerStage a Collapse stage on it (the thorns' angles from
    ///     HemoSpikeAngle, the same on every screen) reach HemoReach and cut every other enemy they cross once for HemoSpikeMult
    ///     (30) and a bleed stack. It spends a charge (`Player.HemoCharges`, replicated, up to HemoMax); each Implosion click on an
    ///     enemy gives one back. No health cost.
    public partial class Game
    {
        public const float ClHold = 1.5f, ClDecay = 0.4f;
        public const float ImplodeFall = 0.45f, ImplodeFxTime = 1.05f;  // held while the others fall in; the effect plays on past the blast
        public const float ImplodeBlastMult = 110f / 12f, ImplodeAreaMult = 50f / 12f;  // of the weapon's Damage (the first stage's 12)
        public const float ImplodeAreaR = 140f, ImplodePullR = 200f, ImplodePull = 60f, ImplodeThrow = 18f;
        public const float ImplodeChain = 180f, ImplodeChainMult = 0.6f;
        public const int HemoMax = 2, HemoSpikes = 8, HemoPerStage = 2;
        public const float HemoReach = 160f, HemoHalfWidth = 8f, HemoHitMult = 25f / 12f, HemoSpikeMult = 30f / 12f, HemoBleed = 6f;
        public const float HemoFxTime = 0.78f;
        static readonly float[] ClStageMult = { 1f, 1.5f, 26f / 12f, 3f };
        static readonly Rgba ClRed = new Rgba(0.9f, 0.12f, 0.2f);

        class Falling { public int Owner, Target, Extra; public V2 At; public float T, Power; }

        readonly List<Falling> falling = new List<Falling>();

        /// The damage of Collapse stage `stage` (1-4), as a share of the weapon's Damage.
        public static float ClStageDamage(int stage) => ClStageMult[Math.Max(1, Math.Min(4, stage)) - 1];

        /// A number in [0, 1) from i and seed, the same on every screen (Hemorrhage's thorns).
        public static float HemoHash(int i, float seed)
        {
            double v = Math.Sin(i * 12.9898 + seed * 78.233) * 43758.5453;
            return (float)(v - Math.Floor(v));
        }

        /// Thorn i of n: its angle, and its length as a share of HemoReach (every other one shorter).
        public static float HemoSpikeAngle(int i, int n, float seed) => seed + i * MathX.Tau / n + (HemoHash(i, seed) - 0.5f) * 0.24f;
        public static float HemoSpikeLength(int i, float seed) => (i % 2 == 1 ? 0.8f : 1f) * (0.85f + 0.15f * HemoHash(i + 9, seed));

        /// Is this enemy already falling into its own implosion?
        bool IsFalling(int enemyId)
        {
            foreach (var f in falling)
                if (f.Target == enemyId)
                    return true;
            return false;
        }

        /// Host: one Implosion click (from FireBloodWeapon): the next Collapse stage on the enemy under the cursor, or the implosion.
        void FireImplosion(Player p, float power, int extra)
        {
            var e = ImplodeTarget(p, p.AimAt);
            if (e == null || IsFalling(e.Id))
                return;
            int stage = e.Id == p.ClTarget ? p.ClStage + 1 : 1;
            p.HemoCharges = Math.Min(HemoMax, p.HemoCharges + 1);
            p.Run.ShotsFired++;
            p.Run.ShotsHit++;
            if (stage <= 4)
            {
                p.ClTarget = e.Id;
                p.ClStage = stage;
                p.ClT = 0f;
                HitImplode(p, e, p.Weapon.Damage * ClStageDamage(stage) * power);
                BroadcastSound(Sfx.ImplodeSqueeze);  // its blood squeezed tighter (SpellWeaponSoundBank.cs)
                return;
            }
            p.ClTarget = 0;
            p.ClStage = 0;
            p.ClT = 0f;
            float areaR = ImplodeAreaR * AreaMult(p) * p.Stats.ImplodeReachMult;
            falling.Add(new Falling { Owner = p.Id, Target = e.Id, Extra = extra, At = e.Pos, Power = power });
            if (!Heavy(e))
                Stun(e, ImplodeFall + 0.15f);
            BroadcastFx(FxKind.ImplosionBlast, e.Pos, ClRed, areaR, ImplodeFxTime, Sfx.ImplodeBlast);
        }

        /// Host, every tick: Collapse holding and dropping, falling enemies pulling the others in, then the blasts.
        void TickImplosion(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.Weapon.Id != WeaponId.Implosion || p.Downed)
                {
                    p.ClTarget = 0;
                    p.ClStage = 0;
                    continue;
                }
                if (p.ClStage <= 0)
                    continue;
                Enemy t;
                if (!TryFoe(p.ClTarget, out t) || t.Hp <= 0f)
                {
                    p.ClTarget = 0;
                    p.ClStage = 0;
                    continue;
                }
                if ((p.ClT += dt) > ClHold)
                {
                    p.ClT = ClHold - ClDecay;
                    if (--p.ClStage <= 0)
                    {
                        p.ClTarget = 0;
                        p.ClStage = 0;
                    }
                }
            }
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var f = falling[i];
                Player p;
                if (!Players.TryGetValue(f.Owner, out p))
                {
                    falling.RemoveAt(i);
                    continue;
                }
                Enemy e;
                bool alive = TryFoe(f.Target, out e) && e.Hp > 0f;
                if (alive)
                    f.At = e.Pos;
                float pullR = ImplodePullR * p.Stats.ImplodeReachMult, speed = ImplodePull / ImplodeFall;
                foreach (var o in AllFoes(by: p.Id))  // the others drawn in, never inside it
                {
                    if (o.Id == f.Target || IsSpawning(o) || o.Hp <= 0f || Heavy(o) || o.Pos.FartherOrAt(f.At, pullR + o.Radius))
                        continue;
                    V2 toward = f.At - o.Pos;
                    float d = toward.Length, stop = (alive ? e.Radius : 10f) + o.Radius;
                    if (d > stop + 0.5f)
                        o.Pos = ClampToArena(o.Pos + toward / d * Math.Min(speed * dt, d - stop), o.Radius);
                }
                if ((f.T += dt) < ImplodeFall)
                    continue;
                falling.RemoveAt(i);
                if (!p.Downed)
                    Detonate(p, f, alive ? e : null);
            }
        }

        /// The blast: the target, everything round it (thrown back), and one more enemy near it per extra projectile.
        void Detonate(Player p, Falling f, Enemy target)
        {
            float dmg = p.Weapon.Damage * f.Power, areaR = ImplodeAreaR * AreaMult(p) * p.Stats.ImplodeReachMult;
            var hit = new List<Enemy>();
            if (target != null)
            {
                hit.Add(target);
                HitImplode(p, target, dmg * ImplodeBlastMult * p.Stats.ImplodeDmgMult);
            }
            foreach (var o in AllFoes(by: p.Id))
            {
                if (hit.Contains(o) || IsSpawning(o) || o.Hp <= 0f || o.Pos.FartherOrAt(f.At, areaR + o.Radius))
                    continue;
                hit.Add(o);
                HitImplode(p, o, dmg * ImplodeAreaMult);
                V2 away = o.Pos - f.At;
                float d = away.Length;
                if (!Heavy(o) && d > 0.01f)
                    o.Pos = ClampToArena(o.Pos + away / d * ImplodeThrow, o.Radius);
            }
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
                HitImplode(p, next, dmg * ImplodeBlastMult * ImplodeChainMult * p.Stats.ImplodeDmgMult);
                BroadcastFx(FxKind.Implode, next.Pos, ClRed, next.Radius + 30f, 0.35f, Sfx.None);
            }
            BroadcastFx(FxKind.Ring, f.At, ClRed, areaR, 0.3f, Sfx.Explode);
        }

        /// Host: the Alt, Hemorrhage, at `aimAt`.
        void HostHemorrhage(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.Implosion || p.Downed || p.HemoCharges <= 0)
                return;
            var e = ImplodeTarget(p, aimAt);
            if (e == null)
                return;
            p.HemoCharges--;
            int stage = e.Id == p.ClTarget ? p.ClStage : 0, n = HemoSpikes + HemoPerStage * stage;
            float seed = Rand(0f, MathX.Tau), dmg = p.Weapon.Damage;
            HitImplode(p, e, dmg * HemoHitMult);
            ApplyBleed(e, HemoBleed, p.Id);
            var cut = new List<Enemy>();
            for (int i = 0; i < n; i++)
            {
                V2 from = e.Pos, to = e.Pos + V2.FromAngle(HemoSpikeAngle(i, n, seed)) * (HemoReach * HemoSpikeLength(i, seed));
                foreach (var o in AllFoes(by: p.Id))
                {
                    if (o == e || cut.Contains(o) || IsSpawning(o) || o.Hp <= 0f || o.Pos.DistanceToSegment(from, to) > o.Radius + HemoHalfWidth)
                        continue;
                    cut.Add(o);
                    HitImplode(p, o, dmg * HemoSpikeMult);
                    ApplyBleed(o, HemoBleed, p.Id);
                }
            }
            BroadcastFx(FxKind.Hemorrhage, e.Pos, new V2(n, seed), ClRed, e.Radius, HemoFxTime, Sfx.Explode);
        }

        /// Your own game: Alt was pressed with the Implosion (the host checks the rest).
        bool LocalHemorrhage(Player me, bool pressed, V2 aimAt)
        {
            if (me.Weapon.Id != WeaponId.Implosion)
                return false;
            if (!pressed)
                return true;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Hemorrhage, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Hemorrhage);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        // --- Network: the player's Implosion fields (SyncPlayer) ---

        void SyncImplosion(NetSync s, Player p)
        {
            s.Int(ref p.ClTarget);  // Collapse: the enemy, its stage, the time since the click
            s.Byte(ref p.ClStage);
            s.Float(ref p.ClT);
            s.Byte(ref p.HemoCharges);  // Hemorrhage's charges
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Hemorrhage on a target with company.
        static bool ImplosionBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (late || me.HemoCharges <= 0)
                return false;
            var e = g.ImplodeTarget(me, aimAt);
            return e != null && g.Tap(g.EnemiesNear(e.Pos, HemoReach * 0.8f) >= 3, 1.5f);
        }
    }
}
