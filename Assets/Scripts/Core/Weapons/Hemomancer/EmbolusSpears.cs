using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Hemomancer's Embolus Spears (the DPS weapon on the lobby's 4th key; Docs/EmbolusSpearsRework.md): a hardened blood spear in each hand.
    ///   Fire (TickEmbolus), a chain of three that starts over when you leave it EsChainWindow s:
    ///     Crosscast   a spear from each hand, bowing out so the two cross at the cursor, through everyone and into the floor past it; both are torn back out on
    ///                 cords of blood, through everyone again. Each strikes an enemy once on its way out and once on its way back
    ///     Clot Rain   both hurled into the sky: EsRainSpears come down in a circle at the cursor, each enemy struck once, and then all of them burst
    ///     Pinwheel    both swung round you on their cords, EsWheelAgain s between two hits on the same enemy; it steps you in
    ///   Alt (Msg.WeaponDash, WeaponAlt.Embolus), Great Embolus, EsGreatCd: the two become one giant spear over your head; hurled at the cursor it takes who's in front along
    ///     and blows up where it stops.
    ///   Each costs EsCost of your max health as it's thrown (PayHealth: never below the blood floor): what you catch gives it back, and a burst gives EsBurstHeal for
    ///   each enemy in it, up to what it cost. Going down or putting the weapon away crumbles what's on a cord, its health lost; what flies free still lands.
    ///   Extra projectiles: EsExtraDmg more damage each, and EsExtraRain spears in the rain. Burst Vessels (Stats.EsBlastMult): wider, harder bursts.
    /// Host only but for the key. Everything is seen by effects: EmbolusMove (a move begins: Radius = their id * 10 + EsMove, or EsDropped or EsCrumbled; Dur = its length + EsTail),
    /// EmbolusCast (something leaves: EsCastOf), EmbolusHit (an enemy struck: Pos2 = (the enemy, id * 100 + EsPart, + EsMore past the first), Radius the way it went) and EmbolusBlast (a
    /// burst: Pos2 = (id, EsPart)). Where they are in between is EmbolusMotion's. Game/EmbolusLook.cs, Game/EmbolusFxLook.cs.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef EmbolusSpearsDef() => new WeaponDef
        {
            Damage = 42f, FireInterval = 1.33f, Speed = Game.EsSpeed, BotRange = 380f,
            Id = WeaponId.EmbolusSpears, Kit = Kit.Hemomancer, Role = Role.Dps, Choice = 3, Sound = Sfx.EmbolusThrow,
            Range = (g, p, w, x) => g.EsReach(p),
            BotAlt = EmbolusSpearsBotAlt,
            Name = "Embolus Spears",
            Desc = "Primary Fire: a chain of three. Crosscast: a spear from each hand, crossing at your cursor, then both torn back through everyone. Clot Rain: 16 spears fall at your cursor, then burst. Pinwheel: both swing round you on cords of blood. What you catch, and each enemy a burst hits, gives back the health you paid.\n\nAlternative Fire: Great Embolus: the two become one giant spear; hurled at your cursor, it drags the enemies in front along and blows up (10 s cooldown).",
            ExtraDesc = "+20% spear and burst damage, and 4 more spears in the Clot Rain",
            AreaDesc = "the Clot Rain, the Great Embolus and their bursts 25% wider",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef EmbolusSpearsCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.EmbolusSpears }, MaxStacks = 2, Name = "Burst Vessels", Desc = "The Embolus Spears' bursts (Clot Rain, Great Embolus) are 30% wider and hit 30% harder",
            Apply = s => s.EsBlastMult += 0.3f };

        public const float EsCost = 0.12f, EsBurstHeal = 0.04f, EsChainWindow = 0.9f, EsExtraDmg = 0.2f, EsTail = 0.6f;
        public const int EsExtraRain = 4, EsRainSpears = 16;
        public const float EsHandFwd = 14f, EsHandSide = 11f;  // the hands, held out in front
        public const float EsNear = 90f, EsRange = 520f, EsSpeed = (EsRange - EsHandFwd) / EmbolusMotion.CrossFly;
        public const float EsHalf = 9f, EsBackHalf = 13f, EsPush = 13f, EsTear = 26f;             // px either side; how far it takes them, out and back
        public const float EsRainMult = 30f / 42f, EsRainFar = 420f, EsRainR = 100f, EsRainTouch = 22f;  // x the weapon's damage; how far off, how wide, what one strikes round it
        public const float EsRainBurst = 90f / 42f, EsRainBurstR = 126f, EsRainStun = 0.9f, EsRainKnock = 46f, EsRainUp = 46f;
        public const float EsWheelMult = 28f / 42f, EsWheelHalf = 15f, EsWheelAgain = 0.24f, EsWheelPush = 15f, EsWheelStun = 0.25f;
        public const float EsGreatCd = 10f, EsGreatFar = 480f, EsGreatMult = 100f / 42f, EsGreatHalf = 22f, EsGreatPin = 16f, EsGreatAside = 36f;  // (who's within EsGreatPin of its middle it takes along)
        public const float EsGreatBurst = 130f / 42f, EsGreatR = 166f, EsGreatStun = 1f, EsGreatKnock = 56f, EsGreatUp = 52f;
        public const int EsDropped = 0, EsCrumbled = 9;  // EmbolusMove's codes that are no move: what hasn't left their hands is off, and their wheel; and everything on a cord
        public const int EsMore = 20, EsBurstHit = 9;    // EmbolusHit's: not the first; a burst's
        public static readonly Rgba EsBlood = new Rgba(0.56f, 0.06f, 0.13f);

        /// Something leaving their hands at a point of a move, until it's done.
        class EsRun
        {
            public int Owner, Spears;
            public EsPart Part;
            public float T, Was, Rate, Dmg, Size, Paid, D;   // T: s of the move; D: how far off the cursor was
            public bool Left, Back, Burst, Struck;
            public V2 At, Dir, End, Last;
            public float Cut = 1f;                           // a wall has it stop at this share of the way
            public readonly Dictionary<int, float> Hits = new Dictionary<int, float>();
            public readonly List<int> Pinned = new List<int>();
        }

        readonly List<EsRun> esRuns = new List<EsRun>();
        readonly Dictionary<int, float> esGreatCd = new Dictionary<int, float>();
        float esGreatLocalCd;

        /// s until your own Great Embolus is ready again.
        public float EsGreatLeft => esGreatLocalCd;

        /// Where hand i (0 left, 1 right) holds its spear, for someone at `pos` aiming along `aim`.
        public static V2 EsHand(V2 pos, float aim, int i) => pos + V2.FromAngle(aim) * EsHandFwd + V2.FromAngle(aim + MathX.Pi / 2f) * (i == 0 ? -EsHandSide : EsHandSide);

        /// How far the burst of `part` reaches for `p`.
        public float EsBurstRadius(Player p, EsPart part) => (part == EsPart.Great ? EsGreatR : EsRainBurstR) * AreaMult(p) * p.Stats.EsBlastMult;

        float EsReach(Player p) => EsRange * p.Stats.ShotSpeedMult;

        // --- The effects' numbers ---

        /// EmbolusCast's Radius: whose, what, and how many spears come down. Its Dur: what's left of the move at their fire rate, + EsTail. Its colour's alpha: for the Crosscast the
        /// share of its way at which a wall stops it, else its size / 4. Pos2: the cursor (the Crosscast's crossing), the rain's middle, the wheel's way, or where the Great one stops.
        static float EsCastCode(int id, EsPart part, int spears) => id * 1000 + (int)part * 100 + spears;
        public static void EsCastOf(Effect fx, out int id, out EsPart part, out int spears)
        {
            int code = (int)Math.Round(fx.Radius);
            id = code / 1000; part = (EsPart)(code / 100 % 10); spears = code % 100;
        }
        /// s of its move an EmbolusCast is at now.
        public static float EsCastAt(Effect fx, EsPart part)
        {
            float leave = EmbolusMotion.Leave(part), whole = EmbolusMotion.Len(EmbolusMotion.MoveOf(part)) - leave;
            return leave + fx.T * whole / Math.Max(0.05f, fx.Dur - EsTail);
        }

        // --- Fire ---

        /// Host, every tick the Embolus Spears are out and you're up: the trigger.
        void TickEmbolus(Player p)
        {
            if (!p.Firing || p.ParryActive || p.FireCd > 0f || p.StunT > 0f || State == MatchState.GameOver)
                return;
            int step = TwinBladesMotion.StepOf(p.Combo);
            step = step >= 1 && step < 3 && p.ComboT > 0f ? step + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            EsBegin(p, (EsMove)step, Math.Max(0.2f, FireRate(p)));
            p.ComboT = p.FireCd + EsChainWindow;
        }

        void EsBegin(Player p, EsMove move, float rate)
        {
            p.FireCd = EmbolusMotion.Len(move) / rate;
            BroadcastFx(FxKind.EmbolusMove, p.Pos, p.Pos + V2.FromAngle(p.Aim), EsBlood, p.Id * 10 + (int)move, p.FireCd + EsTail, move == EsMove.Great ? Sfx.EmbolusFuse : Sfx.None);
            int extra = ExtraShots(p);
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * (1f + EsExtraDmg * extra);
            for (var part = move == EsMove.Cross ? EsPart.CrossL : (EsPart)(move + 1); EmbolusMotion.MoveOf(part) == move; part++)
                esRuns.Add(new EsRun { Owner = p.Id, Part = part, Rate = rate, Dmg = dmg, Size = move == EsMove.Wheel ? 1f : AreaMult(p), Spears = part == EsPart.Rain ? Math.Min(99, EsRainSpears + EsExtraRain * extra) : 0 });
        }

        /// Host, every tick: what's in the air goes on, strikes and comes home.
        void TickEmbolusRuns(float dt)
        {
            foreach (var id in new List<int>(esGreatCd.Keys))
                esGreatCd[id] = Math.Max(0f, esGreatCd[id] - dt);
            for (int i = esRuns.Count - 1; i >= 0; i--)
            {
                var r = esRuns[i];
                Player p;
                if (!Players.TryGetValue(r.Owner, out p))
                {
                    esRuns.RemoveAt(i);
                    continue;
                }
                r.Was = r.T;
                r.T += dt * r.Rate;
                if (!r.Left)
                {
                    if (p.StunT > 0f && r.Part != EsPart.Great)
                    {
                        esRuns.RemoveAt(i);
                        continue;
                    }
                    if (r.T < EmbolusMotion.Leave(r.Part))
                        continue;
                    r.Left = true;
                    EsLeaves(p, r);
                }
                switch (r.Part)
                {
                    case EsPart.Rain: EsRains(p, r); break;
                    case EsPart.Wheel: EsWheels(p, r); break;
                    case EsPart.Great: EsGreats(p, r); break;
                    default: EsCrosses(p, r); break;
                }
                if (r.T >= EmbolusMotion.Done(r.Part))
                    esRuns.RemoveAt(i);
            }
        }

        /// It leaves their hands: it's paid for, and where it's going is settled.
        void EsLeaves(Player p, EsRun r)
        {
            bool cross = r.Part <= EsPart.CrossR;
            r.Paid = PayHealth(p, p.MaxHp * EsCost * (cross ? 0.5f : 1f), p.Weapon.Name);
            if (r.Paid >= 1f)
                BroadcastFx(FxKind.Bleed, p.Pos, new V2(p.Id, 0f), new Rgba(0.85f, 0.12f, 0.2f), r.Paid, 0.55f, Sfx.None);
            p.Run.ShotsFired++;
            V2 to = p.AimAt - p.Pos;
            r.At = p.Pos;
            r.Dir = to.Length > 4f ? to.Normalized() : V2.FromAngle(p.Aim);
            float far = r.Part == EsPart.Rain ? EsRainFar * p.Stats.ShotSpeedMult : r.Part == EsPart.Great ? EsGreatFar * p.Stats.ShotSpeedMult : EsReach(p) - EmbolusMotion.CrossPast, alpha = r.Size / 4f;
            r.D = Math.Max(EsNear, Math.Min(to.Length, far));
            r.End = r.At + r.Dir * r.D;
            var sound = Sfx.EmbolusThrow;
            switch (r.Part)
            {
                case EsPart.Rain:
                    r.End = ClampToArena(r.End, 20f);
                    sound = Sfx.EmbolusSky;
                    break;
                case EsPart.Wheel:
                    sound = Sfx.EmbolusWheel;
                    break;
                case EsPart.Great:
                    for (float d = 0f; d < r.D; d += 6f)
                        if (EsBlocked(r.At + r.Dir * d))
                        {
                            r.D = Math.Max(20f, d - 6f);
                            break;
                        }
                    r.End = r.At + r.Dir * r.D;
                    r.Last = r.At;
                    sound = Sfx.EmbolusHurl;
                    break;
                default:
                    int side = r.Part == EsPart.CrossL ? -1 : 1;
                    for (float u = 0f; u < 1f; u += 0.01f)
                        if (EsBlocked(EmbolusMotion.CrossAt(r.At, r.Dir, r.D, side, u)))
                        {
                            r.Cut = Math.Max(0.02f, u - 0.01f);
                            break;
                        }
                    r.Cut = (float)Math.Round(r.Cut * 255f) / 255f;  // (as the effect carries it)
                    r.Last = EmbolusMotion.CrossAt(r.At, r.Dir, r.D, side, 0f);
                    alpha = r.Cut;
                    break;
            }
            BroadcastFx(FxKind.EmbolusCast, r.At, r.End, EsBlood.WithAlpha(alpha), EsCastCode(p.Id, r.Part, r.Spears), (EmbolusMotion.Len(EmbolusMotion.MoveOf(r.Part)) - EmbolusMotion.Leave(r.Part)) / r.Rate + EsTail, sound);
        }

        /// Does a spear tip at `at` touch a wall, a pillar or the arena's edge?
        bool EsBlocked(V2 at)
        {
            V2 lo = ArenaMin, hi = ArenaMax;
            if (at.X < lo.X || at.Y < lo.Y || at.X > hi.X || at.Y > hi.Y)
                return true;
            var d = ActiveLayout;
            if (d != null)
                foreach (var s in d.Solids)
                    if (Counts(s) && Layouts.Inside(s, at, 0f))
                        return true;
            return false;
        }

        // --- What each does in the air ---

        void EsCrosses(Player p, EsRun r)
        {
            int hand = r.Part == EsPart.CrossL ? 0 : 1, side = hand == 0 ? -1 : 1;
            float leave = EmbolusMotion.CrossLeave[hand], size = p.Stats.ShotSizeMult;
            if (r.Was < leave + EmbolusMotion.CrossFly)
            {
                float from = MathX.Clamp01((r.Was - leave) / EmbolusMotion.CrossFly), to = MathX.Clamp01((r.T - leave) / EmbolusMotion.CrossFly);
                const int N = 4;
                for (int k = 1; k <= N; k++)
                {
                    V2 at = EmbolusMotion.CrossAt(r.At, r.Dir, r.D, side, (from + (to - from) * k / N) * r.Cut);
                    EsPierce(p, r, r.Last, at, EsHalf * size, r.Dmg, r.Dir * EsPush, 5f, 0.16f);
                    r.Last = at;
                }
                return;
            }
            if (r.T < EmbolusMotion.CrossPull)
                return;
            if (!r.Back)
            {
                r.Back = true;
                r.End = r.Last;
                r.Struck = false;
                r.Hits.Clear();  // (everyone again on the way back)
                if (hand == 0)
                    BroadcastSound(Sfx.EmbolusRecall);
            }
            V2 home = EsHand(p.Pos, p.Aim, hand), now = r.Last;
            float w0 = EmbolusMotion.CrossBack(r.Was, hand), w1 = EmbolusMotion.CrossBack(r.T, hand);
            for (int k = 1; k <= 4; k++)
            {
                now = EmbolusMotion.CrossHomeAt(r.At, r.Dir, r.D, side, r.Cut, w0 + (w1 - w0) * k / 4f, home);
                EsPierce(p, r, r.Last, now, EsBackHalf * size, r.Dmg, (home - r.End).Normalized() * EsTear, 9f, 0.2f);
                r.Last = now;
            }
            if (r.T >= EmbolusMotion.CrossHome[hand])
                EsGiveBack(p, r.Paid);
        }

        void EsRains(Player p, EsRun r)
        {
            for (int i = 0; i < r.Spears; i++)
            {
                float at = EmbolusMotion.RainAt(i, r.Spears);
                if (at <= r.Was || at > r.T)
                    continue;
                if (i == 0)
                    BroadcastSound(Sfx.EmbolusRain);
                V2 spot = EmbolusMotion.RainSpot(r.End, i, r.Spears, EsRainR * r.Size);
                EsPierce(p, r, spot, spot, EsRainTouch * p.Stats.ShotSizeMult, r.Dmg * EsRainMult, V2.Zero, 0f, EmbolusMotion.RainBurst - at - 0.1f);
            }
            if (r.T >= EmbolusMotion.RainBurst)
                EsBursts(p, r, r.End, EsRainBurst, EsRainStun, EsRainKnock, EsRainUp);
        }

        void EsWheels(Player p, EsRun r)
        {
            const int N = 5;
            float a0 = r.Dir.Angle, half = EsWheelHalf * p.Stats.ShotSizeMult;
            for (int s = 0; s < 2; s++)
                for (int k = 0; k < N; k++)
                {
                    float t0 = Math.Max(EmbolusMotion.WheelLeave, r.Was + (r.T - r.Was) * k / N), t1 = Math.Max(EmbolusMotion.WheelLeave, r.Was + (r.T - r.Was) * (k + 1) / N);
                    V2 a = p.Pos + V2.FromAngle(a0 + EmbolusMotion.WheelTurn(t0) + s * MathX.Pi) * EmbolusMotion.WheelRad(t0, 1f), b = p.Pos + V2.FromAngle(a0 + EmbolusMotion.WheelTurn(t1) + s * MathX.Pi) * EmbolusMotion.WheelRad(t1, 1f);
                    EsPierce(p, r, a, b, half, r.Dmg * EsWheelMult, (b - a).Normalized() * EsWheelPush, 8f, EsWheelStun, EsWheelAgain);
                }
            if (r.T >= EmbolusMotion.WheelCatch)
                EsGiveBack(p, r.Paid);
        }

        void EsGreats(Player p, EsRun r)
        {
            V2 now = V2.Lerp(r.At, r.End, EmbolusMotion.GreatAt(r.T, r.D));
            if (r.Was < EmbolusMotion.GreatStop)
            {
                foreach (var e in EsStruckBy(p, r, r.Last, now + r.Dir * 20f, EsGreatHalf * p.Stats.ShotSizeMult, 9f))
                {
                    V2 off = e.Pos - r.At;
                    float aside = Dot(off, r.Dir.Orthogonal());
                    bool pin = Math.Abs(aside) < EsGreatPin && !Heavy(e);
                    EsStrike(p, r, e, r.Dmg * EsGreatMult, r.Dir, pin ? V2.Zero : r.Dir * 20f + r.Dir.Orthogonal() * (aside < 0f ? -EsGreatAside : EsGreatAside), pin ? 0f : 24f, EmbolusMotion.GreatBurst - r.T + 0.05f);
                    if (pin && e.Hp > 0f)
                        r.Pinned.Add(e.Id);
                }
                foreach (int id in r.Pinned)  // carried on its point
                {
                    Enemy e;
                    if (!TryFoe(id, out e) || e.Hp <= 0f)
                        continue;
                    float ahead = Dot(now - e.Pos - e.KnockLeft, r.Dir) + 6f;
                    if (ahead > 0f)
                        PushFoe(e, r.Dir * ahead);
                }
            }
            r.Last = now;
            if (r.T >= EmbolusMotion.GreatBurst)
                EsBursts(p, r, r.End, EsGreatBurst, EsGreatStun, EsGreatKnock, EsGreatUp);
        }

        // --- Striking ---

        /// Everyone within `half` px of the way from a to b whom it hasn't struck in the last `again` s of the move, nearest first.
        List<Enemy> EsStruckBy(Player p, EsRun r, V2 a, V2 b, float half, float again)
        {
            var found = new List<Enemy>();
            V2 ab = b - a;
            float len2 = Math.Max(0.01f, ab.LengthSq);
            var snap = SnapFoes(p.Id);
            foreach (var e in snap)
            {
                float was;
                if (!Targetable(e) || r.Hits.TryGetValue(e.Id, out was) && r.T - was < again)
                    continue;
                if (e.Pos.DistanceTo(a + ab * MathX.Clamp01((e.Pos - a).Dot(ab) / len2)) > e.Radius + half)
                    continue;
                r.Hits[e.Id] = r.T;
                found.Add(e);
            }
            Free(snap);
            found.Sort((x, y) => x.Pos.DistanceSq(a).CompareTo(y.Pos.DistanceSq(a)));
            return found;
        }

        void EsPierce(Player p, EsRun r, V2 a, V2 b, float half, float dmg, V2 push, float up, float stun, float again = 99f)
        {
            foreach (var e in EsStruckBy(p, r, a, b, half, again))
                EsStrike(p, r, e, dmg, push.IsZero ? V2.FromAngle(0f) : push.Normalized(), push, up, stun);
        }

        void EsStrike(Player p, EsRun r, Enemy e, float dmg, V2 way, V2 push, float up, float stun, bool burst = false)
        {
            if (!r.Struck)
                p.Run.ShotsHit++;
            BroadcastFx(FxKind.EmbolusHit, e.Pos, new V2(e.Id, p.Id * 100 + (burst ? EsBurstHit : (int)r.Part) + (r.Struck ? EsMore : 0)), EsBlood, way.Angle, 0.55f, burst || r.Struck ? Sfx.None : Sfx.EmbolusPierce);
            r.Struck = true;
            WeaponHurt(e, dmg, p.Id);
            if (e.Hp <= 0f)
                return;
            if (!push.IsZero)
                PushFoe(e, push);
            if (up > 20f)
                Launch(e, HbAir(up), true);
            if (stun > 0f && !e.Def.IsBoss)
                Stun(e, stun);
            Daze(e);
        }

        /// What's left standing in the floor goes off, and gives blood back for everyone in it.
        void EsBursts(Player p, EsRun r, V2 at, float mult, float stun, float knock, float up)
        {
            if (r.Burst)
                return;
            r.Burst = true;
            r.Struck = false;
            float reach = EsBurstRadius(p, r.Part);
            BroadcastFx(FxKind.EmbolusBlast, at, new V2(p.Id, (int)r.Part), EsBlood, reach, 1.6f, r.Part == EsPart.Great ? Sfx.EmbolusBlast : Sfx.EmbolusBurst);
            PropBlast(at, reach, p.Id);
            int n = 0;
            foreach (var e in FoesInCircle(at, reach, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                n++;
                float near = 1f - 0.4f * MathX.Clamp01(e.Pos.DistanceTo(at) / reach);
                V2 way = AwayFrom(e.Pos, at, r.Dir);
                EsStrike(p, r, e, r.Dmg * mult * p.Stats.EsBlastMult, way, way * (knock * near), up * near, stun, true);
            }
            EsGiveBack(p, Math.Min(r.Paid, p.MaxHp * EsBurstHeal * n));
        }

        void EsGiveBack(Player p, float heal)
        {
            if (heal > 0f && !p.Downed)
                Heal(p, heal, p, p.Weapon.Name);
        }

        // --- Dropped ---

        /// Raising the parry takes back what hasn't left the hands, catches the wheel, and starts the chain over. (A Great Embolus on its way is hurled all the same.)
        void ResetEmbolus(Player p)
        {
            EsDrop(p, false);
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            foreach (var r in esRuns)
                if (r.Owner == p.Id && r.Part == EsPart.Great && !r.Left)
                    p.FireCd = EmbolusMotion.Len(EsMove.Great) - r.T;
        }

        /// Off when you go down or put it away: what's in the hands or on a cord crumbles, and its health is lost.
        void ClearEmbolus(Player p)
        {
            if (esRuns.Exists(r => r.Owner == p.Id && !(r.Left && (r.Part == EsPart.Rain || r.Part == EsPart.Great))))
                EsDrop(p, true);
        }

        void EsDrop(Player p, bool all)
        {
            bool any = false;
            for (int i = esRuns.Count - 1; i >= 0; i--)
            {
                var r = esRuns[i];
                bool cord = r.Left && r.Part != EsPart.Rain && r.Part != EsPart.Great;
                if (r.Owner != p.Id || !(all ? !r.Left || cord : !r.Left && r.Part != EsPart.Great || r.Left && r.Part == EsPart.Wheel))
                    continue;
                if (r.Left && !all)
                    EsGiveBack(p, r.Paid);
                esRuns.RemoveAt(i);
                any = true;
            }
            if (any)
                BroadcastFx(FxKind.EmbolusMove, p.Pos, p.Pos + V2.FromAngle(p.Aim), EsBlood, p.Id * 10 + (all ? EsCrumbled : EsDropped), 2f, Sfx.None);
        }

        // --- Alt: Great Embolus ---

        /// Host: the key was pressed with the Embolus Spears.
        void HostGreatEmbolus(Player p)
        {
            float cd;
            if (p.Weapon.Id != WeaponId.EmbolusSpears || p.Downed || p.StunT > 0f || p.SwallowT > 0f || State == MatchState.GameOver || esGreatCd.TryGetValue(p.Id, out cd) && cd > 0f)
                return;
            esGreatCd[p.Id] = EsGreatCd - 0.05f;  // (slack for a guest's trip, which keeps the real cooldown)
            ResetEmbolus(p);
            EsBegin(p, EsMove.Great, 1f);
        }

        /// Your own game: the cooldown, the step in of a Pinwheel, and the key. True while the Embolus Spears are out (nothing else uses the key then).
        bool LocalEmbolus(Player me, V2 move, V2 aimAt, bool pressed, float dt)
        {
            esGreatLocalCd = Math.Max(0f, esGreatLocalCd - dt);
            if (me.Weapon.Id != WeaponId.EmbolusSpears)
            {
                esCountSeen = -1;
                esStepWait = -1f;
                return false;
            }
            float rate = Math.Max(0.2f, FireRate(me));
            if (esStepWait >= 0f && (esStepWait -= dt) < 0f && Dot(move, V2.FromAngle(me.Aim)) > -0.1f)
                StepAhead(me, EmbolusMotion.WheelStep, EmbolusMotion.WheelStepTime / rate);  // Halberd.cs (not while you're walking back)
            int count = me.Combo >> 3;
            if (esCountSeen >= 0 && count != esCountSeen && TwinBladesMotion.StepOf(me.Combo) == (int)EsMove.Wheel)
                esStepWait = EmbolusMotion.WheelStepAt / rate;
            esCountSeen = count;
            if (!pressed || esGreatLocalCd > 0f || me.Downed || me.StunT > 0f || me.ParryActive)
                return true;
            esGreatLocalCd = EsGreatCd;
            esStepWait = -1f;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Embolus, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Embolus);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        int esCountSeen = -1;
        float esStepWait = -1f;

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): on a pack, or a boss.
        static bool EmbolusSpearsBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || g.esGreatLocalCd > 0f || e == null || v.ShootD > EsGreatFar)
                return false;
            return g.Tap(e.Def.IsBoss || g.EnemiesNear(e.Pos, EsGreatR * 0.8f) >= 3, 1.5f);
        }
    }
}
