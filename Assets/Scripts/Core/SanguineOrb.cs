using System;
using System.Collections.Generic;

namespace Arena
{
    /// Sanguine Orb (Hemomancer Healer): Blood Volley (picked from Docs/SanguineOrbRework.md). A ball of blood played in three presses, or Fire held:
    ///   - Serve: it goes off the enemy nearest your cursor (or on the way to it) and up to two more (BvBounce apart), then comes back to your hand;
    ///   - Return: you smack it back through up to three, first those the Serve missed, harder (BvMult); it comes home high over your head;
    ///   - Spike: you jump and smack it down at your cursor. It bursts (BvBurstR), throws them out and up, and its blood coats hurt allies, then you.
    /// It grows at every touch (BvHop says how far along it is). Every enemy hit bleeds (BvBleed) and fills the heal reserve (Player.BloodReserve); a coat costs
    /// AllyCoatCost of it and heals AllyCoatHeal over AllyCoatTime s. With nothing hurt the reserve is kept, for the next Spike or the Alt (CrimsonMaw.cs).
    /// A press while the ball is out counts for when it's back; left alone for BvReset s, the chain starts over at the Serve.
    /// The host plays it (Player.Volley): VolleyTrigger starts a swing, TickBloodVolley flies the ball. Every screen gets one FxKind.VolleySwing a swing, one
    /// FxKind.VolleyHop for each leg of its way, FxKind.VolleyBurst where it lands and FxKind.VolleyGift for blood on its way to someone
    /// (Game/Views/Models/SanguineMoves.cs).
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef SanguineOrbDef() => new WeaponDef
        {
            Damage = 14f, FireInterval = 0.5f, Reach = 360f, BotRange = 260f,
            Id = WeaponId.SanguineOrb, Kit = Kit.Hemomancer, Role = Role.Healer, Choice = 1, Sound = Sfx.VolleyServe,
            Range = (g, p, w, x) => g.VolleyReach(p),
            BotAlt = SanguineOrbBotAlt,
            Name = "Sanguine Orb",
            Desc = "Primary Fire: Blood Volley, a growing orb that bounces through 3 enemies, is smacked back through 3 more, then spiked at your cursor in a blast that throws them. Its blood heals hurt allies.\n\nAlternative Fire: Crimson Maw, jaws rise at your cursor, drag enemies in and bite three times, then spit your heal reserve at hurt allies (8 s cooldown).",
            ExtraDesc = "+15% damage and healing",
            AreaDesc = "the Spike's burst and the Crimson Maw 25% wider",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef SanguineOrbCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.SanguineOrb }, MaxStacks = 2, Name = "Rich Blood", Desc = "The Sanguine Orb's heal reserve fills 30% faster, and its coats of healing blood heal 30% more",
            Apply = s => { s.ReserveGainMult += 0.3f; s.CoatHealMult += 0.3f; } };

        public const int BvServe = 0, BvReturn = 1, BvSpike = 2, BvSteps = 3, BvBroken = 3;  // the chain; a VolleySwing's step: BvBroken takes the last one back (a parry)
        public const int BvToFoe = 0, BvToSpot = 1, BvToHand = 2, BvDown = 3, BvFromHand = 4;  // where a leg goes (and came from)
        public const int BvHops = 3, BvLastHop = 2 * (BvHops + 1);  // enemies a swing; the hop of the Spike (0-3 the Serve's three and the way home, 4-7 the Return's)
        public static readonly float[] BvWind = { 0.16f, 0.2f, 0.45f };  // s from a swing starting to the palm meeting the ball
        public const float BvBaseInterval = 0.5f;    // the weapon's FireInterval these times are for
        public const float BvSmash = 0.12f, BvReset = 1f;  // the Spike from palm to floor; until the chain starts over
        public const float BvTail = 0.8f, BvSwingTail = 0.5f, BvBurstTime = 1.2f, BvGiftTime = 0.34f;  // how long the effects outlast what they show
        public const float ReserveMax = 100f, AllyCoatCost = 25f, AllyCoatTime = 4f, AllyCoatHeal = 30f;  // the heal reserve, and a coat of healing blood from it
        public const float BvBleed = 0.15f;          // each hit bleeds this share of the weapon's damage a second (a stack)
        static readonly float[] BvGain = { 6f, 6f, 10f };  // reserve an enemy hit; the Spike's: once however many it catches
        static readonly float[] BvMult = { 1f, 20f / 14f, 54f / 14f };
        static readonly float[] BvSpeed = { 760f, 1150f };  // px a second between enemies
        static readonly float[] BvHome = { 0.25f, 0.45f };  // s home after three enemies...
        const float BvHomeMore = 0.1f;  // ...and a higher lob for each one fewer, so a lone enemy isn't hit faster
        const float BvLegMin = 0.1f, BvLegMax = 0.3f, BvBounce = 200f, BvRest = 0.4f, BvKept = 0.9f;  // ...the rest after a Spike; with longer than that to wait (the Crimson Maw) a press isn't kept
        const float BvBurst = 112f, BvShove = 52f, BvAir = 0.55f, BvNudge = 8f, BvGiftReach = 300f, BvCoatLeft = 1f;
        const float BvMore = 0.15f;  // an extra projectile, or a Barrage: this much harder, and that much more healed
        static Rgba BvRed => Defs.BulletColor(Defs.SanguineShot);

        /// How far from you the orb can go (Velocity and Piercing Rounds stretch it).
        public float VolleyReach(Player p) => p.Weapon.Reach * p.Stats.ShotSpeedMult * PierceReach(p);

        /// How wide the Spike bursts (Homing Rounds).
        public static float VolleyBurstRadius(Player p) => BvBurst * AreaMult(p);

        /// Your cursor, held within the orb's reach of you: where the Spike lands.
        public V2 VolleyGoal(Player p, V2 aimAt) => p.Pos + (aimAt - p.Pos).LimitLength(VolleyReach(p));

        /// How much harder it all hits and heals with extra projectiles and Barrage.
        float VolleyPower(Player p) => 1f + BvMore * (ExtraShots(p) + p.Stats.Fan);

        float VolleyPace(Player p) => FireRate(p) * BvBaseInterval / p.Weapon.FireInterval;

        /// FxKind.VolleyHop's Radius: whose ball, which hop of the chain it is, what it came off and where it's going.
        static float BvPack(int owner, int hop, int from, int kind) => owner * 1000 + hop * 100 + from * 10 + kind;
        public static void BvUnpack(float packed, out int owner, out int hop, out int from, out int kind)
        {
            int n = (int)packed;
            owner = n / 1000; hop = n / 100 % 10; from = n / 10 % 10; kind = n % 10;
        }

        /// Host, from TickPlayers with the weapon in hand and nothing in its way: the next swing of the chain.
        void VolleyTrigger(Player p)
        {
            var o = p.Volley;
            if (p.Firing && !o.Held)
                o.Want = true;
            o.Held = p.Firing;
            if (p.ParryActive || p.FireCd > BvKept || State == MatchState.GameOver)
            {
                o.Want = false;
                return;
            }
            if (!p.Firing && !o.Want || o.Swing >= 0 || p.FireCd > 0f)
                return;
            float wind = BvWind[o.Step] / VolleyPace(p);
            if (BvHomeIn(o) > wind)
                return;  // (still too far out to meet)
            o.Want = false;
            o.Swing = o.Step;
            o.Wind = wind;
            BroadcastFx(FxKind.VolleySwing, p.Pos, new V2(p.Id, o.Swing), BvRed, wind, wind + BvSwingTail, Sfx.None);
        }

        /// How long until the ball is back in your hand.
        static float BvHomeIn(VolleyPlay o)
        {
            float t = 0f;
            for (int i = 0; i < o.Way.Count; i++)
                t += i == 0 ? o.Way[i].Dur - o.T : o.Way[i].Dur;
            return t;
        }

        /// Host, every tick the weapon is out: the ball along its way, and the palm meeting it.
        void TickBloodVolley(Player p, float dt)
        {
            var o = p.Volley;
            if (p.Downed || State == MatchState.GameOver)
            {
                ClearBloodVolley(p);
                return;
            }
            o.T += dt;
            while (o.Way.Count > 0 && o.T >= o.Way[0].Dur - 0.0001f)
                BvArrives(p);
            if (o.Way.Count == 0)
                o.T = 0f;
            else
                BvFollow(p, o.Way[0]);
            if (o.Swing >= 0 && (o.Wind -= dt) <= 0.0001f)
            {
                while (o.Way.Count > 0)
                    BvArrives(p);  // (a tick's rounding: it's home)
                BvContact(p);
            }
            o.Idle = o.Swing >= 0 || o.Way.Count > 0 ? 0f : o.Idle + dt;
            if (o.Idle > BvReset)
                o.Step = BvServe;
        }

        /// What it's flying at moves: the ball goes with it.
        void BvFollow(Player p, OrbLeg leg)
        {
            Enemy e;
            if (leg.Kind == BvToHand)
                leg.To = p.Pos;
            else if (leg.Kind == BvToFoe && TryFoe(leg.Target, out e) && Targetable(e))
                leg.To = e.Pos;
        }

        /// The palm meets the ball: off it goes.
        void BvContact(Player p)
        {
            var o = p.Volley;
            int step = o.Swing;
            o.Swing = -1;
            o.Step = (step + 1) % BvSteps;
            o.At = step;
            o.Hit = false;
            o.T = 0f;
            o.Hop = step * (BvHops + 1);
            float pace = VolleyPace(p);
            if (step == BvSpike)
            {
                o.Way.Add(new OrbLeg { Kind = BvDown, To = ClampToArena(VolleyGoal(p, p.AimAt), 4f), Dur = BvSmash });
                p.FireCd = BvSmash + BvRest / pace;
            }
            else
            {
                if (step == BvServe)
                    o.Served.Clear();
                o.Struck.Clear();
                V2 goal = VolleyGoal(p, p.AimAt);
                var e = OrbFirst(p, goal);  // (RadiantOrb.cs)
                if (e == null)
                    o.Way.Add(new OrbLeg { Kind = BvToSpot, To = ClampToArena(goal, 8f) });
                for (int i = 0; i < BvHops && e != null; i++)
                {
                    o.Way.Add(new OrbLeg { Kind = BvToFoe, Target = e.Id, To = e.Pos });
                    o.Struck.Add(e.Id);
                    e = BvNext(p, e.Pos);
                }
                V2 at = p.Pos;
                foreach (var leg in o.Way)
                {
                    leg.Dur = Math.Max(BvLegMin, Math.Min(BvLegMax, leg.To.DistanceTo(at) / (BvSpeed[step] * p.Stats.ShotSpeedMult))) / pace;
                    at = leg.To;
                }
                if (step == BvServe)
                    o.Served.AddRange(o.Struck);
                o.Way.Add(new OrbLeg { Kind = BvToHand, To = p.Pos, Dur = (BvHome[step] + BvHomeMore * (BvHops - o.Way.Count)) / pace });
            }
            p.Run.ShotsFired++;
            BvLeaves(p, p.Pos, BvFromHand, step == BvServe ? Sfx.VolleyServe : step == BvReturn ? Sfx.VolleyReturn : Sfx.VolleySmack);
        }

        /// The next leg of its way starts at `from`, off what it has just touched.
        void BvLeaves(Player p, V2 from, int off, Sfx sound)
        {
            var o = p.Volley;
            var leg = o.Way[0];
            Enemy e;
            if (leg.Kind == BvToFoe && !(TryFoe(leg.Target, out e) && Targetable(e)))  // (it died on the way: another, if there is one)
            {
                var other = BvNext(p, from);
                leg.Target = other == null ? 0 : other.Id;
                if (other != null)
                {
                    leg.To = other.Pos;
                    o.Struck.Add(other.Id);
                }
                else
                    leg.Kind = BvToSpot;
            }
            BvFollow(p, leg);
            leg.From = from;
            BroadcastFx(FxKind.VolleyHop, from, leg.To, BvRed, BvPack(p.Id, leg.Kind == BvToHand ? (o.At + 1) * (BvHops + 1) - 1 : o.Hop++, off, leg.Kind), leg.Dur + BvTail, sound);
        }

        /// The end of a leg: what it does there, and on to the next.
        void BvArrives(Player p)
        {
            var o = p.Volley;
            var leg = o.Way[0];
            BvFollow(p, leg);
            o.T = Math.Max(0f, o.T - leg.Dur);
            o.Way.RemoveAt(0);
            var next = Sfx.None;
            Enemy e;
            if (leg.Kind == BvToFoe && TryFoe(leg.Target, out e) && Targetable(e))
            {
                if (BvHits(p, e, o.At, AwayFrom(e.Pos, leg.From, V2.FromAngle(p.Aim)), leg.From) && e.Hp > 0f)
                    PushFoe(e, AwayFrom(e.Pos, leg.From, V2.FromAngle(p.Aim)) * BvNudge);
                next = Sfx.VolleyBounce;
            }
            else if (leg.Kind == BvDown)
                BvLands(p, leg.To);
            if (o.Way.Count > 0)
                BvLeaves(p, leg.To, leg.Kind, next);
        }

        /// One enemy hit by a step: damage, a bleed stack, reserve. False: its shield took it.
        bool BvHits(Player p, Enemy e, int step, V2 dir, V2 from)
        {
            float power = p.Stats.DmgMult * VolleyPower(p), dmg = p.Weapon.Damage * BvMult[step] * power;
            if (step != BvSpike && BlocksShot(e, from))
            {
                WearShield(e, dmg);
                return false;
            }
            if (!p.Volley.Hit)
                p.Run.ShotsHit++;  // (one hit a swing, however many it touches)
            if (step != BvSpike || !p.Volley.Hit)
                FillReserve(p, BvGain[step]);
            p.Volley.Hit = true;
            WeaponHurt(e, dmg, p.Id);
            ApplyBleed(e, p.Weapon.Damage * BvBleed * power, p.Id);  // KitWeapons.cs
            ModHit(e, p.Id, dmg, Defs.SanguineShot, dir);  // weapon mods ride it
            return true;
        }

        void FillReserve(Player p, float by) => p.BloodReserve = Math.Min(ReserveMax, p.BloodReserve + by * p.Stats.ReserveGainMult);  // (Rich Blood: faster)

        /// The Spike hits the floor.
        void BvLands(Player p, V2 at)
        {
            float r = VolleyBurstRadius(p);
            V2 ahead = V2.FromAngle(p.Aim);
            BroadcastFx(FxKind.VolleyBurst, at, new V2(p.Id, 0f), BvRed, r, BvBurstTime, Sfx.VolleyBurst);
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                BvHits(p, e, BvSpike, AwayFrom(e.Pos, at, ahead), at);
                if (e.Hp <= 0f)
                    continue;
                PushFoeFrom(e, at, BvShove, ahead);
                Launch(e, BvAir, true);
            }
            PropBlast(at, r, p.Id);
            BvCoats(p, at);
        }

        /// The Spike's blood coats the hurt ones by it or by you, the most hurt first and you last, as far as the reserve goes.
        void BvCoats(Player p, V2 at)
        {
            while (p.BloodReserve >= AllyCoatCost)
            {
                Player best = null;
                foreach (var q in Players.Values)
                    if (q != p && BvCanCoat(q) && (q.Pos.CloserThan(at, BvGiftReach) || q.Pos.CloserThan(p.Pos, BvGiftReach)) && MoreHurt(q, best))
                        best = q;
                if (best == null && BvCanCoat(p))
                    best = p;
                if (best == null)
                    return;
                p.BloodReserve -= AllyCoatCost;
                best.CoatT = AllyCoatTime;
                best.CoatBy = p.Id;
                best.CoatPower = VolleyPower(p);
                GiveBlood(at, best, 0);
            }
        }

        static bool BvCanCoat(Player q) => !q.Downed && q.Hp < q.MaxHp - 0.5f && q.CoatT <= BvCoatLeft;

        /// Every screen sees blood go from `from` to `q` and heal them (0 the Spike's, 1 the clot the Crimson Maw spits, 2 its strand back to you).
        void GiveBlood(V2 from, Player q, int kind) => BroadcastFx(FxKind.VolleyGift, from, new V2(q.Id, kind), BvRed, q.Def.BodyR, BvGiftTime + OrbHealTime, Sfx.None);

        /// Host, every tick: coats of healing blood heal.
        void TickCoats(float dt)
        {
            foreach (var q in Players.Values)
            {
                if (q.CoatT <= 0f)
                    continue;
                q.CoatT = q.Downed ? 0f : Math.Max(0f, q.CoatT - dt);
                if (q.CoatT > 0f)
                {
                    var coater = PlayerOrNull(q.CoatBy);
                    Heal(q, AllyCoatHeal / AllyCoatTime * dt * q.CoatPower * (coater != null ? coater.Stats.CoatHealMult : 1f), coater);  // (Rich Blood: more)
                }
            }
        }

        // --- Who it goes for -----------------------------------------------------------------------------------------------------

        /// The nearest enemy this swing hasn't hit; on the Return, those the Serve missed first.
        Enemy BvNext(Player p, V2 from)
        {
            var o = p.Volley;
            Enemy best = null;
            float near = float.MaxValue;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e) || o.Struck.Contains(e.Id) || !e.Pos.CloserThan(from, BvBounce + e.Radius) || !e.Pos.CloserThan(p.Pos, VolleyReach(p) + BvBounce))
                    continue;
                float d = e.Pos.DistanceTo(from) + (o.At == BvReturn && o.Served.Contains(e.Id) ? BvBounce * 2f : 0f);
                if (d < near)
                {
                    near = d;
                    best = e;
                }
            }
            return best;
        }

        // --- Taken out of the hand -----------------------------------------------------------------------------------------------

        /// Parry: a swing that hasn't met the ball yet is dropped; the ball flies on, and the chain keeps its place.
        void ResetVolleySwing(Player p)
        {
            var o = p.Volley;
            o.Want = false;
            if (o.Swing < 0)
                return;
            o.Swing = -1;
            BroadcastFx(FxKind.VolleySwing, p.Pos, new V2(p.Id, BvBroken), BvRed, 0f, 0.1f, Sfx.None);
        }

        /// Down, put away, or slammed into a Crimson Maw: no ball, and the chain at its start.
        void ClearBloodVolley(Player p)
        {
            var o = p.Volley;
            o.Way.Clear();
            o.Swing = -1;
            o.Step = BvServe;
            o.Want = false;
            o.T = o.Idle = 0f;
        }
    }

    public partial class Player
    {
        public readonly VolleyPlay Volley = new VolleyPlay();  // host: the Sanguine Orb's ball (SanguineOrb.cs)
    }

    /// Host: one player's ball of blood (SanguineOrb.cs).
    public class VolleyPlay
    {
        public int Step, Swing = -1, At, Hop;  // the chain's next step; the one being swung (-1: none); the one the ball was sent off with; how many hops it has made
        public float Wind, T, Idle;            // until the palm meets it; how far into its leg; how long it has lain in the hand
        public bool Want, Held, Hit;
        internal readonly List<OrbLeg> Way = new List<OrbLeg>();  // what's left of its way: the first is the one it's on
        internal readonly List<int> Struck = new List<int>(), Served = new List<int>();  // whom this swing goes for; whom the Serve did
        public bool Out => Way.Count > 0;
        public bool Busy => Out || Swing >= 0 || Step != 0;
    }
}
