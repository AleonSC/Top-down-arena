using System;

namespace Arena
{
    /// The late Alts of the Soldier and Elementalist (hub LateAlts.cs), each over Msg.WeaponDash with its WeaponAlt kind:
    ///   - Burst SMG, Mag Dump (WeaponAlt.MagDump): the gun jumps to full spin (tightest spray, +SmgSpinDamage) and for MagDumpTime fires
    ///     on its own at twice its rate (its fire cooldown runs down twice as fast), then overheats: no Fire for SmgOverheatTime. Host:
    ///     Player.MagDumpT / SmgHeatT; the look: FxKind.MagDump and FxKind.SmgOverheat (Radius = the gunner's id; Game/SmgDumpLook.cs).
    ///   - Radiant Orb, Flare (WeaponAlt.Flare): the orb (where it is, or at your cursor within its reach when it isn't out) bursts:
    ///     FlareDmg and a FlareStun stun (not bosses) and a dazzle to enemies within FlareRadius, FlareHeal to allies there; the orb is
    ///     gone for FlareReform (TickRadiantOrb waits on Player.FlareGoneT). The look: FxKind.RadiantFlare (Game/RadiantOrbLooks.cs).
    ///   - Chain Light, Lightning Rod (WeaponAlt.LightningRod): a rod planted at the cursor (at most ChainRodMaxReach from you) for ChainRodTime;
    ///     while it stands, each Chain Light cast (KitWeapons.cs) also arcs from the rod's tip to the enemies within ChainRodReach of it,
    ///     sharing ChainRodShare of the cast's damage like the cone does (ChainRodArcs). Chain Light doesn't heal, so the rod doesn't either.
    ///     The look: FxKind.ChainRod for its life, and the arcs as Chain Light's own bolts (Game/ChainLightLooks.cs).
    /// Cooldowns run on the host clock (Player.*ReadyAt); your own screen keeps its own (*LocalCd) for the ring under you.
    public partial class Game
    {
        public const float MagDumpCd = 8f, MagDumpTime = 1f, SmgOverheatTime = 1.5f;
        public const float FlareCd = 6f, FlareRadius = 120f, FlareDmg = 30f, FlareHeal = 20f, FlareStun = 0.6f, FlareReform = 1f, FlareFxTime = 0.7f;
        public const float ChainRodCd = 10f, ChainRodTime = 5f, ChainRodMaxReach = 400f, ChainRodReach = 200f, ChainRodShare = 0.5f, ChainRodTip = 34f;

        public static readonly Rgba SmgHeat = new Rgba(1f, 0.6f, 0.25f), ChainRodLight = new Rgba(1f, 0.93f, 0.6f);

        float magDumpLocalCd, flareLocalCd, chainRodLocalCd;  // your own game: until each is ready again
        public float MagDumpLocalCd => magDumpLocalCd;
        public float FlareLocalCd => flareLocalCd;
        public float ChainRodLocalCd => chainRodLocalCd;

        bool LocalSoldierElementAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt)
        {
            magDumpLocalCd = Math.Max(0f, magDumpLocalCd - dt);
            flareLocalCd = Math.Max(0f, flareLocalCd - dt);
            chainRodLocalCd = Math.Max(0f, chainRodLocalCd - dt);
            if (!pressed)
                return false;
            byte kind;
            switch (me.Weapon.Id)
            {
                case WeaponId.BurstSmg:
                    if (magDumpLocalCd > 0f) return false;
                    magDumpLocalCd = MagDumpCd;
                    kind = WeaponAlt.MagDump;
                    break;
                case WeaponId.RadiantOrb:
                    if (flareLocalCd > 0f) return false;
                    flareLocalCd = FlareCd;
                    kind = WeaponAlt.Flare;
                    break;
                case WeaponId.ChainLight:
                    if (chainRodLocalCd > 0f) return false;
                    chainRodLocalCd = ChainRodCd;
                    kind = WeaponAlt.LightningRod;
                    break;
                default:
                    return false;
            }
            SendWeaponAlt(kind, aimAt);  // (FlameStream.cs: Msg.WeaponDash, or straight in on the host)
            return true;
        }

        bool HostSoldierElementAlts(Player p, int kind, V2 target)
        {
            switch (kind)
            {
                case WeaponAlt.MagDump: HostMagDump(p); return true;
                case WeaponAlt.Flare: HostFlare(p, target); return true;
                case WeaponAlt.LightningRod: HostLightningRod(p, target); return true;
            }
            return false;
        }

        bool AltBlocked(Player p, WeaponId id, float readyAt) => p.Weapon.Id != id || p.Downed || p.StunT > 0f || hostClock < readyAt || State == MatchState.GameOver;

