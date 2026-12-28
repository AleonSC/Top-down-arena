using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Frost Lance's Alt (Docs/FrostLanceRework.md): Winterfall.
    ///   Alt (Msg.WeaponDash, WeaponAlt.Winterfall) hurls the lance up over everything; it grows into a spire of ice and falls on
    ///   your cursor, WfMax px away at most (ZoneKind.Winterfall: Pos the spot, Origin where it was thrown from, its age the clock:
    ///   WfWind in your hands, WfFlight in the air). It lands for WfMult x the damage and freezes everything within WfR (bosses only
    ///   slow), then stands for WfStand s. Alt again, or that time run out, calls it back: the spire bursts, WfBackMult x, shattering
    ///   what's frozen, and the lance spins home to your hand in WfBackTime s (FxKind.WinterfallBack), cutting each enemy it crosses
    ///   once (WfCutMult x, one chill). Alt pressed while it's in the air calls it back the moment it has landed.
    ///   You grow a new lance as it leaves, so Fire goes on after WfHold s. WfCd from the throw.
    /// Look: Game/WinterfallLook.cs, all of it from the zone's and the effects' ages.
    public partial class Game
    {
        public const float WfMax = 420f, WfR = 110f, WfWind = 0.34f, WfFlight = 0.5f, WfStand = 3f, WfBackTime = 0.42f, WfCutW = 34f, WfCd = 10f, WfPull = 0.14f, WfHold = 0.62f;
        public const float WfMult = 0.6f, WfBackMult = 1f, WfCutMult = 0.6f;
        public const float WfLand = WfWind + WfFlight;

        class LanceHome
        {
            public int Owner;
            public V2 From;
            public float Age, Dmg;
            public readonly HashSet<int> Cut = new HashSet<int>();
        }
        readonly List<LanceHome> lancesHome = new List<LanceHome>();

        float wfLocalCd;  // your own game: until the lance can be hurled again (the ring under your feet)
        public float WinterfallLocalCd => wfLocalCd;

        public static float WinterfallAge(Zone z) => z.Duration - z.T;
        /// How far along the way home it is, `age` s after it was called.
        public static float WinterfallHome(float age)
        {
            float u = MathX.Clamp01(age / WfBackTime);
            return u * u * (1.6f - 0.6f * u);
        }

        /// The lance this player has out, or null.
        public Zone WinterfallOf(int id)
        {
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.Winterfall && z.Owner == id)
                    return z;
            return null;
        }

        /// Your own game: Alt with the Frost Lance: hurl it, or call it back. True when it sent something.
        bool LocalWinterfall(Player me, V2 aimAt, bool pressed, float dt)
        {
            wfLocalCd = Math.Max(0f, wfLocalCd - dt);
            if (!pressed || me.Weapon.Id != WeaponId.FrostLance)
                return false;
            if (WinterfallOf(me.Id) == null)
            {
                if (wfLocalCd > 0f)
                    return false;
                wfLocalCd = WfCd;
            }
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Winterfall, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Winterfall);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// Host: Alt pressed with the Frost Lance.
        void HostWinterfall(Player p, V2 at)
        {
            if (p.Weapon.Id != WeaponId.FrostLance || p.Downed || p.StunT > 0f || State == MatchState.GameOver || !Finite(at.X) || !Finite(at.Y))
                return;
            var lance = WinterfallOf(p.Id);
            if (lance != null)
            {
                lance.T = Math.Min(lance.T, Math.Max(WfPull, WfLand + WfPull - WinterfallAge(lance)));  // (WfPull s of it straining first; still in the air: as soon as it has landed)
                lance.Duration = lance.T + WinterfallAge(lance);
                return;
            }
            if (hostClock < p.WinterfallReadyAt)
                return;
            p.WinterfallReadyAt = hostClock + WfCd - 0.1f;  // (a little slack for the thrower's own timer)
            p.FireCd = Math.Max(p.FireCd, WfHold);
            V2 to = at - p.Pos;
            var z = AddZone(ZoneKind.Winterfall, p, ClampToArena(to.Length > WfMax ? p.Pos + to.Normalized() * WfMax : at, 14f), WfR * FlScale(p), WfLand + WfStand);
            z.Origin = p.Pos;
            z.Landed = false;
            BroadcastSound(Sfx.WinterfallThrow);
            p.Run.ShotsFired++;
        }

        float WinterfallDamage(Player p) => p.Weapon.Damage * p.Stats.DmgMult * (1f + 0.2f * ExtraShots(p)) * HomingCost(p);

        readonly List<Zone> wfDone = new List<Zone>();

        /// Host, every tick, before the zones run down (TickZones): lances landing, called back, and on their way home.
        void TickWinterfall(float dt)
        {
            wfDone.Clear();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.Winterfall && (!z.Landed && WinterfallAge(z) + dt >= WfLand || z.T <= dt))
                    wfDone.Add(z);
            foreach (var z in wfDone)
            {
                Player p;
                if (!Players.TryGetValue(z.Owner, out p))
                {
                    Zones.Remove(z.Id);
                    continue;
                }
                if (!z.Landed)
                {
                    z.Landed = true;
                    WinterfallBlast(p, z, WfMult, FlFreezeAt, false, 35f);
                    BroadcastFx(FxKind.FrostBurst, z.Pos, new V2(z.Radius, 0f), FlColor, 2f, 1.1f, Sfx.WinterfallLand);
                    PropBlast(z.Pos, z.Radius, z.Owner);
                }
                if (z.T > dt)
                    continue;
                Zones.Remove(z.Id);
                WinterfallBlast(p, z, WfBackMult, 0, true, 55f);
                BroadcastFx(FxKind.FrostBurst, z.Pos, new V2(z.Radius, 0f), FlColor, 3f, 1.1f, Sfx.WinterfallBurst);
                BroadcastFx(FxKind.WinterfallBack, z.Pos, new V2(p.Id, 0f), FlColor, z.Radius, WfBackTime + 0.4f, Sfx.WinterfallBack);
                lancesHome.Add(new LanceHome { Owner = p.Id, From = z.Pos, Dmg = WinterfallDamage(p) * WfCutMult });
            }
            for (int i = lancesHome.Count - 1; i >= 0; i--)
            {
                var h = lancesHome[i];
                Player p;
                if (!Players.TryGetValue(h.Owner, out p) || h.Age >= WfBackTime)
                {
                    lancesHome.RemoveAt(i);
                    continue;
                }
                V2 a = V2.Lerp(h.From, p.Pos, WinterfallHome(h.Age)), b = V2.Lerp(h.From, p.Pos, WinterfallHome(h.Age += dt)), way = b - a;
                foreach (var e in AllFoes(by: p.Id))
                {
                    if (!Targetable(e) || h.Cut.Contains(e.Id) || e.Pos.DistanceTo(h.From) < WfR * 0.5f)  // (the burst had those)
                        continue;
                    float u = way.Length > 0.01f ? MathX.Clamp01(((e.Pos.X - a.X) * way.X + (e.Pos.Y - a.Y) * way.Y) / (way.Length * way.Length)) : 0f;
                    if (!e.Pos.WithinReach(a + way * u, WfCutW + e.Radius))
                        continue;
                    h.Cut.Add(e.Id);
                    FrostHit(p, e, h.Dmg, 1, false, V2.Zero);
                }
            }
        }

        void WinterfallBlast(Player p, Zone z, float mult, int chill, bool shatter, float shove)
        {
            bool any = false;
            float dmg = WinterfallDamage(p) * mult;
            foreach (var e in FoesInCircle(z.Pos, z.Radius, by: p.Id))
            {
                any = true;
                V2 push = e.Pos - z.Pos;
                FrostHit(p, e, dmg, chill, shatter, push.Length > 1f ? push / push.Length * shove : V2.Zero);
            }
            if (any && !shatter)
                p.Run.ShotsHit++;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): hurl it at what it shoots at, call it back once the ice has held a moment.
        static bool FrostLanceBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var lance = g.WinterfallOf(v.Me.Id);
            if (lance != null)
                return g.Tap(WinterfallAge(lance) > WfLand + 0.8f, 0.5f);
            if (g.wfLocalCd > 0f || v.ShootAt == null || v.ShootD > WfMax || g.EnemiesNear(v.ShootAt.Pos, WfR) < 2 && !v.ShootAt.Def.Heavy)
                return false;
            aimAt = v.ShootAt.Pos;
            return g.Tap(true, 1f);
        }
    }
}
