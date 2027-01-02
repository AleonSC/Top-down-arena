using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Bone Guard (the Tank Summoner's second weapon): a femur club, a squad of Skeleton Guards, and the Bone Colossus
    /// (Docs/Mockups/bone-guard-melee.html; drawn by Game/BoneGuardLook.cs).
    ///   Bone Combo: Fire swings the club, Sweep, Backhand, Crush, then it starts over (the step is Player.Combo's low bits, as
    ///     the Censer keeps its; BoneChainWindow after a step without a press, back to the Sweep). The sweeps only daze; the Crush
    ///     hits harder and shoves BoneCrushKnock px (not bosses or heavies). Each step is one FxKind.BoneSwing (Radius = id * 10 +
    ///     step), drawn from its age.
    ///   Marks: every enemy a step hits is marked for BoneMarkTime (Enemy.BoneMarkT; Enemy.BoneMarked is replicated, drawn as a
    ///     rune). Skeletons and the Colossus go for marked enemies first and hit them BoneMarkBonus harder.
    ///   Charge: every enemy a step hits charges the next skeleton (Player.BoneCharge, replicated); BoneHitsPerSkel of them
    ///     raise one (FxKind.BoneRise). You start with none and keep at most BoneSkelMax; with that many up, hits charge nothing
    ///     until one falls.
    ///   Skeleton Guards (MinionKind.SkeletonGuard companions): health that enemy shots and bodies wear down (Stun.cs HasHealth), a
    ///     slash in reach (Minion.Wind plays it); they fall into a pile of bones (FxKind.BoneCrumble).
    ///   Ossuary Fusion: Alt (Msg.WeaponDash, WeaponAlt.BoneFuse) drags every skeleton to your cursor (BoneFuseReach at most)
    ///     and fuses them into the Bone Colossus (a Guard with Minion.Alpha > 0, drawn big from its Scale): its health is what
    ///     they had left, summed. With the Colossus up, Alt feeds it every new skeleton instead: their health is added (its most
    ///     is ColossusCap) and it grows a little. One at most; it doesn't count toward BoneSkelMax. It slams in front of it
    ///     (FxKind.BoneSlam). Cooldown BoneFuseCd; no skeletons, nothing happens.
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef BoneGuardDef() => new WeaponDef
        {
            Damage = 12f, FireInterval = 0.32f, Reach = 60f, CompanionCount = 0,
            Id = WeaponId.BoneGuard, Kit = Kit.Summoner, Role = Role.Tank, Choice = 1, Melee = true, Sound = Sfx.None, Companion = MinionKind.SkeletonGuard,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireBoneClub(p, aim, dmg, extra),
            BotAlt = BoneGuardBotAlt,
            Name = "Bone Guard",
            Desc = "Primary Fire: A femur club: sweep, backhand, then a crushing shove. Hits mark enemies for your skeletons; every 6 hits raise a Skeleton Guard (up to 3).\n\nAlternative Fire: Fuse your skeletons into a Bone Colossus, or feed it new ones.",
            ExtraDesc = "+1 Skeleton Guard at most",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef BoneGuardCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BoneGuard }, MaxStacks = 2, Name = "Ossuary", Desc = "The Bone Guard keeps one more Skeleton Guard, and its skeletons and Colossus hit 20% harder",
            Apply = s => { s.BoneSkelBonus += 1; s.BoneSkelDmgMult += 0.2f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef SkeletonGuardMinion() => new MinionDef { Name = "Skeleton Guard", Radius = 10f, Sides = 4, Color = new Rgba(0.92f, 0.9f, 0.8f), Move = MinionMove.Chase, Speed = 170f,
            Attack = MinionAttack.Bite, Interval = 0.6f, Damage = 10f };  // the Bone Guard's skeletons and Colossus: moved and fought by TickSkeleton (BoneGuard.cs), health in Hp (Stun.cs HasHealth)

        public const int BoneSkelBase = 3, BoneHitsPerSkel = 6;
        public const float BoneChainWindow = 0.8f, BoneRecover = 0.2f, BoneCrushKnock = 60f;
        public static readonly float[] BoneStepDur = { 0.3f, 0.3f, 0.42f };   // each step's swing, s
        public static readonly float[] BoneStepLand = { 0.45f, 0.45f, 0.62f }; // when in it the hit lands (a fraction)
        public static readonly float[] BoneStepNext = { 0.8f, 0.8f, 0.95f };   // when the next press counts (a fraction)
        public static readonly float[] BoneStepArc = { 150f, 150f, 110f };     // the arc swept, degrees
        public static readonly float[] BoneStepMult = { 1f, 1f, 20f / 12f };   // damage against the weapon's (12, 12, 20)
        public const float BoneMarkTime = 4f, BoneMarkBonus = 0.25f;
        public const float SkelHp = 90f, SkelRise = 0.6f, SkelSlashTime = 0.3f, SkelLand = 0.12f, SkelLeash = 300f, SkelHeel = 42f;
        public const float ColossusScale = 2.2f, ColossusGrowPer = 0.08f, ColossusGrowMax = 1.5f, ColossusCap = 400f, ColossusSpeed = 120f;
        public const float ColossusSlam = 35f, ColossusSlamR = 50f, ColossusEvery = 1.4f, ColossusWind = 0.45f, ColossusFollow = 0.3f;
        public const float ColossusKnock = 24f, ColossusLeash = 360f;
        public const float BoneFuseCd = 6f, BoneFuseReach = 260f, BoneFuseFly = 0.5f, ColossusForm = BoneFuseFly + 0.4f;
        public static readonly Rgba BoneWhite = new Rgba(0.93f, 0.89f, 0.8f), BoneSoul = new Rgba(0.62f, 0.95f, 0.84f);

        float boneFuseLocalCd;  // your own game: until Alt fuses again (drawn as a ring under your feet)
        public float BoneFuseLocalCd => boneFuseLocalCd;

        /// How many Skeleton Guards a player can keep: three, one more per extra projectile and per Ossuary.
        public static int BoneSkelMax(Player p) => BoneSkelBase + p.Stats.ExtraShots + p.Stats.BoneSkelBonus;

        /// One of the Bone Guard's own: a skeleton or the Colossus (Guards are only ever the Bone Guard's).
        static bool BoneMinion(Minion m, int owner) => m.Owner == owner && m.Kind == MinionKind.SkeletonGuard && m.T < 0f;

        /// The Bone Colossus, on every screen (from the replicated Scale).
        public static bool IsColossus(Minion m) => m.Kind == MinionKind.SkeletonGuard && m.Scale > 1.5f;

        /// The player's small skeletons now (works on every screen).
        public int SkeletonsOf(Player p)
        {
            int n = 0;
            foreach (var m in Minions.Values)
                if (BoneMinion(m, p.Id) && !IsColossus(m))
                    n++;
            return n;
        }

        Minion ColossusOf(Player p)
        {
            foreach (var m in Minions.Values)
                if (BoneMinion(m, p.Id) && m.Alpha > 0)
                    return m;
            return null;
        }

        /// A skeleton's full health this wave: grows with the enemies' damage, as a pack wolf's does.
        float SkelMaxHp(Player p) => SkelHp * EnemyDamageScale(Math.Max(1, Wave)) * p.Stats.MinionToughMult;

        // --- The club ---------------------------------------------------------------

        /// Host: one press of Fire with the Bone Guard: the next step of the combo.
        void FireBoneClub(Player p, float aim, float dmg, int extra)
        {
            p.SwingCount++;
            var w = p.Weapon;
            int last = p.Combo & 7;
            int step = last >= 1 && last < 3 && p.ComboT > 0f ? last + 1 : 1;
            int count = ((p.Combo >> 3) + 1) & 31;
            p.Combo = (byte)((count << 3) | step);
            int i = step - 1;
            float dur = BoneStepDur[i];
            p.ComboT = dur + BoneChainWindow;
            p.FireCd = dur * BoneStepNext[i] / FireRate(p);
            bool crush = step == 3;
            var s = NewSwing(p, aim, w.Reach, BoneStepArc[i], w.Damage * dmg * BoneStepMult[i]);
            s.Delay = dur * BoneStepLand[i];
            s.NoFx = true;  // the step's own effect draws it
            s.NoCut = true;  // a club, not a blade
            s.FromWeapon = true;
            s.BoneStep = (byte)step;
            s.Heavy = crush;
            if (crush)
                s.Knock = BoneCrushKnock;
            else
                s.NoKnock = true;  // the sweeps only daze, so what you hit stays in reach of the next
            s.Sound = crush ? Sfx.BoneClubCrush : Sfx.BoneClubSwing;
            QueueSwing(s);
            BroadcastFx(FxKind.BoneSwing, p.Pos, p.Pos + V2.FromAngle(aim) * s.Reach, BoneWhite, p.Id * 10 + step, dur + BoneRecover, Sfx.None);
        }

        /// Raising the parry cancels the combo (ResetAttackChains): back to the Sweep, a step still winding up never lands.
        void ResetBoneCombo(Player p)
        {
            p.Combo = (byte)(p.Combo & ~7);
            p.ComboT = 0f;
            p.FireCd = 0f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.BoneStep > 0 && s.Delay > 0f);
        }

        /// Host: a step landed on `hits` (from the swing resolution, Knight.cs): marks and the charge.
        void BoneClubLanded(Player p, Swing s, List<Enemy> hits)
        {
            if (hits.Count == 0)
                return;
            foreach (var e in hits)
            {
                e.BoneMarkT = BoneMarkTime;
                e.BoneMarked = true;
            }
            BroadcastSound(s.BoneStep == 3 ? Sfx.BoneClubSmash : Sfx.BoneClubHit);
            ChargeSkeleton(p, hits.Count);
        }

        /// Host: `hits` toward the next skeleton; each BoneHitsPerSkel raise one, none while the squad is full.
        void ChargeSkeleton(Player p, int hits)
        {
            int max = BoneSkelMax(p), have = SkeletonsOf(p);
            if (have >= max)
            {
                p.BoneCharge = 0;
                return;
            }
            int c = p.BoneCharge + hits;
            while (c >= BoneHitsPerSkel && have < max)
            {
                c -= BoneHitsPerSkel;
                RaiseSkeleton(p, have++);
            }
            p.BoneCharge = (byte)(have >= max ? 0 : Math.Min(c, BoneHitsPerSkel - 1));
        }

        /// Host: a Skeleton Guard claws up out of the floor beside you.
        Minion RaiseSkeleton(Player p, int slot)
        {
            V2 at = p.Pos + V2.FromAngle(p.Aim + MathX.Pi + (slot % 2 == 0 ? 0.9f : -0.9f) + slot * 0.25f) * 34f;
            var m = SpawnMinion(MinionKind.SkeletonGuard, p, at, -1f, true);
            m.MaxHp = m.Hp = SkelMaxHp(p);
            m.Aim = p.Aim;
            m.SentT = 0f;
            m.SlamT = -1f;
            BroadcastFx(FxKind.BoneRise, m.Pos, BoneSoul, 1f, 0.9f, Sfx.GuardRise);
            return m;
        }

        // --- The squad -------------------------------------------------------------

        readonly List<int> boneGone = new List<int>();

        /// Host, every tick, for a player holding the Bone Guard (instead of the usual companion top-up): the last weapon's
        /// companions leave, health keeps up with the wave, and a full squad holds no charge.
        void TickBoneSquad(Player p, float dt)
        {
            p.BoneFuseCd = Math.Max(0f, p.BoneFuseCd - dt);
            if ((p.Combo & 7) != 0 && ((p.ComboT -= dt) <= 0f || p.Downed))
                p.Combo = (byte)(p.Combo & ~7);  // back to the Sweep (the swing count stays)
            boneGone.Clear();
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Companion && m.Kind != MinionKind.SkeletonGuard && !OtherCompanion(m))
                    boneGone.Add(m.Id);
            foreach (int id in boneGone)
                Minions.Remove(id);
            float max = SkelMaxHp(p);
            foreach (var m in Minions.Values)
                if (BoneMinion(m, p.Id) && m.Alpha == 0 && Math.Abs(max - m.MaxHp) > 0.01f)
                {
                    m.Hp = m.MaxHp > 0f ? m.Hp * max / m.MaxHp : max;
                    m.MaxHp = max;
                }
            if (SkeletonsOf(p) >= BoneSkelMax(p))
                p.BoneCharge = 0;
        }

        /// Host: the enemy a skeleton (or the Colossus) goes for: the nearest marked one in its leash, else the nearest.
        Enemy SkelTarget(Minion m, Player owner, float leash)
        {
            Enemy best = null;
            foreach (var e in AllFoes(by: owner.Id))
                if (e.BoneMarkT > 0f && e.Pos.CloserThan(owner.Pos, leash + e.Radius) && (best == null || e.Pos.DistanceSq(m.Pos) < best.Pos.DistanceSq(m.Pos)))
                    best = e;
            return best ?? NearestInLeash(m.Pos, owner.Pos, leash, by: owner.Id);
        }

        static float MarkMult(Enemy e) => e.BoneMarkT > 0f ? 1f + BoneMarkBonus : 1f;

        /// Host, from TickMinions: a Skeleton Guard or the Colossus moves and fights. `speed` and `dmg` are a skeleton's, with
        /// the owner's frenzies and cards in.
        void TickSkeleton(Minion m, Player owner, float dt, float speed, float dmg)
        {
            bool big = m.Alpha > 0;
            m.SentT += dt;  // (its age)
            if (m.SentT < (big ? ColossusForm : SkelRise))
            {
                m.Wind = 0f;
                return;  // still rising, or still being fused
            }
            float reachAdd = big ? 18f : 6f;
            if (m.SlamT >= 0f)  // a slash or slam in progress: it stands and plays it out
            {
                m.SlamT += dt;
                float land = big ? ColossusWind : SkelLand, total = big ? ColossusWind + ColossusFollow : SkelSlashTime;
                if (!m.SlamHit && m.SlamT >= land)
                {
                    m.SlamHit = true;
                    if (big)
                        ColossusSlams(m, owner);
                    else
                    {
                        Enemy e;
                        if (TryFoe(m.GoalEnemy, out e) && Targetable(e) && e.Pos.CloserThan(m.Pos, e.Radius + MinionRadius(m) + reachAdd + 8f))
                        {
                            HurtEnemy(e, dmg * MarkMult(e) * owner.Stats.BoneSkelDmgMult, m.Owner);
                            BroadcastFx(FxKind.Slash, m.Pos, e.Pos, BoneWhite, 0.7f, 0.18f, Sfx.SkeletonSlash);
                        }
                    }
                }
                m.Wind = Math.Min(1f, m.SlamT / total);
                if (m.SlamT >= total)
                {
                    m.SlamT = -1f;
                    m.Wind = 0f;
                }
                return;
            }
            m.Wind = 0f;
            var target = SkelTarget(m, owner, big ? ColossusLeash : SkelLeash);
            float r = MinionRadius(m), sp = big ? speed * ColossusSpeed / m.Def.Speed : speed;
            V2 goal = target != null ? target.Pos : BesideOwner(owner, big ? 60f : SkelHeel, big ? 0f : (m.Id % 4) * 0.55f - 0.8f);
            V2 to = goal - m.Pos;
            float stop = target != null ? target.Radius + r + reachAdd * 0.5f : 4f;
            if (to.Length > stop)
            {
                m.Pos += to.Normalized() * Math.Min(sp * dt, to.Length - stop);
                if (to.Length > 1f)
                    m.Aim = to.Angle;
            }
            else if (target != null)
                m.Aim = to.Angle;
            else if (owner.Pos.FartherThan(m.Pos, 1f))
                m.Aim += MathX.WrapPi(owner.Aim - m.Aim) * Math.Min(1f, dt * 4f);
            foreach (var o in Minions.Values)  // the squad keeps a little apart
                if (o != m && o.Kind == MinionKind.SkeletonGuard && o.Owner == m.Owner)
                {
                    V2 d = m.Pos - o.Pos;
                    float min = r + MinionRadius(o) + 2f, len = d.Length;
                    if (len < min && len > 0.01f)
                        m.Pos += d * ((min - len) / len * (big ? 0.15f : 0.5f));
                }
            m.Pos = ClampToArena(m.Pos, r);
            if (target != null && m.Cd <= 0f && Battle && target.Pos.CloserThan(m.Pos, target.Radius + r + reachAdd))
            {
                m.Cd = big ? ColossusEvery : m.Def.Interval;
                m.SlamT = 0f;
                m.SlamHit = false;
                m.GoalEnemy = target.Id;
                m.Aim = (target.Pos - m.Pos).Angle;
            }
        }

        /// Host: the Colossus's fist lands in front of it.
        void ColossusSlams(Minion m, Player owner)
        {
            V2 at = m.Pos + V2.FromAngle(m.Aim) * (MinionRadius(m) + 18f);
            float dmg = ColossusSlam * owner.Stats.DmgMult * m.Power * owner.Stats.BoneSkelDmgMult;
            foreach (var e in FoesInCircle(at, ColossusSlamR, by: m.Owner))
            {
                HurtEnemy(e, dmg * MarkMult(e), m.Owner);
                V2 d = e.Pos - at;
                PushFoe(e, (d.IsZero ? V2.FromAngle(m.Aim) : d.Normalized()) * ColossusKnock);
            }
            BroadcastFx(FxKind.BoneSlam, at, at + V2.FromAngle(m.Aim), BoneWhite, ColossusSlamR, 0.55f, Sfx.BoneColossusSlam);
        }

        /// Host, from HurtGuard: a skeleton (or the Colossus) at 0 health falls apart. The charge picks up again.
        void BoneFallen(Minion m)
        {
            BroadcastFx(FxKind.BoneCrumble, m.Pos, m.Pos + V2.FromAngle(m.Aim), BoneWhite, m.Scale, 1.2f, Sfx.BoneCrumble);
        }

        /// Host, every tick for each enemy: a mark fades.
        void TickBoneMark(Enemy e, float dt)
        {
            if (e.BoneMarkT > 0f)
                e.BoneMarkT -= dt;
            e.BoneMarked = e.BoneMarkT > 0f;
        }

        // --- Ossuary Fusion ---------------------------------------------------------

        /// Host: Alt with the Bone Guard, aimed at `aimAt`: every skeleton fuses into the Colossus (a new one at the cursor, or
        /// the one you have).
        void HostBoneFuse(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.BoneGuard || p.BoneFuseCd > 0f || p.Downed || p.StunT > 0f || State == MatchState.GameOver)
                return;
            var small = new List<Minion>();
            foreach (var m in Minions.Values)
                if (BoneMinion(m, p.Id) && m.Alpha == 0)
                    small.Add(m);
            if (small.Count == 0)
                return;  // nothing to fuse (and no cooldown)
            var big = ColossusOf(p);
            V2 at;
            if (big != null)
                at = big.Pos;
            else
            {
                V2 to = aimAt - p.Pos;
                float len = to.Length;
                at = ClampToArena(p.Pos + (len > 1f ? to / len : V2.FromAngle(p.Aim)) * Math.Min(BoneFuseReach, len), 24f);
            }
            float hp = 0f, max = 0f;
            foreach (var m in small)
            {
                hp += Math.Max(0f, m.Hp);
                max += m.MaxHp;
                BroadcastFx(FxKind.BoneFuse, m.Pos, at, BoneWhite, 0f, BoneFuseFly, Sfx.None);  // its bones fly in
                Minions.Remove(m.Id);
            }
            bool fresh = big == null;
            if (fresh)
            {
                big = SpawnMinion(MinionKind.SkeletonGuard, p, at, -1f, true);
                big.Hp = big.MaxHp = 0f;
                big.Aim = (at - p.Pos).IsZero ? p.Aim : (at - p.Pos).Angle;
                big.SentT = 0f;  // it forms as the bones arrive
                big.SlamT = -1f;
            }
            float cap = ColossusCap * SkelMaxHp(p) / SkelHp;
            big.Alpha += small.Count;
            big.MaxHp = Math.Min(cap, big.MaxHp + max);
            big.Hp = Math.Min(big.MaxHp, big.Hp + hp);
            big.Scale = ColossusScale * Math.Min(ColossusGrowMax, 1f + ColossusGrowPer * (big.Alpha - 1));
            p.BoneFuseCd = BoneFuseCd;
            BroadcastFx(FxKind.BoneFuse, at, at, BoneSoul, fresh ? 2f : 1f, ColossusForm + 0.3f, Sfx.BoneFuse);  // the bones knit together there
        }

        /// Your own game: Alt with the Bone Guard. True when it sent something (LocalTankAlt).
        bool LocalBoneFuse(Player me, V2 aimAt)
        {
            if (boneFuseLocalCd > 0f || SkeletonsOf(me) == 0)
                return false;
            boneFuseLocalCd = BoneFuseCd;
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): fuse once the squad is full (its hits would charge nothing), or early for a boss
        /// or a heavy (one big body to hit it hard); feeding the Colossus waits for a full squad too.
        static bool BoneGuardBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.Target;
            if (late || e == null)
                return false;
            int small = g.SkeletonsOf(v.Me);
            bool big = g.ColossusOf(v.Me) != null;
            bool tough = e.Def.IsBoss || e.Def.Heavy;
            if (!g.Tap(small >= BoneSkelMax(v.Me) || small >= 2 && tough && !big, 1f))
                return false;
            aimAt = v.Me.Pos + (e.Pos - v.Me.Pos) * 0.5f;
            return true;
        }
    }
}
