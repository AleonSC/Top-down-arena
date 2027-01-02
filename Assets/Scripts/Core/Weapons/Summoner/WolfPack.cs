using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Wolf Whistle's pack (the DPS Summoner's weapon; what it does when you whistle: WolfWhistle.cs, its Alt: MoonHowl.cs).
    ///   Growing: you start with one wolf (Player.PackGiven: plus one per extra projectile and per Barrage, also when the card
    ///     comes later). Every PackKillsPerWolf of your kills, a wolf joins, up to PackCap. With every slot taken, the new
    ///     wolf replaces your most wounded one instead. Player.PackKills is the count towards the next one (replicated, for
    ///     the pips under your feet). If the whole pack falls, one finds its way back after PackBack s.
    ///   Soaking: PackShare of every hit you take goes to the pack instead (PackSoak, from Damage), always the most
    ///     wounded wolf first, so they fall one at a time. A wolf at 0 health is gone. That is the price of the pack.
    ///     A wolf's health grows with the enemies' damage each wave (EnemyDamageScale), so a wolf soaks the same share
    ///     of hits all run. Pack Bond makes it tougher.
    public partial class Game
    {
        public const int PackMax = 5, PackKillsPerWolf = 10;
        public const float PackShare = 0.1f, WolfHp = 20f, PackBack = 4f;

        /// One of the Wolf Whistle's pack (not Alpha Call's or Legion's short-lived wolves).
        static bool PackWolf(Minion m, int owner) => m.Owner == owner && m.Kind == MinionKind.Wolf && m.Companion;

        /// Companions a weapon keeps that aren't the weapon's own (legendaries and Force Pact: they stay).
        static bool OtherCompanion(Minion m) =>
            m.Kind == MinionKind.WardenGuard || m.Kind == MinionKind.Thrall || m.Kind == MinionKind.HiveDrone || m.Kind == MinionKind.TwinScythe || IsCalling(m.Kind);  // (and the Calling minions, Callings.cs)

        /// A pack wolf's full health this wave.
        float WolfMaxHp(Player p) => WolfHp * EnemyDamageScale(Math.Max(1, Wave)) * p.Stats.MinionToughMult;

        readonly List<Minion> packScratch = new List<Minion>();
        readonly List<int> packGone = new List<int>();

        /// The player's pack, the first to join first.
        List<Minion> PackOf(Player p)
        {
            packScratch.Clear();
            foreach (var m in Minions.Values)
                if (PackWolf(m, p.Id))
                    packScratch.Add(m);
            packScratch.Sort((a, b) => a.Id.CompareTo(b.Id));
            return packScratch;
        }

        /// Host, every tick, for a player holding the Wolf Whistle (instead of the usual companion top-up).
        void TickWolfPack(Player p, float dt)
        {
            var gone = packGone;
            gone.Clear();
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Companion && m.Kind != MinionKind.Wolf && !OtherCompanion(m))
                    gone.Add(m.Id);  // the last weapon's companions leave
            foreach (int id in gone)
                Minions.Remove(id);
            var pack = PackOf(p);
            int start = Math.Min(PackCap(p), 1 + p.Stats.ExtraShots + p.Stats.Fan);
            if (!p.PackStarted)
            {
                p.PackStarted = true;
                p.PackGiven = Math.Min(start, pack.Count);
            }
            for (; p.PackGiven < start; p.PackGiven++)
                if (PackOf(p).Count < PackCap(p))
                    AddWolf(p);
            pack = PackOf(p);
            p.Pack.LoneT = pack.Count > 0 || p.Downed ? 0f : p.Pack.LoneT + dt;
            if (p.Pack.LoneT >= PackBack)
            {
                var back = AddWolf(p);
                BroadcastFx(FxKind.Ring, back.Pos, back.Def.Color, 22f, 0.3f, Sfx.WolfBark);
                pack = PackOf(p);
            }
            foreach (var m in pack)  // health keeps up with the wave (the same fraction of a bigger pool)
            {
                float max = WolfMaxHp(p);
                if (Math.Abs(max - m.MaxHp) > 0.01f)
                {
                    m.Hp = m.MaxHp > 0f ? m.Hp * max / m.MaxHp : max;
                    m.MaxHp = max;
                }
            }
            TickWhistle(p, dt);  // the marks and Moon Howl
        }

        Minion AddWolf(Player p, V2? at = null)
        {
            var m = SpawnMinion(MinionKind.Wolf, p, at ?? p.Pos + RandDir() * 30f, -1f, true);
            m.MaxHp = m.Hp = WolfMaxHp(p);
            return m;
        }

        /// Host: `killer` got a kill. With the Wolf Whistle, every PackKillsPerWolf a wolf joins (or replaces one).
        void PackKill(Player killer)
        {
            if (killer == null || killer.Weapon.Id != WeaponId.WolfWhistle || killer.Downed)
                return;
            var pack = PackOf(killer);
            Minion worst = null;
            foreach (var m in pack)
                if (m.Hp < m.MaxHp - 0.01f && (worst == null || m.Hp < worst.Hp))
                    worst = m;
            bool full = pack.Count >= PackCap(killer);
            if (full && worst == null)
            {
                killer.PackKills = (byte)PackKillsPerWolf;  // a fresh pack: the next wolf waits, ready
                return;
            }
            if (++killer.PackKills < PackKillsPerWolf)
                return;
            killer.PackKills = 0;
            if (!full)
            {
                var w = AddWolf(killer);
                BroadcastFx(FxKind.Ring, w.Pos, w.Def.Color, 22f, 0.3f, Sfx.WolfBark);
            }
            else
            {
                V2 at = worst.Pos;
                Minions.Remove(worst.Id);  // a fresh wolf takes the wounded one's place
                var w = AddWolf(killer, at);
                BroadcastFx(FxKind.Ring, at, w.Def.Color, 22f, 0.3f, Sfx.WolfBark);
            }
        }

        /// Host, from Damage: the pack takes PackShare of the hit, most wounded wolf first. Returns what's left for you.
        float PackSoak(Player p, float amount)
        {
            if (amount <= 0f || p.Weapon.Id != WeaponId.WolfWhistle)
                return amount;
            float share = amount * PackShare, left = share;
            while (left > 0.0001f)
            {
                Minion worst = null;
                foreach (var m in Minions.Values)
                    if (PackWolf(m, p.Id) && m.Hp > 0f && (worst == null || m.Hp < worst.Hp))
                        worst = m;
                if (worst == null)
                    break;
                float take = Math.Min(left, worst.Hp);
                worst.Hp -= take;
                left -= take;
                if (worst.Hp <= 0.001f)
                {
                    BroadcastFx(FxKind.Boom, worst.Pos, worst.Def.Color, 16f * worst.Scale, 0.3f, Sfx.Hurt);
                    Minions.Remove(worst.Id);
                }
            }
            return amount - (share - left);
        }
    }
}
