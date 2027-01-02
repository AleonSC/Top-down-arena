using System;
using System.Collections.Generic;

namespace Arena
{
    /// Wisp Lantern (Summoner DPS): five presses, or Fire held (the steps picked from Docs/WispLanternRework.md):
    ///   - Flick: one wisp through the enemy nearest your cursor and on through one near it, and back;
    ///   - Cross: two sweep in wide from both sides and cross on them;
    ///   - Haunt, twice: a wisp goes into an enemy, then two more; each burns it from inside (WispBurn a second) for up to WispStay s;
    ///   - Tear out: the lantern held out, every enemy with a wisp in it lifted, then all torn out at once: a burst round each, hauled toward you.
    /// A haunted enemy that dies: its wisp goes on into another close by, or comes home. No wisp in anyone: Tear out is passed over.
    /// Every wisp over three (Multishot, Barrage, Will-o'-Wisp) joins the steps (WispsOf). Left alone for WispReset s, the chain starts over.
    /// The host plays it (Player.Wisps): WispTrigger starts a step, TickWispLantern flies the wisps. The Minions themselves only circle you
    /// (MoveSent); a wisp out is its place among them (its rank), and every screen gets FxKind.WispStep for the body, then WispFlight, WispHaunt and
    /// WispHome for where each wisp is, and WispTear for the bursts (Game/Views/Models/WispMoves.cs). The Alt, Lock-Up: LockUp.cs.
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef WispLanternDef() => new WeaponDef
        {
            Damage = 30f, FireInterval = WispBaseInterval, CompanionCount = 3, BotRange = 300f,
            Id = WeaponId.WispLantern, Kit = Kit.Summoner, Role = Role.Dps, Choice = 1, Companion = MinionKind.Wisp, Sound = Sfx.WispSend,
            BotAlt = WispLanternBotAlt,
            Range = (g, p, w, x) => WispReach * PierceReach(p),
            Mods = WeaponMods.Say(ModId.Homing, "wisps pick an enemy 50% farther from your cursor per stack, and one sent at empty ground turns onto an enemy near it. 5% less damage per stack"),
            Name = "Wisp Lantern",
            Desc = "Primary Fire: Five steps: a wisp through two enemies, two crossing, then one and two more that go into enemies and burn them, and all torn out at once, hauling them toward you.\n\nAlternative Fire: Lock-Up, the lantern drops on a crowd as a cage, burns it with the wisps inside, then blows open.",
            ExtraDesc = "+1 Wisp, and it joins every step",
            BarrageDesc = "+1 wisp per stack, and it joins every step",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef WispLanternCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.WispLantern }, MaxStacks = 2, Name = "Will-o'-Wisp", Desc = "One more wisp orbits you and joins every step",
            Apply = s => { s.WispExtra += 1; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef WispMinion() => new MinionDef { Name = "Wisp", Radius = 6f, Sides = 5, Color = new Rgba(0.85f, 1f, 0.95f), Move = MinionMove.Orbit, Speed = 2.5f, OrbitRadius = 40f,
            Attack = MinionAttack.Shoot, Interval = 0.5f, Damage = 7f, Range = 380f };

        public const float WispReach = 420f;

        public const int WispFlick = 0, WispCross = 1, WispHauntOne = 2, WispHauntTwo = 3, WispTearOut = 4, WispSteps = 5, WispBroken = 5;  // (a WispStep's step: WispBroken takes the last one back, a parry)
        public static readonly float[] WispWind = { 0.1f, 0.04f, 0.1f, 0.06f, 0.49f };  // s from a step starting to the wisps going (Tear out: to the rip)
        public static readonly float[] WispLong = { 0.6f, 0.5f, 0.6f, 0.53f, 1f };      // s until the next step can start
        static readonly float[] WispSlow = { 1f, 1.35f, 1.1f, 1.1f, 1f };               // how much longer its way there takes (the cross goes wide)
        public const float WispBaseInterval = 0.6f;  // the weapon's FireInterval these times are for
        public const float WispReset = 1f, WispStay = 3f, WispTearR = 46f;
        public const float WispStepTail = 0.5f, WispTearTime = 0.95f;  // how long the effects outlast what they show
        const float WispNear = 200f, WispHop = 180f, WispHaul = 34f, WispBurnEvery = 0.25f;  // from one enemy to the next; on from a dead one; the haul; between burns
        const float WispCrossDmg = 26f / 30f, WispHauntDmg = 12f / 30f, WispBurn = 20f / 30f, WispTearDmg = 70f / 30f, WispTearMore = 10f / 30f;  // of the weapon's Damage (Flick's)
        static readonly Rgba WispLight = new Rgba(0.6f, 1f, 0.92f);

        float WispPace(Player p) => FireRate(p) * WispBaseInterval / p.Weapon.FireInterval;

        /// The Radius of WispFlight, WispHaunt and WispHome: whose wisp, which of theirs, in which step, and a flag.
        static float WispPack(int owner, int rank, int step, bool flag) => owner * 10000 + rank * 100 + step * 10 + (flag ? 1 : 0);
        public static void WispUnpack(float packed, out int owner, out int rank, out int step, out bool flag)
        {
            int n = (int)packed;
            owner = n / 10000; rank = n / 100 % 100; step = n / 10 % 10; flag = n % 10 == 1;
        }

        /// A wisp's way from `from` through `a` (and `b`) and home, in s: a WispFlight's Dur is `end` over its speed, so a screen works the rest out.
        public static void WispWay(V2 from, V2 a, V2 b, bool two, int step, out float ta, out float tb, out float end)
        {
            ta = Math.Max(0.14f, a.DistanceTo(from) / 1250f) * WispSlow[step];
            tb = two ? ta + Math.Max(0.07f, b.DistanceTo(a) / 1100f) : ta;
            end = tb + Math.Max(0.28f, Math.Min(0.5f, (two ? b : a).DistanceTo(from) / 800f));
        }

        /// How many wisps a step sends, of `n`: what's over three joins in, half of it in each Haunt.
        static int WispsOf(int step, int n)
        {
            int more = Math.Max(0, n - 3);
            return step == WispFlick ? 1 + more : step == WispCross ? 2 + more : step == WispHauntOne ? 1 + more / 2 : 2 + (more + 1) / 2;
        }

        int WispCount(Player p)
        {
            int n = 0;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Wisp && m.Companion)
                    n++;
            return n;
        }

