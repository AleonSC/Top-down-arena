using System;

namespace Arena
{
    /// The late Alts of the Soldier and Elementalist (hub LateAlts.cs), each over Msg.WeaponDash with its WeaponAlt kind:
    ///   - Burst SMG (WeaponAlt.SmgMode): switch between automatic and burst fire; its rules are in BurstSmg.cs.
    ///   - Radiant Orb, Supernova (WeaponAlt.Supernova): its rules are in Supernova.cs.
    ///   - Chain Light, Storm Rod (WeaponAlt.StormRod): a rod planted at the cursor (at most ChainRodMaxReach from you) for ChainRodTime;
    ///     while it stands, each Chain Light cast (KitWeapons.cs) also arcs from the rod's tip to the enemies within ChainRodReach of it,
    ///     sharing ChainRodShare of the cast's damage like the cone does (ChainRodArcs). Chain Light doesn't heal, so the rod doesn't either.
    ///     The look: FxKind.ChainRod for its life, and the arcs as Chain Light's own bolts (Game/ChainLightLooks.cs).
    /// Cooldowns run on the host clock (Player.*ReadyAt); your own screen keeps its own (*LocalCd) for the ring under you.
    public partial class Game
    {
        public const float ChainRodCd = 10f, ChainRodTime = 5f, ChainRodMaxReach = 400f, ChainRodReach = 200f, ChainRodShare = 0.5f, ChainRodTip = 34f;

        public static readonly Rgba ChainRodLight = new Rgba(1f, 0.93f, 0.6f);

        float smgSwitchLocalCd, chainRodLocalCd;  // your own game: until each is ready again
        public float ChainRodLocalCd => chainRodLocalCd;

        bool LocalSoldierElementAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt)
        {
            smgSwitchLocalCd = Math.Max(0f, smgSwitchLocalCd - dt);
            supernovaLocalCd = Math.Max(0f, supernovaLocalCd - dt);
            chainRodLocalCd = Math.Max(0f, chainRodLocalCd - dt);
            if (!pressed)
                return false;
            byte kind;
            switch (me.Weapon.Id)
            {
                case WeaponId.BurstSmg:
                    if (smgSwitchLocalCd > 0f) return false;
                    smgSwitchLocalCd = SmgSwitchCd;
                    kind = WeaponAlt.SmgMode;  // (BurstSmg.cs)
                    break;
                case WeaponId.RadiantOrb:
                    if (supernovaLocalCd > 0f) return false;
                    supernovaLocalCd = SupernovaCd;
                    kind = WeaponAlt.Supernova;  // (Supernova.cs)
                    break;
                case WeaponId.ChainLight:
                    if (chainRodLocalCd > 0f) return false;
                    chainRodLocalCd = ChainRodCd;
                    kind = WeaponAlt.StormRod;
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
                case WeaponAlt.SmgMode: HostSmgMode(p); return true;
                case WeaponAlt.Supernova: HostSupernova(p, target); return true;
                case WeaponAlt.StormRod: HostStormRod(p, target); return true;
            }
            return false;
        }

        bool AltBlocked(Player p, WeaponId id, float readyAt) => p.Weapon.Id != id || p.Downed || p.StunT > 0f || hostClock < readyAt || State == MatchState.GameOver;

        // --- Chain Light: Storm Rod ------------------------------------------------------------------------------

        void HostStormRod(Player p, V2 target)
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
                if (p.ChainRodT > 0f)
                    p.ChainRodT = Math.Max(0f, p.ChainRodT - dt);
            }
            TickSupernovas(dt);  // (Supernova.cs)
        }

        public float SoldierElementAltCd(WeaponId id) =>
            id == WeaponId.RadiantOrb ? supernovaLocalCd / SupernovaCd : id == WeaponId.ChainLight ? chainRodLocalCd / ChainRodCd : 0f;

        public static Rgba? SoldierElementAltColor(WeaponId id) =>
            id == WeaponId.RadiantOrb ? Defs.BulletColor(Defs.HolyShot) : id == WeaponId.ChainLight ? ChainRodLight : (Rgba?)null;
    }

    public partial class Player
    {
        public float ChainRodReadyAt;  // host: when the Storm Rod is ready again, on the host clock (SoldierElementAlts.cs)
        public float ChainRodT;                // host: the Storm Rod standing
        public V2 ChainRodPos;                 // host: where it stands
    }
}
