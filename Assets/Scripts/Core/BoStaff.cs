using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Bo Staff (Tank Ninja; Docs/BoStaffRework.md): two stances with a four-step chain in each. The moves are BoStaffMotion.cs, which the
    /// hits below are timed from.
    ///   - River (stance 0), held in the middle: quick and all round you. The Water Wheel bats small shots back, the Whirlpool draws them in.
    ///   - Mountain (stance 1), held by its end: long and heavy, down a line.
    ///   - Alt (the weapon-action key, Msg.WeaponDash WeaponAlt.BoStance) switches stance, and the switch is a move of its own, each way every
    ///     BoChangeCd s: Pole Kick (into Mountain) and Floodgate (into River). With that way's move still cooling, Alt only changes stance. Each
    ///     stance keeps its place in its chain (Player.BoRiver, BoMountain): there is no timer. The step playing is cut short by the switch
    ///     (what hasn't landed of it never does). Raising the parry sends both chains back to their first step (ResetBoChain).
    ///   - Your own game runs you ahead with the Floodgate, and holds you at the pole, when Player.BoCount changes (LocalBoStaff).
    /// Each step is one effect (FxKind.BoStep: Pos the Ninja, Pos2 along the aim, Radius = id * 100 + code, code = stance * 8 + step, step 4 the
    /// change into that stance), drawn from its age (Game/BoStaffLook.cs, BoStaffPose.cs, BoStaffFxLook.cs).
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef BoStaffDef() => new WeaponDef
        {
            Damage = 16f, FireInterval = 0.47f, Reach = 122f, Grow = 20f,
            Id = WeaponId.BoStaff, Kit = Kit.Ninja, Role = Role.Tank, Choice = 1, Melee = true,
            Range = (g, p, w, x) => MeleeReach(p, BoRangeOf(p) + w.Grow * x),
            BotAlt = BoStaffBotAlt,
            Name = "Bo Staff",
            Desc = "Primary Fire: A staff with two four-step combo stances: quick strikes all round you, or long heavy ones down a line.\n\nAlternative Fire: Switch stance with a strike: swing round the planted staff with both feet, or run them back behind it (5 s cooldown each way; in between, it only switches).",
            ExtraDesc = "+20 px reach and +15% damage on every move",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef BoStaffCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BoStaff }, MaxStacks = 2, Name = "Iron Bo", Desc = "The Bo Staff's Pole Kick and Floodgate push 40% farther, and Whirlpool and Heaven Pillar hit 30% harder",
            Apply = s => { s.BoKnockMult += 0.4f; s.BoFinishMult += 0.3f; } };

        public const float BoSwitchCd = 0.3f, BoChangeCd = 5f;  // until the key switches again; the Pole Kick's cooldown, and the Floodgate's own
        public const float BoExtraDmg = 0.15f;  // each extra projectile (upgrade): +15% damage on every move, on top of the weapon's Grow in reach
        const float BoPullReach = 190f, BoPullSpeed = 72f, BoPullEase = 8.3f, BoPullTurn = 0.055f;  // the Whirlpool: who it draws, px/s, and faster the farther out; the turn round you it gives them
        public static readonly Rgba BoStaffSage = new Rgba(0.78f, 0.9f, 0.62f), BoJade = new Rgba(0.66f, 0.96f, 0.62f), BoAmber = new Rgba(1f, 0.74f, 0.3f);

        /// Each step's own sound, sent at the press and timed to its strikes (Game/BoStaffSoundBank.cs), by its code.
        static Sfx BoStepSound(int code)
        {
            switch (code)
            {
                case 0: return Sfx.BoTap;
                case 1: return Sfx.BoReap;
                case 2: return Sfx.BoMill;
                case 3: return Sfx.BoPool;
                case 4: return Sfx.BoGate;
                case 8: return Sfx.BoRam;
                case 9: return Sfx.BoSweep;
                case 10: return Sfx.BoFalls;
                case 11: return Sfx.BoPillar;
                default: return Sfx.BoKick;
            }
        }

        float boSwitchLocalCd, boKickLocalCd, boGateLocalCd;  // your own game: until the key switches again, and until that way's move is ready (the host checks its own)
        byte boCountSeen;              // your own game: the last step you moved along
        BoMotion.Step boCarry;         // ... the step that has hold of you, how far into it, and the way it goes
        float boCarryT, boCarryAim;

        /// The place a stance's chain is at: the index of the step the next press plays.
        public static int BoAt(Player p, int stance) => stance == 0 ? p.BoRiver : p.BoMountain;

        /// How far the next press strikes, before the melee reach upgrades (WeaponDef.Range).
        static float BoRangeOf(Player p) => BoMotion.StepOf(BoMotion.Code(p.BoStance, BoAt(p, p.BoStance))).Reach;

        /// Host: one press of the primary with the Bo Staff (from FireNinjaWeapon): the next step of the stance you're in.
        void FireBoStaff(Player p, float aim, float dmg, int extra)
        {
            int stance = p.BoStance, idx = BoAt(p, stance);
            if (stance == 0)
                p.BoRiver = (byte)((idx + 1) % BoMotion.Steps);
            else
                p.BoMountain = (byte)((idx + 1) % BoMotion.Steps);
            PlayBo(p, BoMotion.Code(stance, idx), aim, dmg, extra);
        }

        /// Host: a step begins: its strikes wait for their moment, and everyone sees and hears it.
        void PlayBo(Player p, int code, float aim, float dmg, int extra)
        {
            var s = BoMotion.StepOf(code);
            p.BoCode = (byte)code;
            p.BoCount++;
            p.BoT = 0f;
            p.BoAim = aim;
            p.FireCd = s.Next / FireRate(p);
            V2 dir = V2.FromAngle(aim);
            float grow = p.Weapon.Grow * extra, w = p.Weapon.Damage * dmg * (1f + BoExtraDmg * extra) * (s.Finisher ? p.Stats.BoFinishMult : 1f);  // (Iron Bo: the finishers hit harder)
            float push = BoMotion.IsChange(code) ? p.Stats.BoKnockMult : 1f;  // (and the changes push farther)
            foreach (var h in s.Hits)
            {
                // An arc lands in slices, each as the staff comes round to it; an enemy is struck once an arc.
                float span = Math.Abs(h.A1 - h.A0);
                int n = h.Arc ? Math.Max(1, (int)Math.Ceiling(span / 40f)) : 1, group = ++sweepCount;
                for (int i = 0; i < n; i++)
                {
                    float f = (i + 0.5f) / n, at = s.Pole > 0f ? BoMotion.Round(f) : f;
                    var hit = NewSwing(p, aim + (h.A0 + (h.A1 - h.A0) * at) * MathX.Pi / 180f, h.Reach + grow, h.Arc ? span / n * (s.Pole > 0f ? 1.5f : 1f) + 14f : 0f, w * h.Dmg);
                    hit.HalfWidth = h.Half;
                    hit.Thrust = !h.Arc;
                    hit.Delay = h.Arc ? h.T0 + (h.T1 - h.T0) * f : h.T0;
                    hit.Sweep = group;
                    hit.Slice = i > 0;
                    hit.Heavy = true;
                    hit.Knock = h.Push * push;
                    hit.Stun = h.Stun;
                    hit.StarStun = true;  // stars, not ice (Daze.cs)
                    hit.Launch = h.Launch;
                    hit.Bo = (byte)(h.Arc ? 1 : 2);  // (the parry and the switch take back one still winding up)
                    hit.NoFx = true;  // the step's own effect draws it
                    if (s.Pole > 0f)
                    {
                        hit.FromSet = true;
                        hit.From = p.Pos + dir * s.Pole;  // round the planted staff
                    }
                    QueueSwing(hit);
                }
            }
            if (s.Air > 0f)
                p.InvulnT = Math.Max(p.InvulnT, s.Air);
            BroadcastFx(FxKind.BoStep, p.Pos, p.Pos + dir * MeleeReach(p, s.Reach + grow), BoMotion.StanceOf(code) == 0 ? BoJade : BoAmber, p.Id * 100 + code, s.Dur + s.Tail, BoStepSound(code));
        }

        /// Raising the parry cancels both chains (ResetAttackChains): each stance back to its first step, a step still winding up never lands.
        void ResetBoChain(Player p)
        {
            p.BoRiver = p.BoMountain = 0;
            p.FireCd = 0f;
            StopBo(p);
        }

        void StopBo(Player p)
        {
            p.TapQueued = false;
            p.BoT = 99f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Bo > 0 && s.Delay > 0f);
        }

        /// Host: the weapon-action key with the Bo Staff: River to Mountain and back, with the Pole Kick or the Floodgate when it's ready. Both
        /// chains keep their place; the step playing stops.
        void HostBoSwitch(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.BoStaff || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.BoSwitchCd > 0f || State == MatchState.GameOver)
                return;
            p.BoSwitchCd = BoSwitchCd - 0.05f;  // (slack for a guest's trip, which keeps the real cooldown)
            p.BoStance = (byte)(p.BoStance ^ 1);
            p.FireCd = 0f;
            StopBo(p);
            bool kick = p.BoStance == 1;
            if ((kick ? p.BoKickCd : p.BoGateCd) <= 0f)
            {
                if (kick)
                    p.BoKickCd = BoChangeCd - 0.05f;
                else
                    p.BoGateCd = BoChangeCd - 0.05f;
                p.SwingCount++;
                V2 toward = aimAt - p.Pos;  // along the cursor they pressed it at (their aim as the host last heard it can be a frame old)
                PlayBo(p, BoMotion.Code(p.BoStance, BoMotion.Steps), toward.Length > 1f ? toward.Angle : p.Aim, p.Stats.DmgMult, ExtraShots(p));
                return;
            }
            BroadcastFx(FxKind.Ring, p.Pos, kick ? BoAmber : BoJade, 40f, 0.3f, kick ? Sfx.BoToMountain : Sfx.BoToRiver);
        }

        readonly List<int> boStopped = new List<int>();

        /// Host, every tick for every player: the step's clock, the switch's cooldowns, and what a step does between its strikes: the Water
        /// Wheel's batting, the Whirlpool's pull, the Floodgate carrying the front along (heavies and bosses stay put) and stopping small shots.
        void TickBoStaff(Player p, float dt)
        {
            if (p.Weapon.Id != WeaponId.BoStaff)
            {
                p.BoStance = p.BoRiver = p.BoMountain = 0;
                return;
            }
            if (p.Downed)
                p.BoRiver = p.BoMountain = 0;
            p.BoSwitchCd = Math.Max(0f, p.BoSwitchCd - dt);
            p.BoKickCd = Math.Max(0f, p.BoKickCd - dt);
            p.BoGateCd = Math.Max(0f, p.BoGateCd - dt);
            p.BoT = Math.Min(p.BoT + dt, 99f);
            var s = BoMotion.StepOf(p.BoCode);
            float t = p.BoT;
            if (s == null || t >= s.Dur || p.Downed)
                return;
            if (s.Bats != null && t >= s.Bats[0] && t <= s.Bats[1])
                DeflectBullets(p, p.Pos, p.BoAim, MeleeReach(p, 100f), 0.9f);
            bool pulls = s.Pull != null && t >= s.Pull[0] && t <= s.Pull[1], plows = s.Plow != null && t >= s.Plow[0] && t <= s.Plow[1];
            if (!pulls && !plows)
                return;
            V2 dir = V2.FromAngle(p.BoAim), side = dir.Orthogonal();
            var foes = SnapFoes(p.Id);
            foreach (var e in foes)
            {
                if (!Targetable(e))
                    continue;
                V2 rel = e.Pos - p.Pos;
                if (pulls)
                {
                    float d = rel.Length, far = d - s.Pull[2] - e.Radius;
                    if (far <= 0f || d > MeleeReach(p, BoPullReach) + e.Radius)
                        continue;
                    if (Heavy(e))
                    {
                        RockBack(e, rel * (-BoPullSpeed * dt / d));
                        continue;
                    }
                    far -= Math.Min(far, far * (1f - (float)Math.Exp(-BoPullEase * dt)) + BoPullSpeed * dt);
                    e.Pos = ClampToArena(p.Pos + V2.FromAngle(rel.Angle - BoPullTurn * far * dt) * (s.Pull[2] + e.Radius + far), e.Radius);
                    continue;
                }
                float along = Dot(rel, dir), ahead = s.Plow[3] + e.Radius * 0.5f;
                if (Math.Abs(Dot(rel, side)) > s.Plow[2] + e.Radius * 0.5f || along < -4f || along > ahead || BlocksShot(e, p.Pos))
                    continue;
                if (Heavy(e))
                    RockBack(e, dir * (ahead - along));
                else
                    e.Pos = ClampToArena(e.Pos + dir * (ahead - along), e.Radius);
            }
            Free(foes);
            if (!plows)
                return;
            boStopped.Clear();
            foreach (var b in Bullets.Values)
            {
                if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind))
                    continue;
                V2 rel = b.Pos - p.Pos;
                float along = Dot(rel, dir);
                if (along > 0f && along < s.Plow[3] + 14f + b.Radius && Math.Abs(Dot(rel, side)) < s.Plow[2] + b.Radius)
                    boStopped.Add(b.Id);
            }
            foreach (int id in boStopped)
                if (Bullets.TryGetValue(id, out Bullet b))
                {
                    KillBullet(id);
                    AddFx(FxKind.Spark, b.Pos, BoJade, 10f, 0.22f);
                }
        }

        /// Your own game, every tick: the step that takes hold of you (when BoCount changes), and the stance switch on the weapon-action key with
        /// its cooldowns (the ring round you). Returns true while the Bo Staff is out (nothing else uses the key then).
        bool LocalBoStaff(Player me, V2 aimAt, bool pressed, float dt)
        {
            boSwitchLocalCd = Math.Max(0f, boSwitchLocalCd - dt);
            boKickLocalCd = Math.Max(0f, boKickLocalCd - dt);
            boGateLocalCd = Math.Max(0f, boGateLocalCd - dt);
            bool bo = me.Weapon.Id == WeaponId.BoStaff;
            if (bo && me.BoCount != boCountSeen)
            {
                boCarry = BoMotion.StepOf(me.BoCode);
                if (boCarry?.Holds == null)
                    boCarry = null;
                boCarryT = 0f;
                boCarryAim = me.Aim;
            }
            boCountSeen = me.BoCount;
            if (!bo || me.Downed || me.StunT > 0f || me.Parrying || DashT > 0f)
                boCarry = null;  // (a Dodge gets you out of it)
            if (!bo)
                return false;
            if (!pressed || boSwitchLocalCd > 0f || me.Downed || me.StunT > 0f)
                return true;
            boSwitchLocalCd = BoSwitchCd;
            if (me.BoStance == 0)
            {
                if (boKickLocalCd <= 0f) boKickLocalCd = BoChangeCd;
            }
            else if (boGateLocalCd <= 0f)
                boGateLocalCd = BoChangeCd;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.BoStance, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.BoStance);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// Your own game, as you would walk: the step that has hold of you moves you instead. False: you walk.
        bool LocalBoCarry(Player me, float dt)
        {
            var s = boCarry;
            if (s == null)
                return false;
            float was = boCarryT, now = boCarryT += dt;
            if (now >= s.Holds[1])
                boCarry = null;
            if (s.Path != null)
                me.Pos += V2.FromAngle(boCarryAim) * (s.Path.At(0, now) - s.Path.At(0, was));
            if (was < s.Holds[0])
                return false;
            iceVel = V2.Zero;
            return true;
        }

        /// Your own game: until the next switch's move (the Pole Kick or the Floodgate) is ready, s.
        public float BoChangeLocalCd(Player me) => me.BoStance == 0 ? boKickLocalCd : boGateLocalCd;

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): each change is a strike of its own, so whenever its move is ready and someone is there to take it.
        static bool BoStaffBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt) =>
            !late && g.Tap(g.BoChangeLocalCd(v.Me) <= 0f && g.EnemiesAhead(v.Me, 100f, 0.9f) > 0, 1.2f);

        // --- Network: the player's Bo Staff fields (SyncPlayer) ---

        void SyncBoStaff(NetSync s, Player p)
        {
            s.Byte(ref p.BoStance);
            s.Byte(ref p.BoRiver);
            s.Byte(ref p.BoMountain);
            s.Byte(ref p.BoCode);
            s.Byte(ref p.BoCount);
        }
    }
}