        /// Host, from TickPlayers with the lantern in hand and nothing in its way: the next step of the chain.
        void WispTrigger(Player p)
        {
            var o = p.Wisps;
            if (p.Firing && !o.Held)
                o.Want = true;
            o.Held = p.Firing;
            if (p.ParryActive || State == MatchState.GameOver)
            {
                o.Want = false;
                return;
            }
            if (!p.Firing && !o.Want || o.Swing >= 0 || p.FireCd > 0f || o.GoneT > 0f || WispCount(p) == 0)
                return;
            if (o.Step == WispTearOut && o.In.Count == 0)
                o.Step = WispFlick;  // (nobody to tear them out of)
            float pace = WispPace(p);
            o.Want = false;
            o.Swing = o.Step;
            o.Wind = WispWind[o.Swing] / pace;
            p.FireCd = WispLong[o.Swing] / pace;
            BroadcastFx(FxKind.WispStep, p.Pos, new V2(p.Id, o.Swing), WispLight, pace, (o.Swing == WispTearOut ? 1.3f : WispLong[o.Swing]) / pace + WispStepTail, o.Swing == WispTearOut ? Sfx.WispDraw : Sfx.None);
            if (o.Swing == WispTearOut)
                foreach (var h in o.In)
                {
                    Enemy e;
                    if (h.T >= 0f && TryFoe(h.Enemy, out e) && Targetable(e))
                    {
                        Launch(e, o.Wind + 0.02f, true);  // lifted on the line, and held for the rip
                        if (!Heavy(e))
                            Stun(e, o.Wind + 0.05f);
                    }
                }
        }

        /// Host, every tick the lantern is out.
        void TickWispLantern(Player p, float dt)
        {
            var o = p.Wisps;
            o.GoneT = Math.Max(0f, o.GoneT - dt);
            if (p.Downed || State == MatchState.GameOver)
            {
                ClearWisps(p);
                return;
            }
            if (o.Swing >= 0 && (o.Wind -= dt) <= 0.0001f)
                WispsGo(p);
            for (int i = o.Out.Count - 1; i >= 0; i--)
                if (WispFlies(p, o.Out[i], dt))
                    o.Out.RemoveAt(i);
            for (int i = o.In.Count - 1; i >= 0; i--)
                if (WispHaunts(p, o.In[i], dt))
                    o.In.RemoveAt(i);
            o.Idle = o.Swing >= 0 || o.In.Count > 0 || p.FireCd > 0f ? 0f : o.Idle + dt;
            if (o.Idle > WispReset)
                o.Step = WispFlick;
        }