        // --- Burst SMG: Mag Dump -------------------------------------------------------------------------------------

        void HostMagDump(Player p)
        {
            if (AltBlocked(p, WeaponId.BurstSmg, p.MagDumpReadyAt) || p.SmgHeatT > 0f)
                return;
            p.MagDumpReadyAt = hostClock + MagDumpCd;
            p.MagDumpT = MagDumpTime;
            p.SpinUp = 1f;
            p.FireCd = 0f;
            BroadcastFx(FxKind.MagDump, p.Pos, p.Pos + V2.FromAngle(p.Aim) * 30f, SmgHeat, p.Id, MagDumpTime, Sfx.DtSpool);
        }

        /// Host, every tick, after the players' tick: the dump holds the trigger at full spin with its fire cooldown running down
        /// twice as fast; the overheat keeps it from firing and lets the barrels spin down.
        void TickMagDump(Player p, float dt)
        {
            if (p.MagDumpT <= 0f && p.SmgHeatT <= 0f)
                return;
            if (p.Weapon.Id != WeaponId.BurstSmg || p.Downed)
            {
                p.MagDumpT = p.SmgHeatT = 0f;
                return;
            }
            if (p.MagDumpT > 0f)
            {
                p.SpinUp = 1f;
                p.FireCd -= dt;  // (with the players' tick's own: twice the rate)
                if (p.FireCd <= 0f && !p.ParryActive && State != MatchState.GameOver)
                {
                    p.FireCd = p.Weapon.FireInterval / FireRate(p);  // it empties on its own, trigger or not
                    FirePlayer(p);
                }
                if ((p.MagDumpT -= dt) <= 0f)
                {
                    p.MagDumpT = 0f;
                    p.SmgHeatT = SmgOverheatTime;
                    BroadcastFx(FxKind.SmgOverheat, p.Pos, p.Pos + V2.FromAngle(p.Aim) * 30f, SmgHeat, p.Id, SmgOverheatTime, Sfx.DtHeat);
                }
                return;
            }
            p.SmgHeatT = Math.Max(0f, p.SmgHeatT - dt);
            p.FireCd = Math.Max(p.FireCd, p.SmgHeatT + dt);  // no Fire while it's hot
            p.SpinUp = Math.Max(0f, p.SpinUp - dt * 2.5f);  // the barrels wind down (TickSpinUp would hold them up while you hold Fire)
        }

