using System;

namespace Arena
{
    /// The Alt of the Fireball, the Waterball and the Earthball (Docs/FireballThrow.md): the Lob.
    ///   Hold Alt and a spot follows your cursor: how far it may go grows from BallLobMin to BallLobMax over BallLobDraw. Let go
    ///   (Msg.WeaponDash, WeaponAlt.BallLob) and the ball is lobbed there over everything in between (ZoneKind.BallLob: Pos the
    ///   spot, Origin where it left your hand, Side its shot kind), and bursts BallLobFlight later (TickBallLobs): a Fireball sets
    ///   what it hits burning, a Waterball shoves and soaks it, an Earthball stuns it. BallLobCd to cool down (host:
    ///   Player.BallLobReadyAt on the host clock; your own screen: ballLobCd). Aiming, you don't shoot, and a ball you were
    ///   charging is dropped. Barrage lobs more, landing side by side.
    /// Look: Game/BallLobLook.cs.
    public partial class Game
    {
        public const float BallLobMin = 90f, BallLobMax = 380f, BallLobDraw = 0.6f;  // px it may go at once and at full, s to get there
        public const float BallLobFlight = 0.55f, BallLobCd = 3f, BallLobR = 70f;    // s in the air, s to cool down, px the burst reaches
        public const float FireLobDmg = 45f, WaterLobDmg = 30f, EarthLobDmg = 45f;
        public const float WaterLobShove = 60f, WaterLobWet = 3f, EarthLobStun = 0.6f;  // (the stun halved on heavies, a quarter on bosses)
        public const float BallLobFan = 0.3f;  // radians between two lobbed at once

        float ballLobCd, ballLobT = -1f;  // your own game: until the Lob is ready again; how long you've been aiming one (-1: not)
        V2 ballLobAt;
        public float BallLobLocalCd => ballLobCd;
        /// Your own game: how long you've been aiming a Lob, -1 when you aren't; and where it would land.
        public float BallLobAimT => ballLobT;
        public V2 BallLobSpot => ballLobAt;

        /// How far a Lob held this long may go.
        public static float BallLobReach(float held)
        {
            float u = 1f - MathX.Clamp01(held / BallLobDraw);
            return BallLobMin + (BallLobMax - BallLobMin) * (1f - u * u * u);
        }

        V2 BallLobLanding(Player p, V2 aimAt, float reach)
        {
            V2 to = aimAt - p.Pos;
            return ClampToArena(to.Length > reach ? p.Pos + to.Normalized() * reach : aimAt, 12f);
        }

        /// Your own game: Alt with a ball weapon, held to aim and let go to throw. True while it has the key.
        bool LocalBallLob(Player me, V2 aimAt, bool held, float dt)
        {
            ballLobCd = Math.Max(0f, ballLobCd - dt);
            if (!IsBall(me.Weapon.Id) || me.Downed || me.StunT > 0f || me.ParryActive)
            {
                ballLobT = -1f;
                return false;
            }
            if (held)
            {
                if (ballLobCd > 0f)
                    return true;  // (still held when it's ready, it starts then)
                ballLobT = ballLobT < 0f ? 0f : ballLobT + dt;
                ballLobAt = BallLobLanding(me, aimAt, BallLobReach(ballLobT));
                bowDraw = -1f;
                me.DrawT = 0f;
                return true;
            }
            if (ballLobT < 0f)
                return false;
            V2 at = BallLobLanding(me, aimAt, BallLobReach(ballLobT));
            ballLobT = -1f;
            ballLobCd = BallLobCd;
            bowCd = BallRecover / FireRate(me);
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.BallLob, at);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.BallLob);
                w.Write(at);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// Host: a ball lobbed to `at`, if it's ready.
        void HostBallLob(Player p, V2 at)
        {
            if (!IsBall(p.Weapon.Id) || p.Downed || p.StunT > 0f || hostClock < p.BallLobReadyAt || State == MatchState.GameOver || !Finite(at.X) || !Finite(at.Y))
                return;
            p.BallLobReadyAt = hostClock + BallLobCd - 0.1f;  // (a little slack for the shooter's own timer)
            at = BallLobLanding(p, at, BallLobMax);
            V2 to = at - p.Pos;
            int n = 1 + ExtraShots(p);
            for (int i = 0; i < n; i++)
            {
                V2 land = n == 1 ? at : ClampToArena(p.Pos + V2.FromAngle(Fanned(to.Length > 1f ? to.Angle : p.Aim, i, n, BallLobFan)) * to.Length, 12f);
                var z = AddZone(ZoneKind.BallLob, p, land, BallLobR * AreaMult(p), BallLobFlight);
                z.Origin = p.Pos;
                z.Side = BallShotOf(p.Weapon.Id);
            }
            BroadcastSound(p.Weapon.Sound);
        }

