using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Eclipse's legendaries, each one of its own lights turned yours (Docs/BossLegendaries.md; the cards and hooks
    /// are in LateLoot.cs): Echo (a little eclipse follows you and casts its echoes of the other bosses in turn: the
    /// Colossus's stomp, the Lich's soul sweep, the Herald's strikes, the Singularity's pull), Totality (a 2nd, 3rd or
    /// 4th ability: the dark falls round you, enemies lose you and your hits land harder) and Corona (its ring of light
    /// circles you, burning enemies in it and the small bullets that cross it).
    public partial class Game
    {
        // --- Echo ----------------------------------------------------------------------------

        public const float EchoFollow = 56f, EchoWind = 0.6f, EchoLook = 320f;
        public const float EchoStompR = 160f, EchoStomp = 40f, EchoShove = 70f;              // the Colossus's
        public const float EchoSweepR = 190f, EchoSweepHalf = 1.1f, EchoSweep = 45f;         // the Lich's
        public const float EchoStrikeReach = 300f, EchoStrike = 35f;                         // the Herald's
        public const float EchoPullR = 260f, EchoPull = 110f, EchoPullHit = 20f;             // the Singularity's
        public const int EchoStrikes = 4, EchoKinds = 4;
        static readonly float[] EchoEvery = { 12f, 10f, 8f };

        public static float EchoCycle(int stacks) => EchoEvery[Math.Max(0, Math.Min(EchoEvery.Length - 1, stacks - 1))];

        /// The boss each echo borrows (LinkTo on the minion: which one is next), for the look.
        public static EnemyType EchoBoss(int k) => k == 0 ? EnemyType.Colossus : k == 1 ? EnemyType.Lich : k == 2 ? EnemyType.StormHerald : EnemyType.Singularity;

        void TickEchoes(Player p)
        {
            int want = p.Stats.Echo > 0 ? 1 : 0, have = 0;
            Minion surplus = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Echo)
                {
                    have++;
                    surplus = m;
                }
            if (have > want && surplus != null)
                Minions.Remove(surplus.Id);
            if (have >= want)
                return;
            var e = SpawnMinion(MinionKind.Echo, p, p.Pos + V2.FromAngle(p.Aim + 2.2f) * EchoFollow, -1f, true);
            e.Cd = EchoCycle(p.Stats.Echo);
            e.LinkTo = 0;
        }

        /// Host, each tick for the echo: it floats at its owner's shoulder; every few seconds, with an enemy within
        /// EchoLook, it winds up (Wind, replicated) and casts the next echo (LinkTo, replicated), then the one after.
        void MoveEcho(Minion m, Player owner, float dt)
        {
            int stacks = Math.Max(1, owner.Stats.Echo);
            V2 slot = owner.Pos + V2.FromAngle(owner.Aim + 2.2f) * EchoFollow;
            m.Pos += (slot - m.Pos).LimitLength(420f * dt);
            if (owner.Downed || !Battle)
            {
                m.Wind = 0f;
                m.Cd = Math.Max(m.Cd, EchoWind);
                return;
            }
            if (m.Cd > EchoWind)
                return;
            var near = NearestEnemy(m.Pos, EchoLook, by: owner.Id);
            if (near == null && m.Wind <= 0f)
            {
                m.Cd = EchoWind;
                return;
            }
            if (near != null)
                m.Aim = (near.Pos - m.Pos).Angle;
            m.Wind = MathX.Clamp01(1f - m.Cd / EchoWind);
            if (m.Cd > 0f)
                return;
            m.Wind = 0f;
            m.Cd = EchoCycle(stacks);
            CastEcho(m, owner, m.LinkTo % EchoKinds);
            m.LinkTo = (m.LinkTo + 1) % EchoKinds;
        }

        void CastEcho(Minion m, Player owner, int kind)
        {
            float mult = owner.Stats.DmgMult;
            switch (kind)
            {
                case 0:  // the Colossus's stomp
                    foreach (var e in FoesInCircle(m.Pos, EchoStompR, by: owner.Id))
                    {
                        LateHurt(e, EchoStomp * mult, owner.Id);
                        V2 away = ((e.Pos - m.Pos).IsZero ? RandDir() : (e.Pos - m.Pos).Normalized()) * EchoShove;
                        RockBack(e, away);
                        if (!Heavy(e))
                            e.Pos = ClampToArena(e.Pos + away, e.Radius);
                    }
                    EraseEnemyBullets(m.Pos, EchoStompR);
                    BroadcastFx(FxKind.Ring, m.Pos, new Rgba(0.85f, 0.63f, 0.4f), EchoStompR, 0.45f, Sfx.BossSlam);
                    break;
                case 1:  // the Lich's soul sweep: a fan of soul light across its aim
                    foreach (var e in FoesInCircle(m.Pos, EchoSweepR, by: owner.Id))
                        if (Math.Abs(MathX.WrapPi((e.Pos - m.Pos).Angle - m.Aim)) <= EchoSweepHalf + 0.15f)
                            LateHurt(e, EchoSweep * mult, owner.Id);
                    for (int k = -2; k <= 2; k++)
                        BroadcastFx(FxKind.LootStreak, m.Pos, m.Pos + V2.FromAngle(m.Aim + k * EchoSweepHalf / 2f) * EchoSweepR, new Rgba(0.43f, 1f, 0.69f), 7f, 0.4f, k == 0 ? Sfx.BossLaserWarn : Sfx.None);
                    break;
                case 2:  // the Herald's strikes on enemies round it
                {
                    orbPicks.Clear();
                    foreach (var e in AllFoes(by: owner.Id))
                        if (e.Pos.CloserThan(m.Pos, EchoStrikeReach))
                            orbPicks.Add(e);
                    for (int i = 0; i < EchoStrikes && orbPicks.Count > 0; i++)
                    {
                        var e = orbPicks[rng.Next(orbPicks.Count)];
                        LateHurt(e, EchoStrike * mult, owner.Id);
                        BroadcastFx(FxKind.LootStreak, e.Pos - new V2(0f, 320f), e.Pos, new Rgba(0.85f, 0.93f, 1f), 6f, 0.25f, i == 0 ? Sfx.BossThunder : Sfx.None);
                    }
                    break;
                }
                default:  // the Singularity's pull
                    foreach (var e in FoesInCircle(m.Pos, EchoPullR, by: owner.Id))
                    {
                        LateHurt(e, EchoPullHit * mult, owner.Id);
                        V2 to = m.Pos - e.Pos;
                        to = to.LimitLength(Math.Max(0f, Math.Min(EchoPull, to.Length - e.Radius - 20f)));
                        RockBack(e, to);
                        if (!Heavy(e))
                            e.Pos = ClampToArena(e.Pos + to, e.Radius);
                    }
                    BroadcastFx(FxKind.Ring, m.Pos, new Rgba(0.61f, 0.48f, 1f), EchoPullR, 0.5f, Sfx.BossWarp);
                    break;
            }
        }

        // --- Totality ------------------------------------------------------------------------

        public const float DarkTime = 4f, DarkMastered = 6f, DarkMult = 1.5f, DarkReach = 420f;

        readonly Dictionary<int, Zone> totality = new Dictionary<int, Zone>();  // host: each player's dark, while it lasts

        /// Cast (CastAbility): the dark falls round you (a zone on you, so every game draws it).
        void StartTotality(Player p, bool mastered)
        {
            Zone z;
            if (totality.TryGetValue(p.Id, out z))
                z.T = 0f;
            z = AddZone(ZoneKind.Totality, p, p.Pos, DarkReach, mastered ? DarkMastered : DarkTime);
            z.Follow = true;
            totality[p.Id] = z;
            p.VanishT = Math.Max(p.VanishT, 0.2f);
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(1f, 0.3f, 0.26f), 90f, 0.5f, Sfx.BossWarp);
        }

        /// Host, from TickLateLoot: while it lasts, enemies can't see you (as the Cloak: Vanish).
        void TickTotality()
        {
            if (totality.Count == 0)
                return;
            List<int> done = null;
            foreach (var kv in totality)
            {
                Player p;
                if (kv.Value.T <= 0f || !Zones.ContainsKey(kv.Value.Id) || !Players.TryGetValue(kv.Key, out p))
                {
                    (done ?? (done = new List<int>())).Add(kv.Key);
                    continue;
                }
                p.VanishT = Math.Max(p.VanishT, 0.2f);
            }
            if (done != null)
                foreach (int id in done)
                    totality.Remove(id);
        }

        /// HurtEnemy: your hits in your Totality land harder.
        float TotalityHit(Player p)
        {
            Zone z;
            return totality.Count > 0 && totality.TryGetValue(p.Id, out z) && z.T > 0f ? DarkMult : 1f;
        }

        // --- Corona --------------------------------------------------------------------------

        public const float CoronaR = 70f, CoronaRPer = 15f, CoronaBand = 14f, CoronaDps = 20f, CoronaDpsPer = 10f, CoronaEvery = 0.25f;

        public static float CoronaRadius(int stacks) => CoronaR + CoronaRPer * Math.Max(0, stacks - 1);

        readonly Dictionary<int, float> coronaCd = new Dictionary<int, float>();
        readonly List<int> coronaCut = new List<int>();

        /// Host, from TickLateLoot: the ring burns enemies in its band (a tick every CoronaEvery s) and the small enemy
        /// bullets crossing it.
        void TickCorona(Player p, float dt)
        {
            if (p.Stats.Corona <= 0 || p.Downed)
                return;
            float r = CoronaRadius(p.Stats.Corona);
            coronaCut.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && (b.Kind == Defs.SmallShot || b.Kind == Defs.FastShot)
                    && Math.Abs(b.Pos.DistanceTo(p.Pos) - r) <= CoronaBand * 0.6f + b.Radius)
                    coronaCut.Add(b.Id);
            foreach (int id in coronaCut)
                KillBullet(id);
            float cd;
            coronaCd.TryGetValue(p.Id, out cd);
            cd -= dt;
            if (cd > 0f)
            {
                coronaCd[p.Id] = cd;
                return;
            }
            coronaCd[p.Id] = CoronaEvery;
            float dmg = (CoronaDps + CoronaDpsPer * (p.Stats.Corona - 1)) * CoronaEvery * p.Stats.DmgMult;
            foreach (var e in AllFoes(by: p.Id))
                if (Math.Abs(e.Pos.DistanceTo(p.Pos) - r) <= CoronaBand + e.Radius)
                    LateHurt(e, dmg, p.Id);
        }
    }
}