        static bool BurstSmgBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return !late && v.ShootAt != null && v.ShootD < 260f && g.Tap(g.MagDumpLocalCd <= 0f && (v.Near >= 3 || v.ShootAt.Def.IsBoss), 1f);
        }

        // --- Radiant Orb: Flare --------------------------------------------------------------------------------------

        void HostFlare(Player p, V2 target)
        {
            if (AltBlocked(p, WeaponId.RadiantOrb, p.FlareReadyAt))
                return;
            p.FlareReadyAt = hostClock + FlareCd;
            V2 at = p.RadiantOn ? p.RadiantPos : RadiantGoal(p, target);
            float r = FlareRadius * AreaMult(p), dmg = FlareDmg * p.Stats.DmgMult;
            p.RadiantOn = false;
            p.FlareGoneT = FlareReform;
            BroadcastFx(FxKind.RadiantFlare, at, p.Pos, Defs.BulletColor(Defs.HolyShot), r, FlareFxTime, Sfx.LightRadiant);
            bool hit = false;
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                hit = true;
                Dazzle(e);  // light (Dazzled.cs)
                HurtEnemy(e, dmg, p.Id);
                if (!e.Def.IsBoss)
                    Stun(e, FlareStun);  // blinded for a moment: the daze stars (Daze.cs)
            }
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Pos.WithinReach(at, r + q.Def.BodyR))
                    Heal(q, FlareHeal * p.Stats.DmgMult * p.Stats.OrbHealMult2, p);
            p.Run.ShotsFired++;
            if (hit)
                p.Run.ShotsHit++;
        }

        /// TickRadiantOrb: the orb can't be cast again until it has reformed after a Flare.
        static bool FlareGone(Player p) => p.FlareGoneT > 0f;

        static bool RadiantOrbBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            return !late && me.RadiantOn && g.Tap(g.FlareLocalCd <= 0f && (g.EnemiesNear(me.RadiantPos, FlareRadius) >= 2 || v.ShootAt != null && v.ShootAt.Def.IsBoss && v.ShootAt.Pos.CloserThan(me.RadiantPos, FlareRadius)), 1f);
        }

        // --- Chain Light: Lightning Rod ------------------------------------------------------------------------------

        void HostLightningRod(Player p, V2 target)
        {
            if (AltBlocked(p, WeaponId.ChainLight, p.ChainRodReadyAt))
                return;
            p.ChainRodReadyAt = hostClock + ChainRodCd;
            p.ChainRodPos = ClampToArena(p.Pos + (target - p.Pos).LimitLength(ChainRodMaxReach), 12f);
            p.ChainRodT = ChainRodTime;
            BroadcastFx(FxKind.ChainRod, p.ChainRodPos, p.Pos, ChainRodLight, ChainRodReachOf(p), ChainRodTime, Sfx.HammerThunder);
        }

        public static float ChainRodReachOf(Player p) => ChainRodReach * AreaMult(p);

        /// Where a rod's arcs leave from: the crystal on its tip.
        public static V2 ChainRodTipOf(V2 rod) => rod + new V2(0f, -ChainRodTip);

        /// Host, from a Chain Light cast (KitWeapons.cs): the rod arcs to the enemies near it, sharing ChainRodShare of the cast's damage.
        void ChainRodArcs(Player p, float total)
        {
            if (p.ChainRodT <= 0f)
                return;
            float reach = ChainRodReachOf(p);
            V2 tip = ChainRodTipOf(p.ChainRodPos);
            var hits = chainRodScratch;
            hits.Clear();
            foreach (var e in FoesInCircle(p.ChainRodPos, reach, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                if (BlocksShot(e, p.ChainRodPos))
                    WearShield(e, total * ChainRodShare);
                else
                    hits.Add(e);
            }
            if (hits.Count == 0)
                return;
            float share = total * ChainRodShare / hits.Count;
            var light = Defs.BulletColor(Defs.HolyShot);
            bool first = true;
            foreach (var e in hits)
            {
                Dazzle(e);
                HurtEnemy(e, share, p.Id);
                ModHit(e, p.Id, share, Defs.HolyShot, (e.Pos - p.ChainRodPos).Normalized());
                BroadcastFx(FxKind.Bolt, tip, e.Pos, light, 0f, 0.2f, first ? Sfx.ChainLightArc : Sfx.None);  // drawn as Chain Light's beams
                first = false;
            }
        }

        readonly System.Collections.Generic.List<Enemy> chainRodScratch = new System.Collections.Generic.List<Enemy>();

        static bool ChainLightBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || e.Pos.DistanceTo(v.Me.Pos) > ChainRodMaxReach || !g.Tap(g.ChainRodLocalCd <= 0f && g.EnemiesNear(e.Pos, ChainRodReach) >= 3, 1f))
                return false;
            aimAt = e.Pos;  // the rod in the middle of the pack
            return true;
        }

        /// The lobby preview (ShowcaseAlt.cs): ALT FIRE never pulls the trigger, so the rod's preview casts Chain Light itself.
        public void ShowcaseChainLight(Player p)
        {
            if (p.FireCd > 0f || p.Weapon.Id != WeaponId.ChainLight)
                return;
            p.FireCd = p.Weapon.FireInterval / FireRate(p);
            FirePlayer(p);
        }

        // --- the hub's hooks -------------------------------------------------------------------------------------------

        void TickSoldierElementAlts(float dt)
        {
            foreach (var p in Players.Values)
            {
                TickMagDump(p, dt);
                if (p.FlareGoneT > 0f)
                    p.FlareGoneT = Math.Max(0f, p.FlareGoneT - dt);
                if (p.ChainRodT > 0f)
                    p.ChainRodT = Math.Max(0f, p.ChainRodT - dt);
            }
        }

        public float SoldierElementAltCd(WeaponId id) =>
            id == WeaponId.BurstSmg ? magDumpLocalCd / MagDumpCd : id == WeaponId.RadiantOrb ? flareLocalCd / FlareCd : id == WeaponId.ChainLight ? chainRodLocalCd / ChainRodCd : 0f;

        public static Rgba? SoldierElementAltColor(WeaponId id) =>
            id == WeaponId.BurstSmg ? SmgHeat : id == WeaponId.RadiantOrb ? Defs.BulletColor(Defs.HolyShot) : id == WeaponId.ChainLight ? ChainRodLight : (Rgba?)null;
    }

    public partial class Player
    {
        public float MagDumpReadyAt, FlareReadyAt, ChainRodReadyAt;  // host: when each Alt is ready again, on the host clock (SoldierElementAlts.cs)
        public float MagDumpT, SmgHeatT;  // host: the Burst SMG's Mag Dump running, then its overheat
        public float FlareGoneT;          // host: the Radiant Orb reforming after a Flare
        public float ChainRodT;                // host: the Lightning Rod standing
        public V2 ChainRodPos;                 // host: where it stands
    }
}
