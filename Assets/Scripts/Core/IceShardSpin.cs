using System;
using System.Collections.Generic;

namespace Arena
{
    /// Ice Shards' Alt, the Shard Spin (held; Msg.WeaponDash, WeaponAlt.SpinOn / WeaponAlt.SpinOff): while it is held, the
    /// shards in orbit stop launching and whirl round you very fast, out at SpinR, as a contact weapon. Every SpinTick each
    /// enemy touching the ring (or inside it) takes the weapon's damage times SpinHitsPerShard a second per shard in orbit,
    /// and the gated ice chill like a launched shard. Casting still adds shards. Let go and they go back to launching.
    /// Player.ShardSpin is replicated (SyncShardSpin); the look is in Game/WorldRenderer.cs (the orbit, spun up client-side).
    public partial class Game
    {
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
    }
}