        /// How far through its flight a lobbed ball is, 0 to 1.
        public static float BallLobK(Zone z) => MathX.Clamp01(1f - z.T / Math.Max(0.01f, z.Duration));

        /// Host, every tick, before the zones run down (TickZones): the balls coming down.
        void TickBallLobs(float dt)
        {
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.BallLob && !z.Landed && z.T <= dt)
                {
                    z.Landed = true;
                    ballLobsDown.Add(z);
                }
            foreach (var z in ballLobsDown)
                BallLobBurst(z);
            ballLobsDown.Clear();
        }

        readonly System.Collections.Generic.List<Zone> ballLobsDown = new System.Collections.Generic.List<Zone>();

        void BallLobBurst(Zone z)
        {
            Player p;
            Players.TryGetValue(z.Owner, out p);
            byte kind = (byte)z.Side;
            bool fire = kind == Defs.FireballShot, water = kind == Defs.WaterballShot;
            float dmg = (fire ? FireLobDmg : water ? WaterLobDmg : EarthLobDmg) * z.DmgMult;
            foreach (var e in FoesInCircle(z.Pos, z.Radius, by: z.Owner))
            {
                HurtEnemy(e, dmg, z.Owner);
                if (fire)
                {
                    e.BurnT = Math.Max(e.BurnT, FlameBurnTime + (p != null ? p.Stats.FireballBurnBonus : 0f));
                    e.BurnDps = Math.Max(e.BurnDps, FireballBurn * z.DmgMult * (p != null ? p.Stats.FireballBurnMult : 1f));
                    e.BurnBy = z.Owner;
                }
                else if (water)
                {
                    e.WetT = Math.Max(e.WetT, WaterLobWet);
                    if (!Heavy(e))
                        ShoveFrom(e, z.Pos, WaterLobShove);
                }
                else
                {
                    Stun(e, EarthLobStun * (e.Def.IsBoss ? 0.25f : e.Def.Heavy ? 0.5f : 1f));
                    e.Winding = false;  // a wind-up it was in starts over
                    Embrittle(e, z.Owner);
                }
            }
            BroadcastFx(FxKind.BallLobBurst, z.Pos, new V2(kind, 0f), Defs.BulletColor(kind), z.Radius, BallLobFxTime, fire ? Sfx.Explode : water ? Sfx.WaterballBurst : Sfx.StoneHit);
            PropBlast(z.Pos, z.Radius, z.Owner);
        }

        public const float BallLobFxTime = 1f;

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): hold until what it shoots at (or a pair of enemies) is within the throw, then let go on it.
        static bool BallBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.ballLobCd > 0f || v.ShootAt == null || v.ShootD > BallLobMax || g.ballLobT < 0f && (late || g.bowDraw >= 0f))
                return false;
            aimAt = v.ShootAt.Pos;
            return g.ballLobT < 0f || BallLobReach(g.ballLobT) < aimAt.DistanceTo(v.Me.Pos) && g.ballLobT < 1f;
        }
    }
}
