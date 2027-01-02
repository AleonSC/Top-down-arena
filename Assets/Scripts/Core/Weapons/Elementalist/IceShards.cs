using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Ice Shards (DPS Elementalist). Fire: shards gather in orbit round you (FireIceShards) and launch at enemies that come near (TickOrbiters).
    ///
    /// Their Alt, the Shard Spin (held; Msg.WeaponDash, WeaponAlt.SpinOn / WeaponAlt.SpinOff): while it is held, the
    /// shards in orbit stop launching and whirl round you very fast, out at SpinR, as a contact weapon. Every SpinTick each
    /// enemy touching the ring (or inside it) takes the weapon's damage times SpinHitsPerShard a second per shard in orbit,
    /// and the gated ice chill like a launched shard. Casting still adds shards. Let go and they go back to launching.
    /// Player.ShardSpin is replicated (SyncShardSpin); the look is in Game/WorldRenderer.cs (the orbit, spun up client-side).
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef IceShardsDef() => new WeaponDef
        {
            Damage = 10.5f, FireInterval = 0.3f, Speed = 520f, Life = 1f,
            Id = WeaponId.IceShards, BotAltHold = true, Kit = Kit.Elementalist, Role = Role.Dps, Choice = 2, Sound = Sfx.IceShardsLaunch,
            BotAlt = IceShardsBotAlt,
            Name = "Ice Shards",
            Desc = "Primary Fire: Ice shards orbit you, then launch homing at nearby enemies.\n\nAlternative Fire: Hold to spin the shards very fast round you, cutting and chilling every enemy they touch.",
            ExtraDesc = "+1 shard a cast, +2 in orbit, and faster launches",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef IceShardsCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.IceShards }, MaxStacks = 2, Name = "Frozen Halo", Desc = "Ice Shards' orbit holds 2 more shards, and they launch at enemies 25% farther out",
            Apply = s => { s.OrbitExtra += 2; s.LaunchRangeMult += 0.25f; } };

        public const float OrbitRadius = 34f, LaunchRange = 300f, LaunchEvery = 0.08f, MissileTurn = 6f;  // launching outpaces casting, so more missiles a cast is more damage

        public const float SpinR = 52f, SpinShardR = 7f, SpinTick = 0.1f, SpinHitsPerShard = 2f, SpinTurn = 22f;  // px out, px a shard, s between hits, hits a shard a second, radians a second (the look)

        readonly Dictionary<int, float> spinCd = new Dictionary<int, float>();  // host: each spinning player's time to the next hit

        /// Your own game: Ice Shards' Alt is held, so both edges go to the host.
        bool LocalShardSpin(Player me, bool pressed, bool released, V2 aimAt)
        {
            if (me.Weapon.Id != WeaponId.IceShards)
                return false;
            if (!pressed && !released)
                return true;
            byte kind = pressed ? WeaponAlt.SpinOn : WeaponAlt.SpinOff;
            if (IsHost)
                HostWeaponDash(MyId, kind, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(kind);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// From HostWeaponDash: the Shard Spin's kinds.
        bool HostShardSpinDash(Player p, int kind)
        {
            if (kind != WeaponAlt.SpinOn && kind != WeaponAlt.SpinOff)
                return false;
            bool on = kind == WeaponAlt.SpinOn && p.Weapon.Id == WeaponId.IceShards && !p.Downed;
            if (on && !p.ShardSpin)
            {
                spinCd[p.Id] = 0f;
                BroadcastSound(Sfx.IceShardsForm);
            }
            p.ShardSpin = on;
            return true;
        }

        /// Host, every tick (before TickOrbiters): the spinning ring's contact hits.
        void TickShardSpin(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (!p.ShardSpin)
                    continue;
                if (p.Downed || p.Weapon.Id != WeaponId.IceShards || State == MatchState.GameOver || Riding(p) || TankOn(p))  // (boarding drops the SpinOff press: HostWeaponDash)
                {
                    p.ShardSpin = false;
                    continue;
                }
                float cd;
                spinCd.TryGetValue(p.Id, out cd);
                cd -= dt;
                if (cd <= 0f && p.Orbiters > 0 && p.StunT <= 0f)
                {
                    cd += SpinTick;
                    float hit = p.Weapon.Damage * p.Stats.DmgMult * p.Orbiters * SpinHitsPerShard * SpinTick;
                    foreach (var e in AllFoes(by: p.Id))
                    {
                        if (!Targetable(e) || !e.Pos.WithinReach(p.Pos, SpinR + SpinShardR + e.Radius))
                            continue;
                        WeaponHurt(e, hit, p.Id);
                        if (!Heavy(e))
                            Chill(e, 1, IceShardChillTime, 1f - IceShardSlow, gated: true);  // a shard's chill (Chill.cs)
                    }
                }
                spinCd[p.Id] = Math.Max(cd, 0f);
            }
        }

        // --- Network: the player's Shard Spin (SyncPlayer) ---

        void SyncShardSpin(NetSync s, Player p) => s.Bool(ref p.ShardSpin);

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): spin while enemies crowd in and there are shards to spin.
        static bool IceShardsBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            int near = g.EnemiesNear(v.Me.Pos, SpinR + 40f);
            if (g.botAltWas)
                return v.Me.Orbiters > 0 && near >= 1 && g.botAltHoldT < 5f;
            return v.Me.Orbiters >= 3 && g.Tap(near >= 2, 1f);
        }

        /// Fire: conjured into orbit round you (TickOrbiters launches them at enemies that come near). With the orbit full, the cast flies
        /// at your aim instead: fanned out, homing.
        void FireIceShards(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            int n = 3 + extra;
            if (p.Orbiters < OrbitCap(extra, p))
            {
                p.Orbiters = Math.Min(OrbitCap(extra, p), p.Orbiters + n);
                BroadcastSound(Sfx.IceShardsForm);  // conjured into orbit (SpellWeaponSoundBank.cs)
                return;
            }
            for (int i = 0; i < n; i++)
                SpawnBullet(Defs.ArcaneShot, muzzle, V2.FromAngle(aim + (i * 2f / (n - 1) - 1f) * 0.3f) * w.Speed, 0f, w.Life, w.Damage * dmg, p.Id, false, MissileTurn);
        }

        public static int OrbitCap(int extra, Player p = null) => 6 + 2 * extra + (p != null ? p.Stats.OrbitExtra : 0);  // (Frozen Halo: more)

        /// Where the i-th of n orbiting missiles is now (the same formula draws them).
        public static V2 OrbiterPos(V2 center, int i, int n, float t) => center + V2.FromAngle(t * 3f + MathX.Tau * i / Math.Max(1, n)) * OrbitRadius;

        /// Host, every tick: while an enemy is within LaunchRange, orbiting missiles launch at the nearest, one every LaunchEvery.
        void TickOrbiters(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.LaunchCd -= dt;
                if (p.Orbiters <= 0)
                    continue;
                if (p.Downed || p.Weapon.Id != WeaponId.IceShards)
                {
                    p.Orbiters = 0;
                    continue;
                }
                if (p.LaunchCd > 0f || p.ShardSpin || State == MatchState.GameOver)
                    continue;  // (spinning: they stay in the ring, IceShards.cs)
                var e = NearestEnemy(p.Pos, LaunchRange * p.Stats.LaunchRangeMult, by: p.Id);  // (Frozen Halo: farther)
                if (e == null)
                    continue;
                V2 from = OrbiterPos(p.Pos, p.Orbiters - 1, p.Orbiters, AnimT);
                var w = p.Weapon;
                SpawnBullet(Defs.ArcaneShot, from, (e.Pos - from).Normalized() * w.Speed, 0f, w.Life, w.Damage * p.Stats.DmgMult, p.Id, false, MissileTurn);
                p.Orbiters--;
                p.LaunchCd = LaunchEvery / (1f + 0.35f * ExtraShots(p));  // more missiles a cast: they launch faster too
            }
        }
    }
}