        /// The step's moment: its wisps leave, or are torn out.
        void WispsGo(Player p)
        {
            var o = p.Wisps;
            int step = o.Swing;
            o.Swing = -1;
            o.Step = (step + 1) % WispSteps;
            if (step == WispTearOut)
            {
                WispsTorn(p);
                return;
            }
            int n = WispCount(p), send = Math.Min(WispsOf(step, n), n);
            float speed = WispPace(p) * p.Stats.ShotSpeedMult;
            bool haunt = step == WispHauntOne || step == WispHauntTwo;
            V2 goal = p.Pos + (p.AimAt - p.Pos).LimitLength(WispReach * PierceReach(p));  // Piercing Rounds send them farther
            var foes = WispFoes(p, goal, haunt ? send : send * 2, haunt);
            for (int i = 0; i < send; i++)
            {
                int rank = WispFree(o, n);
                if (rank < 0)
                    break;
                p.Run.ShotsFired++;
                float ta, tb, end;
                if (haunt && foes.Count > 0)
                {
                    var e = foes[i % foes.Count];
                    WispWay(p.Pos, e.Pos, e.Pos, false, step, out ta, out tb, out end);
                    WispInto(p, rank, e, ta / speed, false);
                    continue;
                }
                var run = new WispRun { Rank = rank, Step = step, To = ClampToArena(goal, 10f), To2 = goal };
                if (foes.Count > 0)
                {
                    var e = foes[i % foes.Count];
                    run.Foe = e.Id;
                    run.To = e.Pos;
                    if (i + send < foes.Count)  // (and on through one that no other is going for)
                    {
                        run.Foe2 = foes[i + send].Id;
                        run.To2 = foes[i + send].Pos;
                        run.Two = true;
                    }
                }
                if (!run.Two)
                    run.To2 = run.To;
                WispWay(p.Pos, run.To, run.To2, run.Two, step, out ta, out tb, out end);
                run.At = ta / speed; run.At2 = tb / speed; run.End = end / speed;
                o.Out.Add(run);
                BroadcastFx(FxKind.WispFlight, run.To, run.To2, WispLight, WispPack(p.Id, rank, step, run.Two), run.End, i == 0 ? Sfx.WispSend : Sfx.None);
            }
        }

        /// The next wisp that isn't inside anyone or on its way out; they take turns. -1: none.
        static int WispFree(WispPlay o, int n)
        {
            for (int i = 0; i < n; i++)
            {
                int rank = (o.Next + i) % n;
                bool busy = false;
                foreach (var h in o.In)
                    busy |= h.Rank == rank;
                foreach (var r in o.Out)
                    busy |= r.Rank == rank && r.T < r.At2;  // (on its way home it can turn round)
                if (busy)
                    continue;
                o.Out.RemoveAll(r => r.Rank == rank);
                o.Next = (rank + 1) % n;
                return rank;
            }
            return -1;
        }

        /// Who a step goes for: the enemy nearest your cursor, then those nearest it, up to `want`. `fresh`: ones without a wisp in them first.
        List<Enemy> WispFoes(Player p, V2 goal, int want, bool fresh)
        {
            var list = new List<Enemy>();
            var first = NearestEnemy(goal, SendPickRange(p), by: p.Id);
            if (first == null && p.Stats.Homing > 0f)
                first = NearestEnemy(goal, HomingRange, by: p.Id);  // Homing Rounds: sent at empty ground, they turn onto one near it
            if (first == null)
                return list;
            list.Add(first);
            if (fresh)
                want += p.Wisps.In.Count;  // (past those who have one)
            while (list.Count < want)
            {
                var next = NearestEnemy(first.Pos, e => Targetable(e) && !list.Contains(e), WispNear, by: p.Id);
                if (next == null)
                    break;
                list.Add(next);
            }
            if (fresh && list.Exists(e => !WispIn(p, e.Id)))
                list.RemoveAll(e => WispIn(p, e.Id));
            return list;
        }

        static bool WispIn(Player p, int enemy) => p.Wisps.In.Exists(h => h.Enemy == enemy);

