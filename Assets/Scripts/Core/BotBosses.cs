using System;
using System.Collections.Generic;

namespace Arena
{
    /// The smart bot's boss reads that BotBrain.cs's danger map didn't have yet (Docs/BotAi.md step 1): what each boss
    /// warns before it hits, where it's safe, and when shooting it does nothing or hurts you. Read once a tick
    /// (ReadBossReads, from ReadMoveScene), scored for every step ChooseMove and ScoreDodges try (AddBossReadDanger), and
    /// weighed in where the bot likes to stand (BossReadPlace) and whether it fires (BossReadHoldFire).
    public partial class Game
    {
        readonly List<Enemy> botCams = new List<Enemy>();   // Security Cameras sweeping or locked (SecurityCamera.cs): out of the light
        readonly List<Enemy> botDuels = new List<Enemy>();  // the Duelist and the Court's Blade Dancers with a dash on (Duelist.cs)
        float botDuelRing;                                   // the dueling circle's radius round the middle (0: none)
        Enemy botGuard;                                      // a Duelist with its guard up: its front sends shots back
        Enemy botLich;                                       // the Lich, while it's in the arena (Lich.cs)
        readonly List<Enemy> botPhyls = new List<Enemy>();   // its phylacteries in Soul Harvest, joined by soul beams
        Enemy botMoonSun;                                    // the Eclipse while its moon is up: the moon soaks shots (Eclipse.cs)
        static readonly Comparison<Enemy> byId = (a, b) => a.Id.CompareTo(b.Id);

        void ReadBossReads(Player me)
        {
            botDuels.Clear();
            botCams.Clear();
            botDuelRing = 0f;
            botGuard = null;
            botLich = null;
            botPhyls.Clear();
            var ecl = TheEclipse();
            botMoonSun = ecl != null && ecl.Eclipse.MoonD > 0f && ecl.Eclipse.TransT <= 0f ? ecl : null;
            foreach (var e in Enemies.Values)
            {
                if (e.Type == EnemyType.SecurityCamera && e.Hp > 0f && (e.Phase == CamSweep || e.Phase == CamLock))
                    botCams.Add(e);
                if (e.Type == EnemyType.Lich && e.Lich != null && !IsSpawning(e) && e.Hp > 0f)
                {
                    botLich = e;
                    if (e.Lich.Stage == LichStage.Harvest)
                    {
                        foreach (var o in Enemies.Values)  // (as LichPhylacteries lists them, without a new list each tick)
                            if (o.Type == EnemyType.Phylactery && o.ParentId == e.Id && o.Hp > 0f)
                                botPhyls.Add(o);
                        botPhyls.Sort(byId);
                    }
                }
                var s = e.Duel;
                if (s == null || IsSpawning(e) || e.Hp <= 0f)
                    continue;
                if (s.Dash != DuelDash.None && s.DashDone < s.DashLen)
                    botDuels.Add(e);
                if (e.Type == EnemyType.Duelist && s.TransT <= 0f && s.Ring > 0f)
                    botDuelRing = s.Ring;
                if (DuelGuarding(e))
                    botGuard = e;
            }
        }

        /// Danger at p, t seconds on: a lunge's or a crossing's warning line (and the rest of a dash under way), and
        /// the dueling circle's edge, which burns.
        void AddBossReadDanger(ref float d, Player me, SkillParams sk, V2 p, float t, float w, float hitR)
        {
            foreach (var e in botDuels)
            {
                var s = e.Duel;
                V2 dir = V2.FromAngle(s.DashAng);
                V2 a = s.DashFrom + dir * s.DashDone, b = s.DashFrom + dir * s.DashLen;
                if (p.DistanceToSegment(a, b) < e.Radius + hitR + sk.Margin + 14f)
                    d += w * 3f;
            }
            if (botDuelRing > 0f && p.FartherThan(ArenaMid, botDuelRing - hitR - 26f))
                d += w * 2.5f;
            if (botLich != null)
                AddLichDanger(ref d, sk, botLich, p, t, w, hitR);
            foreach (var cam in botCams)  // a camera's light: being seen for long calls enemies in
                if (InCameraLight(cam, p, hitR + sk.Margin + 8f))
                    d += w * 1.2f;
            if (Reapers != null)
                AddReaperDanger(ref d, sk, Reapers, p, t, w, hitR);
        }

