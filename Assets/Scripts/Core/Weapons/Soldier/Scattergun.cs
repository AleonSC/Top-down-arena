using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Soldier's Scattergun (Docs/ScattergunRework.md).
    ///   Fire, Slamfire: held, every blast comes sooner than the last (ScatGap, s, shorter with a higher fire rate). The sixth is the big one: ScatSlamPellets
    ///     pellets in a wider cone, and whoever they hit is thrown back (ScatSlamKnock) and stunned; then two shells are thumbed in (the last of ScatGap).
    ///     Not firing (let go, parrying), the pace falls back a blast every ScatCool s. Pellets that hit within ScatterClose do double and shove (PointBlankMult).
    ///   Alt, Skeet: ScatShellMax shock grenades (Player.ScatShells) that load back over time, one every ScatRegen s (Player.ScatCharge is the percent toward the
    ///     next). Each press tosses one up over your cursor (ZoneKind.ShockGrenade, up to ScatLobRange px out) and ScatFlight later you shoot it out of the air:
    ///     every enemy within ScatShockRadius takes ScatShockDamage and is stunned ScatStun s (ScatBossStun on bosses). The zone lingers ScatShockLinger s for
    ///     the lightning. The gun is busy with it until ScatShotRest after the shot.
    /// Replicated: ScatBlast (the last blast's number, 1-6) and ScatSeq (rises with each), ScatShells, ScatCharge. The moves are drawn in
    /// Game/Views/Models/ScatterMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef ScattergunDef() => new WeaponDef
        {
            Damage = 4.5f, FireInterval = 0.45f, Speed = 520f, Life = 0.5f, BotRange = 210f,
            Id = WeaponId.Scattergun, Kit = Kit.Soldier, Role = Role.Tank, Choice = 0, Sound = Sfx.ShotShotgun,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireScattergun(p, aim, muzzle, dmg, extra),
            BotAlt = ScattergunBotAlt,
            Name = "Scattergun",
            Desc = "Primary Fire: Slamfire. Hold it: each blast comes sooner than the last, and the sixth throws them back. Brutal up close.\n\nAlternative Fire: Skeet. Toss up a shock grenade and shoot it over their heads: lightning stuns everyone under it.",
            ExtraDesc = "+2 pellets (the sixth blast +4) and a 15% tighter cone",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef ScattergunCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Scattergun }, MaxStacks = 2, Name = "Point Blank", Desc = "The Scattergun's close-range double damage reaches 30% farther, and its shove is 30% harder",
            Apply = s => { s.PointBlankReachMult += 0.3f; s.ScatterShoveMult += 0.3f; } };

        /// Scattergun: pellets that hit within ScatterClose of you (to the enemy's edge) do double and shove it back.
        public const float ScatterClose = 120f, ScatterPointBlank = 2f, ScatterShove = 4f;

        public const int ScatBlasts = 6;
        public static readonly float[] ScatGap = { 0.38f, 0.32f, 0.25f, 0.2f, 0.42f, 1.13f };  // s after each blast until the next (after the sixth: the reload)
        public static readonly float[] ScatLoadAt = { 0.61f, 0.33f };  // s before the reload is done: a shell goes in
        public const float ScatCool = 0.4f;
        public const int ScatPellets = 5, ScatSlamPellets = 11;
        public const float ScatCone = 0.52f, ScatSlamCone = 0.72f;     // radians across
        public const float ScatSlamKnock = 90f, ScatSlamFar = 215f, ScatSlamAir = 0.45f, ScatSlamStun = 0.8f, ScatSlamFx = 0.55f;  // (the shove: half as far at ScatSlamFar px)

        public const int ScatShellMax = 3;
        public const float ScatDumpCd = 0.85f, ScatRegen = 5f, ScatFlight = 0.6f, ScatShockLinger = 0.75f, ScatLobRange = 380f, ScatShotRest = 0.2f;
        public const float ScatShockRadius = 150f, ScatShockDamage = 40f, ScatStun = 1.8f, ScatBossStun = 0.7f;
        public static readonly Rgba ShockColor = new Rgba(0.45f, 0.85f, 1f);

        bool scatSlam;  // the blast leaving the gun now is a sixth

        /// Host, every tick (the fire loop in Game.cs): Slamfire.
        void TickScattergun(Player p, float dt)
        {
            if (p.ScatBlast == ScatBlasts && p.ScatLoad < ScatLoadAt.Length && p.FireCd <= ScatLoadAt[p.ScatLoad] / FireRate(p))
            {
                p.ScatLoad++;
                BroadcastSound(Sfx.TankShellLoad);  // thumbed in
            }
            if (!p.Firing || p.ParryActive)
            {
                p.ScatIdle += dt;
                if (p.ScatStep > 0 && p.ScatIdle >= ScatCool)
                {
                    p.ScatIdle -= ScatCool;
                    p.ScatStep--;
                }
                return;
            }
            p.ScatIdle = 0f;
            if (p.FireCd > 0f || State == MatchState.GameOver)
                return;
            int n = p.ScatStep;
            p.ScatStep = (n + 1) % ScatBlasts;
            p.ScatBlast = (byte)(n + 1);
            p.ScatSeq++;
            p.ScatLoad = 0;
            p.FireCd = ScatGap[n] / FireRate(p);
            scatSlam = n == ScatBlasts - 1;
            if (scatSlam)
                p.ScatSlammed.Clear();
            FirePlayer(p);
            if (scatSlam)
                BroadcastSound(Sfx.DoubleBarrelShot);  // (over the shotgun's own crack)
            scatSlam = false;
        }

        /// The Scattergun is put away, or you're down: the next string starts from the first blast.
        void ResetScattergun(Player p)
        {
            p.ScatStep = 0;
            p.ScatBlast = 0;
            p.ScatIdle = 0f;
        }

        /// One blast (WeaponDef.Fire): +2 pellets (the big one +4) and a 15% tighter cone per extra projectile.
        void FireScattergun(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            int n = scatSlam ? ScatSlamPellets + 4 * extra : ScatPellets + 2 * extra;
            float cone = (scatSlam ? ScatSlamCone : ScatCone) * (float)Math.Pow(0.85, extra);
            for (int i = 0; i < n; i++)
            {
                var b = SpawnBullet(Defs.TankShot, muzzle, V2.FromAngle(aim + (i / (n - 1f) - 0.5f) * cone) * w.Speed, 0f, w.Life, w.Damage * dmg, p.Id);
                b.PointBlank = true;
                b.Slam = scatSlam;
            }
        }

        /// A pellet of the sixth blast hit `e`: the first one to reach it throws it back.
        void ScatterSlam(Player p, Bullet b, Enemy e)
        {
            if (!p.ScatSlammed.Add(e.Id))
                return;
            V2 away = AwayFrom(e.Pos, p.Pos, b.Vel.Normalized());
            BroadcastFx(FxKind.ScatterSlam, e.Pos - away * (e.Radius * 0.6f), new V2(p.Id, 0f), ScatGold, away.Angle, ScatSlamFx, Sfx.None);
            float far = MathX.Clamp01((p.Pos.DistanceTo(e.Pos) - e.Radius) / ScatSlamFar);
            PushFoe(e, away * (ScatSlamKnock * p.Stats.ScatterShoveMult * (1f - 0.5f * far)));
            if (Heavy(e))
                return;
            Launch(e, ScatSlamAir);
            Stun(e, ScatSlamStun);
        }

        static readonly Rgba ScatGold = new Rgba(1f, 0.76f, 0.24f);

        /// Host: Skeet. Tossed up over the cursor; it's shot ScatFlight later (TickTankAlts).
        void HostSkeet(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.Scattergun || p.StunT > 0f || p.ScatShells == 0 || p.ScatCd > 0f || State == MatchState.GameOver)
                return;
            V2 at = TankAltLanding(p, aimAt, ScatLobRange);
            var z = AddZone(ZoneKind.ShockGrenade, p, at, ScatShockRadius * AreaMult(p), ScatFlight + ScatShockLinger);
            z.Aim = (at - p.Pos).Angle;
            p.ScatShells--;
            p.ScatCd = ScatDumpCd;
            p.FireCd = Math.Max(p.FireCd, ScatFlight + ScatShotRest);
            BroadcastSound(Sfx.TankGasLaunch);  // (the toss)
        }

        /// Host: the grenade is shot: damage and a stun for everyone under it.
        void ShockGrenadeBurst(Zone z)
        {
            foreach (var e in FoesInCircle(z.Pos, z.Radius, by: z.Owner))
            {
                BroadcastFx(FxKind.Bolt, z.Pos, e.Pos, ShockColor, 0f, 0.25f, Sfx.None);
                HurtEnemy(e, ScatShockDamage * z.DmgMult, z.Owner);
                Charge(e, z.Owner);  // Charged.cs
                if (e.Hp > 0f)
                    Stun(e, e.Def.IsBoss ? ScatBossStun : ScatStun);
            }
            if (Players.TryGetValue(z.Owner, out var p))
                BroadcastFx(FxKind.Skeet, p.Pos + (z.Pos - p.Pos).Normalized() * p.Def.BodyR, z.Pos, ShockColor, p.Id * 10 + 1, 0.45f, Sfx.TankDouble);  // the shot
            BroadcastFx(FxKind.Ring, z.Pos, ShockColor, z.Radius, 0.35f, Sfx.TankMineBurst);
        }

        /// Host, every tick (TickTankAlts): the grenades loading back; full again once the gun is put away.
        void LoadScattergun(Player p, float dt)
        {
            p.ScatCd = Math.Max(0f, p.ScatCd - dt);
            if (p.Weapon.Id != WeaponId.Scattergun)
                p.ScatShells = ScatShellMax;
            if (p.ScatShells >= ScatShellMax)
            {
                p.ScatCharge = 0;
                p.ScatAcc = 0f;
                return;
            }
            p.ScatAcc += dt / ScatRegen * 100f;  // percent toward the next grenade
            if (p.ScatAcc >= 100f)
            {
                p.ScatAcc -= 100f;
                p.ScatShells++;
                BroadcastFx(FxKind.Ring, p.Pos, ShockColor, 24f, 0.25f, Sfx.TankShellLoad);
            }
            p.ScatCharge = (byte)Math.Min(99f, p.ScatAcc);
        }

        /// WeaponDef.BotAlt: Skeet over two or more of them, or whoever is in its face (never a boss from afar: its stuns would stall the fight).
        static bool ScattergunBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            var e = v.ShootAt;
            return !late && g.Tap(me.ScatShells > 0 && (e != null && v.ShootD < ScatLobRange && (v.ShootD < 150f || g.EnemiesNear(e.Pos, ScatShockRadius * 0.8f) >= 2) || g.BotDanger > 2f && v.Near > 0), 1f);
        }

        // --- Network: the player's Scattergun fields (SyncPlayer) ---

        void SyncScattergun(NetSync s, Player p)
        {
            s.Byte(ref p.ScatShells);   // Skeet's grenades
            s.Byte(ref p.ScatCharge);
            s.Byte(ref p.ScatBlast);    // Slamfire
            s.Byte(ref p.ScatSeq);
        }

        float PointBlankMult(Bullet b, Enemy e)
        {
            Player p;
            if (!b.PointBlank || !Players.TryGetValue(b.Owner, out p))
                return 1f;
            if (b.Slam)
                ScatterSlam(p, b, e);  // Slamfire's sixth blast (Scattergun.cs)
            if (p.Pos.DistanceTo(e.Pos) - e.Radius > ScatterClose * p.Stats.PointBlankReachMult)  // (Point Blank: farther, harder)
                return 1f;
            if (!b.Slam)
                PushFoeFrom(e, p.Pos, ScatterShove * p.Stats.ScatterShoveMult, b.Vel.Normalized());  // slides (Knock.cs)
            return ScatterPointBlank;
        }
    }
}
