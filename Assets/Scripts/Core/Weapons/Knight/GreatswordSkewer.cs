using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// The Greatsword's Alt, Skewer and Hurl (the weapon-action key; HostSkewer).
    ///   - A lunge drives the blade straight through everything in line. Up to SkewerMax of them, the nearest first, stay on it: heaved up
    ///     overhead, swung round once and thrown to your cursor, where they crash in a ring that hits harder the more of them there are.
    ///   - Heavies, bosses, what never moves and other players take the stab and stay where they are. With nobody on the blade but one of those (not a player), it
    ///     sticks fast in the nearest: a move of its own (GreatMove.Wrench), its times from the stab. You're carried up to it and go where it goes (LocalGreatHold), its
    ///     body doesn't hurt you, and at WrenchRip the blade comes out again: what one thrown would have crashed for, to it and whoever is by it, a rock towards you
    ///     (RockBack.cs), and you leap WrenchFar px off it, untouchable till you land. A dodge lets go; so does one that gets away.
    ///   - On the blade they count as thrown in the air (Launch.cs): stunned, harmless to touch, and everyone's hits on them do +25%.
    ///   - You can walk and turn with them, but not swing. The parry, a stun, going down or putting the sword away drops them. A stab that
    ///     catches no one is over at once (SkewerMissDur).
    /// Player.Skewered (replicated, nearest the hands first) is who is on the blade: every screen draws them where its own blade is
    /// (Game/Views/Models/GreatswordMoves.cs); the host keeps them at SkewerSpot, close to that.
    public partial class Game
    {
        public const float SkewerReach = 185f, SkewerHalfWidth = 24f, SkewerMult = 1.75f;
        public const int SkewerMax = 5;
        public const float SkewerHit = 0.17f, SkewerHurl = 1.02f, SkewerDur = 1.35f, SkewerMissDur = 0.55f;  // s from the press: the stab, the throw, the next swing
        public const float SkewerFlight = 0.28f, SkewerMin = 140f, SkewerFar = 320f;
        public const float SkewerCrash = 95f, SkewerCrashMult = 1.5f, SkewerCrashPer = 0.35f, SkewerCrashKnock = 60f, SkewerCrashStun = 0.5f;
        public const float SkewerCooldown = 5f;  // from the press

        public const float WrenchRip = 0.56f, WrenchDur = 0.98f, WrenchFar = 92f, WrenchLeap = 0.32f;
        const float WrenchStand = 8f, WrenchSpeed = 900f, WrenchSlip = 55f;  // how far off its edge you brace, past your own; how fast you get there; how far off it pulls free

        class SkewerRun
        {
            public int Owner;
            public float T;          // seconds since the press
            public bool Hurled;
            public int Stuck;        // who it's stuck fast in, 0 nobody
            public float StuckT;     // s since
            public V2 Land;
            public float Dmg;        // the crash's
            public readonly List<int> Ids = new List<int>();   // thrown
            public readonly List<V2> From = new List<V2>(), To = new List<V2>();
        }

        readonly List<SkewerRun> skewerRuns = new List<SkewerRun>();
        readonly List<Enemy> skewerLine = new List<Enemy>();  // (scratch)

        /// Can it be lifted on the blade (or swung by the Blood Brawler's Puppet Flail, Leech Tendrils, or Exsanguinate)?
        bool Skewerable(Enemy e) => !StaysDown(e) && e.Stand == null && e.Hp > 0f && e.SpawnT <= 0f && !IsSkewered(e.Id) && !IsPuppet(e.Id) && !IsPinned(e.Id) && !IsThreshed(e.Id) && !IsDrunk(e.Id) && e.GulpBy == 0 && e.ReelBy == 0;

        bool IsSkewered(int id)
        {
            foreach (var p in Players.Values)
                if (p.Skewered.Contains(id))
                    return true;
            return false;
        }

        /// Host: the weapon-action key with the Greatsword.
        void HostSkewer(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.Greatsword || p.FangCd > 0f || p.Skewered.Count > 0 || p.Downed || p.StunT > 0f || p.ParryActive || State == MatchState.GameOver)
                return;
            V2 to = aimAt - p.Pos;
            float aim = to.LengthSq > 1f ? to.Angle : p.Aim;
            p.AimAt = aimAt;
            ResetGreatChain(p);
            StartGreatMove(p, GreatMove.Skewer);
            p.FangCd = SkewerCooldown;
            p.FireCd = SkewerMissDur;
            skewerRuns.Add(new SkewerRun { Owner = p.Id });
            var s = GreatSwing(p, aim, SkewerReach * p.Stats.SkewerRangeMult, 0f, p.Weapon.Damage * p.Stats.DmgMult * p.Stats.SkewerDmgMult * SkewerMult, SkewerHit, GreatMove.Skewer);
            s.HalfWidth = SkewerHalfWidth;
            s.NoKnock = true;
            s.NoFx = true;
            s.FromWeapon = true;
            s.Sound = Sfx.GreatSkewer;
        }

        public static readonly Rgba GreatRingColor = new Rgba(1f, 0.55f, 0.28f);

        /// A hit of the Greatsword landed (LandSwing), before its damage. Sent as an effect that draws nothing: it carries the cut's sound,
        /// and the swordsman's own game holds the picture and shakes (Game/Juice.cs, GreatHitFeel).
        void GreatLands(Player p, Swing s, V2 origin, List<Enemy> hits)
        {
            if (hits.Count == 0)
                return;
            var m = (GreatMove)s.Great;
            BroadcastFx(FxKind.GreatHit, p.Pos, new V2(p.Id, s.Great), GreatRingColor, hits.Count, 0.2f, m >= GreatMove.Cartwheel ? Sfx.GreatHitHeavy : Sfx.GreatHit);
            if (m == GreatMove.Skewer)
                SkewerLands(p, origin, hits);
        }

        /// The stab landed: who stays on the blade.
        void SkewerLands(Player p, V2 origin, List<Enemy> hits)
        {
            skewerLine.Clear();
            foreach (var e in hits)
                if (Skewerable(e))
                    skewerLine.Add(e);
            swingByDist.Origin = origin;
            skewerLine.Sort(swingByDist);
            for (int i = 0; i < skewerLine.Count && i < SkewerMax; i++)
                p.Skewered.Add(skewerLine[i].Id);
            if (p.Skewered.Count > 0)
                p.FireCd = Math.Max(p.FireCd, SkewerDur - SkewerHit);
            else
                StickSkewer(p, origin, hits);
        }

        /// Nobody to lift: the blade sticks fast in the nearest of those too heavy for it.
        void StickSkewer(Player p, V2 origin, List<Enemy> hits)
        {
            Enemy on = null;
            foreach (var e in hits)
                if (Anchors(e) && e.Hp > 0f && e.SpawnT <= 0f && !OffTheFloor(e) && Enemies.ContainsKey(e.Id) && (on == null || e.Pos.DistanceSq(origin) < on.Pos.DistanceSq(origin)))
                    on = e;
            var r = on == null ? null : skewerRuns.Find(q => q.Owner == p.Id && !q.Hurled);
            if (r == null)
                return;
            r.Stuck = on.Id;
            p.Skewered.Add(on.Id);
            StartGreatMove(p, GreatMove.Wrench);
            p.FireCd = Math.Max(p.FireCd, WrenchDur);
        }

        /// The sword stuck fast in somebody. False: it's out.
        bool WrenchSkewer(Player p, SkewerRun r, float dt)
        {
            var e = Enemies[r.Stuck];
            r.StuckT += dt;
            V2 to = e.Pos - p.Pos, dir = to.Length > 1f ? to.Normalized() : V2.FromAngle(p.Aim);
            if (OffTheFloor(e) || r.StuckT > 0.3f && to.Length > e.Radius + p.Def.BodyR + WrenchSlip)
            {
                p.Skewered.Clear();
                p.FireCd = Math.Min(p.FireCd, 0.15f);
                return false;
            }
            if (r.StuckT < WrenchRip)
                return true;
            p.Skewered.Clear();
            p.InvulnT = Math.Max(p.InvulnT, WrenchLeap);
            RockBack(e, dir * -RockHaul);
            var s = GreatSwing(p, dir.Angle, 0f, 0f, p.Weapon.Damage * p.Stats.DmgMult * p.Stats.SkewerDmgMult * (SkewerCrashMult + SkewerCrashPer), 0f, GreatMove.Wrench);
            s.FromWeapon = true;
            s.FromSet = true;
            s.From = e.Pos - dir * e.Radius;
            s.Circle = SkewerCrash;
            s.Knock = SkewerCrashKnock;
            s.NoFx = true;  // (the look has its own)
            s.Sound = Sfx.GreatWrench;
            return false;
        }

        /// How far up the blade the `i`th of `n` sits (0 the hands, 1 the point).
        public static float SkewerAlong(int i, int n) => n <= 1 ? 0.72f : 0.36f + 0.56f * i / (n - 1);

        /// About where that is `t` seconds after the press: out ahead, in over your head, out again as they're thrown.
        static V2 SkewerSpot(Player p, float t, float share)
        {
            float held = t < 0.42f ? 1f : t < 0.6f ? 1f - 0.75f * (t - 0.42f) / 0.18f : t < 0.9f ? 0.25f : Math.Min(1f, 0.25f + 0.75f * (t - 0.9f) / (SkewerHurl - 0.9f));
            return p.Pos + V2.FromAngle(p.Aim) * ((25f + 130f * share) * held);
        }

        /// Where a throw at `aimAt` comes down: short of the first wall on its way.
        public V2 SkewerLanding(Player p, V2 aimAt)
        {
            V2 to = aimAt - p.Pos;
            V2 dir = to.LengthSq > 1f ? to.Normalized() : V2.FromAngle(p.Aim);
            float far = Math.Max(SkewerMin, Math.Min(SkewerFar * p.Stats.SkewerRangeMult, to.Length));
            V2 at = p.Pos;
            for (float d = 0f; d < far;)
            {
                d = Math.Min(far, d + 12f);
                V2 next = p.Pos + dir * d;
                if (FangHitsWall(next))
                    break;
                at = next;
            }
            return at;
        }

        /// Host, every tick (TickGreat): who's on a blade goes with it, who's thrown flies.
        void TickSkewers(float dt)
        {
            for (int i = skewerRuns.Count - 1; i >= 0; i--)
            {
                var r = skewerRuns[i];
                r.T += dt;
                Player p;
                Players.TryGetValue(r.Owner, out p);
                if (r.Hurled ? FlySkewered(p, r) : CarrySkewered(p, r, dt))
                    continue;
                skewerRuns.Remove(r);  // (dropped, it's gone already)
            }
        }

        /// False: nothing left to carry.
        bool CarrySkewered(Player p, SkewerRun r, float dt)
        {
            if (p == null)
                return false;
            if (p.Downed || p.StunT > 0f || p.Weapon.Id != WeaponId.Greatsword)
            {
                pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Great == (byte)GreatMove.Skewer);
                DropSkewered(p);
                return false;
            }
            p.Skewered.RemoveAll(id => !Enemies.ContainsKey(id) || Enemies[id].Hp <= 0f);
            if (p.Skewered.Count == 0)
            {
                if (r.T < SkewerHit + 0.1f)
                    return true;  // (the stab hasn't landed yet)
                p.FireCd = Math.Min(p.FireCd, Math.Max(r.Stuck != 0 ? 0.15f : 0f, SkewerMissDur - r.T));  // empty: the sword is free again
                return false;
            }
            if (r.Stuck != 0)
                return WrenchSkewer(p, r, dt);
            bool hurl = r.T >= SkewerHurl;
            for (int k = 0; k < p.Skewered.Count; k++)
            {
                var e = Enemies[p.Skewered[k]];
                e.Pos = ClampToArena(SkewerSpot(p, r.T, SkewerAlong(k, p.Skewered.Count)), e.Radius);
                e.KnockLeft = V2.Zero;
                e.KnockSpeed = 0f;
                Stun(e, 0.2f);
                e.AirT = e.AirMax = 0.4f;
                e.AirRestT = 0f;
                if (hurl)
                    r.Ids.Add(e.Id);
            }
            if (!hurl)
                return true;
            r.Hurled = true;
            r.Land = SkewerLanding(p, p.AimAt);
            r.Dmg = p.Weapon.Damage * p.Stats.DmgMult * p.Stats.SkewerDmgMult * (SkewerCrashMult + SkewerCrashPer * r.Ids.Count);
            for (int k = 0; k < r.Ids.Count; k++)
            {
                var e = Enemies[r.Ids[k]];
                r.From.Add(e.Pos);
                r.To.Add(r.Ids.Count == 1 ? r.Land : r.Land + V2.FromAngle(p.Aim + k * MathX.Tau / r.Ids.Count) * 24f);  // (a heap, not a stack)
                e.AirFrom = 0f;
                e.AirT = e.AirMax = SkewerFlight;
            }
            p.Skewered.Clear();
            BroadcastSound(Sfx.GreatHurl);
            return true;
        }

        /// False: down.
        bool FlySkewered(Player p, SkewerRun r)
        {
            float u = MathX.Clamp01((r.T - SkewerHurl) / SkewerFlight);
            bool down = u >= 1f;
            for (int k = 0; k < r.Ids.Count; k++)
            {
                Enemy e;
                if (!Enemies.TryGetValue(r.Ids[k], out e) || e.Hp <= 0f)
                    continue;
                V2 at = ClampToArena(V2.Lerp(r.From[k], r.To[k], u), e.Radius);
                e.Pos = down && LayoutOn ? PushOutOfSolids(at, e.Radius * 0.8f) : at;
                e.KnockLeft = V2.Zero;
                e.KnockSpeed = 0f;
                Stun(e, down ? SkewerCrashStun : 0.2f);
                if (!down)
                    e.AirT = Math.Max(e.AirT, 0.02f);  // (up until it lands)
                else
                {
                    e.AirT = 0f;
                    e.AirRestT = LaunchRest;
                }
            }
            if (!down)
                return true;
            if (p == null || p.Weapon.Id != WeaponId.Greatsword)
                return false;
            var s = GreatSwing(p, p.Aim, 0f, 0f, r.Dmg, 0f, GreatMove.Crater);
            s.FromWeapon = true;
            s.FromSet = true;
            s.From = r.Land;
            s.Circle = SkewerCrash;
            s.Knock = SkewerCrashKnock;
            return false;
        }

        /// Host: whoever is on this player's blade falls off it.
        void DropSkewered(Player p)
        {
            foreach (int id in p.Skewered)
            {
                Enemy e;
                if (!Enemies.TryGetValue(id, out e) || Anchors(e))
                    continue;
                e.AirT = e.AirMax = 0.2f;
                if (LayoutOn)
                    e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
            }
            p.Skewered.Clear();
            skewerRuns.RemoveAll(r => r.Owner == p.Id && !r.Hurled);
        }

        /// The Greatsword's part of a player's snapshot.
        void SyncGreat(NetSync s, Player p)
        {
            s.Byte(ref p.GreatStep);
            byte n = (byte)p.Skewered.Count;
            s.Byte(ref n);
            if (n > SkewerMax)
                throw new InvalidDataException("skewered " + n);
            if (s.Reading)
                p.Skewered.Clear();
            for (int i = 0; i < n; i++)
            {
                int id = s.Reading ? 0 : p.Skewered[i];
                s.Int(ref id);
                if (s.Reading)
                    p.Skewered.Add(id);
            }
        }

        // --- Your own game: the sword stuck in somebody ---

        int greatHold, greatHoldStep = -1;  // who it's in, 0 nobody; the swing count of the move it began with
        bool greatHoldOff;                  // it's out again, or you let go
        float greatHoldT;                   // s since it stuck
        V2 greatSide;                       // which side of them you stand on
        public bool GreatHanging => greatHold != 0 && !greatHoldOff;

        /// Every tick (LocalCling): up to who the sword is stuck in and along with them, till it comes out.
        void LocalGreatHold(Player me, ref V2 move, float dt)
        {
            int step = me.Weapon.Id == WeaponId.Greatsword && me.GreatStep == (byte)GreatMove.Wrench ? me.Combo >> 3 : -1;
            if (step != greatHoldStep)
            {
                greatHoldStep = step;
                greatHold = 0;
                greatHoldOff = false;
                greatHoldT = 0f;
            }
            if (step < 0 || greatHoldOff)
                return;
            greatHoldT += dt;
            bool fit = !me.Downed && me.StunT <= 0f && !me.Parrying && (DashT <= 0f || greatHold == 0);  // (a dodge lets go)
            if (greatHold != 0 && fit && (greatHoldT >= WrenchRip || me.Skewered.Count == 0 && greatHoldT > WrenchRip - 0.12f))
            {
                greatHoldOff = true;
                LeapOff(me, greatSide, WrenchFar, WrenchLeap);  // (Cling.cs)
                return;
            }
            Enemy e;
            if (!fit || me.Skewered.Count == 0 || !Enemies.TryGetValue(me.Skewered[0], out e) || e.Hp <= 0f || OffTheFloor(e))
            {
                greatHoldOff = greatHold != 0 || greatHoldT > 0.3f;
                return;
            }
            if (greatHold == 0)
                greatSide = AwayFrom(me.Pos, e.Pos, V2.FromAngle(me.Aim + MathX.Pi));
            greatHold = e.Id;
            V2 go = e.Pos + greatSide * (e.Radius + me.Def.BodyR + WrenchStand) - me.Pos;
            if (go.Length > SkewerReach + 40f)
            {
                greatHoldOff = true;  // (it has blinked away)
                return;
            }
            DashT = 0f;
            move = iceVel = V2.Zero;
            me.Pos += go.LimitLength(WrenchSpeed * dt);
            me.Aim = greatSide.Angle + MathX.Pi;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): when a stab would catch two, or one with others to throw it at; or a boss to wrench it out of.
        static bool SkewerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (g.TwinFangCd > 0f || me.Skewered.Count > 0)
                return false;
            Enemy best = null;
            int most = 0;
            foreach (var e in g.Enemies.Values)
            {
                float d = e.Pos.DistanceTo(me.Pos);
                if (d > SkewerReach - 15f || d < 1f || !g.Skewerable(e) || !g.BotSees(me.Pos, e.Pos))
                    continue;
                V2 dir = (e.Pos - me.Pos) / d;
                int line = 0;
                foreach (var o in g.Enemies.Values)
                {
                    V2 rel = o.Pos - me.Pos;
                    if (g.Skewerable(o) && Dot(rel, dir) > 0f && Dot(rel, dir) < SkewerReach && Math.Abs(Dot(rel, dir.Orthogonal())) < SkewerHalfWidth)
                        line++;
                }
                if (line > most)
                {
                    most = line;
                    best = e;
                }
            }
            var big = v.ShootAt;
            if (best == null && big != null && Anchors(big) && v.ShootD - big.Radius < SkewerReach - 30f && g.BotSees(me.Pos, big.Pos))
            {
                best = big;
                most = 2;
            }
            if (best == null || !g.Tap(most >= 2 || g.EnemiesNear(me.Pos, 400f) >= 3, 1f))
                return false;
            aimAt = best.Pos;
            return true;
        }
    }
}
