using System;

namespace Arena
{
    /// The Revolver's Fan the Hammer and Pistol Whip (Healer Soldier). A click is the Gunslinger shot (RevolverTrigger:
    /// click to fire, click to pull the hammer); holding Fire past RevChargeStart loads Fan the Hammer one round at a time
    /// (RevChargeGap each, up to FanRoundsOf), and letting go fans every loaded round in a cone, RevFanGap apart, hitting stunned
    /// enemies RevFanStunMult harder; then the hammer needs RevFanReload before it loads again. The parry, going down or a stun
    /// drops the load. Alt (the weapon-action key, Msg.WeaponDash with WeaponAlt.PistolWhip) is the Pistol Whip: the gun swung
    /// across a 110° arc in front of you (120 px) that stuns everything it hits for WhipStun (not bosses) and cuts small enemy
    /// shots (a Knight swing, Knight.cs, drawn by Game/PistolWhipLook.cs), every WhipCd. You can whip while loading a fan.
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef RevolverDef() => new WeaponDef
        {
            Damage = 50f, FireInterval = 0.5f, Speed = 700f, Life = 1.1f,
            Id = WeaponId.Revolver, Kit = Kit.Soldier, Role = Role.Healer, Choice = 1, Sound = Sfx.RevolverShot,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireRevolver(p, dir, muzzle, dmg, extra),
            BotAlt = RevolverBotAlt,
            Name = "Revolver",
            Desc = "Primary Fire: Click to fire a hard, aimed shot, click again to pull the hammer back: it shoots as fast as you click. Hold to load Fan the Hammer one round at a time (up to 6), let go to fan them all in a cone (harder on stunned enemies).\n\nAlternative Fire: Pistol Whip: swing the gun across the arc in front of you, stunning everything it hits for 1 s and cutting small shots (2 s cooldown).",
            ExtraDesc = "The shot goes through one more enemy, and Fan the Hammer fires 2 more rounds",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef RevolverCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Revolver }, MaxStacks = 2, Name = "Hot Lead", Desc = "The Revolver's hammer comes back 25% faster (Fan the Hammer reloads faster too), and its shot hits 25% harder",
            Apply = s => { s.RevolverCockMult *= 0.75f; s.RevolverShotBonus += 0.25f; } };

        public const float RevCock = 0.15f;     // a click after a shot pulls the hammer back over this long...
        public const float RevShotRecover = 0.08f;  // ...and a shot holds the gun this long before the next click counts
        const float RevBotClick = 0.25f;        // a bot holding Fire clicks this often (four clicks a second: two shots)

        public const byte RevIdle = 0, RevCharge = 1, RevFan = 2;  // Player.RevStep
        public const float WhipReach = 120f, WhipArc = 110f;  // the arc's radius (px) and width (degrees)
        public const float WhipMult = 0.5f;                   // damage against a Gunslinger shot's
        public const float WhipKnock = 30f;                   // a short shove: the pack stays together for the fan
        public const float WhipStun = 1f;
        public const float WhipCd = 2f;                       // between whips
        public const float WhipWind = 0.07f;                  // from the key to the hit (the gun is halfway across)
        public const float WhipSweep = 0.16f, WhipFxTime = 0.5f;  // the gun's sweep, and its look with the fade
        public const float RevChargeStart = 0.2f;             // held this long, the first round loads...
        public const float RevChargeGap = 0.12f;              // ...and another every this long (fire-rate upgrades shorten both)
        public const int RevFanRounds = 6;                       // + 2 per extra projectile
        public const float RevFanGap = 0.07f, RevFanCone = 30f, RevFanRange = 280f;
        public const float RevFanMult = 0.32f;                   // each round, against a Gunslinger shot
        public const float RevFanStunMult = 1.25f;               // against a stunned enemy
        public const float RevFanReload = 1.2f;                  // after a full fan (less after a short one)
        public static readonly Rgba WhipColor = new Rgba(1f, 0.86f, 0.55f);

        float whipLocalCd;

        public int FanRoundsOf(Player p) => RevFanRounds + 2 * ExtraShots(p);

        /// Your game: the weapon-action key with the Revolver is the Pistol Whip. True when the key belongs to it (pressed or not).
        bool LocalPistolWhip(Player me, bool pressed, V2 aimAt, float dt)
        {
            whipLocalCd -= dt;
            if (me.Weapon.Id != WeaponId.Revolver)
                return false;
            if (pressed && whipLocalCd <= 0f && me.RevWhipCd <= 0f && !me.Downed && me.StunT <= 0f)
            {
                whipLocalCd = 0.25f;  // (until the host's snapshot shows the cooldown)
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.PistolWhip, aimAt);
                else
                {
                    var w = Proto.Begin(Msg.WeaponDash);
                    w.Write(WeaponAlt.PistolWhip);
                    w.Write(aimAt);
                    session.SendToHost(Proto.End(w));
                }
            }
            return true;
        }

        /// Host: a player pressed Alt with the Revolver.
        void HostPistolWhip(Player p)
        {
            if (p.Weapon.Id != WeaponId.Revolver || p.RevWhipCd > 0f || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive
                || p.RevStep == RevFan || State == MatchState.GameOver)
                return;
            p.RevWhipCd = WhipCd;
            PistolWhip(p);
        }

        /// Host, every tick: the hold that loads Fan the Hammer, the fan's rounds, and the reload and whip cooldowns.
        void RevFanTick(Player p, float dt)
        {
            p.RevFanReload = Math.Max(0f, p.RevFanReload - dt);
            p.RevWhipCd = Math.Max(0f, p.RevWhipCd - dt);
            if (p.RevStep == RevFan)
            {
                for (p.RevFanNext -= dt; p.RevFanLeft > 0 && p.RevFanNext <= 0f; p.RevFanNext += RevFanGap / FireRate(p))
                    FanRound(p);
                if (p.RevFanLeft <= 0)
                {
                    p.RevStep = RevIdle;
                    float full = (float)p.RevFanCount / Math.Max(1, FanRoundsOf(p));
                    p.RevFanReload = RevFanReload * (0.4f + 0.6f * full) / FireRate(p) * p.Stats.RevolverCockMult;
                }
                return;
            }
            bool blocked = p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || State == MatchState.GameOver;
            if (blocked)
            {
                p.RevStep = RevIdle;  // the load is dropped (hold again after letting go)
                p.RevCharge = 0;
                p.RevHoldT = p.Firing ? -1f : 0f;
                return;
            }
            if (p.Firing && !p.IsBot)
            {
                if (p.RevHoldT < 0f || p.RevFanReload > 0f)
                    return;  // wait for a release, or for the hammer to reload
                p.RevHoldT += dt;
                float rate = FireRate(p);
                if (p.RevHoldT < RevChargeStart / rate)
                    return;
                int n = Math.Min(FanRoundsOf(p), 1 + (int)((p.RevHoldT - RevChargeStart / rate) / (RevChargeGap / rate)));
                if (n > p.RevCharge)
                    BroadcastSound(Sfx.DiskClick);  // a round in
                p.RevStep = RevCharge;
                p.RevCharge = (byte)n;
                return;
            }
            if (p.RevStep == RevCharge && p.RevCharge > 0)
                StartFan(p, p.RevCharge);
            p.RevCharge = 0;
            p.RevHoldT = 0f;
        }

        /// The Pistol Whip: a Knight swing with its own look, landing WhipWind after the click.
        void PistolWhip(Player p)
        {
            p.SwingCount++;
            float aim = p.Aim;
            var s = NewSwing(p, aim, WhipReach, WhipArc, p.Weapon.Damage * WhipMult * p.Stats.DmgMult);
            s.Knock = WhipKnock;
            s.Stun = WhipStun;
            s.StarStun = true;        // stars, not ice (Daze.cs)
            s.NoFx = true;            // its look is FxKind.PistolWhip, sent now
            s.Sound = Sfx.PistolWhipSwing;
            s.Delay = WhipWind;
            QueueSwing(s);
            BroadcastFx(FxKind.PistolWhip, p.Pos, p.Pos + V2.FromAngle(aim) * s.Reach, WhipColor, p.Id, WhipFxTime, Sfx.None);  // (Radius = their id)
        }

        void StartFan(Player p, int rounds)
        {
            p.RevStep = RevFan;
            p.RevCharge = 0;
            p.RevFanCount = p.RevFanLeft = rounds;
            p.RevFanNext = 0f;
            p.RevFanAim = p.Aim;
        }

        /// One round of Fan the Hammer, spread evenly across the cone (left to right, the cone as wide as the rounds loaded) with a little jitter.
        void FanRound(Player p)
        {
            int n = p.RevFanCount, i = n - p.RevFanLeft;
            p.RevFanLeft--;
            float cone = RevFanCone * MathX.Pi / 180f * Math.Min(1f, n / (float)RevFanRounds);
            float aim = p.RevFanAim + (n <= 1 ? 0f : (i / (n - 1f) - 0.5f) * cone) + Rand(-0.03f, 0.03f);
            var w = p.Weapon;
            V2 dir = V2.FromAngle(aim);
            firingWeapon = true;
            var b = SpawnBullet(Defs.HealerShot, p.Pos + dir * p.Def.BodyR, dir * w.Speed, 0f, RevFanRange / w.Speed, w.Damage * RevFanMult * p.Stats.DmgMult, p.Id);
            b.Radius = 4.5f * p.Stats.ShotSizeMult;
            b.FanRound = true;
            firingWeapon = false;
        }

        /// A Fan the Hammer round against a stunned enemy hits RevFanStunMult harder.
        float FanStunBonus(Bullet b, Enemy e) => b.FanRound && e.StunT > 0f ? RevFanStunMult : 1f;

        // --- Network: the player's Revolver fields (SyncPlayer) ---

        void SyncRevolver(NetSync s, Player p)
        {
            s.Byte(ref p.RevStep);  // the Revolver
            s.Byte(ref p.RevCharge);
            s.Bool(ref p.RevCocked);
            s.Float(ref p.RevCockT);
            s.Float(ref p.RevFanReload);
            s.Float(ref p.RevWhipCd);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the Pistol Whip on something in your face.
        static bool RevolverBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return !late && v.Me.RevWhipCd <= 0f && g.Tap(v.ShootAt != null && v.ShootD < WhipReach, 0.5f);
        }

        /// How long the hammer takes to come back (fire-rate upgrades and Hot Lead shorten it).
        public float RevCockTime(Player p) => RevCock / FireRate(p) * p.Stats.RevolverCockMult;

        /// The Revolver's trigger. Every click alternates between firing (a hard, perfectly aimed round) and pulling the hammer
        /// back (RevCock), so it shoots as fast as you click; a click that comes while the gun is busy is kept and used the
        /// moment it can be. Holding Fire loads Fan the Hammer (Revolver.cs). A bot holding Fire clicks every RevBotClick.
        void RevolverTrigger(Player p, float dt)
        {
            bool pressed = p.Firing && !p.WasFiring;
            p.WasFiring = p.Firing;
            if (p.IsBot)
            {
                p.RevBotClick -= dt;
                pressed = p.Firing && p.RevBotClick <= 0f;
                if (pressed)
                    p.RevBotClick = RevBotClick;
            }
            if (p.RevCockT > 0f)
            {
                p.RevCockT -= dt;
                if (p.RevCockT <= 0f)
                {
                    p.RevCockT = 0f;
                    p.RevCocked = true;
                }
            }
            p.TapQueued |= pressed;
            RevFanTick(p, dt);  // the hold that loads Fan the Hammer, and the fan (Revolver.cs)
            if (!p.TapQueued || p.FireCd > 0f || p.RevCockT > 0f || p.RevStep == RevFan || p.Downed || p.StunT > 0f || State == MatchState.GameOver)
                return;
            if (p.ParryActive)
            {
                p.TapQueued = false;  // (can't shoot behind the shield)
                return;
            }
            p.TapQueued = false;
            if (p.RevCocked)
            {
                p.RevCocked = false;
                p.FireCd = RevShotRecover / FireRate(p);
                FirePlayer(p);
            }
            else
                p.RevCockT = RevCockTime(p);
        }

        /// The Revolver's Fire: one hard, perfectly accurate round; each extra projectile lets it go through one more enemy.
        void FireRevolver(Player p, V2 dir, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            var rb = SpawnBullet(Defs.HealerShot, muzzle, dir * w.Speed, 0f, w.Life, w.Damage * (1f + p.Stats.RevolverShotBonus) * dmg, p.Id);  // (Hot Lead: harder)
            rb.Radius = 6f * p.Stats.ShotSizeMult;  // Magnum Rounds
            rb.Pierce += extra;
        }
    }
}
