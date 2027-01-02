using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Orbit Shards (Tank Arcanist). Shards circle you and cut small shots; Fire sends one at your cursor and it curves home. Alt held, Shard
    /// Guard: they close in and catch shots, flung back as Refract; Alt tapped, Prism Lance. Sending and flying out, shared with the Dancing Blades:
    /// Arcanist.cs (SendArcane, MoveArcane).
    public partial class Game
    {
        /// Its entry (ArcanistWeapons, Arcanist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef OrbitShardsDef() => new WeaponDef
        {
            Damage = 18f, FireInterval = 0.3f, Speed = ShardOut, Life = ShardReach / ShardOut, CompanionCount = 4, BotRange = 260f,
            Id = WeaponId.OrbitShards, BotAltHold = true, Kit = Kit.Arcanist, FillsGaps = true, Role = Role.Tank, Choice = 0, Companion = MinionKind.OrbitShard, Sound = Sfx.ShardFling,
            BotAlt = OrbitShardsBotAlt,
            Range = (g, p, w, x) => ShardReach * PierceReach(p),
            Name = "Orbit Shards",
            Desc = "Primary Fire: Fling one of four orbiting shards that cuts everything it passes, out and back.\n\nAlternative Fire: Hold to pull the shards in tight and catch every bullet, but you move slower; let go to fire the caught bullets back. Tap to drive the shards forward as one piercing lance.",
            ExtraDesc = "+1 shard, and one more flung with each click",
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef OrbitShardMinion() => new MinionDef { Name = "Orbit Shard", Radius = 7f, Sides = 4, Color = new Rgba(0.72f, 0.55f, 1f), Move = MinionMove.Static };  // flown by Arcanist.cs (MoveArcane)

        public const float OsOrbit = 44f, OsGuardOrbit = 30f, OsSpin = 2.6f, OsGuardSpin = 6f, ShardCut = 11f;
        public const float ShardOut = 800f, ShardBack = 900f, ShardReach = 360f, ShardHitR = 12f;
        public const float ShardGuardSlow = 0.55f, ShardGuardR = 46f;                // Shard Guard: your speed; the ring that stops shots
        public const float ShardTap = 0.2f;                                          // Alt let go sooner than this: a tap (Prism Lance), not a guard
        public const int RefractMax = 12;                                            // Refract: shots the guard holds, fired back when Alt is let go
        public const float RefractDmg = 10f;
        public const float PrismForm = 0.18f, PrismDrive = 0.3f, PrismHold = 0.12f;  // Prism Lance: forming, driving out, a beat at the end
        public const float PrismReach = 300f, PrismDmg = 30f, PrismCd = 5f, PrismBase = 36f, PrismGap = 16f, PrismHitR = 14f;
        public const float ShardCurve = 70f, ShardCurveShare = 0.35f;  // the way home bows out sideways this far (at most this share of the trip)

        class HomeRun { public V2 From; public float Side, T, Dur; }

        readonly Dictionary<int, HomeRun> shardHome = new Dictionary<int, HomeRun>();  // host: a shard on its curved way home

        /// A shard flying home: a boomerang curve from where it turned to its place in the orbit (which moves with you), slow at the turn
        /// and the catch, bowing out to one side (alternate shards the other way). It cuts what it passes, as on the way out.
        void MoveShardHome(Minion m, V2 slot, HashSet<int> hits, float dmg, Player owner, float dt)
        {
            HomeRun run;
            if (!shardHome.TryGetValue(m.Id, out run))
            {
                float d = (slot - m.Pos).Length;
                shardHome[m.Id] = run = new HomeRun
                {
                    From = m.Pos,
                    Dur = Math.Max(0.18f, Math.Min(0.6f, d / ShardBack * 1.25f)),
                    Side = (m.Id % 2 == 0 ? 1f : -1f) * Math.Min(ShardCurve, d * ShardCurveShare),
                };
            }
            run.T += dt;
            float u = Math.Min(1f, run.T / run.Dur);
            V2 was = m.Pos;
            m.Pos = ShardHomeAt(run.From, slot, run.Side, u);
            m.Wind = 0.5f;
            if ((m.Pos - was).LengthSq > 0.01f)
                m.Aim = (m.Pos - was).Angle;
            if (u >= 1f)
            {
                shardHome.Remove(m.Id);
                m.Pos = slot;
                m.Sent = m.Returning = false;
                hits.Clear();
                return;
            }
            ArcCut(m, owner, hits, dmg, ShardHitR);
        }

        /// Where a shard is `u` (0..1) along its curved way home from `from` to `to`, bowed `side` px to its left.
        public static V2 ShardHomeAt(V2 from, V2 to, float side, float u)
        {
            float e = (1f - (float)Math.Cos(Math.PI * u)) * 0.5f;
            V2 d = to - from;
            float len = d.Length;
            V2 perp = len > 0.01f ? new V2(-d.Y, d.X) / len : new V2(0f, 0f);
            V2 c = (from + to) * 0.5f + perp * side * 2f;  // (a quadratic's middle reaches half its control's offset: `side` at the peak)
            return from * ((1f - e) * (1f - e)) + c * (2f * e * (1f - e)) + to * (e * e);
        }

        /// WeaponDef.BotAlt: Shard Guard held while a spray of small shots comes in (it stops them), let go once it thins
        /// out or after a few seconds, which sends what it caught back out as Refract's blades.
        static bool OrbitShardsBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.botAltWas)
                return g.botAltHoldT < 2.5f && v.Incoming >= 1;
            return !late && g.Tap(v.Incoming >= 2, 1f);  // (2: spread-out enemies seldom line up 3 shots at once, EnemySpacing.cs)
        }

        readonly Dictionary<int, float> guardSince = new Dictionary<int, float>();  // host: when Alt went down (-1 once held past ShardTap)
        readonly Dictionary<int, float> prismReady = new Dictionary<int, float>();  // host: arcClock when a player's next lance is ready

        class PrismRun { public float T; public V2 Origin, Dir; public readonly HashSet<int> Hits = new HashSet<int>(); }

        readonly Dictionary<int, PrismRun> prisms = new Dictionary<int, PrismRun>();

        /// Refract: the shots Shard Guard caught fly back out from its ring as spectral blades, each curving in on one of the
        /// three enemies nearest you in turn (Runic Array's homing, SteerArrayBlade); with no enemy near they fly out round your aim.
        void Refract(Player p)
        {
            int n = p.ShardCaught;
            p.ShardCaught = 0;
            if (n <= 0 || p.Downed)
                return;
            arrayMarks.Clear();
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && e.Pos.CloserThan(p.Pos, 520f + e.Radius))
                    arrayMarks.Add(e);
            arrayMarks.Sort((x, y) => x.Pos.DistanceTo(p.Pos).CompareTo(y.Pos.DistanceTo(p.Pos)));
            int marks = Math.Min(3, arrayMarks.Count);
            float dmg = RefractDmg * p.Stats.DmgMult;
            for (int k = 0; k < n; k++)
            {
                float a = RefractAngle(arcClock, k, n);
                V2 from = p.Pos + V2.FromAngle(a) * ShardGuardR;
                if (marks == 0)
                {
                    SpawnBullet(Defs.SpectralBlade, from, V2.FromAngle(p.Aim + (k - (n - 1) / 2f) * 0.12f) * ArrayTop, 0f, ArrayShotLife * 0.6f, dmg, p.Id);
                    continue;
                }
                var b = SpawnBullet(Defs.SpectralBlade, from, V2.FromAngle(a) * ArrayLaunch, 0f, ArrayShotLife, dmg, p.Id);
                b.HomeOn = arrayMarks[k % marks].Id;
                b.Homing = 0f;
                b.ArrayBlade = true;
                b.Pulled = true;  // the host sends its course
            }
            BroadcastFx(FxKind.Ring, p.Pos, Kits.Get(MinionKind.OrbitShard).Color, ShardGuardR + 30f, 0.3f, Sfx.SpellArcane);
        }

        /// Where the k-th of n caught shots rides on Shard Guard's ring (the look draws them here too; `clock` any running time).
        public static float RefractAngle(float clock, int k, int n) => clock * 1.1f + MathX.Tau * k / Math.Max(1, n);

        /// Prism Lance (Alt tapped): every shard forms a spear along your aim, drives PrismReach out as one, cutting every enemy on
        /// the line once for PrismDmg and small shots, then they fly home. Not while one is out, and not again for PrismCd.
        void CastPrism(Player p)
        {
            float ready;
            if (p.Downed || p.Weapon.Id != WeaponId.OrbitShards || prisms.ContainsKey(p.Id) || (prismReady.TryGetValue(p.Id, out ready) && arcClock < ready))
                return;
            var run = new PrismRun { Origin = p.Pos, Dir = V2.FromAngle(p.Aim) };
            prisms[p.Id] = run;
            prismReady[p.Id] = arcClock + PrismCd;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.OrbitShard && m.Companion)
                {
                    m.Sent = true;  // (so Fire can't fling one meanwhile)
                    m.Returning = false;
                    m.SentT = 0f;
                    ArcHits(m).Clear();
                }
            p.Run.ShotsFired++;
            BroadcastSound(Sfx.SpellArcane);
        }

        /// How far a lance has driven out at time `t` into it.
        static float PrismOff(float t, float reach) => t < PrismForm ? 0f : reach * (1f - (float)Math.Pow(1f - Math.Min(1f, (t - PrismForm) / PrismDrive), 4));

        /// Where the i-th of n shards sits in a lance (i = 0 the head).
        static V2 PrismPoint(V2 origin, V2 dir, float off, int i, int n) => origin + dir * (PrismBase + off + (n - 1 - i) * PrismGap);

        /// Host, from TickArcanist: a player's lance forms on them (following their aim), drives out, then lets the shards go home.
        void TickPrism(Player p, float dt)
        {
            PrismRun run;
            if (!prisms.TryGetValue(p.Id, out run))
                return;
            run.T += dt;
            if (run.T < PrismForm)
            {
                run.Origin = p.Pos;
                run.Dir = V2.FromAngle(p.Aim);
            }
            bool end = p.Downed || p.Weapon.Id != WeaponId.OrbitShards || run.T >= PrismForm + PrismDrive + PrismHold;
            if (!end && run.T >= PrismForm)
            {
                if (run.T - dt < PrismForm)
                    BroadcastFx(FxKind.Ring, run.Origin + run.Dir * PrismBase, Kits.Get(MinionKind.OrbitShard).Color, 30f, 0.25f, Sfx.SpellArcane);
                int n = 0;
                foreach (var m in Minions.Values)
                    if (m.Owner == p.Id && m.Kind == MinionKind.OrbitShard && m.Companion)
                        n++;
                float off = PrismOff(run.T, PrismReach * PierceReach(p));
                V2 tail = PrismPoint(run.Origin, run.Dir, off, Math.Max(0, n - 1), Math.Max(1, n)) - run.Dir * 8f;
                V2 head = PrismPoint(run.Origin, run.Dir, off, 0, Math.Max(1, n)) + run.Dir * 12f;
                float dmg = PrismDmg * p.Stats.DmgMult;
                foreach (var e in AllFoes(by: p.Id))
                    if (!run.Hits.Contains(e.Id) && Targetable(e) && SegDistance(e.Pos, tail, head) < e.Radius + PrismHitR)
                    {
                        run.Hits.Add(e.Id);
                        WeaponHurt(e, dmg, p.Id);
                        ModHit(e, p.Id, dmg, Defs.ArcaneShot, run.Dir);
                        p.Run.ShotsHit++;
                        BroadcastFx(FxKind.Spark, e.Pos, Kits.Get(MinionKind.OrbitShard).Color, e.Radius + 10f, 0.2f, Sfx.None);
                    }
                for (int k = 0; k <= 4; k++)
                    CutSmallBullets(tail + (head - tail) * (k / 4f), ShardCut);
            }
            if (!end)
                return;
            prisms.Remove(p.Id);
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.OrbitShard && m.Companion && m.Sent)
                {
                    m.Returning = true;
                    ArcHits(m).Clear();
                }
        }

        /// A shard in a lance: it flies into its place in the spear while it forms, then rides it out (Wind 0.8: the look's beam).
        void MovePrismShard(Minion m, Player owner, PrismRun run, int i, int n, float dt)
        {
            float off = PrismOff(run.T, PrismReach * PierceReach(owner));
            V2 at = ClampToArena(PrismPoint(run.Origin, run.Dir, off, i, n), 10f);
            if (run.T < PrismForm)
                m.Pos += (at - m.Pos).LimitLength(1400f * dt);
            else
                m.Pos = at;
            m.Aim = run.Dir.Angle;
            m.Wind = 0.8f;
        }
    }
}