        /// The Reapers: the Dual Reaper's two spinning lasers (where they'll have turned to), its pull-and-blast once
        /// the pillars stood, and in Sundered each Reaper's reap: the swing's arc where its marked dash ends.
        void AddReaperDanger(ref float d, SkillParams sk, ReaperFight R, V2 p, float t, float w, float hitR)
        {
            var dual = FindEnemy(EnemyType.DualReaper);
            if (dual != null && !IsSpawning(dual) && R.Turn == ReaperTurn.Lasers && !R.Trapped && R.Leap <= 0f)
            {
                // The blast: its pull (300 a second) outruns a walk, so be out of its reach before it starts, and
                // fight the pull all the way once it has.
                bool blastSoon = R.Suck > 0f || R.TurnT + t > DualLaserTime - 1.5f;
                if (blastSoon && p.CloserThan(dual.Pos, SuckRadius + hitR + sk.Margin + 30f))
                    d += w * (R.Suck > 0f ? 3f : 1.5f);
                if (R.Suck <= 0f)
                {
                    float live = Math.Max(0f, R.TurnT + t - DualLaserWarm) - Math.Max(0f, R.TurnT - DualLaserWarm);
                    float a = R.Laser + DualLaserSpin * live, reach = DualLaserWidth + hitR + sk.Margin + 6f;
                    for (int k = 0; k < 2; k++)
                    {
                        V2 dir = V2.FromAngle(a + k * MathX.Pi), rel = p - dual.Pos;
                        float along = rel.X * dir.X + rel.Y * dir.Y, across = Math.Abs(rel.X * -dir.Y + rel.Y * dir.X);
                        if (along > dual.Radius - 10f && across < reach)
                        {
                            d += w * (R.TurnT + t > DualLaserWarm ? 2.5f : 1.2f);
                            break;
                        }
                    }
                }
            }
            if (dual != null && R.Turn == ReaperTurn.Chase && !R.Trapped && R.Leap <= 0f && p.CloserThan(dual.Pos + V2.FromAngle(R.Heading) * ChaseSpeed * t, SwingReach + hitR + 12f))
                d += w * 1.5f;  // its double swing, every 1.1 s, to both sides
            if (R.Turn == ReaperTurn.Reap)
            {
                AddReapDanger(ref d, FindEnemy(EnemyType.ReaperOfDusk), R.ReapA, p, w, hitR);
                AddReapDanger(ref d, FindEnemy(EnemyType.ReaperOfDawn), R.ReapB, p, w, hitR);
            }
        }

        void AddReapDanger(ref float d, Enemy e, ReaperReap rp, V2 p, float w, float hitR)
        {
            if (e == null || rp.Phase != 1 && rp.Phase != 2)
                return;
            V2 end = e.Pos + V2.FromAngle(rp.A) * (rp.Phase == 1 ? rp.Len : rp.Left);
            if (p.CloserThan(end, ReapReach + hitR + 14f) && Math.Abs(MathX.WrapPi((p - end).Angle - rp.A)) < ReapHalfArc + 0.25f)
                d += w * 3f;
            else if (rp.Phase == 2 && p.DistanceToSegment(e.Pos, end) < e.Radius + hitR + 10f)
                d += w * 2f;  // in the dash's way
        }

        /// The Lich: its soul sweep where the beam will be by then, the soul beams between Soul Harvest's phylacteries,
        /// a bone prison closing round you (out before the spikes fire inward) and the wailing spirits' dives.
        void AddLichDanger(ref float d, SkillParams sk, Enemy e, V2 p, float t, float w, float hitR)
        {
            var s = e.Lich;
            if (s.SweepOn > 0)
            {
                float reach = LichSweepWidth + hitR + sk.Margin + 6f;
                float live = Math.Max(0f, s.SweepT + t - LichSweepWarn) * LichSweepSpin;
                if (IsHost)  // the host knows which way it swings
                {
                    float a = s.SweepFrom + s.SweepDir * Math.Min(LichSweepArc, live);
                    if (OnSegment(e.Pos, e.Pos + V2.FromAngle(a) * LichSweepLen, p, reach))
                        d += w * 3f;
                }
                else  // a guest sees only where it points now: either way it may swing
                {
                    float swing = s.SweepOn == 2 ? LichSweepSpin * t : 0f;
                    if (OnSegment(e.Pos, e.Pos + V2.FromAngle(s.SweepA + swing) * LichSweepLen, p, reach)
                        || OnSegment(e.Pos, e.Pos + V2.FromAngle(s.SweepA - swing) * LichSweepLen, p, reach))
                        d += w * 3f;
                }
            }
            if (botPhyls.Count >= 2)
                for (int i = 0; i < botPhyls.Count; i++)
                {
                    if (botPhyls.Count == 2 && i == 1)
                        break;  // two left: one beam between them
                    var a = botPhyls[i];
                    var b = botPhyls[(i + 1) % botPhyls.Count];
                    if (!IsSpawning(a) && !IsSpawning(b) && OnSegment(a.Pos, b.Pos, p, SoulBeamWidth / 2f + hitR + sk.Margin + 4f))
                    {
                        d += w * 2f;
                        break;
                    }
                }
            foreach (var q in s.Prisons)
                if (!q.Fired && q.T + t > PrisonRise - 0.35f && q.Center.CloserThan(p, PrisonR + hitR + 6f))
                    d += w * 2.5f;
            foreach (var sp in s.Spirits)
                if (sp.Diving && sp.Pos.CloserThan(p, SpiritR + hitR + sk.Margin + 30f))
                    d += w * 2f;
        }