        // --- Flick and Cross -----------------------------------------------------------------------------------------------------

        /// One wisp on its way; true once it's home.
        bool WispFlies(Player p, WispRun r, float dt)
        {
            float was = r.T;
            r.T += dt;
            if (was < r.At && r.T >= r.At)
                WispStrikes(p, r, r.Foe, r.To, p.Pos);
            if (r.Two && was < r.At2 && r.T >= r.At2)
                WispStrikes(p, r, r.Foe2, r.To2, r.To);
            return r.T >= r.End;
        }

        void WispStrikes(Player p, WispRun r, int foe, V2 at, V2 from)
        {
            Enemy e;
            if (foe == 0 || !(TryFoe(foe, out e) && Targetable(e)) && (e = NearestEnemy(at, 60f, by: p.Id)) == null)  // (it died on the way: another standing there)
                return;
            WispHits(p, e, r.Step == WispCross ? WispCrossDmg : 1f, from);
            if (!r.Hit)
                p.Run.ShotsHit++;
            r.Hit = true;
            BroadcastSound(Sfx.WispHit);
        }

        /// `part` of the weapon's damage to `e`, weapon mods riding it.
        void WispHits(Player p, Enemy e, float part, V2 from)
        {
            float dmg = p.Weapon.Damage * part * p.Stats.DmgMult * HomingCost(p);  // Homing Rounds trade damage for forgiveness
            HurtEnemy(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.ArcaneShot, AwayFrom(e.Pos, from, V2.FromAngle(p.Aim)));
        }

        // --- Haunt ---------------------------------------------------------------------------------------------------------------

        void WispInto(Player p, int rank, Enemy e, float way, bool hop)
        {
            p.Wisps.In.Add(new WispIn { Rank = rank, Enemy = e.Id, At = e.Pos, T = -way, Hop = hop });
            BroadcastFx(FxKind.WispHaunt, e.Pos, new V2(e.Id, way), WispLight, WispPack(p.Id, rank, WispHauntOne, hop), way + WispStay + 0.6f, Sfx.WispSend);
        }

        /// One wisp on its way into an enemy, or in it; true once it's out.
        bool WispHaunts(Player p, WispIn h, float dt)
        {
            Enemy e;
            if (!TryFoe(h.Enemy, out e) || !Targetable(e))
            {
                var next = NearestEnemy(h.At, o => Targetable(o) && !WispIn(p, o.Id), WispHop, by: p.Id) ?? NearestEnemy(h.At, o => Targetable(o), WispHop, by: p.Id);
                if (next == null || h.T >= WispStay)
                {
                    WispGoesHome(p, h, false);
                    return true;
                }
                float way = Math.Max(0.1f, next.Pos.DistanceTo(h.At) / 900f);  // on into another, for what's left of its stay
                BroadcastFx(FxKind.WispHaunt, next.Pos, new V2(next.Id, way), WispLight, WispPack(p.Id, h.Rank, WispHauntOne, true), way + WispStay + 0.6f, Sfx.WispSend);
                h.Enemy = next.Id;
                h.At = next.Pos;
                h.Hop = h.Hop || h.T >= 0f;
                h.T = -way;
                h.Burn = 0f;
                return false;
            }
            h.At = e.Pos;
            float was = h.T;
            h.T += dt;
            if (h.T < 0f)
                return false;
            if (was < 0f)
            {
                if (!h.Hop)  // (its bite is for the one it was sent into)
                {
                    WispHits(p, e, WispHauntDmg, p.Pos);
                    p.Run.ShotsHit++;
                }
                BroadcastSound(Sfx.WispEnter);
                return false;
            }
            h.Burn += dt * WispPace(p);
            if (h.Burn >= WispBurnEvery && e.Hp > 0f)
            {
                h.Burn -= WispBurnEvery;
                HurtEnemy(e, p.Weapon.Damage * WispBurn * WispBurnEvery * p.Stats.DmgMult * HomingCost(p), p.Id);
            }
            if (h.T < WispStay || p.Wisps.Swing == WispTearOut)
                return false;
            WispGoesHome(p, h, false);
            return true;
        }

