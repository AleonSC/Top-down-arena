using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// The DPS Ninja's Shuriken, Great Star stance (Docs/GreatStar.md; what the star does now, Ride the Route: Docs/ShurikenRework.md).
    ///   - The weapon-action key swaps between the skipping stars (StarStance 0, SkipStars.cs) and the Great Star (1).
    ///   - In the Great Star stance, holding Fire draws a route of ink from your Ninja through the cursor (your own game: LocalGreatStar, up to
    ///     GreatStarInkMax of ink). Letting go throws the huge star along it and you jump on (Msg.StarThrow carries the points); a click without drawing
    ///     goes straight at the cursor, GreatStarStraight far.
    ///   - Your own game carries you (LocalStarRide, as Vein Rush does): the route at StarRideSpeed, then straight home to where you stood. Alt or Dodge
    ///     hops off; so do a wall or a crate in the way, a stun and going down. However it ends the star is straight back in your hand.
    ///   - The star is a bullet (Defs.GreatStar) that every game keeps under its rider (TickGreatStars). The host does the cutting (StarRideHits): GreatStarMult x
    ///     a skipping star's damage on the way out and GreatStarBackShare of it on the way home, again every StarRideAgain s it stays on someone; who isn't
    ///     too heavy is thrown up and aside. A shield takes the cut and wears. Enemies you touch don't hurt you; their shots do.
    ///   - Msg.StarThrow: guest -> host the points (none: it hopped off), host -> all the bullet's id, whose, and the points.
    ///   - The look is Game/GreatStarLook.cs (the held star, the ink) and Game/Views/Models/StarMoves.cs (the ride).
    public partial class Game
    {
        public const float GreatStarInkMax = 900f, GreatStarStraight = 600f, GreatStarMinInk = 30f, GreatStarPointGap = 16f;  // the most ink a route can use; a click's straight ride; less ink than this is a click; the gap between the route's points
        public const int GreatStarMaxPoints = 64;
        public const float GreatStarCatchCd = 0.25f, GreatStarLife = 6f;  // the wait before the next throw
        public const float GreatStarMult = 60f / 24f, GreatStarBackShare = 0.5f, GreatStarExtra = 0.15f;  // damage against a skipping star's (24 -> 60); on the way back; +15% an extra projectile
        public const float StarRideSpeed = 470f, StarRideWind = 0.12f, StarRideOff = 14f;  // px/s; s it takes to get up to it; pushed this far off the line, you've come off
        public const float StarRideReach = 24f, StarRideAgain = 0.3f, StarRideSide = 1.05f, StarRideShove = 26f, StarRideAir = 0.27f, StarRideStun = 0.3f;  // how near (plus its radius) an enemy is cut; the gap between cuts; how it's thrown: rad off the way you go, px, s in the air, s stunned
        const float StarRideSlack = 0.35f, StarRideWait = 1f, StarGrindEvery = 0.24f;  // the host ends a ride this long after it should be over; a guest's own, with no word from the host; the grinding sound
        public const float StarSwitchCd = 0.3f;
        public static readonly Rgba GreatStarInk = new Rgba(0.7f, 0.64f, 1f);

        class StarFlight
        {
            public int Owner;
            public bool Back, Seen;  // on the way home; (a client) its bullet has arrived
            public float Age, S, Out, Len, Dmg, LockT, GrindT;  // px along the line, to the route's end, to home again; host: the damage on the way out; until it hits a lock again; until the next grind
            public List<V2> Line;  // from the Ninja along the route and home
            public readonly Dictionary<int, float> Cut = new Dictionary<int, float>();  // host: enemy id -> Age of its last cut
        }

        readonly Dictionary<int, StarFlight> starFlights = new Dictionary<int, StarFlight>();  // bullet id -> its ride (every game)
        readonly List<int> starGone = new List<int>();

        /// Is this player's Great Star out of their hand (they're riding it)? Every game knows (the bullet is everywhere).
        public bool GreatStarOut(int owner)
        {
            foreach (var b in Bullets.Values)
                if (b.Kind == Defs.GreatStar && b.Owner == owner)
                    return true;
            return false;
        }

        public static bool InGreatStar(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.Shuriken && p.StarStance == 1;

        /// How much ink a route from `from` through these points uses.
        public static float InkLength(V2 from, List<V2> pts)
        {
            float len = 0f;
            foreach (var q in pts)
            {
                len += from.DistanceTo(q);
                from = q;
            }
            return len;
        }

        /// The whole ride for a route drawn from `p`: where they stand, along the points while the ink lasts (a click: straight out) and home. `outLen`:
        /// px to the route's end. Null: nowhere to go.
        List<V2> StarLine(Player p, List<V2> pts, out float outLen)
        {
            V2 from = p.Pos;
            var line = new List<V2> { from };
            outLen = 0f;
            if (pts.Count == 0)
                return null;
            if (InkLength(from, pts) < GreatStarMinInk || pts.Count == 1)
            {
                V2 d = pts[pts.Count - 1] - from;  // a click: straight out toward it
                line.Add(ClampToArena(from + (d.LengthSq < 1f ? V2.FromAngle(p.Aim) : d.Normalized()) * GreatStarStraight, p.Def.BodyR));
            }
            else
            {
                float left = GreatStarInkMax;
                foreach (var raw in pts)
                {
                    V2 q = ClampToArena(raw, p.Def.BodyR);
                    float d = from.DistanceTo(q);
                    if (d < 0.5f)
                        continue;
                    if (d >= left)
                    {
                        line.Add(from + (q - from) * (left / d));
                        break;
                    }
                    line.Add(q);
                    left -= d;
                    from = q;
                }
            }
            outLen = InkLength(line[0], line);
            if (outLen < 1f)
                return null;
            line.Add(line[0]);
            return line;
        }

        /// px a ride goes in this tick, `age` s in.
        static float StarRideStep(Player p, float age, float dt) => StarRideSpeed * p.Stats.ShotSpeedMult * (0.35f + 0.65f * MathX.Clamp01(age / StarRideWind)) * dt;

        // --- Your own game -------------------------------------------------------------------------------------------

        /// The route being drawn on this machine (arena points; the Ninja is its start). Drawn by GreatStarLook.cs.
        public readonly List<V2> GreatStarRoute = new List<V2>();
        bool starWasFiring;
        float starThrowLocalCd, starSwitchLocalCd;
        List<V2> starRide;  // the line you're riding (null: none)
        float starRideS, starRideLen, starRideT;
        bool starAltWas;

        /// Your own game: you're on the Great Star.
        public bool RidingStar => starRide != null;

        /// Your own game, every tick, before you move: carries you along the line.
        void LocalStarRide(Player me, bool alt, bool dodge, float dt)
        {
            bool altPress = alt && !starAltWas;
            starAltWas = alt;
            if (starRide == null)
                return;
            V2 dir, at = PointAlong(starRide, starRideS, out dir);
            bool mine = starRideT < StarRideWait || GreatStarOut(me.Id);  // (the host never threw it, or has taken it back)
            if (me.Downed || me.StunT > 0f || HoldControls || State == MatchState.GameOver || !InGreatStar(me) || !mine || me.Pos.FartherThan(at, StarRideOff))
            {
                EndStarRide(me);
                return;
            }
            if (altPress || dodge)
            {
                EndStarRide(me);
                DashT = dt * 1.5f;  // (this press is spent: no stance switch, no Dodge)
                DashDir = dir;
                dashSpeed = 0f;
                return;
            }
            starRideS = Math.Min(starRideLen, starRideS + StarRideStep(me, starRideT, dt));
            starRideT += dt;
            me.Pos = PointAlong(starRide, starRideS, out dir);
            if (!dir.IsZero)
                me.Aim = dir.Angle;
            DashDir = dir;
            dashSpeed = 0f;  // (the dash adds nothing: you're placed on the line)
            DashT = dt * 2f;
            if (starRideS >= starRideLen)
                EndStarRide(me);
        }

        void EndStarRide(Player me)
        {
            starRide = null;
            DashT = 0f;
            starThrowLocalCd = GreatStarCatchCd + 0.05f;
            starOffScratch.Clear();
            SendStarThrow(starOffScratch);
        }

        readonly List<V2> starOffScratch = new List<V2>();

        /// Your own game, every tick. In the Great Star stance Fire belongs to the stance: holding it draws the route and letting go
        /// throws. True when it does (then nothing else fires).
        bool LocalGreatStar(Player me, bool firing, V2 aimAt, float dt)
        {
            starThrowLocalCd -= dt;
            if (!InGreatStar(me))
            {
                GreatStarRoute.Clear();
                starWasFiring = false;
                return false;
            }
            bool ready = !me.Downed && me.StunT <= 0f && !me.ParryActive && starThrowLocalCd <= 0f && starRide == null && !GreatStarOut(me.Id) && State != MatchState.GameOver;
            if (!ready)
                GreatStarRoute.Clear();
            else if (firing)
                AddInk(me.Pos, ClampToArena(aimAt, me.Def.BodyR));
            else if (starWasFiring && GreatStarRoute.Count > 0)
            {
                float outLen;
                starRide = StarLine(me, GreatStarRoute, out outLen);
                if (starRide != null)
                {
                    starRideS = starRideT = 0f;
                    starRideLen = InkLength(starRide[0], starRide);
                    SendStarThrow(GreatStarRoute);
                }
                GreatStarRoute.Clear();
            }
            else
                GreatStarRoute.Clear();
            starWasFiring = firing && ready;
            return true;
        }

        /// The route goes on to the cursor, a point every GreatStarPointGap, until the ink runs out.
        void AddInk(V2 from, V2 at)
        {
            var r = GreatStarRoute;
            if (r.Count >= GreatStarMaxPoints)
                return;
            if (r.Count > 0 && r[r.Count - 1].CloserThan(at, GreatStarPointGap))
                return;
            float left = GreatStarInkMax - InkLength(from, r);
            V2 last = r.Count > 0 ? r[r.Count - 1] : from;
            float d = last.DistanceTo(at);
            if (left <= 1f || d < 0.5f)
                return;
            r.Add(d > left ? last + (at - last) * (left / d) : at);
        }

        void SendStarThrow(List<V2> pts)
        {
            if (IsHost)
            {
                Player me;
                if (Players.TryGetValue(MyId, out me))
                    HostStarThrow(me, pts);
                return;
            }
            var w = Proto.Begin(Msg.StarThrow);
            int n = Math.Min(pts.Count, GreatStarMaxPoints);
            w.Write((byte)n);
            for (int i = 0; i < n; i++)
                w.Write(pts[i]);
            session.SendToHost(Proto.End(w));
        }

        // --- Host ----------------------------------------------------------------------------------------------------

        readonly List<V2> starPtsScratch = new List<V2>();

        /// Host: a guest let go of a drawn route (Msg.StarThrow).
        public void OnStarThrow(int peer, BinaryReader r)
        {
            int n = r.ReadByte();
            starPtsScratch.Clear();
            for (int i = 0; i < n; i++)
            {
                V2 q = r.ReadV2();
                if (q.IsFinite && i < GreatStarMaxPoints)
                    starPtsScratch.Add(q);
            }
            Player p;
            if (Players.TryGetValue(peer, out p))
                HostStarThrow(p, starPtsScratch);
        }

        /// Host: a player let go of a route, or (no points) hopped off.
        void HostStarThrow(Player p, List<V2> pts)
        {
            if (pts.Count > 0)
            {
                HostGreatStarThrow(p, pts);
                return;
            }
            foreach (var kv in starFlights)
                if (kv.Value.Owner == p.Id)
                    kv.Value.S = float.MaxValue;  // (TickGreatStars takes it back)
        }

        /// A client: a player rides the Great Star along this route (Msg.StarThrow, host -> all). The bullet itself comes with the next Spawn.
        public void ReadStarThrow(BinaryReader r)
        {
            int id = r.ReadInt32(), owner = r.ReadInt32(), n = r.ReadByte();
            starPtsScratch.Clear();
            for (int i = 0; i < n; i++)
                starPtsScratch.Add(r.ReadV2());
            Player p;
            if (n > 0 && Players.TryGetValue(owner, out p))
                starFlights[id] = NewStarFlight(p, starPtsScratch);
        }

        /// `route`: the ride's own points, without the Ninja at either end.
        static StarFlight NewStarFlight(Player p, List<V2> route)
        {
            var f = new StarFlight { Owner = p.Id, Line = new List<V2> { p.Pos } };
            f.Line.AddRange(route);
            f.Out = InkLength(p.Pos, route);
            f.Line.Add(p.Pos);
            f.Len = f.Out + route[route.Count - 1].DistanceTo(p.Pos);
            return f;
        }

        /// The weapon-action key with the Shuriken: the skipping stars to the Great Star and back.
        void HostStarSwitch(Player p)
        {
            if (p.Weapon.Id != WeaponId.Shuriken || p.Downed || p.StunT > 0f || p.StarSwitchCd > 0f)
                return;
            p.StarSwitchCd = StarSwitchCd - 0.05f;  // (slack for a guest's trip, which keeps the real cooldown)
            if (p.StarStance == 0)
            {
                p.StarStance = 1;
                BroadcastFx(FxKind.Ring, p.Pos, GreatStarInk, 30f, 0.3f, Sfx.ShurikenStance);
                return;
            }
            p.StarStance = 0;
            p.FireCd = Math.Max(p.FireCd, 0.15f);
            BroadcastSound(Sfx.ShurikenStance);
        }

        /// Throws the Great Star along a route (arena points; it starts at the thrower), who jumps on. Nothing happens unless it's in the hand.
        void HostGreatStarThrow(Player p, List<V2> pts)
        {
            if (!InGreatStar(p) || p.Downed || p.StunT > 0f || p.ParryActive || p.StarCatchCd > 0f || pts.Count == 0 || State == MatchState.GameOver || GreatStarOut(p.Id))
                return;
            float outLen;
            var line = StarLine(p, pts, out outLen);
            if (line == null)
                return;
            var f = NewStarFlight(p, line.GetRange(1, line.Count - 2));
            V2 dir = (line[1] - p.Pos).Normalized();
            f.Dmg = p.Weapon.Damage * p.Stats.DmgMult * GreatStarMult * (1f + GreatStarExtra * ExtraShots(p));
            bool was = firingWeapon;
            firingWeapon = true;  // (a weapon shot: accuracy, weapon mods)
            var b = SpawnBullet(Defs.GreatStar, p.Pos, dir * StarRideSpeed, 0f, GreatStarLife, f.Dmg, p.Id);
            firingWeapon = was;
            f.Dmg = b.Dmg;
            b.Homing = 0f;  // (it goes where you drew it, Homing Rounds or not)
            if (b.Sent != null)
                b.Sent.Homing = 0f;
            starFlights[b.Id] = f;
            f.Seen = true;
            p.StarRiding = true;
            var w = Proto.Begin(Msg.StarThrow);
            w.Write(b.Id);
            w.Write(p.Id);
            w.Write((byte)(line.Count - 2));
            for (int i = 1; i < line.Count - 1; i++)
                w.Write(line[i]);
            session.Broadcast(Proto.End(w));
            p.Aim = dir.Angle;
            BroadcastFx(FxKind.Ring, p.Pos, GreatStarInk, 34f, 0.22f, Sfx.GreatStarThrow);
        }

        /// Every game, every tick before bullets move (PrepareNinjaBullets): each Great Star under its rider, and how far along they are. The host takes it
        /// back when the ride is over.
        void TickGreatStars(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.StarRiding = false;  // (set again below)
                if (!IsHost)
                    continue;
                p.StarSwitchCd -= dt;
                p.StarCatchCd -= dt;
                if (p.StarStance != 0 && (p.Weapon == null || p.Weapon.Id != WeaponId.Shuriken))
                    p.StarStance = 0;
            }
            if (starFlights.Count == 0 || dt <= 0f)
                return;
            starGone.Clear();
            foreach (var kv in starFlights)
            {
                var f = kv.Value;
                Bullet b;
                Player p;
                Players.TryGetValue(f.Owner, out p);
                f.Age += dt;
                if (!Bullets.TryGetValue(kv.Key, out b))
                {
                    if (f.Seen || f.Age > 2f)
                        starGone.Add(kv.Key);
                    continue;
                }
                f.Seen = true;
                if (p == null || IsHost && (p.Downed || p.StunT > 0f || !InGreatStar(p) || f.S >= f.Len + StarRideSlack * StarRideSpeed * p.Stats.ShotSpeedMult))
                {
                    if (!IsHost)
                        continue;
                    KillBullet(b.Id);
                    starGone.Add(kv.Key);
                    if (p == null)
                        continue;
                    p.StarCatchCd = GreatStarCatchCd - 0.05f;  // (slack for a guest's trip, which keeps the real cooldown)
                    BroadcastFx(FxKind.StarCatch, p.Pos, new V2(p.Id, StarCatchBig), GreatStarInk, p.Aim + MathX.Pi, SkipStarFxTime, Sfx.GreatStarCatch);
                    continue;
                }
                p.StarRiding = true;
                f.S += StarRideStep(p, f.Age, dt);
                f.Back = f.S >= f.Out;
                V2 dir;
                PointAlong(f.Line, f.S, out dir);
                V2 at = IsHost || p.Id == MyId ? p.Pos : p.Disp;
                b.Life = GreatStarLife;  // (it never runs out while it's ridden)
                b.Vel = dir * StarRideSpeed;
                b.Pos = at - b.Vel * dt;  // (MoveBullets puts it under them)
                if (f.S < f.Len && (f.GrindT -= dt) <= 0f)
                {
                    f.GrindT = StarGrindEvery;
                    Sounds.Add(new SoundCue { Sfx = Sfx.ShurikenGrind, Ally = p.Id != MyId, Quiet = QuietAt(at) });
                }
            }
            foreach (int id in starGone)
                starFlights.Remove(id);
        }

        /// How far along its route a ridden star is, for drawing its ink: the line, px gone, px to the route's end. False: no such ride.
        public bool StarRideOf(int owner, out List<V2> line, out float gone, out float outLen)
        {
            line = null;
            gone = outLen = 0f;
            foreach (var f in starFlights.Values)
                if (f.Owner == owner && f.Seen)
                {
                    line = f.Line;
                    gone = f.S;
                    outLen = f.Out;
                    return true;
                }
            return false;
        }

        /// Host, in the collision loop: everyone the ridden star touches is cut and thrown aside.
        void StarRideHits(Bullet b)
        {
            StarFlight f;
            if (!IsHost || !starFlights.TryGetValue(b.Id, out f) || f.S > f.Len)
                return;
            if (f.Age >= f.LockT && (GateLockHit(b) || CellLockHit(b) || CageHit(b)))
                f.LockT = f.Age + StarRideAgain;  // a Warden gate's lock, a Holding Cell's padlock, a cage's bars
            PropBlast(b.Pos, StarRideReach, b.Owner);  // (it sets barrels off)
            V2 way = b.Vel.Normalized();
            foreach (var e in FoesInCircle(b.Pos, StarRideReach, by: b.Owner))
            {
                float last;
                if (f.Cut.TryGetValue(e.Id, out last) && f.Age - last < StarRideAgain || DevourUnder(e) || GutwormUnder(e) || HeldUp(e) || !Targetable(e))
                    continue;
                f.Cut[e.Id] = f.Age;
                b.Dmg = f.Dmg * (f.Back ? GreatStarBackShare : 1f);
                b.Pierce = 99;
                if (BlocksShot(e, b.Pos))
                {
                    WearShield(e, b.Dmg);
                    BroadcastFx(FxKind.Spark, e.Pos, GreatStarInk, e.Radius + 6f, 0.2f, Sfx.Clang);
                }
                else if (!MirrorBounces(e, b))
                    ShotLands(b, e);
                BroadcastFx(FxKind.StarHit, e.Pos, new V2(b.Owner, f.Back ? StarHitRideHome : StarHitRide), GreatStarInk, way.Angle, SkipStarFxTime, Sfx.ShurikenSkip);
                if (StaysDown(e) || e.Hp <= 0f)
                {
                    RockBack(e, way * StarRideShove);
                    continue;
                }
                float side = way.Orthogonal().Dot(e.Pos - b.Pos) >= 0f ? 1f : -1f;
                KnockEnemy(e, way.Rotated(-side * StarRideSide) * StarRideShove);
                Launch(e, StarRideAir);
                Stun(e, StarRideStun);
            }
        }
    }
}