        /// Somewhere to be that beats the usual anchor, or false: the Dual Reaper chasing you, led over a pillar's hole
        /// (it falls in and is trapped, shield up, then open to damage).
        bool BossReadAnchor(Player me, ref V2 anchor)
        {
            var R = Reapers;
            if (R == null || R.Turn != ReaperTurn.Chase || R.Trapped || R.Leap > 0f || R.Holes.Count == 0)
                return false;
            var dual = FindEnemy(EnemyType.DualReaper);
            if (dual == null || dual.TargetId != me.Id)
                return false;
            V2 best = V2.Zero;
            float bestD = float.MaxValue;
            foreach (var h in R.Holes)  // the hole nearest the line between us costs the least walking
            {
                float hd = h.DistanceTo(dual.Pos) + h.DistanceTo(me.Pos);
                if (hd < bestD) { bestD = hd; best = h; }
            }
            V2 away = (best - dual.Pos).Normalized();
            if (away.IsZero)
                return false;
            anchor = best + away * 150f;  // past the hole, so its straight chase runs over it
            float m = 50f;
            anchor = new V2(Math.Max(m, Math.Min(Width - m, anchor.X)), Math.Max(m, Math.Min(Height - m, anchor.Y)));
            return true;
        }

        /// Where to stand: with the Duelist's guard up, round its side or back rather than in front of the blade.
        /// Where to stand: with the Duelist's guard up, round its side or back rather than in front of the blade; with
        /// the Eclipse's moon up, somewhere the moon isn't between you and the sun.
        float BossReadPlace(Player me, V2 p)
        {
            float c = 0f;
            if (botGuard != null && p.CloserThan(botGuard.Pos, 700f) && MathX.AngleWithin((p - botGuard.Pos).Angle, botGuard.Facing, GuardHalfArc + 0.25f))
                c += 0.7f;
            if (botMoonSun != null && MoonInTheWay(p, botMoonSun.Pos, 24f))
                c += 0.5f;
            return c + ColVolleyPlace(p);
        }

        /// The Eclipse's moon is on the line from `from` to `to` (pad: how close counts).
        bool MoonInTheWay(V2 from, V2 to, float pad)
        {
            V2 m = MoonPos(botMoonSun, botMoonSun.Pos);
            return m.DistanceToSegment(from, to) < MoonRadius + pad && m.DistanceSq(from) < to.DistanceSq(from);
        }

        /// The Colossus is throwing its rock volleys (ColossusFire's turns): three slow red shots aimed at you.
        static bool ColVolleys(ColossusState c) => c.TransT <= 0f && c.ChargeLeft <= 0f && !c.Stagger && c.HoldT <= 0f
            && (c.Stage == ColStage.LastStand || c.Stage == ColStage.Awakening && (c.Turn == ColTurn.Rest || c.Turn == ColTurn.Boulders)
                || c.Stage == ColStage.Crumbling && c.Turn == ColTurn.Rest);

        /// While it throws them, farther off is better: a slow shot from far gives more time, and the fan's gaps are wider.
        float ColVolleyPlace(V2 p)
        {
            var e = TheColossus();
            if (e == null || e.Colossus == null || !ColVolleys(e.Colossus))
                return 0f;
            float d = p.DistanceTo(e.Pos) - e.Radius;
            return d < ColVolleyKeep ? 0.4f * (ColVolleyKeep - d) / ColVolleyKeep : 0f;
        }

        const float ColVolleyKeep = 340f;

        /// True when shooting `at` from here does no good: its guard would send the shot back, or the moon would soak it.
        bool BossReadHoldFire(Player me, Enemy at) => at != null
            && (at == botGuard && DuelGuardBlocks(at, me.Pos) || botMoonSun != null && MoonInTheWay(me.Pos, at.Pos, 6f));

        /// Tests: the boss-read danger at p, t seconds on, as the bot `me` would score it (read fresh), and its anchor.
        public float BossReadDangerAt(Player me, V2 p, float t)
        {
            ReadBossReads(me);
            float d = 0f;
            AddBossReadDanger(ref d, me, Skill(BotLevel), p, t, 1f, me.Def.HitR);
            return d;
        }

        public bool BossReadAnchorFor(Player me, out V2 anchor)
        {
            anchor = me.Pos;
            return BossReadAnchor(me, ref anchor);
        }

        public bool BossReadHoldsFire(Player me, Enemy at)
        {
            ReadBossReads(me);
            return BossReadHoldFire(me, at);
        }
    }
}
