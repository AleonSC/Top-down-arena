using System;
using System.Collections.Generic;

namespace Arena
{
    /// Radiant Orb (Elementalist Healer): Keep It Up (picked from Docs/RadiantOrbRework.md). A ball of light played in three presses, or Fire held:
    ///   - Serve: off the enemy nearest your cursor (or on the way to it), a second one near that, back through an ally who is hurt, and home to your hand;
    ///   - Backhand: met as it comes home and sent off two more, harder (OrbMult);
    ///   - Spike: it comes home high, you leap and smash it down at your cursor: a blast of light (OrbSpikeRadius) that heals allies in it too.
    /// A press while the ball is out counts for when it's back; left alone for OrbReset s, the chain starts over at the Serve.
    /// The host plays it (Player.Orb): OrbTrigger starts a swing, TickRadiantOrb flies the ball. Every screen gets one FxKind.OrbSwing a swing, one
    /// FxKind.OrbFlight for each leg of its way, FxKind.OrbSpike where it lands and FxKind.OrbHeal on whoever it heals
    /// (Game/Views/Models/OrbMoves.cs). The Alt, Supernova: Supernova.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef RadiantOrbDef() => new WeaponDef
        {
            Damage = 14f, FireInterval = 0.55f, Reach = 520f, BotRange = 300f,
            Id = WeaponId.RadiantOrb, Kit = Kit.Elementalist, Role = Role.Healer, Choice = 0, Sound = Sfx.SpellHoly,
            Range = (g, p, w, x) => g.RadiantReach(p),
            BotAlt = RadiantOrbBotAlt,
            Name = "Radiant Orb",
            Desc = "Primary Fire: A ball of light played in three hits: a serve and a backhand, each off two enemies and back through a hurt ally, then a leaping spike that bursts at your cursor and heals allies there.\n\nAlternative Fire: Supernova: the ball hangs at your cursor, drags enemies within 130 px in and goes off for 70 damage, healing allies there for 25 (8 s cooldown).",
            ExtraDesc = "+1 light orb that circles your Radiant Orb (you, when it's in your hand), hurting enemies and healing allies it touches",
            AreaDesc = "the spike and Supernova 25% bigger",
            BarrageDesc = "+1 light orb per stack that circles your orb, hurting enemies and healing allies it touches",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef RadiantOrbCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.RadiantOrb }, MaxStacks = 2, Name = "Sunstone", Desc = "The Radiant Orb, its spike and Supernova are 30% bigger, and it heals 30% more",
            Apply = s => { s.OrbSizeMult += 0.3f; s.OrbHealMult2 += 0.3f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef LightOrbMinion() => new MinionDef { Name = "Light Orb", Radius = 8f, Sides = 6, Color = new Rgba(1f, 0.95f, 0.6f), Move = MinionMove.Orbit, Speed = 2.2f, OrbitRadius = 85f,
            Attack = MinionAttack.Bite, Interval = 0.35f, Damage = 12f, HealRate = 6f, Range = 22f };

        /// Companions a player's weapon keeps around: the weapon's own, plus one per extra projectile
        /// (Golems top out at 3). The Radiant Orb gets Light Orbs; the Treant grows instead of multiplying.
        public const float LightOrbRing = 45f, LightOrbSpeed = 900f;  // Radiant Orb's light orbs: their ring round the orb; how fast they follow it

        public const float RadiantRadius = 20f;
        public const int OrbServe = 0, OrbBackhand = 1, OrbSpike = 2, OrbSteps = 3, OrbBroken = 3;  // the chain; an OrbSwing's step: OrbBroken takes the last one back (a parry)
        public const int OrbToFoe = 0, OrbToAlly = 1, OrbToHand = 2, OrbToSpot = 3, OrbDown = 4, OrbFromHand = 5;  // where a leg goes (and came from)
        public static readonly float[] OrbWind = { 0.16f, 0.2f, 0.3f };  // s from a swing starting to the hand meeting the ball
        public const float OrbBaseInterval = 0.55f;   // the weapon's FireInterval these times are for
        public const float OrbSmash = 0.08f, OrbRest = 0.26f, OrbReset = 1f;  // the spike from hand to floor; until the next Serve after it; until the chain starts over
        public const float OrbTail = 0.2f, OrbSwingTail = 0.4f, OrbSpikeTime = 0.95f, OrbHealTime = 0.9f;  // how long the effects outlast what they show
        const float OrbPass = 0.56f, OrbPassFor = 450f;  // a pass takes this long over this many px
        const float OrbSeek = 80f, OrbLane = 40f, OrbBounce = 220f, OrbAllyReach = 260f;  // from your cursor; either side of the line to it; to the second enemy; to an ally
        const float OrbHealPass = 12f, OrbHealSpike = 20f, OrbNudge = 11f, OrbShove = 50f;
        const float OrbSpikeR = 110f;
        static readonly float[] OrbMult = { 1f, 20f / 14f, 40f / 14f };
        static Rgba OrbLight => Defs.BulletColor(Defs.HolyShot);

        /// How far from you the orb can go: the weapon's Reach (Velocity Rounds stretch it).
        public float RadiantReach(Player p) => p.Weapon.Reach * p.Stats.ShotSpeedMult * PierceReach(p);  // Velocity and Piercing Rounds

        /// How big the orb is: Homing Rounds grow it (area).
        public static float RadiantSize(Player p) => RadiantRadius * AreaMult(p) * p.Stats.OrbSizeMult;  // (Sunstone: bigger)

        /// The Spike's blast grows with the orb.
        public static float OrbSpikeRadius(Player p) => OrbSpikeR * RadiantSize(p) / RadiantRadius;

        /// Your cursor, held within the orb's reach of you: where the Spike lands.
        public V2 RadiantGoal(Player p, V2 aimAt) => p.Pos + (aimAt - p.Pos).LimitLength(RadiantReach(p));

        float OrbPace(Player p) => FireRate(p) * OrbBaseInterval / p.Weapon.FireInterval;

        /// FxKind.OrbFlight's Radius: whose ball, in which step of the chain, what it came off and where it's going.
        static float OrbPack(int owner, int step, int from, int kind) => owner * 1000 + step * 100 + from * 10 + kind;
        public static void OrbUnpack(float packed, out int owner, out int step, out int from, out int kind)
        {
            int n = (int)packed;
            owner = n / 1000; step = n / 100 % 10; from = n / 10 % 10; kind = n % 10;
        }

        /// Host, from TickPlayers with the weapon in hand and nothing in its way: the next swing of the chain.
        void OrbTrigger(Player p)
        {
            var o = p.Orb;
            if (p.Firing && !o.Held)
                o.Want = true;
            o.Held = p.Firing;
            if (p.ParryActive || State == MatchState.GameOver)
            {
                o.Want = false;
                return;
            }
            if (!p.Firing && !o.Want || o.Swing >= 0 || p.FireCd > 0f || o.GoneT > 0f)
                return;
            float wind = OrbWind[o.Step] / OrbPace(p);
            if (OrbHomeIn(o) > wind)
                return;  // (still too far out to meet)
            o.Want = false;
            o.Swing = o.Step;
            o.Wind = wind;
            BroadcastFx(FxKind.OrbSwing, p.Pos, new V2(p.Id, o.Swing), OrbLight, wind, wind + OrbSwingTail, Sfx.None);
        }

        /// How long until the ball is back in your hand.
        static float OrbHomeIn(OrbPlay o)
        {
            float t = 0f;
            for (int i = 0; i < o.Way.Count; i++)
                t += i == 0 ? o.Way[i].Dur - o.T : o.Way[i].Dur;
            return t;
        }

        /// Host, every tick the weapon is out: the ball along its way, and the hand meeting it.
        void TickRadiantOrb(Player p, float dt)
        {
            var o = p.Orb;
            o.GoneT = Math.Max(0f, o.GoneT - dt);
            if (p.Downed || State == MatchState.GameOver)
            {
                ClearRadiantOrb(p);
                return;
            }
            o.T += dt;
            while (o.Way.Count > 0 && o.T >= o.Way[0].Dur - 0.0001f)
                OrbArrives(p);
            if (o.Way.Count == 0)
                o.T = 0f;
            else
            {
                var leg = o.Way[0];
                OrbFollow(p, leg);
                p.RadiantPos = V2.Lerp(leg.From, leg.To, o.T / leg.Dur);
            }
            if (o.Swing >= 0 && (o.Wind -= dt) <= 0.0001f)
            {
                while (o.Way.Count > 0)
                    OrbArrives(p);  // (a tick's rounding: it's home)
                OrbContact(p);
            }
            p.RadiantOn = o.Way.Count > 0;
            o.Idle = o.Swing >= 0 || p.RadiantOn ? 0f : o.Idle + dt;
            if (o.Idle > OrbReset)
                o.Step = OrbServe;
        }

        /// What it's flying at moves: the ball goes with it.
        void OrbFollow(Player p, OrbLeg leg)
        {
            Enemy e;
            Player q;
            if (leg.Kind == OrbToHand)
                leg.To = p.Pos;
            else if (leg.Kind == OrbToAlly && Players.TryGetValue(leg.Target, out q) && !q.Downed)
                leg.To = q.Pos;
            else if (leg.Kind == OrbToFoe && TryFoe(leg.Target, out e) && Targetable(e))
                leg.To = e.Pos;
        }

        /// The hand meets the ball: off it goes.
        void OrbContact(Player p)
        {
            var o = p.Orb;
            int step = o.Swing;
            o.Swing = -1;
            o.Step = (step + 1) % OrbSteps;
            o.At = step;
            o.Hit = false;
            o.T = 0f;
            float pace = OrbPace(p) * p.Stats.ShotSpeedMult;
            if (step == OrbSpike)
            {
                o.Way.Add(new OrbLeg { Kind = OrbDown, To = ClampToArena(RadiantGoal(p, p.AimAt), 4f), Dur = OrbSmash });
                p.FireCd = OrbSmash + OrbRest / OrbPace(p);
            }
            else
            {
                V2 at = p.Pos, goal = RadiantGoal(p, p.AimAt);
                float far = 0f;
                Action<OrbLeg> go = leg => { far += Math.Max(60f, leg.To.DistanceTo(at)); at = leg.To; o.Way.Add(leg); };
                var first = OrbFirst(p, goal);
                if (first == null)
                    go(new OrbLeg { Kind = OrbToSpot, To = ClampToArena(goal, 8f) });
                else
                {
                    go(new OrbLeg { Kind = OrbToFoe, Target = first.Id, To = first.Pos });
                    var second = OrbNext(p, first.Pos, first.Id);
                    if (second != null)
                        go(new OrbLeg { Kind = OrbToFoe, Target = second.Id, To = second.Pos });
                }
                var ally = OrbAlly(p, at);
                if (ally != null)
                    go(new OrbLeg { Kind = OrbToAlly, Target = ally.Id, To = ally.Pos });
                go(new OrbLeg { Kind = OrbToHand, To = p.Pos });
                float time = OrbPass * Math.Max(0.9f, Math.Min(1.4f, far / OrbPassFor)) / pace;
                at = p.Pos;
                foreach (var leg in o.Way)
                {
                    leg.Dur = time * Math.Max(60f, leg.To.DistanceTo(at)) / far;
                    at = leg.To;
                }
            }
            p.Run.ShotsFired++;
            OrbLeaves(p, p.Pos, OrbFromHand, step == OrbServe ? Sfx.OrbServe : step == OrbBackhand ? Sfx.OrbBackhand : Sfx.OrbSmash);
        }

        /// The next leg of its way starts at `from`, off what it has just touched.
        void OrbLeaves(Player p, V2 from, int off, Sfx sound)
        {
            var o = p.Orb;
            var leg = o.Way[0];
            Enemy e;
            if (leg.Kind == OrbToFoe && !(TryFoe(leg.Target, out e) && Targetable(e)))  // (it died on the way: another, if there is one)
            {
                var other = OrbNext(p, from, leg.Target);
                leg.Target = other == null ? 0 : other.Id;
                if (other != null)
                    leg.To = other.Pos;
                else
                    leg.Kind = OrbToSpot;
            }
            OrbFollow(p, leg);
            leg.From = p.RadiantPos = from;
            BroadcastFx(FxKind.OrbFlight, from, leg.To, OrbLight, OrbPack(p.Id, o.At, off, leg.Kind), leg.Dur + OrbTail, sound);
        }

        /// The end of a leg: what it does there, and on to the next.
        void OrbArrives(Player p)
        {
            var o = p.Orb;
            var leg = o.Way[0];
            OrbFollow(p, leg);
            o.T = Math.Max(0f, o.T - leg.Dur);
            o.Way.RemoveAt(0);
            p.RadiantPos = leg.To;
            var next = Sfx.None;
            Enemy e;
            Player q;
            if (leg.Kind == OrbToFoe && TryFoe(leg.Target, out e) && Targetable(e))
            {
                OrbHits(p, e, p.Weapon.Damage * OrbMult[o.At] * p.Stats.DmgMult, leg.From);
                next = Sfx.OrbBounce;
            }
            else if (leg.Kind == OrbToAlly && Players.TryGetValue(leg.Target, out q) && !q.Downed)
            {
                OrbHeals(p, q, OrbHealPass);
                next = Sfx.OrbHeal;
            }
            else if (leg.Kind == OrbDown)
                OrbLands(p, leg.To);
            if (o.Way.Count > 0)
                OrbLeaves(p, leg.To, leg.Kind, next);
        }

        void OrbHits(Player p, Enemy e, float dmg, V2 from)
        {
            if (BlocksShot(e, from))
            {
                WearShield(e, dmg);
                return;
            }
            OrbCounts(p);
            V2 dir = AwayFrom(e.Pos, from, V2.FromAngle(p.Aim));
            Dazzle(e);  // light (Dazzled.cs)
            HurtEnemy(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.HolyShot, dir);  // weapon mods ride it
            if (e.Hp > 0f)
                PushFoe(e, dir * OrbNudge);
        }

        /// One hit a swing, however many it touches (the run's accuracy).
        static void OrbCounts(Player p)
        {
            if (!p.Orb.Hit)
                p.Run.ShotsHit++;
            p.Orb.Hit = true;
        }

        void OrbHeals(Player p, Player q, float amount)
        {
            Heal(q, amount * p.Stats.DmgMult * p.Stats.OrbHealMult2, p);  // (Sunstone: more)
            BroadcastFx(FxKind.OrbHeal, q.Pos, new V2(q.Id, 0f), OrbLight, q.Def.BodyR, OrbHealTime, Sfx.None);
        }

        /// The Spike hits the floor.
        void OrbLands(Player p, V2 at)
        {
            float r = OrbSpikeRadius(p), dmg = p.Weapon.Damage * OrbMult[OrbSpike] * p.Stats.DmgMult;
            BroadcastFx(FxKind.OrbSpike, at, new V2(p.Id, 0f), OrbLight, r, OrbSpikeTime, Sfx.OrbSpike);
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                OrbCounts(p);
                Dazzle(e);
                HurtEnemy(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.HolyShot, AwayFrom(e.Pos, at, V2.FromAngle(p.Aim)));
                if (e.Hp > 0f)
                    PushFoeFrom(e, at, OrbShove, V2.FromAngle(p.Aim));
            }
            PropBlast(at, r, p.Id);
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Pos.WithinReach(at, r + q.Def.BodyR))
                    OrbHeals(p, q, OrbHealSpike);
        }

        // --- Who it goes for -----------------------------------------------------------------------------------------------------

        /// The enemy nearest your cursor; none by it: the nearest one on the line to it.
        Enemy OrbFirst(Player p, V2 goal)
        {
            Enemy best = null;
            float bestD = OrbSeek, near = float.MaxValue;
            V2 to = goal - p.Pos;
            float len = Math.Max(1f, to.Length);
            V2 dir = to / len;
            Enemy lane = null;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                float d = e.Pos.DistanceTo(goal) - e.Radius;
                if (d < bestD)
                {
                    bestD = d;
                    best = e;
                }
                V2 rel = e.Pos - p.Pos;
                float along = rel.Dot(dir);
                if (along > 0f && along < len && along < near && Math.Abs(rel.X * dir.Y - rel.Y * dir.X) < OrbLane + e.Radius)
                {
                    near = along;
                    lane = e;
                }
            }
            return best ?? lane;
        }

        Enemy OrbNext(Player p, V2 from, int not) =>
            NearestEnemy(from, e => Targetable(e) && e.Id != not && e.Pos.WithinReach(p.Pos, RadiantReach(p) + OrbBounce), OrbBounce, by: p.Id);

        /// The most hurt ally near the ball's way home.
        Player OrbAlly(Player p, V2 from)
        {
            Player best = null;
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Hp < q.MaxHp - 0.5f && (q.Pos.WithinReach(from, OrbAllyReach) || q.Pos.WithinReach(p.Pos, OrbAllyReach)) && MoreHurt(q, best))
                    best = q;
            return best;
        }

        // --- Taken out of the hand -----------------------------------------------------------------------------------------------

        /// Parry: a swing that hasn't met the ball yet is dropped; the ball flies on, and the chain keeps its place.
        void ResetOrbSwing(Player p)
        {
            var o = p.Orb;
            o.Want = false;
            if (o.Swing < 0)
                return;
            o.Swing = -1;
            BroadcastFx(FxKind.OrbSwing, p.Pos, new V2(p.Id, OrbBroken), OrbLight, 0f, 0.1f, Sfx.None);
        }

        /// Down, put away, or gone into a Supernova: no ball, and the chain at its start.
        void ClearRadiantOrb(Player p)
        {
            var o = p.Orb;
            o.Way.Clear();
            o.Swing = -1;
            o.Step = OrbServe;
            o.Want = false;
            o.T = o.Idle = 0f;
            p.RadiantOn = false;
        }
    }

    /// Host: one player's ball of light (RadiantOrb.cs).
    public class OrbPlay
    {
        public int Step, Swing = -1, At;   // the chain's next step; the one being swung (-1: none); the one the ball was sent off with
        public float Wind, T, Idle, GoneT;  // until the hand meets it; how far into its leg; how long it has lain in the hand; until it's back from a Supernova
        public bool Want, Held, Hit;
        internal readonly List<OrbLeg> Way = new List<OrbLeg>();  // what's left of its way: the first is the one it's on
    }

    class OrbLeg
    {
        public int Kind, Target;
        public V2 From, To;
        public float Dur;
    }
}
