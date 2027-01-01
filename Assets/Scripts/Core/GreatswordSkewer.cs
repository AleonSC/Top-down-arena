using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// The Greatsword's Alt, Skewer and Hurl (the weapon-action key; HostSkewer).
    ///   - A lunge drives the blade straight through everything in line. Up to SkewerMax of them, the nearest first, stay on it: heaved up
    ///     overhead, swung round once and thrown to your cursor, where they crash in a ring that hits harder the more of them there are.
    ///   - Heavies, bosses, what never moves and other players take the stab and stay where they are.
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

        class SkewerRun
        {
            public int Owner;
            public float T;          // seconds since the press
            public bool Hurled;
            public V2 Land;
            public float Dmg;        // the crash's
            public readonly List<int> Ids = new List<int>();   // thrown
            public readonly List<V2> From = new List<V2>(), To = new List<V2>();
        }

        readonly List<SkewerRun> skewerRuns = new List<SkewerRun>();
        readonly List<Enemy> skewerLine = new List<Enemy>();  // (scratch)

        /// Can it be lifted on the blade (or swung by the Blood Brawler's Puppet Flail, or Leech Tendrils)?
        bool Skewerable(Enemy e) => !StaysDown(e) && e.Stand == null && e.Hp > 0f && e.SpawnT <= 0f && !IsSkewered(e.Id) && !IsPuppet(e.Id) && !IsPinned(e.Id) && !IsThreshed(e.Id) && !IsDrunk(e.Id) && e.GulpBy == 0;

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
                if (r.Hurled ? FlySkewered(p, r) : CarrySkewered(p, r))
                    continue;
                skewerRuns.Remove(r);  // (dropped, it's gone already)
            }
        }

        /// False: nothing left to carry.
        bool CarrySkewered(Player p, SkewerRun r)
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
                p.FireCd = Math.Min(p.FireCd, Math.Max(0f, SkewerMissDur - r.T));  // empty: the sword is free again
                return false;
            }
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
                if (!Enemies.TryGetValue(id, out e))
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

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): when a stab would catch two, or one with others to throw it at.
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
            if (best == null || !g.Tap(most >= 2 || g.EnemiesNear(me.Pos, 400f) >= 3, 1f))
                return false;
            aimAt = best.Pos;
            return true;
        }
    }
}
