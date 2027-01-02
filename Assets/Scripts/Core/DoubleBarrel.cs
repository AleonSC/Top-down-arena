using System;

namespace Arena
{
    /// The Soldier DPS's Double Barrel (the DPS weapon on the lobby's 4th key; Docs/DoubleBarrelRework.md): a side-by-side shotgun.
    ///   Fire: one barrel, then the other DbInterval later (DbPellets pellets of DbDamage each, in a tight random cone). A pellet pierces
    ///     DbPierce enemies and does less the farther it has flown: full to DbFull px, falling to DbMinMult at DbReach.
    ///   Two shells (Player.DbUsed counts the spent ones), then a break-open reload of DbReloadTime (Player.DbReload counts it down; it
    ///     speeds up with fire rate). The gun snaps shut DbSnapAt of the way through it.
    ///   Snap Shut: Fire pressed anew right on the snap (DbWindow) skips the rest: both barrels are loaded with dragon's breath (Player.DbHot),
    ///     whose hits burn, and the first goes off at once. Pressed too early, that reload has no second try. Your own game judges the press
    ///     (LocalSnap) and sends Msg.WeaponDash (WeaponAlt.Snap), so lag never costs you one.
    ///   Alt: Both Barrels (BothBarrels.cs).
    ///   Extra projectiles add DbExtraPellets a barrel. Player.DbBarrel is the barrel that fires next (0 left, 1 right): replicated, as are
    ///   DbUsed, DbReload and DbHot, for the look (Game/DoubleBarrelLook.cs, Game/Views/Models/DoubleBarrelMoves.cs).
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef DoubleBarrelDef() => new WeaponDef
        {
            Damage = 10f, FireInterval = 0.32f, Speed = 900f, Life = 0.5f, BotRange = 200f,
            Id = WeaponId.DoubleBarrel, Kit = Kit.Soldier, Role = Role.Dps, Choice = 3, Sound = Sfx.DoubleBarrelShot,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireDoubleBarrel(p, aim, dmg, extra),
            BotAlt = DoubleBarrelBotAlt,
            Name = "Double Barrel",
            Desc = "Primary Fire: A two-shell shotgun, strongest up close. Press again right as it snaps shut to load two shells that burn.\n\nAlternative Fire: Fire both barrels at once. Everyone in front is thrown back and you slide away.",
            ExtraDesc = "+4 pellets a barrel, and Both Barrels hits 25% harder",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef DoubleBarrelCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.DoubleBarrel }, MaxStacks = 2, Name = "Quick Loader", Desc = "The Double Barrel reloads 25% faster, and its pellets keep full damage 30% farther",
            Apply = s => { s.DbReloadMult *= 0.75f; s.DbFullMult += 0.3f; } };

        public const int DbPellets = 9, DbExtraPellets = 4, DbPierce = 2, DbShells = 2;
        public const float DbFull = 140f, DbReach = 400f, DbMinMult = 0.35f, DbCone = 0.13f, DbInterval = 0.32f, DbReloadTime = 1f, DbBarrelGap = 5f;
        public const float DbSnapAt = 0.74f;                       // of the reload: the gun snaps shut
        public const float DbEarly = 0.1f, DbLate = 0.16f;         // of the reload, before and after it: a press that counts...
        public const float DbEarlyMin = 0.07f, DbLateMin = 0.13f;  // ...but never less than this many seconds, however fast it loads
        public const float DbGrace = 0.2f;                         // of the reload, from its start: a press here is the last shot's, not a try
        public const float DbLenient = 0.35f;                      // host: how far off (s, or of the reload) its own clock may be from yours
        public const float DbBurnTime = 2.5f, DbBurnDps = 15f, DbBreathFx = 0.5f;

        /// How much of a pellet's damage is left after it has flown `d` px.
        public static float DbFalloff(float d, float full = DbFull) => d <= full ? 1f : Math.Max(DbMinMult, 1f - (d - full) / Math.Max(1f, DbReach - full) * (1f - DbMinMult));

        /// Where this player's pellets stop doing full damage (Quick Loader pushes it out).
        public static float DbFullOf(Player p) => DbFull * (p != null ? p.Stats.DbFullMult : 1f);

        float RangeMult(Bullet b) => b.FallOrigin.IsZero ? 1f : DbFalloff(b.Pos.DistanceTo(b.FallOrigin), DbFullOf(PlayerOrNull(b.Owner)));

        /// How far through the reload the gun is, 0 to 1; under 0: not reloading.
        public static float DbReloadU(Player p) => p.DbReload > 0f ? MathX.Clamp01(1f - p.DbReload / (DbReloadTime * p.Stats.DbReloadMult)) : -1f;

        /// Seconds this player's reload takes.
        public static float DbReloadSecs(Player p) => DbReloadTime * p.Stats.DbReloadMult / Math.Max(0.1f, p.Stats.FireRateMult);

        /// When a press counts as on the snap, as parts of the reload.
        public static void DbWindow(Player p, out float from, out float to)
        {
            float secs = DbReloadSecs(p);
            from = DbSnapAt - Math.Min(0.35f, Math.Max(DbEarly, DbEarlyMin / secs));
            to = Math.Min(1f, DbSnapAt + Math.Max(DbLate, DbLateMin / secs));
        }

        /// Host, every tick the Double Barrel is out: the reload, and the trigger.
        void TickDoubleBarrel(Player p, float dt)
        {
            if (p.DbAlt > 0f)
                return;  // (both barrels: BothBarrels.cs)
            p.DbShut += dt;
            if (p.DbReload > 0f)
            {
                p.DbReload -= dt * p.Stats.FireRateMult;
                if (p.DbReload <= 0f)
                {
                    DbLoaded(p);
                    Sounds.Add(Sfx.TankShellLoad);
                }
                return;
            }
            if (p.DbUsed >= DbShells)
            {
                DbStartReload(p);
                return;
            }
            if (p.ParryActive)
                p.DbAsked = false;
            if ((p.Firing || p.DbAsked) && !p.ParryActive && !p.RepelPull && p.FireCd <= 0f && State != MatchState.GameOver)
            {
                p.DbAsked = false;
                p.FireCd = DbInterval / FireRate(p);
                FirePlayer(p);  // (FireVolley: FireDoubleBarrel, once more for each Barrage copy)
                p.DbUsed++;
                p.DbBarrel = 1 - p.DbBarrel;
                p.DbShot = (byte)(p.DbShot + 1);  // (the look counts shots by this)
                p.DbHot = (byte)Math.Max(0, p.DbHot - 1);
                if (p.DbUsed >= DbShells)
                    DbStartReload(p);
            }
        }

        static void DbStartReload(Player p)
        {
            p.DbReload = DbReloadTime * p.Stats.DbReloadMult;  // (Quick Loader: faster)
            p.DbHot = 0;
        }

        /// Shut, with two shells in it.
        static void DbLoaded(Player p)
        {
            p.DbReload = p.DbShut = 0f;
            p.DbUsed = p.DbBarrel = 0;
        }

        /// One barrel (FireVolley): the pellets, and the dragon's breath when that is what's in it.
        void FireDoubleBarrel(Player p, float aim, float dmg, int extra)
        {
            var w = p.Weapon;
            V2.Axes(aim, out V2 dir, out V2 side);
            V2 muzzle = p.Pos + dir * (p.Def.BodyR + 12f) + side * ((p.DbBarrel == 0 ? -1f : 1f) * DbBarrelGap);
            bool hot = p.DbHot > 0;
            for (int i = 0, n = DbPellets + DbExtraPellets * extra; i < n; i++)
            {
                float a = aim + (i == 0 ? 0f : (Rand(-1f, 1f) + Rand(-1f, 1f)) * 0.5f * DbCone);
                var b = SpawnBullet(Defs.DpsShot, muzzle, V2.FromAngle(a) * w.Speed * Rand(0.94f, 1.06f), 0f, w.Life, w.Damage * dmg, p.Id);
                b.Pierce += DbPierce;
                b.Bolts = true;  // it pierces: Ricochet flings bounce bolts off it
                b.FallOrigin = muzzle;
                b.Breath = hot;
            }
            if (hot)  // (Radius = their id)
                BroadcastFx(FxKind.DragonBreath, muzzle, muzzle + dir * (DbReach * 0.6f), DbBreathColor, p.Id, DbBreathFx, Sfx.DragonBreath);
        }

        public static readonly Rgba DbBreathColor = new Rgba(1f, 0.55f, 0.14f);

        /// Host: a dragon's breath pellet hit an enemy (Combat.cs): it burns.
        void DragonBreathHit(Bullet b, Enemy e)
        {
            Player p;
            if (!Players.TryGetValue(b.Owner, out p))
                return;
            e.BurnT = Math.Max(e.BurnT, DbBurnTime);
            e.BurnDps = Math.Max(e.BurnDps, DbBurnDps * p.Stats.DmgMult);
            e.BurnBy = p.Id;
            Cauterize(e, p.Id);  // fire on a bleed (Cauterize.cs)
        }

        /// Host: a player's own game says they pressed Fire right on the snap. Its reload may have run a little ahead of what they saw.
        void HostSnap(Player p)
        {
            if (p.Weapon.Id != WeaponId.DoubleBarrel || p.Downed || p.StunT > 0f || p.DbAlt > 0f || p.DbHot > 0 || State == MatchState.GameOver)
                return;
            float u = DbReloadU(p);
            if (u >= DbSnapAt - DbLenient)
            {
                DbLoaded(p);
                p.FireCd = 0f;
            }
            else if (u >= 0f || p.DbShut > DbLenient || p.DbUsed >= DbShells)
                return;
            p.DbHot = (byte)(DbShells - p.DbUsed);
            p.DbAsked = true;
            Sounds.Add(Sfx.DoubleBarrelSnap);
        }

        // --- Your own game: the press on the snap ---

        float dbU = -1f;         // how far through your reload you see it (0 to 1; under 0: not reloading)
        bool dbFireWas;
        int dbLoads;             // reloads begun (a bot's luck with each)
        byte dbTry;              // this reload's press: DbNoTry, DbMissed, DbSnapped

        public const byte DbNoTry = 0, DbMissed = 1, DbSnapped = 2;

        /// Your own reload as your screen shows it, 0 to 1 (under 0: none), and how this one's press went.
        public float DbSeen => dbU;
        public byte DbTry => dbTry;

        /// Every tick (Game.cs), after the Alt. `firing`: Fire is down.
        void LocalSnap(Player me, bool firing, float dt)
        {
            bool pressed = firing && !dbFireWas;
            dbFireWas = firing;
            float u = me.Weapon.Id == WeaponId.DoubleBarrel && !me.Downed ? DbReloadU(me) : -1f;
            if (u < 0f)
            {
                dbU = -1f;
                dbTry = DbNoTry;
                return;
            }
            float was = dbU;
            if (was < 0f || u < was - 0.4f)  // (a new one)
            {
                dbU = was = u;
                dbTry = DbNoTry;
                dbLoads++;
            }
            else  // it runs on by itself between snapshots
                dbU = IsHost ? u : Math.Min(1f, was + dt / DbReloadSecs(me) + (u - was) * Math.Min(1f, 4f * dt));
            if (dbTry != DbNoTry || me.StunT > 0f || me.Parrying)
                return;
            if (Bot || ShowcaseMode)
                pressed = firing && was < DbSnapAt && dbU >= DbSnapAt && (ShowcaseMode || dbLoads * 7 % 10 < DbBotSnaps);  // (they hold Fire: they time it instead)
            if (!pressed || dbU < DbGrace)
                return;
            float from, to;
            DbWindow(me, out from, out to);
            dbTry = dbU >= from && dbU <= to ? DbSnapped : dbU < from ? DbMissed : dbTry;
            if (dbTry != DbSnapped)
                return;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Snap, me.AimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Snap);
                w.Write(me.AimAt);
                session.SendToHost(Proto.End(w));
            }
        }

        const int DbBotSnaps = 6;  // reloads in 10 a bot times right

        // --- Network: the player's Double Barrel fields (SyncPlayer) ---

        void SyncDoubleBarrel(NetSync s, Player p)
        {
            s.Byte(ref p.DbUsed);
            s.Byte(ref p.DbBarrel);
            s.Byte(ref p.DbShot);
            s.Float(ref p.DbReload);
            s.Byte(ref p.DbHot);
            s.Float(ref p.DbAlt);
            s.Float(ref p.DbAltCd);
        }
    }

    public partial class Player
    {
        public int DbUsed, DbBarrel, DbShot;  // Double Barrel: shells spent, the barrel that fires next, shots fired (replicated; DoubleBarrel.cs)
        public float DbReload;                // Double Barrel: reload time left (replicated)
        public byte DbHot;                    // Double Barrel: dragon's breath shells left (replicated)
        public float DbAlt, DbAltCd;          // Double Barrel: s of Both Barrels left, and until the next (replicated; BothBarrels.cs)
        public float DbShut = 9f;             // host: s since the gun last shut
        public bool DbAsked;                  // host: a press on the snap: it fires, let go of or not
    }
}
