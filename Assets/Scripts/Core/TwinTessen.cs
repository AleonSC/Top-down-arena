using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Healer Ninja's fourth weapon (the lobby's 4th key), the Twin Tessen: an iron war fan in each hand (Docs/TessenRework.md; the
    /// moves' times and numbers: TwinTessenMotion.cs).
    ///   Fire: the Paper Crane, a five-step chain (step in Player.Combo's low bits, as the Nunchaku's; TtWindow after a step ends without
    ///     the next and it starts over). Each leaves one big thing of paper, silk or petals in the arena:
    ///     1 Great Unfurl: a step in, and a giant fan opens across everything ahead: three cuts, the last shoves.
    ///     2 Silk Whirl: two silks round you draw everything near in close and cut it over and over, then crack.
    ///     3 Lotus: it opens under the enemies ahead and throws them up, then closes on them; 3 petals.
    ///     4 Thousand Cranes: ten folded cranes fly out and come down on them one after another.
    ///     5 Great Crane: one beat of its wings (enemy shots turn round), and it goes through them all; 8 petals, and Tailwind.
    ///   It heals: the first three brush every ally they reach (TtBrush), the great crane those it passes, and petals fly to the most hurt
    ///     player near you (you too; TtPetalHeal each as they land, FxKind.TessenPetals; tessenPetals).
    ///   Each enemy hit fills Breeze TtBreezeHit, each heal TtBreezeHeal (Player.TtBreeze, 0-100, replicated).
    ///   Alt (one tap, WeaponAlt.SwallowDance): the Swallow Dance. The host picks up to TessenMotion.DanceFoes enemies round you (two more with a
    ///     full Breeze bar, which it uses up; Divine Wind: more) and a way past each of them and home (Player.TtDance, replicated); your own
    ///     game runs it (LocalTessenCarry), nothing can hurt you, and each is cut as you pass. Few enemies: the same ones again. Then the fans
    ///     shut: everyone within TtDanceReachOf of where you began is cut once more and thrown up, and 8 petals fly.
    /// The fans, the figure and the paper: Game/TwinTessenLook.cs, TwinTessenPose.cs, TwinTessenFxLook.cs.
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef TwinTessenDef() => new WeaponDef
        {
            Damage = 10f, FireInterval = 0.8f, Reach = 168f, BotRange = 130f,
            Id = WeaponId.TwinTessen, Kit = Kit.Ninja, Role = Role.Healer, Choice = 3, Melee = true,
            Mods = WeaponMods.As(ModId.Homing, WeaponKind.Area),
            BotAlt = TwinTessenBotAlt,
            Name = "Twin Tessen",
            Desc = "Primary Fire: The Paper Crane, a chain of five: a giant fan opens across everything ahead, silks draw it in close, a lotus throws it up, ten paper cranes come down on it, and a great crane goes through it all. It heals the allies it reaches, and petals fly to the most hurt.\n\nAlternative Fire: Swallow Dance: dash past up to four enemies, untouchable, and back. Your fans shut, and everyone near is cut at once; petals heal the most hurt player for 40 (6 s cooldown).",
            ExtraDesc = "+15% damage, +2 cranes and +2 petals",
            AreaDesc = "the Lotus and Swallow Dance reach 25% wider",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef TwinTessenCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.TwinTessen }, MaxStacks = 2, Name = "Divine Wind", Desc = "The Twin Tessen's Swallow Dance passes two more enemies, and its petals heal 50% more",
            Apply = s => { s.TtDanceMore += 2; s.TtHealMult += 0.5f; } };

        public const float TtWindow = 0.8f, TtFxTail = 1.4f;  // ...; how long a step's effect outlasts it
        public const float TtPetalHeal = 5f, TtPetalRange = 420f, TtPetalFlight = 0.5f, TtBloomTail = 2f, TtCraneHeal = 10f, TtCraneTail = 0.7f;  // TtCraneTail: how long a crane's effect outlasts it
        static readonly float[] TtBrush = { 0f, 10f, 10f, 12f, 0f, 0f };  // what a step heals the allies it reaches, once
        static readonly int[] TtPetals = { 0, 0, 0, 3, 0, 8 };            // ... and the petals it sheds
        public const int TtDancePetals = 8;
        public const float TtExtraDmg = 0.15f;  // each extra projectile: +15% to every step, 2 more cranes, 2 more petals
        public const int TtExtraCranes = 2, TtExtraPetals = 2;
        public const float TtTailSpeed = 1.2f;
        public const float TtBreezeHit = 2f, TtBreezeHeal = 3f, TtBreezeMax = 100f;
        public const float TtDanceCd = 6f, TtDanceReach = 250f, TtDanceMult = 1.4f, TtDanceWide = 74f, TtShutMult = 1.8f, TtShutLaunch = 0.3f;
        public const float TtDanceGap = 24f;  // how far past an enemy's edge the dance goes
        public static readonly Rgba TtPaper = new Rgba(0.95f, 0.9f, 0.81f), TtPetal = new Rgba(1f, 0.76f, 0.82f),
            TtWind = new Rgba(0.35f, 0.85f, 0.91f), TtGold = Rgba.Gold, TtSun = new Rgba(0.85f, 0.26f, 0.31f);
        static readonly Sfx[] TtSounds = { Sfx.None, Sfx.TessenUnfurl, Sfx.TessenWhirl, Sfx.TessenLotus, Sfx.TessenCranes, Sfx.TessenGreatCrane };

        public static float TtEase(float x) { x = Math.Max(0f, Math.Min(1f, x)); return 1f - (1f - x) * (1f - x) * (1f - x); }

        /// How far the chain reaches against its base (Piercing Rounds), how much wider the Lotus is (Homing Rounds' area), and how far the Swallow Dance goes.
        public static float TtFar(Player p) => MeleeReach(p, 1f);
        public static float TtLotusOf(Player p) => TessenMotion.LoReach * AreaMult(p);
        public static float TtDanceReachOf(Player p) => TtDanceReach * AreaMult(p);

        /// How many enemies the next Swallow Dance passes.
        public static int TtDanceFoesOf(Player p) => Math.Min(TessenMotion.DanceMost, TessenMotion.DanceFoes + (p.TtBreeze >= TtBreezeMax - 0.01f ? 2 : 0) + p.Stats.TtDanceMore);

        /// Something a step has going in the arena between its strikes: the silks drawing in, the cranes on their way, the great crane.
        sealed class TtRun
        {
            public int Owner, Step;
            public float T, Aim, Dmg;
            public V2 O;
            public bool Off;                                     // the great crane is on its way, from O
            public readonly List<TtCrane> Cranes = new List<TtCrane>();
            public readonly HashSet<int> Took = new HashSet<int>();  // who the great crane has passed
        }
        sealed class TtCrane { public int Target; public float At; public V2 Last; }
        readonly List<TtRun> tessenRuns = new List<TtRun>();

        /// Host: one press of the primary with the Twin Tessen (from FireNinjaWeapon): the next step of the Paper Crane.
        void FireTessen(Player p, float aim, float dmg, int extra)
        {
            if (p.TtDanceN > 0)
                return;
            int last = TessenMotion.StepOf(p.Combo), step = last >= 1 && last < TessenMotion.Steps && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            var m = TessenMotion.Of(step);
            p.ComboT = m.Dur + TtWindow;
            p.FireCd = m.Next / FireRate(p);
            float hit = p.Weapon.Damage * dmg * (1f + TtExtraDmg * extra);
            for (int i = 0; i < m.Hits.Length; i++)
            {
                var h = m.Hits[i];
                var s = NewSwing(p, aim, h.Reach, 2f * h.Half, hit * h.Mult);
                if (h.Ahead > 0f)
                {
                    s.Circle = TtLotusOf(p);
                    s.CircleAt = h.Ahead * TtFar(p);
                }
                s.Delay = h.At;
                s.NoFx = true;  // the step's own effect draws it (FxKind.TessenStep), and is heard
                s.Sound = Sfx.None;
                s.Twin = true;  // (the parry takes back one still winding up: ResetTessenChain)
                s.Tessen = (byte)(step * 10 + i);
                s.Knock = h.Knock;
                s.NoKnock = h.Knock <= 0f;
                s.Launch = h.Launch;
                s.Slice = i > 0;
                s.Deflect = h.Bats;
                s.Heavy = i == m.Hits.Length - 1;
                QueueSwing(s);
            }
            if (step == TessenMotion.Whirl || step == TessenMotion.Cranes || step == TessenMotion.Great)
            {
                var run = new TtRun { Owner = p.Id, Step = step, Aim = aim, Dmg = hit, O = p.Pos };
                tessenRuns.Add(run);
                if (step == TessenMotion.Cranes)
                    FoldCranes(p, run, aim, TessenMotion.Flock + TtExtraCranes * extra);
            }
            BroadcastFx(FxKind.TessenStep, p.Pos, p.Pos + V2.FromAngle(aim) * (100f * TtFar(p)), TtPaper, p.Id * 10 + step, m.Dur + TtFxTail, TtSounds[step]);
        }

        /// Who the cranes go for: what's ahead of you before what's behind, shared out between them. Nobody near: they come down ahead.
        void FoldCranes(Player p, TtRun run, float aim, int n)
        {
            var foes = new List<Enemy>();
            foreach (var e in FoesInCircle(p.Pos, TessenMotion.CrReach * TtFar(p), by: p.Id))
                foes.Add(e);
            foes.Sort((a, b) => CraneRank(p, aim, a).CompareTo(CraneRank(p, aim, b)));
            int ahead = foes.FindAll(e => AngleTo(p.Pos, e.Pos, aim) < 1.7f).Count, of = Math.Min(n, ahead > 0 ? ahead : foes.Count);
            for (int i = 0; i < n; i++)
            {
                var e = of > 0 ? foes[i % of] : null;
                V2 at = e != null ? e.Pos : p.Pos + V2.FromAngle(aim + (i % 5 - 2f) * 0.16f) * (130f + 34f * (i % 3));
                float lands = TessenMotion.CraneAt(i, n);
                run.Cranes.Add(new TtCrane { Target = e != null ? e.Id : -1, At = lands, Last = at });
                BroadcastFx(FxKind.TessenCrane, at, new V2(e != null ? e.Id : -1, i), TtPaper, p.Id, lands + TtCraneTail, Sfx.None);
            }
        }

        static float CraneRank(Player p, float aim, Enemy e) => e.Pos.DistanceTo(p.Pos) + (AngleTo(p.Pos, e.Pos, aim) < 1.7f ? 0f : 1000f);

        /// From the swing's landing (Knight.cs): Breeze for what it hit, and once a step its healing and petals.
        void TessenLanded(Player p, Swing s, V2 origin, int hits)
        {
            TtAddBreeze(p, TtBreezeHit * hits);
            int step = s.Tessen / 10, i = s.Tessen % 10;
            var m = TessenMotion.Of(step);
            if (step == TessenMotion.Lotus && i == 0)  // (it stays where it opened)
                foreach (var q in pendingSwings)
                    if (q.Owner == p.Id && q.Tessen / 10 == step)
                    {
                        q.FromSet = true;
                        q.From = origin;
                    }
            if (i < m.Hits.Length - 1)
                return;
            V2 at = s.Circle > 0f ? origin + V2.FromAngle(s.Aim) * s.CircleAt : origin;
            float reach = s.Circle > 0f ? s.Circle : s.Reach, half = s.Circle > 0f ? MathX.Pi : s.HalfArc;
            foreach (var q in Players.Values)
            {
                if (q.Id == p.Id || q.Downed || !TtInCone(at, s.Aim, half, reach, q))
                    continue;
                if (TtBrush[step] > 0f)
                    TtHeal(q, TtBrush[step], p);
                if (step == TessenMotion.Great)
                    q.TtTailT = Math.Max(q.TtTailT, TtBloomTail);
            }
            if (step == TessenMotion.Great)
                p.TtTailT = Math.Max(p.TtTailT, TtBloomTail);
            else if (TtPetals[step] > 0)
                TtShedPetals(p, TtPetals[step] + TtExtraPetals * ExtraShots(p));
        }

        /// Whether a player stands in this cone (its body counts).
        static bool TtInCone(V2 origin, float aim, float half, float reach, Player q)
        {
            float d = q.Pos.DistanceTo(origin);
            if (d - q.Def.BodyR > reach)
                return false;
            return half >= MathX.Pi - 0.01f || d <= q.Def.BodyR || AngleTo(origin, q.Pos, aim) <= half + (float)Math.Asin(Math.Min(1f, q.Def.BodyR / Math.Max(d, 1f)));
        }

        void TtHeal(Player q, float amount, Player from)
        {
            if (Heal(q, amount, from) > 0f)
                TtAddBreeze(from, TtBreezeHeal);
        }

        static void TtAddBreeze(Player p, float v)
        {
            if (v > 0f)
                p.TtBreezeF = Math.Min(TtBreezeMax, p.TtBreezeF + v);
            p.TtBreeze = (byte)Math.Round(p.TtBreezeF);
        }

        class TtPetalRun { public int Owner, Target, Count; public float T; }
        readonly List<TtPetalRun> tessenPetals = new List<TtPetalRun>();

        /// Petals fly to the most hurt player near you (you too, alone); none hurt, they scatter and fade.
        void TtShedPetals(Player p, int n)
        {
            Player best = null;
            float worst = 1f;
            foreach (var q in Players.Values)
            {
                if (q.Downed || q.MaxHp <= 0f || q.Pos.FartherThan(p.Pos, TtPetalRange))
                    continue;
                float f = q.Hp / q.MaxHp;
                if (f < worst - 0.001f || f < worst + 0.001f && best != null && best.Id == p.Id && q.Id != p.Id)
                {
                    worst = f;
                    best = q;
                }
            }
            int target = best != null ? best.Id : -1;
            if (best != null)
                tessenPetals.Add(new TtPetalRun { Owner = p.Id, Target = target, Count = n, T = TtPetalFlight });
            BroadcastFx(FxKind.TessenPetals, p.Pos, new V2(target, n), TtPetal, p.Id, TtPetalFlight + 0.15f, Sfx.None);
        }

        /// Host, every tick: petals in flight land on whoever they were flying to, and what the steps have going in the arena goes on.
        void TickTessenRuns(float dt)
        {
            for (int i = tessenPetals.Count - 1; i >= 0; i--)
            {
                var f = tessenPetals[i];
                f.T -= dt;
                if (f.T > 0f)
                    continue;
                tessenPetals.RemoveAt(i);
                Player from, to;
                if (!Players.TryGetValue(f.Owner, out from) || !Players.TryGetValue(f.Target, out to) || to.Downed)
                    continue;
                TtHeal(to, TtPetalHeal * f.Count * from.Stats.TtHealMult, from);
            }
            if (tessenRuns.Count == 0)
                return;
            string was = CreditTo("weapon");
            for (int i = tessenRuns.Count - 1; i >= 0; i--)
            {
                var r = tessenRuns[i];
                r.T += dt;
                Player p;
                bool gone = !Players.TryGetValue(r.Owner, out p) || p.Downed || p.Weapon.Id != WeaponId.TwinTessen && r.T < TessenMotion.Of(r.Step).Cut;
                if (gone || !(r.Step == TessenMotion.Whirl ? DrawIn(p, r, dt) : r.Step == TessenMotion.Cranes ? LandCranes(p, r) : FlyGreat(p, r)))
                    tessenRuns.RemoveAt(i);
            }
            CreditTo(was);
        }

        /// The silks draw everything near you in, and a little round. False: done.
        bool DrawIn(Player p, TtRun r, float dt)
        {
            if (r.T >= TessenMotion.WhFrom && p.Weapon.Id == WeaponId.TwinTessen)
            {
                var foes = SnapFoes(p.Id);
                foreach (var e in foes)
                {
                    V2 rel = e.Pos - p.Pos;
                    float d = rel.Length, far = d - e.Radius;
                    if (!Targetable(e) || d < 1f || far > TessenMotion.WhReach * TtFar(p) || WallBetween(ActiveLayout, ShiftWallsNow, p.Pos, e.Pos))
                        continue;
                    V2 dir = rel / d;
                    float to = Math.Max(-TessenMotion.WhPull * dt, Math.Min(0f, TessenMotion.WhNear - d));
                    if (Heavy(e))
                    {
                        RockBack(e, dir * (-TessenMotion.WhPull * dt));
                        continue;
                    }
                    e.Pos = ClampToArena(e.Pos + dir * to + dir.Orthogonal() * (TessenMotion.WhRound * dt), e.Radius);
                }
                Free(foes);
            }
            return r.T < TessenMotion.WhTo;
        }

        /// Each crane on the one it was folded for, wherever it is by now; gone, on another close by. False: all are down.
        bool LandCranes(Player p, TtRun r)
        {
            for (int i = r.Cranes.Count - 1; i >= 0; i--)
            {
                var c = r.Cranes[i];
                Enemy e;
                bool up = Enemies.TryGetValue(c.Target, out e) && Targetable(e);
                if (up)
                    c.Last = e.Pos;
                if (r.T < c.At)
                    continue;
                r.Cranes.RemoveAt(i);
                if (!up)
                {
                    e = null;
                    foreach (var o in FoesInCircle(c.Last, 110f, by: p.Id))
                        if (e == null || o.Pos.DistanceSq(c.Last) < e.Pos.DistanceSq(c.Last))
                            e = o;
                }
                if (e != null)
                    TtStrike(p, e, r.Dmg * TessenMotion.CrMult, AwayFrom(e.Pos, p.Pos, V2.FromAngle(r.Aim)), 6f, 0f);
            }
            return r.Cranes.Count > 0;
        }

        /// The great crane, from where you were as it left: each enemy once as it gets there, and the allies it passes healed. Its petals fall behind it.
        bool FlyGreat(Player p, TtRun r)
        {
            if (r.T < TessenMotion.GcGo)
                return true;
            if (!r.Off)
            {
                r.Off = true;
                r.O = p.Pos;
            }
            V2 dir = V2.FromAngle(r.Aim), side = dir.Orthogonal();
            float far = TtFar(p), x = Math.Min(TessenMotion.GcAhead(r.T) + 30f, TessenMotion.GcFar + 30f) * far;
            foreach (var e in FoesInBox(r.O, r.O + dir * x, TessenMotion.GcWide, by: p.Id))
            {
                V2 rel = e.Pos - r.O;
                if (Dot(rel, dir) > x || Dot(rel, dir) < -e.Radius || !r.Took.Add(e.Id))
                    continue;
                TtStrike(p, e, r.Dmg * TessenMotion.GcMult, dir, TessenMotion.GcKnock, TessenMotion.GcLaunch);
            }
            foreach (var q in Players.Values)
            {
                V2 rel = q.Pos - r.O;
                if (q.Id == p.Id || q.Downed || Dot(rel, dir) > x || Dot(rel, dir) < 0f || Math.Abs(Dot(rel, side)) > TessenMotion.GcWide || !r.Took.Add(-1 - q.Id))
                    continue;
                TtHeal(q, TtCraneHeal, p);
                q.TtTailT = Math.Max(q.TtTailT, TtBloomTail);
            }
            if (r.T < TessenMotion.GcPetals)
                return true;
            TtShedPetals(p, TtPetals[TessenMotion.Great] + TtExtraPetals * ExtraShots(p));
            return false;
        }

        /// A hit with no swing of its own: a crane, the great crane, a pass of the Swallow Dance.
        void TtStrike(Player p, Enemy e, float dmg, V2 away, float knock, float launch)
        {
            WeaponHurt(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.KnightSlash, away);
            Daze(e);
            TtAddBreeze(p, TtBreezeHit);
            if (launch > 0f)
                Launch(e, launch);
            if (knock > 0f)
                PushFoe(e, away * knock);
            MeleeBiteCue(p);
            MeleeWeightCue(p, 1, dmg);
        }

        /// Raising the parry cancels the chain (ResetAttackChains): back to the Great Unfurl, a step still winding up never lands.
        void ResetTessenChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            if (p.TtDanceN == 0)
                p.FireCd = 0f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Tessen > 0 && s.Delay > 0f);
            tessenRuns.RemoveAll(r => r.Owner == p.Id && (r.Step == TessenMotion.Whirl || r.T < TessenMotion.Of(r.Step).Cut));
        }

        // ---- Swallow Dance (Alt, one tap)

        /// From HostWeaponDash: the Twin Tessen's kind.
        bool HostTessenDash(Player p, int kind)
        {
            if (kind != WeaponAlt.SwallowDance)
                return false;
            if (p.Weapon.Id != WeaponId.TwinTessen || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.TtDanceCd > 0f || p.TtDanceN > 0 || State == MatchState.GameOver)
                return true;
            int n = TtDanceFoesOf(p);
            if (!PlanDance(p, n))
                return true;  // (nobody to dance with)
            if (p.TtBreeze >= TtBreezeMax - 0.01f)
            {
                p.TtBreezeF = 0f;
                p.TtBreeze = 0;
            }
            ResetTessenChain(p);
            p.TtDanceT = 0f;
            p.TtDanceCd = TtDanceCd;
            p.FireCd = TessenMotion.DanceNext(p.TtDanceN);
            p.InvulnT = Math.Max(p.InvulnT, TessenMotion.DanceShut(p.TtDanceN) + 0.05f);
            p.Run.ShotsFired++;
            p.Run.ShotsHit++;
            return true;
        }

        /// Where the dance goes: each time to the nearest it hasn't passed yet, out past it and always with a clear way there and home.
        bool PlanDance(Player p, int n)
        {
            if (p.TtDance == null)
            {
                p.TtDance = new V2[TessenMotion.DanceMost + 1];
                p.TtDanceOn = new int[TessenMotion.DanceMost + 1];
            }
            var foes = new List<Enemy>();
            foreach (var e in FoesInCircle(p.Pos, TtDanceReachOf(p), by: p.Id))
                foes.Add(e);
            var been = new int[foes.Count];
            V2 cur = p.Pos;
            p.TtDance[0] = cur;
            int got = 0, lastOne = -1;
            while (got < n)
            {
                int best = -1;
                V2 to = cur;
                float least = float.MaxValue;
                for (int i = 0; i < foes.Count; i++)
                {
                    var e = foes[i];
                    V2 at;
                    float rank = been[i] * 10000f + (i == lastOne ? 5000f : 0f) + e.Pos.DistanceTo(cur);
                    if (rank >= least || !DancePast(p, cur, e, been[i], out at))
                        continue;
                    least = rank;
                    best = i;
                    to = at;
                }
                if (best < 0)
                    break;
                been[best]++;
                lastOne = best;
                got++;
                p.TtDance[got] = cur = to;
                p.TtDanceOn[got] = foes[best].Id;
            }
            p.TtDanceN = (byte)got;
            return got > 0;
        }

        /// The spot past `e` from `cur` (`again`: how many times it has been passed: from another side each time); short of it if there's no room behind it.
        bool DancePast(Player p, V2 cur, Enemy e, int again, out V2 at)
        {
            V2 dir = AwayFrom(e.Pos, cur, V2.FromAngle(p.Aim));
            if (again > 0)
                dir = V2.FromAngle(dir.Angle + (again % 2 == 0 ? 0.75f : -0.75f));
            float r = e.Radius + TtDanceGap;
            for (int k = 0; k < 3; k++)
            {
                at = ClampToArena(e.Pos + (k == 0 ? dir : k == 1 ? dir.Orthogonal() : -dir) * r, p.Def.BodyR);
                if (PitAt(at, p.Def.HitR) < 0 && !NearSolid(at, p.Def.BodyR) && !WallBetween(ActiveLayout, ShiftWallsNow, cur, at) && !WallBetween(ActiveLayout, ShiftWallsNow, at, p.Pos))
                    return true;
            }
            at = cur;
            return false;
        }

        /// Host, every tick for every player: the chain's window, the dance and its cooldown, Tailwind.
        void TickTessen(Player p, float dt)
        {
            p.TtDanceCd = Math.Max(0f, p.TtDanceCd - dt);
            p.TtTailT = Math.Max(0f, p.TtTailT - dt);
            if (p.TtDanceN == 0)
                return;
            if (p.Weapon.Id != WeaponId.TwinTessen || p.Downed || p.StunT > 0f || State == MatchState.GameOver)
            {
                p.TtDanceN = 0;
                return;
            }
            int n = p.TtDanceN;
            float was = p.TtDanceT, now = p.TtDanceT += dt;
            p.FireCd = Math.Max(p.FireCd, TessenMotion.DanceNext(n) - now);
            string src = CreditTo("weapon");
            for (int i = 1; i <= n + 1; i++)
            {
                float starts = TessenMotion.DanceFrom + TessenMotion.DanceEach * (i - 1), cuts = starts + TessenMotion.DanceCut;
                if (was <= starts && now > starts)
                    BroadcastSound(Sfx.TessenDash);
                if (i <= n && was < cuts && now >= cuts)
                    DancePass(p, p.TtDance[i], p.TtDanceOn[i]);
            }
            float shut = TessenMotion.DanceShut(n);
            if (was < shut && now >= shut)
                ShutFans(p);
            CreditTo(src);
            if (now >= TessenMotion.DanceDur(n))
                p.TtDanceN = 0;
        }

        /// Past one of them: it's cut wherever it has got to, and so is what stands close to the spot.
        void DancePass(Player p, V2 at, int target)
        {
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * (1f + TtExtraDmg * ExtraShots(p)) * TtDanceMult;
            Enemy on;
            if (Enemies.TryGetValue(target, out on) && Targetable(on) && on.Pos.WithinReach(at, 200f + on.Radius))
                TtStrike(p, on, dmg, AwayFrom(on.Pos, at, V2.FromAngle(p.Aim)), 0f, 0f);
            else
                target = -1;
            foreach (var e in FoesInCircle(at, TtDanceWide * AreaMult(p), by: p.Id))
                if (e.Id != target)
                    TtStrike(p, e, dmg, AwayFrom(e.Pos, at, V2.FromAngle(p.Aim)), 0f, 0f);
        }

        /// The fans shut: everyone round where it began feels it at once.
        void ShutFans(Player p)
        {
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * (1f + TtExtraDmg * ExtraShots(p)) * TtShutMult;
            foreach (var e in FoesInCircle(p.TtDance[0], TtDanceReachOf(p), by: p.Id))
                TtStrike(p, e, dmg, AwayFrom(e.Pos, p.TtDance[0], V2.FromAngle(p.Aim)), 0f, TtShutLaunch);
            TtShedPetals(p, TtDancePetals + TtExtraPetals * ExtraShots(p));
            BroadcastSound(Sfx.TessenShut);
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int tessenCountSeen = -1;
        float danceLocalCd, danceLocalT = -1f;  // the key's repeat guard; how far into your own dance, -1 not in one

        /// Your own game: Alt with the Twin Tessen is the Swallow Dance, and the chain takes you in a little if you're standing still. True while the fans are out.
        bool LocalTessen(Player me, V2 move, V2 aimAt, bool pressed, float dt)
        {
            danceLocalCd -= dt;
            if (me.Weapon.Id != WeaponId.TwinTessen)
            {
                tessenCountSeen = -1;
                return false;
            }
            TickStepIn(me, move, dt);
            int count = me.Combo >> 3;
            var m = TessenMotion.Of(TessenMotion.StepOf(me.Combo));
            if (tessenCountSeen >= 0 && count != tessenCountSeen && m != null && m.In > 0f)
                StepIn(m.InAt, m.InTime, m.In);
            tessenCountSeen = count;
            if (pressed && danceLocalCd <= 0f && me.TtDanceCd <= 0f && me.TtDanceN == 0 && !me.Downed && me.StunT <= 0f)
            {
                danceLocalCd = 0.3f;  // (until the host's answer comes back)
                SendWeaponAlt(WeaponAlt.SwallowDance, aimAt);
            }
            return true;
        }

        /// Your own game is dancing: nothing on the floor or in the way gets hold of you.
        public bool TessenDancing => danceLocalT >= 0f;

        /// Your own game, as you would walk: the dance has you, along the way the host picked.
        void LocalTessenCarry(Player me, float dt)
        {
            int n = me.TtDanceN;
            if (n == 0 || me.Downed || me.StunT > 0f || me.Weapon.Id != WeaponId.TwinTessen)
            {
                if (danceLocalT >= 0f && n > 0)
                    DashT = 0f;
                danceLocalT = -1f;
                return;
            }
            danceLocalT = Math.Max(0f, danceLocalT) + dt;
            if (danceLocalT > TessenMotion.DanceShut(n) + 0.08f)
                return;  // (home: you can walk)
            V2 was = me.Pos;
            me.Pos = TessenMotion.DanceAt(me.TtDance, n, danceLocalT);
            DashDir = AwayFrom(me.Pos, was, V2.FromAngle(me.Aim));
            dashSpeed = 0f;  // (the dash adds nothing: you're placed on the line)
            DashT = dt * 2f;
            stepInWait = -1f;
        }

        // --- Network: the player's Twin Tessen fields (SyncPlayer) ---

        void SyncTwinTessen(NetSync s, Player p)
        {
            s.Byte(ref p.TtDanceN);  // the Swallow Dance's way, while it's on
            if (p.TtDanceN > 0)
            {
                if (p.TtDance == null)
                    p.TtDance = new V2[TessenMotion.DanceMost + 1];
                for (int i = 0; i <= Math.Min((int)p.TtDanceN, TessenMotion.DanceMost); i++)
                    s.Vec(ref p.TtDance[i]);
            }
            s.Float(ref p.TtDanceCd);
            s.Float(ref p.TtTailT);
            s.Float(ref p.CrSurgeT);  // a Chakra Surge (ChakraReserves.cs; synced here to keep the snapshot's order)
            if (p.CrSurgeT > 0f)
                s.Float(ref p.CrSurgeMax);
            s.Byte(ref p.TtBreeze);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the Swallow Dance through a few of them or a boss, out of a barrage, or with an ally near to heal.
        static bool TwinTessenBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (me.TtDanceCd > 0f || me.TtDanceN > 0 || v.ShootAt == null || v.ShootD > TtDanceReach * 0.8f)
                return false;
            bool hurt = v.Lowest != null && v.Lowest.Hp < v.Lowest.MaxHp * 0.6f && !v.Lowest.Pos.FartherThan(me.Pos, TtPetalRange);
            return g.Tap(hurt || v.Incoming >= 2 || v.ShootAt.Def.IsBoss || g.EnemiesNear(me.Pos, TtDanceReach * 0.8f) >= 2, 0.5f);
        }
    }
}