        void WispGoesHome(Player p, WispIn h, bool torn) =>
            BroadcastFx(FxKind.WispHome, h.At, p.Pos, WispLight, WispPack(p.Id, h.Rank, WispTearOut, torn), Math.Max(torn ? 0.58f : 0.35f, h.At.DistanceTo(p.Pos) / 900f), Sfx.None);

        /// Tear out: every wisp in an enemy comes out of it at once.
        void WispsTorn(Player p)
        {
            var o = p.Wisps;
            var wisps = new List<WispIn>(o.In);
            o.In.Clear();
            var inside = new Dictionary<int, int>();  // an enemy -> how many are in it
            foreach (var h in wisps)
            {
                int n;
                inside.TryGetValue(h.Enemy, out n);
                inside[h.Enemy] = h.T >= 0f ? n + 1 : n;
                WispGoesHome(p, h, h.T >= 0f);
            }
            var done = new HashSet<int>();  // (each enemy once, however many bursts reach it)
            bool first = true;
            p.Run.ShotsFired++;
            foreach (var h in wisps)
            {
                if (inside[h.Enemy] <= 0)
                    continue;
                BroadcastFx(FxKind.WispTear, h.At, new V2(p.Id, first ? 1f : 0f), WispLight, WispTearR, WispTearTime, first ? Sfx.WispTear : Sfx.None);
                foreach (var e in FoesInCircle(h.At, WispTearR, by: p.Id))
                {
                    if (!Targetable(e) || !done.Add(e.Id))
                        continue;
                    int n;
                    inside.TryGetValue(e.Id, out n);
                    WispHits(p, e, WispTearDmg + WispTearMore * Math.Max(0, n - 1), h.At);
                    if (e.Hp <= 0f)
                        continue;
                    V2 to = p.Pos - e.Pos;
                    PushFoe(e, to.Normalized() * Math.Min(WispHaul, Math.Max(0f, to.Length - 60f)));
                    Launch(e, 0.45f, true);
                }
                PropBlast(h.At, WispTearR, p.Id);
                inside[h.Enemy] = -inside[h.Enemy];  // (one burst an enemy)
                first = false;
            }
            if (done.Count > 0)
                p.Run.ShotsHit++;
        }

        // --- Taken out of the hand -----------------------------------------------------------------------------------------------

        /// Parry: a step whose wisps haven't gone is dropped; those out fly on, and the chain keeps its place.
        void ResetWispStep(Player p)
        {
            var o = p.Wisps;
            o.Want = false;
            if (o.Swing < 0)
                return;
            o.Swing = -1;
            BroadcastFx(FxKind.WispStep, p.Pos, new V2(p.Id, WispBroken), WispLight, 1f, 0.1f, Sfx.None);
        }

        /// Down, put away, or called into the cage: all home, and the chain at its start.
        void ClearWisps(Player p)
        {
            var o = p.Wisps;
            foreach (var h in o.In)
                WispGoesHome(p, h, false);
            o.In.Clear();
            o.Out.Clear();
            o.Swing = -1;
            o.Step = WispFlick;
            o.Want = false;
            o.Idle = 0f;
        }

        /// Host, each tick for a Wisp Lantern wisp (instead of its usual moves): it only circles you (WispLantern.cs has those out).
        void MoveSent(Minion m, Player owner, float dt)
        {
            m.Ang += m.Def.Speed * dt;
            m.Pos = owner.Pos + V2.FromAngle(m.Ang) * m.Def.OrbitRadius;
        }
    }

    /// Host: one player's wisps (WispLantern.cs).
    public class WispPlay
    {
        public int Step, Swing = -1, Next;  // the chain's next step; the one being played (-1: none); whose turn it is
        public float Wind, Idle, GoneT;     // until its wisps go; how long it has been left alone; until the lantern is back from a Lock-Up
        public bool Want, Held;
        internal readonly List<WispRun> Out = new List<WispRun>();  // flying out and back
        internal readonly List<WispIn> In = new List<WispIn>();     // in an enemy, or on its way in
        public int Haunting => In.Count;
        public bool Busy => Swing >= 0 || Step != 0 || Out.Count > 0 || In.Count > 0;
    }

    class WispRun
    {
        public int Rank, Step, Foe, Foe2;
        public V2 To, To2;
        public float T, At, At2, End;
        public bool Two, Hit;
    }

    class WispIn
    {
        public int Rank, Enemy;
        public V2 At;
        public float T, Burn;  // (below 0: still on its way)
        public bool Hop;
    }
}
