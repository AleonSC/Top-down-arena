using System;
using System.Collections.Generic;

namespace Arena
{
    /// Wolf Whistle (Summoner DPS), Fire: Point and Pounce (picked from Docs/WolfWhistleRework.md). Every note is a command: no wolf bites until you whistle.
    ///   - Held (a charge weapon: Player.DrawT): what's in the whistle's narrow cone (WhistleHalf either side of your aim, WhistleReach long) gets a mark
    ///     every WhistleGap, the one with the fewest marks first, so a sweep marks them all and staying on one stacks them there. PackCap marks at once.
    ///   - Let go (WhistleBlown, from FireVolley): the marks are called. The wolves share them out, the nearest free one each time: it leaps (PounceWay),
    ///     bites for the weapon's Damage, throws what it can aside and runs on past. A wolf with nothing left to do comes back to you; one with more
    ///     marks waiting leaps again, PounceEvery after its last leap. So a small pack works through the marks one by one and a big one lands together.
    ///   - Between calls the pack heels: round you, or out in front while you whistle. Moon Howl (MoonHowl.cs) has it hunt by itself, with the same leaps.
    ///   - Alpha Call and Legion set the pack loose as they do any minion: it chases and bites as the other wolves do (TickMinions).
    /// The pack's size, its health and what it soaks: WolfPack.cs. Player.Pack is the host's; its marks are replicated (SyncPack) for the paws over the
    /// marked, and FxKind.WolfPounce (a leap) gives every screen the leap itself (Game/Views/Models/WolfWhistleMoves.cs).
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef WolfWhistleDef() => new WeaponDef
        {
            Damage = 61f, FireInterval = 0.55f, CompanionCount = 1, BotRange = 260f,
            Id = WeaponId.WolfWhistle, Charge = true, Kit = Kit.Summoner, Role = Role.Dps, Choice = 0, Sound = Sfx.WolfWhistleShot, Companion = MinionKind.Wolf,
            Range = (g, p, w, x) => WhistleReach(p),
            BotAlt = WolfWhistleBotAlt,
            Name = "Wolf Whistle",
            Desc = "Primary Fire: Hold and sweep your whistle over enemies to mark them (up to 5, or all on one), let go and your wolves leap at every mark. Kills grow the pack.\n\nAlternative Fire: Moon Howl, everyone close is stunned and the pack hunts by itself for 5 s, biting 50% harder.",
            ExtraDesc = "+1 starting wolf",
            AreaDesc = "the whistle's cone 25% wider",
            BarrageDesc = "+1 wolf a stack, and room for it: one more in the pack and one more mark at once",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef WolfWhistleCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.WolfWhistle }, MaxStacks = 2, Name = "Alpha Pack", Desc = "Wolf Whistle pounces hit 30% harder, and Moon Howl stuns 0.3 s longer",
            Apply = s => { s.PounceMult += 0.3f; s.HowlStunBonus += 0.3f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef WolfMinion() => new MinionDef { Name = "Wolf", Radius = 10f, Sides = 3, Color = new Rgba(0.7f, 0.7f, 0.8f), Move = MinionMove.Chase, Speed = 260f,
            Attack = MinionAttack.Bite, Interval = 0.5f, Damage = 12f };

        public const float WhistleHalf = 0.24f, WhistleMaxHalf = 0.7f, WhistleLong = 340f;  // rad, rad, px
        public const float WhistleFirst = 0.1f, WhistleGap = 0.2f, WhistleRest = 0.45f;     // s to the first mark, between marks, and from a call to the next whistle
        public const float PounceEvery = 0.55f, PounceSlide = 0.14f, PouncePast = 62f, HuntPast = 42f;  // s between a wolf's leaps; running on, and how far
        public const float PounceShove = 46f, PounceAir = 0.4f;
        const float PounceSpeed = 1250f, PounceQuick = 0.2f, PounceLong = 0.36f, PounceApart = 0.04f;  // px/s; s, the shortest and longest leap; between two wolves' leaps
        const float PounceOn = 160f, WhistleForget = 0.25f;  // on to another when the marked one is gone; marks left with no whistle
        const float HeelSpeed = 1.45f, HeelFar = 700f;
        public static readonly Rgba WhistleLight = new Rgba(0.6f, 0.8f, 1f), PounceLight = new Rgba(1f, 0.46f, 0.16f);

        public static float WhistleConeHalf(Player p) => Math.Min(WhistleMaxHalf, WhistleHalf * AreaMult(p));
        public static float WhistleReach(Player p) => WhistleLong * p.Stats.ShotSpeedMult * PierceReach(p);

        /// The most wolves in the pack, and the most marks at once: Barrage adds one of each a stack.
        public static int PackCap(Player p) => PackMax + p.Stats.Fan;

        float WhistleGapOf(Player p) => WhistleGap / FireRate(p);

        /// Long enough to have every mark out (BowFull: what a bot holds for, and the charge camera's full).
        float WhistleFull(Player p) => WhistleFirst + WhistleGapOf(p) * (PackCap(p) - 1);

        static bool InWhistle(Player p, V2 at, float r) => MathX.InCone(p.Pos, p.Aim, WhistleConeHalf(p), WhistleReach(p), at, r, inner: r + p.Def.BodyR, padBody: true);

        /// Host, every tick with the whistle in hand.
        void TickWhistle(Player p, float dt)
        {
            var o = p.Pack;
            TickMoonHowl(p, dt);
            if (p.Downed || State == MatchState.GameOver)
            {
                ClearWhistle(p);
                return;
            }
            o.Marks.RemoveAll(id => !Marked(id));
            o.Runs.RemoveAll(r => !Minions.ContainsKey(r.Wolf));
            for (int i = o.Calls.Count - 1; i >= 0; i--)
            {
                var c = o.Calls[i];
                c.Wait -= dt;
                if (c.Wolf != 0 && !o.Runs.Exists(r => r.Wolf == c.Wolf && r.Call == c))
                    c.Wolf = 0;  // (the wolf on its way fell)
                Enemy e;
                if (TryFoe(c.Foe, out e) && Targetable(e))
                    c.At = e.Pos;
                else if (c.Wolf == 0)
                {
                    e = NearestEnemy(c.At, PounceOn, by: p.Id);  // (it died first: another close by, or nobody)
                    if (e == null)
                        o.Calls.RemoveAt(i);
                    else
                        c.Foe = e.Id;
                }
            }
            if (p.DrawT <= 0f)
            {
                o.MarkT = WhistleFirst;
                if (o.Marks.Count > 0 && p.BowRelease <= 0f && (o.IdleT += dt) > WhistleForget)
                    o.Marks.Clear();  // a whistle that ended without a call (a parry)
                return;
            }
            o.IdleT = 0f;
            o.MarkT -= dt;
            if (o.MarkT <= 0f)
                o.MarkT = !o.Howling && !p.ParryActive && MarkNext(p) ? WhistleGapOf(p) : 0f;  // (nobody there: the next one in is marked at once)
        }

        bool Marked(int id) => TryFoe(id, out Enemy e) && Targetable(e);

        /// One more mark: whoever in the cone has the fewest, then the nearest your aim.
        bool MarkNext(Player p)
        {
            var o = p.Pack;
            if (o.Marks.Count + o.Calls.Count >= PackCap(p))
                return false;
            Enemy best = null;
            float bestAt = 0f;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e) || !InWhistle(p, e.Pos, e.Radius))
                    continue;
                float at = o.MarksOn(e.Id) * 10f + Math.Abs(AngleTo(p.Pos, e.Pos, p.Aim));
                if (best == null || at < bestAt)
                {
                    best = e;
                    bestAt = at;
                }
            }
            if (best == null)
                return false;
            o.Marks.Add(best.Id);
            BroadcastFx(FxKind.WolfMark, best.Pos, new V2(p.Id, best.Id), WhistleLight, o.Marks.Count, 0.35f, Sfx.WolfMark);
            return true;
        }

        /// Host, on letting go (FireVolley; its sound is the weapon's): every mark is called.
        void WhistleBlown(Player p)
        {
            var o = p.Pack;
            if (o.Howling)
                return;
            if (o.Marks.Count == 0)
                MarkNext(p);  // (a tap: whoever is nearest your aim)
            for (int i = 0; i < o.Marks.Count; i++)
            {
                Enemy e;
                if (TryFoe(o.Marks[i], out e))
                    o.Calls.Add(new WolfCall { Foe = e.Id, At = e.Pos, Wait = PounceApart * i });
            }
            o.Marks.Clear();
            o.MarkT = WhistleFirst;
            BroadcastFx(FxKind.WolfCall, p.Pos, new V2(p.Id, p.Aim), PounceLight, o.Calls.Count, 0.7f, Sfx.None);
        }

        // --- The wolves ----------------------------------------------------------------------------------------------------------

        /// Host, each tick for a wolf of the Wolf Whistle's (from TickMinions). False: it's set loose (Alpha Call), and moves as the others do.
        bool MovePackWolf(Minion m, Player p, float dt)
        {
            var o = p.Pack;
            var run = o.Runs.Find(r => r.Wolf == m.Id) ?? PounceNext(p, m);
            if (run != null)
            {
                if (WolfLeaps(m, p, run, dt))
                    o.Runs.Remove(run);
                m.Pos = ClampToArena(m.Pos, m.Def.Radius);
                return true;
            }
            if (!o.Howling && !m.NoFrenzy && (p.FrenzyT > 0f || p.ScentT > 0f))
                return false;
            WolfHeels(m, p, dt);
            return true;
        }

        /// What a free wolf goes for: the nearest mark called, or in the moonlight the nearest enemy the fewest others are on.
        PounceRun PounceNext(Player p, Minion m)
        {
            var o = p.Pack;
            WolfCall call = null;
            foreach (var c in o.Calls)
                if (c.Wolf == 0 && c.Wait <= 0f && (call == null || c.At.DistanceSq(m.Pos) < call.At.DistanceSq(m.Pos)))
                    call = c;
            Enemy e = null;
            if (call != null && !(TryFoe(call.Foe, out e) && Targetable(e)))
                return null;
            if (call == null)
            {
                if (o.Calls.Exists(c => c.Wolf == 0) || p.MoonT <= 0f || (e = MoonPrey(p, m)) == null)
                    return null;
            }
            float pace = Math.Max(1f, FireRate(p));
            var run = new PounceRun { Wolf = m.Id, Foe = e.Id, Call = call, From = m.Pos, To = e.Pos, Pace = pace, Way = PounceWay(p, m.Pos.DistanceTo(e.Pos)) / pace };
            if (call != null)
            {
                call.Wolf = m.Id;
                p.Run.ShotsFired++;
            }
            o.Runs.Add(run);
            BroadcastFx(FxKind.WolfPounce, m.Pos, new V2(e.Id, run.Way), call != null ? PounceLight : WhistleLight, m.Id * 2 + (call != null ? 0 : 1), run.Way + 0.7f, Sfx.None);
            return run;
        }

        static float PounceWay(Player p, float far) => Math.Max(PounceQuick, Math.Min(PounceLong, far / PounceSpeed)) / p.Stats.ShotSpeedMult;

        /// One leap: over to where its mark is now, the bite, and on past it. True once it can leap again.
        bool WolfLeaps(Minion m, Player p, PounceRun r, float dt)
        {
            r.T += dt;
            Enemy e;
            bool there = TryFoe(r.Foe, out e) && Targetable(e);
            if (!r.Bit)
            {
                if (there)
                    r.To = e.Pos - (e.Pos - r.From).Normalized() * Math.Max(0f, e.Radius - 16f);  // (something big: onto its flank)
                V2 way = r.To - r.From;
                if (way.Length > 1f)
                    m.Aim = way.Angle;
                m.Pos = r.From + way * MathX.Clamp01(r.T / r.Way);
                if (r.T < r.Way)
                    return false;
                r.Bit = true;
                V2 dir = V2.FromAngle(m.Aim);
                if (!there)
                    e = NearestEnemy(r.To, 60f, by: p.Id);  // (it died on the way: another standing there)
                var next = e == null && r.Call != null ? NearestEnemy(r.To, PounceOn, by: p.Id) : null;
                if (next != null)
                {
                    r.Call.Foe = next.Id;  // (or one a little farther on: whoever is free leaps again)
                    r.Call.At = next.Pos;
                    r.Call.Wolf = 0;
                }
                else if (r.Call != null)
                    p.Pack.Calls.Remove(r.Call);
                if (e != null)
                    WolfBites(m, p, r, e, dir);
                if (e != null && e.Radius > 24f)
                    dir = V2.FromAngle(m.Aim + MathX.Pi + (m.Id % 2 == 0 ? 0.9f : -0.9f));  // (kicked off something big, not through it)
                r.From = m.Pos;
                r.To = m.Pos + dir * (r.Call != null ? PouncePast : HuntPast);
            }
            float u = 1f - MathX.Clamp01((r.T - r.Way) * r.Pace / PounceSlide);
            m.Pos = r.From + (r.To - r.From) * (1f - u * u);
            return r.T >= (r.Call != null ? PounceEvery : MoonEvery) / r.Pace;
        }

        void WolfBites(Minion m, Player p, PounceRun r, Enemy e, V2 dir)
        {
            bool called = r.Call != null;
            float dmg = (called ? p.Weapon.Damage * p.Stats.PounceMult : m.Def.Damage) * (p.MoonT > 0f ? MoonBite : 1f) * p.Stats.DmgMult * m.Power * HomingCost(p);
            HurtEnemy(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.BoneShot, dir);
            BroadcastSound(called ? Sfx.WolfPounce : Sfx.WolfNip);
            if (called)
                p.Run.ShotsHit++;
            if (e.Hp <= 0f)
                return;
            bool up = Airborne(e);
            PushFoe(e, dir * (!called ? 5f : up ? 10f : PounceShove));  // (the first one throws it, the rest worry it where it is)
            if (called && !up)
                Launch(e, PounceAir);
        }

        /// Where the pack waits: beside and behind you, or spread out in front while you whistle or a call is waiting.
        static V2 HeelSpot(int k, int n, bool ready, bool howling)
        {
            float side = k % 2 == 0 ? -1f : 1f;
            if (howling)
                return k < 2 ? new V2(40f, 44f * side) : k < 4 ? new V2(-16f, 58f * side) : new V2(-52f - 20f * (k / 2 - 2), k == 4 ? 0f : 34f * side);
            if (!ready)
                return k < 2 ? new V2(-4f, 46f * side) : k < 4 ? new V2(-42f, 30f * side) : new V2(-70f - 24f * (k / 2 - 2), k == 4 ? 0f : 30f * side);
            float over = (k - (n - 1) / 2f) * 44f;
            return new V2(86f - Math.Abs(over) * 0.24f, n == 1 ? 34f : over);  // (one alone stands out of your way)
        }

        void WolfHeels(Minion m, Player p, float dt)
        {
            var o = p.Pack;
            int k = 0, n = 0;
            foreach (var w in Minions.Values)
                if (PackWolf(w, p.Id))
                {
                    n++;
                    if (w.Id < m.Id)
                        k++;
                }
            bool ready = p.DrawT > 0f && !o.Howling || o.Calls.Count > 0;
            if (k == 0)  // (the pack wheels round with you, not with every twitch of your aim)
            {
                float turn = MathX.WrapPi(p.Aim - o.Face), fast = ready ? 9f : Math.Abs(turn) > 0.7f || o.Turning ? 3f : 0f;
                o.Turning = Math.Abs(turn) > 0.1f && fast > 0f;
                o.Face += turn * Math.Min(1f, fast * dt);
            }
            V2 ahead = V2.FromAngle(o.Face), spot = HeelSpot(k, n, ready, o.Howling);
            V2 at = ClampToArena(p.Pos + ahead * spot.X + ahead.Orthogonal() * spot.Y, m.Def.Radius), to = at - m.Pos;
            if (to.Length > HeelFar)
            {
                m.Pos = at;  // (you went through a gate, or were thrown across the arena)
                return;
            }
            float fastest = Math.Max(m.Def.Speed * HeelSpeed, p.Speed * 1.3f), go = Math.Min(fastest, to.Length * 9f);
            if (to.Length > 3f)
                m.Pos += to.Normalized() * Math.Min(to.Length, go * dt);
            float look = go > 70f ? to.Angle : p.Aim;
            m.Aim = MathX.WrapPi(m.Aim + MathX.WrapPi(look - m.Aim) * Math.Min(1f, 12f * dt));
        }

        // --- Put away ------------------------------------------------------------------------------------------------------------

        void ClearWhistle(Player p)
        {
            p.Pack.Marks.Clear();
            p.Pack.Calls.Clear();
            p.Pack.Runs.Clear();
            p.Pack.HowlT = -1f;
            p.MoonT = 0f;
        }

        // --- Network: whose paws are over whom (SyncPlayer): an enemy's id, minus it once it's called ----------------------------

        void SyncPack(NetSync s, Player p)
        {
            var o = p.Pack;
            int n = Math.Min(30, o.Marks.Count + o.Calls.Count);
            s.Byte(ref n);
            if (s.Reading)
                o.Seen.Clear();
            for (int k = 0; k < n; k++)
            {
                int id = s.Reading ? 0 : k < o.Marks.Count ? o.Marks[k] : -o.Calls[k - o.Marks.Count].Foe;
                s.Int(ref id);
                if (s.Reading)
                    o.Seen.Add(id);
            }
        }

        /// The marks of `p`'s, on any screen: an enemy's id, minus it once it's called.
        public IEnumerable<int> PackMarks(Player p)
        {
            if (!IsHost)
            {
                foreach (int id in p.Pack.Seen)
                    yield return id;
                yield break;
            }
            foreach (int id in p.Pack.Marks)
                yield return id;
            foreach (var c in p.Pack.Calls)
                yield return -c.Foe;
        }

        /// WeaponDef.BotAlt: Moon Howl on two enemies close by, or something big.
        static bool WolfWhistleBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.Target;
            return !late && e != null && g.Tap(g.howlLocalCd <= 0f && (g.EnemiesNear(v.Me.Pos, MoonHowlRadius * 0.85f) >= 2 || Heavy(e) && e.Pos.CloserThan(v.Me.Pos, MoonHowlRadius)), 1f);
        }
    }

    /// Host: what one player's pack is told to do (WolfWhistle.cs, MoonHowl.cs).
    public class PackPlay
    {
        public readonly List<int> Marks = new List<int>();  // whistled at, not called yet (an enemy's id, once a mark)
        internal readonly List<WolfCall> Calls = new List<WolfCall>();   // called: until the bite
        internal readonly List<PounceRun> Runs = new List<PounceRun>();  // the wolves in a leap
        public readonly List<int> Seen = new List<int>();   // a guest's: the marks as they were sent (Game.PackMarks)
        public float MarkT, IdleT, LoneT, Face;             // until the next mark; since the whistle stopped; with no wolf left; the way the pack faces
        public bool Turning;
        public float HowlT = -1f;                           // s into a Moon Howl, until they hunt (-1: none)
        public V2 HowlAt;
        internal readonly HashSet<int> Stunned = new HashSet<int>();
        public bool Howling => HowlT >= 0f;
        public int Called => Calls.Count;
        public int Leaping => Runs.Count;
        public bool Busy => Marks.Count > 0 || Calls.Count > 0 || Runs.Count > 0 || Howling;

        public int MarksOn(int enemy)
        {
            int n = 0;
            foreach (int id in Marks)
                if (id == enemy)
                    n++;
            foreach (var c in Calls)
                if (c.Foe == enemy)
                    n++;
            return n;
        }
    }

    class WolfCall
    {
        public int Foe, Wolf;  // (Wolf 0: nobody has it yet)
        public V2 At;
        public float Wait;
    }

    class PounceRun
    {
        public int Wolf, Foe;
        public WolfCall Call;  // null: hunting by itself
        public V2 From, To;
        public float T, Way, Pace;
        public bool Bit;
    }

    public partial class Player
    {
        public readonly PackPlay Pack = new PackPlay();  // the Wolf Whistle's marks, calls and leaps (WolfWhistle.cs)
    }
}
