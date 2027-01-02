using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Nunchaku (DPS Ninja, the fourth weapon: Choice 3; Docs/Nunchaku.md, Docs/NunchakuRework.md): a chuck in each hand and two stances, a
    /// four-step chain in each. The moves are NunchakuMotion.cs, which the hits below are timed from.
    ///   - Storm (stance 0): Double Snap, Coil, Drumroll, Thunderclap: up close and fast.
    ///   - Windmill (stance 1): Buzzsaw, Gate, Crosswind, Long Link. Both chucks spin as wheels; small enemy shots that touch one go back at the
    ///     nearest enemy as yours, standing still and through every move but Long Link's slam. Each is counted (Player.NunSwats, up to
    ///     NunSwatCap). You walk slower, and the wheels at rest hurt and shove what touches them.
    ///   - Alt (the weapon-action key, Msg.WeaponDash WeaponAlt.NunStance) changes stance, and the change is a move of its own, each way every
    ///     NunChangeCd s: Rotor (into the Windmill: over them and down on the other side) and Hammerfall (into the Storm: straight up and down).
    ///     With that way's move still cooling, Alt only changes stance. Going back to the Storm throws every counted shot out again (the
    ///     volley): as Hammerfall lands, or at once without it.
    ///   - The chain's step is in Player.Combo's low bits, as the Twin Blades'; NunChainWindow without one, a change of stance or the parry
    ///     (ResetNunChain) starts it over. What hasn't landed of a step cut short never does.
    ///   - Your own game moves you along with a step (its Walk) when Player.NunCount changes (LocalNunchaku).
    /// Each step is one effect (FxKind.NunStep, Radius = id * 100 + code, code = stance * 8 + step, step 4 the change into that stance),
    /// drawn from its age (Game/NunchakuLook.cs, NunchakuFxLook.cs).
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef NunchakuDef() => new WeaponDef
        {
            Damage = 20f, FireInterval = 0.3f, Reach = 95f,
            Id = WeaponId.Nunchaku, Kit = Kit.Ninja, Role = Role.Dps, Choice = 3, Melee = true,
            BotAlt = NunchakuBotAlt,
            Name = "Nunchaku",
            Desc = "Primary Fire: A four-step combo for each stance. Storm hits fast and hard up close. Windmill spins both chucks as wheels that send shots back while you stand and while you attack.\n\nAlternative Fire: Change stance with a leap. Going back to Storm throws every shot you deflected out again.",
            ExtraDesc = "+1 wave after Thunderclap and Long Link, 40 px farther out (60%)",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef NunchakuCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Nunchaku }, MaxStacks = 2, Name = "Iron Links", Desc = "The Windmill's wheels are 25% wider, and each shot thrown back out as you return to Storm deals 3 more",
            Apply = s => { s.NunDiscMult += 0.25f; s.NunSwatBonus += 3f; } };

        public const float NunChainWindow = 1f, NunSwitchCd = 0.3f;
        public const float NunChangeCd = 5f;  // Rotor's cooldown, and Hammerfall's own
        /// Each extra projectile: one more wave after the Thunderclap or Long Link, this much farther out, for this share of its damage.
        public const float NunAftershockOut = 40f, NunAftershockMult = 0.6f, NunAftershockDelay = 0.2f;
        /// The Windmill: how much slower you walk, a deflected shot's damage and speed, how far it looks for an enemy.
        public const float NunGuardSlow = 0.75f, NunSwatDmg = 6f, NunSwatSpeed = 560f, NunSwatSeek = 420f;
        public const int NunSwatCap = 8;
        /// The wheels' contact at rest: each enemy touching one takes this much of the weapon's damage (20 x 0.3 = 6) once every NunDiscGap s and is shoved this far out.
        public const float NunDiscMult = 0.3f, NunDiscGap = 0.3f, NunDiscKnock = 36f;
        /// The volley: a bolt for each counted shot (Iron Links: harder), one every NunVolleyGap s, each turning after its enemy.
        public const float NunVolleyDmg = 10f, NunVolleyGap = 0.025f, NunVolleyTurn = 5f;
        public const float NunPullSpeed = 126f, NunPullStop = 66f;  // Crosswind: how fast it drags them in, and how near
        public static readonly Rgba NunCrimson = new Rgba(1f, 0.3f, 0.37f), NunWind = new Rgba(0.5f, 0.93f, 1f);

        static Sfx NunStepSound(int code)
        {
            switch (code)
            {
                case 0: return Sfx.NunSnap;
                case 1: return Sfx.NunCoil;
                case 2: return Sfx.NunDrum;
                case 3: return Sfx.NunClap;
                case 4: return Sfx.NunFall;
                case 8: return Sfx.NunSaw;
                case 9: return Sfx.NunGate;
                case 10: return Sfx.NunCross;
                case 11: return Sfx.NunLink;
                default: return Sfx.NunRotor;
            }
        }

        float nunSwitchLocalCd;  // your own game: until the key switches again (the host checks its own)
        float nunRotorLocalCd, nunFallLocalCd;  // and until that way's move is ready again
        int nunCountSeen = -1;   // your own game: the last step you moved along
        NunchakuMotion.Step nunWalkOf;  // the step about to carry you, and how long it has played
        float nunWalkT;

        /// The step a Combo value holds (0: the next press is the chain's first).
        public static int NunStepOf(int combo) => combo & 7;

        /// Where a wheel is, for a player aiming `aim` from `pos`.
        public static V2 NunWheelAt(V2 pos, float aim, NunchakuMotion.Wheel w) => pos + V2.FromAngle(aim) * w.X + V2.FromAngle(aim + MathX.Pi / 2f) * w.Y;

        /// How much wider this player's wheels are (Iron Links).
        public static float NunWide(Player p) => p.Stats.NunDiscMult;

        /// What each bolt of the volley deals, before damage upgrades (Iron Links: +3).
        public static float NunVolleyDamage(Player p) => NunVolleyDmg + p.Stats.NunSwatBonus;

        /// The step playing for a player now (its age in `c`), from the host's own clock (NunT); null when none is.
        public static NunchakuMotion.Step NunPlaying(Player p, out float c)
        {
            c = p.NunT;
            var s = NunchakuMotion.StepOf(p.NunCode);
            return s != null && c < s.Dur ? s : null;
        }

        /// Host: one press of the primary with the Nunchaku (from FireNinjaWeapon): the next step of the stance you're in.
        void FireNunchaku(Player p, float aim, float dmg, int extra)
        {
            int last = NunStepOf(p.Combo), step = last >= 1 && last < NunchakuMotion.Steps && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            int code = NunchakuMotion.Code(p.NunStance, step - 1);
            PlayNun(p, code, aim, dmg, extra);
            p.ComboT = NunchakuMotion.StepOf(code).Dur + NunChainWindow;
        }

        /// Host: a step begins: its hits wait for their moment, and everyone sees and hears it.
        void PlayNun(Player p, int code, float aim, float dmg, int extra)
        {
            var s = NunchakuMotion.StepOf(code);
            extra = s.Finisher ? Math.Max(0, extra) : 0;
            p.NunCode = (byte)code;
            p.NunCount++;
            p.NunT = 0f;
            p.FireCd = s.Next / FireRate(p);
            float far = MeleeReach(p, 100f) / 100f;  // (Reach upgrades widen the rings too)
            foreach (var h in s.Hits)
                for (int k = 0; k <= extra; k++)  // each extra projectile: another wave, farther out
                {
                    bool ring = h.K == NunchakuMotion.Kind.Ring;
                    var w = NewSwing(p, aim, ring ? Math.Max(1f, h.Ahead) : h.Reach + NunAftershockOut * k, h.K == NunchakuMotion.Kind.Arc ? h.Wide : 0f, p.Weapon.Damage * dmg * h.Mult * (k == 0 ? 1f : NunAftershockMult));
                    w.Delay = h.At + NunAftershockDelay * k;
                    w.NoFx = true;  // the step's own effect draws it
                    w.Twin = true;  // (no sound of its own; the parry and the switch take back one still winding up)
                    w.Nun = true;   // its hits sound Sfx.NunHit
                    w.Knock = h.Knock;
                    w.Stun = h.Stun;
                    w.StarStun = h.Stun > 0f;  // a stun shows stars, not ice (Daze.cs)
                    w.Launch = h.Launch;
                    w.Heavy = h.Heavy;
                    if (h.K == NunchakuMotion.Kind.Line)
                    {
                        w.HalfWidth = h.Wide;
                        w.Thrust = true;
                    }
                    else if (ring)
                    {
                        w.Circle = h.Reach * far;
                        w.CircleAt = h.Ahead;
                        w.Power = h.Heavy ? 0.8f : 0.3f;
                    }
                    QueueSwing(w);
                }
            BroadcastFx(FxKind.NunStep, p.Pos, p.Pos + V2.FromAngle(aim) * MeleeReach(p, p.Weapon.Reach), p.NunStance == 0 ? NunCrimson : NunWind, p.Id * 100 + code,
                s.Dur + s.Tail + NunAftershockDelay * extra, NunStepSound(code));  // (each timed so its cracks land with the hits)
        }

        /// The step playing stops: what hasn't landed of it never does.
        void StopNun(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            p.NunT = 99f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Nun && s.Delay > 0f);
        }

        /// Raising the parry cancels the chain (ResetAttackChains): back to its first step. The stance and the counted shots stay.
        void ResetNunChain(Player p) => StopNun(p);

        /// Host: the weapon-action key with the Nunchaku: Storm to Windmill and back, with Rotor or Hammerfall when it's ready.
        void HostNunSwitch(Player p)
        {
            if (p.Weapon.Id != WeaponId.Nunchaku || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.NunSwitchCd > 0f || State == MatchState.GameOver)
                return;
            StopNun(p);
            p.TapQueued = false;
            p.NunStance ^= 1;
            bool rotor = p.NunStance == 1, ready = (rotor ? p.NunRotorCd : p.NunFallCd) <= 0f;
            p.NunSwitchCd = NunSwitchCd - 0.05f;  // (slack for a guest's trip, which keeps the real cooldown)
            if (!rotor && p.NunSwats > 0)  // every counted shot goes back out
            {
                p.NunVolley = p.NunSwats;
                p.NunVolleyT = ready ? NunchakuMotion.Change[0].Hits[0].At : 0.04f;
            }
            p.NunSwats = 0;
            if (!ready)
            {
                BroadcastFx(FxKind.Ring, p.Pos, rotor ? NunWind : NunCrimson, 34f, 0.3f, rotor ? Sfx.NunGuard : Sfx.SwingLight);
                return;
            }
            if (rotor) p.NunRotorCd = NunChangeCd - 0.05f;
            else p.NunFallCd = NunChangeCd - 0.05f;
            PlayNun(p, NunchakuMotion.Code(p.NunStance, NunchakuMotion.Steps), p.Aim, p.Stats.DmgMult, 0);
            p.NunSwitchCd = NunchakuMotion.Change[p.NunStance].Next - 0.05f;  // (it's seen through)
        }

        readonly List<int> nunSwatted = new List<int>();
        readonly List<Enemy> nunTouched = new List<Enemy>();
        readonly List<int> nunCooled = new List<int>();

        /// Host: the wheels at rest hit what touches them (NunDiscMult of the weapon's damage, each enemy once every NunDiscGap s) and shove
        /// it straight out from the wheel's centre (not bosses or heavies).
        void WheelContact(Player p, V2 dR, V2 dL, float r, float dt)
        {
            var hitAt = p.NunDiscHit;
            nunCooled.Clear();
            foreach (var kv in hitAt)
                if (kv.Value - dt <= 0f)
                    nunCooled.Add(kv.Key);
            foreach (int id in nunCooled)
                hitAt.Remove(id);
            foreach (int id in new List<int>(hitAt.Keys))
                hitAt[id] -= dt;
            nunTouched.Clear();
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e))
                    continue;
                if (e.Pos.CloserThan(dR, r + e.Radius) || e.Pos.CloserThan(dL, r + e.Radius))
                {
                    if (!hitAt.ContainsKey(e.Id))
                        nunTouched.Add(e);
                }
            }
            foreach (var e in nunTouched)
            {
                hitAt[e.Id] = NunDiscGap;
                V2 c = e.Pos.DistanceSq(dR) < e.Pos.DistanceSq(dL) ? dR : dL;
                V2 away = AwayFrom(e.Pos, c, V2.FromAngle(p.Aim));
                WeaponHurt(e, p.Weapon.Damage * NunDiscMult * p.Stats.DmgMult, p.Id);
                Daze(e);  // a melee hit: it can't hit back for a split second (Daze.cs)
                PushFoe(e, away * NunDiscKnock);
                AddFx(FxKind.Spark, e.Pos - away * e.Radius, NunWind, 10f, 0.22f);
            }
            if (nunTouched.Count > 0)
                BroadcastSound(Sfx.NunHit);
        }

        /// Host, every tick for every player: the step's clock, its time off the floor, Crosswind's pull, the volley, and the wheels turning shots round.
        void TickNunchaku(Player p, float dt)
        {
            if (p.Weapon.Id != WeaponId.Nunchaku)
            {
                p.NunStance = 0;
                p.NunSwats = p.NunVolley = 0;
                p.NunT = 99f;
                return;
            }
            p.NunSwitchCd = Math.Max(0f, p.NunSwitchCd - dt);
            p.NunRotorCd = Math.Max(0f, p.NunRotorCd - dt);
            p.NunFallCd = Math.Max(0f, p.NunFallCd - dt);
            if (p.Downed)
                p.NunVolley = 0;
            if (p.Downed || p.StunT > 0f || p.SwallowT > 0f || State == MatchState.GameOver)
            {
                p.NunT = 99f;  // (both chucks hang: nothing is deflected)
                return;
            }
            p.NunT = Math.Min(p.NunT + dt, 99f);
            var s = NunPlaying(p, out float c);
            if (s != null && NunchakuMotion.InAir(s, c))
                p.InvulnT = Math.Max(p.InvulnT, dt * 2f);
            if (s != null && c >= s.PullFrom && c < s.PullTo)
                NunPull(p, s.Hits[0].Reach, dt);
            if (p.NunVolley > 0)
                TickNunVolley(p, dt);
            if (p.NunStance != 1)
            {
                p.NunDiscHit.Clear();
                return;
            }
            var wheels = NunchakuMotion.WheelsAt(s, c);
            if (s == null)
                WheelContact(p, NunWheelAt(p.Pos, p.Aim, wheels[0]), NunWheelAt(p.Pos, p.Aim, wheels[1]), wheels[0].R * NunWide(p), dt);
            NunDeflect(p, wheels);
        }

        /// Crosswind: everyone it reaches is dragged in (not bosses or heavies).
        void NunPull(Player p, float reach, float dt)
        {
            reach = MeleeReach(p, reach);
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e) || e.Pos.FartherThan(p.Pos, reach + e.Radius) || e.Pos.CloserThan(p.Pos, NunPullStop + e.Radius))
                    continue;
                PushFoe(e, (p.Pos - e.Pos).Normalized() * (NunPullSpeed * dt));
            }
        }

        /// The volley: a bolt at a time, each at the next nearest enemy (round again once each has one; straight out in a fan with none near).
        void TickNunVolley(Player p, float dt)
        {
            p.NunVolleyT -= dt;
            if (p.NunVolleyT > 0f)
                return;
            nunTouched.Clear();
            foreach (var e in Enemies.Values)
                if (Targetable(e) && e.Pos.CloserThan(p.Pos, NunSwatSeek + e.Radius))
                    nunTouched.Add(e);
            nunTouched.Sort((a, b) => a.Pos.DistanceSq(p.Pos).CompareTo(b.Pos.DistanceSq(p.Pos)));
            if (p.NunVolleyK == 0)
                BroadcastSound(Sfx.NunVolley);
            while (p.NunVolley > 0 && p.NunVolleyT <= 0f)
            {
                int k = p.NunVolleyK++;
                float fan = p.Aim + ((k & 1) == 0 ? 1f : -1f) * 0.16f * ((k + 1) / 2);
                V2 dir = nunTouched.Count > 0 ? (nunTouched[k % nunTouched.Count].Pos - p.Pos).Normalized() : V2.FromAngle(fan);
                if (dir.IsZero)
                    dir = V2.FromAngle(fan);
                SpawnBullet(Defs.ArcaneShot, p.Pos + dir * 24f, dir * NunSwatSpeed, 0f, 1f, NunVolleyDamage(p) * p.Stats.DmgMult, p.Id, false, NunVolleyTurn);
                p.NunVolleyT += NunVolleyGap;
                p.NunVolley--;
            }
            if (p.NunVolley == 0)
                p.NunVolleyK = 0;
        }

        /// The wheels send small enemy shots back at the nearest enemy, and count them.
        void NunDeflect(Player p, NunchakuMotion.Wheel[] wheels)
        {
            nunSwatted.Clear();
            foreach (var b in Bullets.Values)
            {
                if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind))
                    continue;
                foreach (var w in wheels)
                    if (b.Pos.CloserThan(NunWheelAt(p.Pos, p.Aim, w), w.R * NunWide(p) + b.Radius))
                    {
                        nunSwatted.Add(b.Id);
                        break;
                    }
            }
            foreach (int id in nunSwatted)
            {
                Bullet b;
                if (!Bullets.TryGetValue(id, out b))
                    continue;
                Enemy target = NearestEnemy(b.Pos, NunSwatSeek, p.Id);
                V2 dir = target != null ? (target.Pos - b.Pos).Normalized() : (b.Vel.IsZero ? V2.FromAngle(p.Aim) : -b.Vel.Normalized());
                if (dir.IsZero)
                    dir = V2.FromAngle(p.Aim);
                KillBullet(id);
                SpawnBullet(Defs.ArcaneShot, b.Pos, dir * NunSwatSpeed, 0f, 1f, NunSwatDmg * p.Stats.DmgMult, p.Id);
                BroadcastFx(FxKind.NunSwat, b.Pos, NunWind, p.Id, 0.2f, id == nunSwatted[0] ? Sfx.NunSwat : Sfx.None);
                p.NunSwats = Math.Min(NunSwatCap, p.NunSwats + 1);
            }
        }

        /// Your own game, every tick: a step's walk, and the weapon-action key changing stance with Rotor's and Hammerfall's cooldowns (the ring
        /// round you). Returns true while the Nunchaku is out (nothing else uses the key then).
        bool LocalNunchaku(Player me, V2 move, V2 aimAt, bool pressed, float dt)
        {
            nunSwitchLocalCd = Math.Max(0f, nunSwitchLocalCd - dt);
            nunRotorLocalCd = Math.Max(0f, nunRotorLocalCd - dt);
            nunFallLocalCd = Math.Max(0f, nunFallLocalCd - dt);
            if (me.Weapon.Id != WeaponId.Nunchaku)
            {
                nunCountSeen = -1;
                nunWalkOf = null;
                return false;
            }
            LocalNunWalk(me, move, dt);
            if (!pressed || nunSwitchLocalCd > 0f || me.Downed || me.StunT > 0f)
                return true;
            bool rotor = me.NunStance == 0, ready = (rotor ? nunRotorLocalCd : nunFallLocalCd) <= 0f;
            nunSwitchLocalCd = ready ? NunchakuMotion.Change[rotor ? 1 : 0].Next : NunSwitchCd;
            if (ready && rotor) nunRotorLocalCd = NunChangeCd;
            else if (ready) nunFallLocalCd = NunChangeCd;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.NunStance, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.NunStance);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// The host counts the steps (NunCount): a change is a new one, which carries you once it gets to its walk. A chain's goes only as far as the
        /// first foe's body, and not while you walk yourself; Rotor and Hammerfall always carry you.
        void LocalNunWalk(Player me, V2 move, float dt)
        {
            if (nunCountSeen >= 0 && me.NunCount != nunCountSeen)
            {
                nunWalkOf = NunchakuMotion.StepOf(me.NunCode);
                nunWalkT = 0f;
            }
            nunCountSeen = me.NunCount;
            var s = nunWalkOf;
            if (s == null)
                return;
            nunWalkT += dt;
            if (nunWalkT < s.WalkFrom)
                return;
            nunWalkOf = null;
            bool change = NunchakuMotion.IsChange(me.NunCode);
            if (s.Walk <= 0f || me.Downed || me.StunT > 0f || DashT > 0f || !change && (me.Parrying || !move.IsZero))
                return;
            V2 dir = V2.FromAngle(me.Aim);
            float x = s.Walk > 60f ? s.Walk : RapierRoom(me, dir, s.Walk);
            if (x < 2f)
                return;
            DashDir = dir;
            dashSpeed = s.Walk / (s.WalkTo - s.WalkFrom);
            DashT = ClampToArena(me.Pos + dir * x, me.Def.BodyR).DistanceTo(me.Pos) / dashSpeed;
        }

        /// Your own game: until the next change's move (Rotor or Hammerfall) is ready, s.
        public float NunChangeLocalCd(Player me) => me.NunStance == 0 ? nunRotorLocalCd : nunFallLocalCd;

        // --- Network: the player's Nunchaku fields (SyncPlayer) ---

        void SyncNunchaku(NetSync s, Player p)
        {
            s.Byte(ref p.NunStance);  // the Nunchaku
            s.Byte(ref p.NunSwats);
            s.Byte(ref p.NunCode);
            s.Byte(ref p.NunCount);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the Windmill under small shots, or with the Rotor ready and enemies ahead to come down on; back to the
        /// Storm with a full volley, or with the shooting over and something close for Hammerfall (or that one still cooling)
        static bool NunchakuBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (late || v.ShootAt == null || g.nunSwitchLocalCd > 0f)
                return false;
            bool ready = g.NunChangeLocalCd(me) <= 0f;
            return g.Tap(me.NunStance == 0 ? v.Incoming >= 2 || ready && v.ShootD < 190f && g.EnemiesAhead(me, 200f, 0.8f) >= 2
                : me.NunSwats >= NunSwatCap || v.Incoming == 0 && (ready ? v.ShootD < 130f : g.BotDanger < 0.5f), 1.2f);
        }
    }
}
