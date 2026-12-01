using System;
using System.Collections.Generic;

namespace Arena
{
    /// The late Alts of the Healer Ninja's Spirit Fan and the Engineer's three robot weapons (hub: LateAlts.cs). Each goes over
    /// Msg.WeaponDash with its WeaponAlt kind; the host keeps the cooldown on its clock (Player.NeAltReadyAt), your own screen in
    /// neLocalCd (the ring under you). No wire change: the robots' Alt states ride Minion.Stacks' spare bits (NeBit*), the rest is FX.
    ///   - Spirit Fan, Spirit Gale (WeaponAlt.SpiritGale, SgCd): one big 180° gust SgReach px out: every enemy shot in it turns
    ///     into one of your gust shots flying outward (SgShotDmg; marked by SgShotSpin so the look can tell them from the
    ///     fan's puffs), enemies are shoved SgShove px (not heavies or bosses), allies in it healed SgHeal. FxKind.SpiritGale.
    ///   - Iron Fist, Bulldoze (WeaponAlt.Bulldoze, BdzCd): the Tank Bot charges to your cursor (up to BdzReach from it, at
    ///     BdzSpeed), hitting each enemy on its path for BdzDmg and shoving it aside, then taunts the regular enemies within
    ///     BdzTaunt px for BdzTauntT s (they go for the bot: NeTauntTarget, from RobotTarget). FxKind.BotBulldoze.
    ///   - Stasis Gun, Triage (WeaponAlt.Triage, TriageCd): the Medic Bot dashes to the most hurt ally (you too) within TriageReach of
    ///     it and heals them TriageHeal at once. FxKind.BotTriage.
    ///   - Vector Blade, Overdrive (WeaponAlt.Overdrive, OdCd): the Assault Bot fires twice as fast for OdTime s
    ///     (Player.NeOverdriveT; TickBot), glowing hot. FxKind.BotOverdrive.
    /// The robot Alts need the robot out (built): without one, or with nobody hurt for Triage, the press does nothing and costs nothing.
    public partial class Game
    {
        // --- Numbers ---
        public const float SgCd = 6f, SgReach = 220f, SgHalf = MathX.Pi / 2f, SgShove = 90f, SgHeal = 10f;
        public const float SgShotDmg = 12f, SgShotSpeed = 600f, SgShotLife = 0.75f, SgShotSpin = 0.0001f, SgFxDur = 0.55f;
        public const float BdzCd = 8f, BdzReach = 450f, BdzSpeed = 1100f, BdzDmg = 30f, BdzAside = 80f;
        public const float BdzTaunt = 200f, BdzTauntT = 3f;
        public const float TriageCd = 8f, TriageReach = 500f, TriageHeal = 40f, TriageSpeed = 1400f;
        public const float OdCd = 10f, OdTime = 3f;
        const float NeRushMax = 1f;  // a rush gives up after this long (an ally running off, a wall)

        /// Minion.Stacks on a robot (replicated): bit 1 sent at a target (TickBot), and these.
        public const int NeBitOverdrive = 2, NeBitBulldoze = 4, NeBitTriage = 8;

        public static readonly Rgba SgJade = new Rgba(0.6f, 1f, 0.82f), BdzAmber = new Rgba(1f, 0.71f, 0.28f),
            OdHeat = new Rgba(1f, 0.42f, 0.12f);

        /// The Alt kind of a weapon of this group, 0 if not one.
        static byte NeAltOf(WeaponId id) =>
            id == WeaponId.SpiritFan ? WeaponAlt.SpiritGale : id == WeaponId.IronFist ? WeaponAlt.Bulldoze
            : id == WeaponId.StasisGun ? WeaponAlt.Triage : id == WeaponId.VectorBlade ? WeaponAlt.Overdrive : (byte)0;

        public static float NeAltCdOf(WeaponId id) =>
            id == WeaponId.SpiritFan ? SgCd : id == WeaponId.IronFist ? BdzCd : id == WeaponId.StasisGun ? TriageCd : id == WeaponId.VectorBlade ? OdCd : 0f;

        // --- Your own game ---

        float neLocalCd;  // until this group's Alt is ready again
        public float NeLocalCd => neLocalCd;

        bool LocalNinjaEngineerAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt)
        {
            neLocalCd = Math.Max(0f, neLocalCd - dt);
            byte kind = NeAltOf(me.Weapon.Id);
            if (kind == 0 || !pressed || neLocalCd > 0f)
                return false;
            if (kind != WeaponAlt.SpiritGale)
            {
                var bot = NeReadyBot(me);
                if (bot == null || kind == WeaponAlt.Triage && NeTriagePick(bot.Pos) == null)
                    return false;  // no robot out, or nobody hurt: nothing, and no cooldown
            }
            neLocalCd = NeAltCdOf(me.Weapon.Id);
            SendWeaponAlt(kind, aimAt);  // (FlameStream.cs)
            return true;
        }

        public float NinjaEngineerAltCd(WeaponId id)
        {
            float cd = NeAltCdOf(id);
            return cd > 0f ? MathX.Clamp01(neLocalCd / cd) : 0f;
        }

        public static Rgba? NinjaEngineerAltColor(WeaponId id) =>
            id == WeaponId.SpiritFan ? SgJade : id == WeaponId.IronFist ? BdzAmber
            : id == WeaponId.StasisGun ? Kits.Get(MinionKind.MedicBot).Color : id == WeaponId.VectorBlade ? OdHeat : (Rgba?)null;

        /// The player's robot once it has built in (any screen: Wind 2-3 is building, replicated), or null.
        Minion NeReadyBot(Player p)
        {
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && IsBot(m.Kind) && m.Wind < 2f && m.Kind == BotFor(p.Weapon.Id))
                    return m;
            return null;
        }

        /// The standing player with the least health for their maximum within TriageReach of `from`, if anyone there is hurt.
        Player NeTriagePick(V2 from)
        {
            Player best = null;
            foreach (var q in Players.Values)
                if (!q.Downed && q.Hp < q.MaxHp - 1f && q.Pos.CloserThan(from, TriageReach) && (best == null || q.Hp / q.MaxHp < best.Hp / best.MaxHp))
                    best = q;
            return best;
        }

        // --- Host ---

        /// A robot's dash in progress (Bulldoze or Triage), by robot id.
        class NeRush
        {
            public byte Kind;
            public V2 From, To;
            public int Ally;  // Triage: who it heals
            public float T;
            public readonly HashSet<int> Hit = new HashSet<int>();
        }

        readonly Dictionary<int, NeRush> neRushes = new Dictionary<int, NeRush>();

        /// Bulldoze's taunt: enemy id -> (robot id, host clock it ends).
        readonly Dictionary<int, KeyValuePair<int, float>> neTaunts = new Dictionary<int, KeyValuePair<int, float>>();
        readonly List<int> neDrop = new List<int>();

        bool HostNinjaEngineerAlts(Player p, int kind, V2 target)
        {
            if (kind != WeaponAlt.SpiritGale && kind != WeaponAlt.Bulldoze && kind != WeaponAlt.Triage && kind != WeaponAlt.Overdrive)
                return false;
            if (NeAltOf(p.Weapon.Id) != kind || p.Downed || p.StunT > 0f || hostClock < p.NeAltReadyAt || State == MatchState.GameOver)
                return true;
            if (kind == WeaponAlt.SpiritGale)
            {
                HostSpiritGale(p, target);
                return true;
            }
            var bot = BotOf(p);
            if (bot == null || bot.SentT < BotBuild || bot.Kind != BotFor(p.Weapon.Id) || neRushes.ContainsKey(bot.Id))
                return true;  // no robot out (or still building, or already dashing): nothing, no cooldown
            if (kind == WeaponAlt.Overdrive)
            {
                p.NeOverdriveT = OdTime;
                BroadcastFx(FxKind.BotOverdrive, bot.Pos, OdHeat, bot.Def.Radius, 0.6f, Sfx.AmmoSpin);
            }
            else if (kind == WeaponAlt.Bulldoze)
            {
                V2 to = ClampToArena(bot.Pos + (target - bot.Pos).LimitLength(BdzReach), bot.Def.Radius);
                neRushes[bot.Id] = new NeRush { Kind = WeaponAlt.Bulldoze, From = bot.Pos, To = to };
                bot.Aim = (to - bot.Pos).Angle;
                BroadcastSound(Sfx.BulldozeCharge);
            }
            else
            {
                var q = NeTriagePick(bot.Pos);
                if (q == null)
                    return true;  // nobody hurt: nothing, no cooldown
                neRushes[bot.Id] = new NeRush { Kind = WeaponAlt.Triage, From = bot.Pos, To = q.Pos, Ally = q.Id };
            }
            p.NeAltReadyAt = hostClock + NeAltCdOf(p.Weapon.Id);
            return true;
        }

        /// Spirit Gale: the 180° gust toward `aimAt`.
        void HostSpiritGale(Player p, V2 aimAt)
        {
            p.NeAltReadyAt = hostClock + SgCd;
            float aim = (aimAt - p.Pos).Angle, reach = SgReach * p.Stats.FanReachMult;  // (Gale Fan reaches it too)
            var turned = new List<Bullet>();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && !b.Pos.FartherThan(p.Pos, reach + b.Radius) && AngleTo(p.Pos, b.Pos, aim) <= SgHalf)
                    turned.Add(b);
            foreach (var b in turned)
            {
                KillBullet(b.Id);
                V2 away = AwayFrom(b.Pos, p.Pos, V2.FromAngle(aim));
                SpawnBullet(Defs.GustShot, b.Pos, away * SgShotSpeed, SgShotSpin, SgShotLife, SgShotDmg * p.Stats.DmgMult, p.Id);
            }
            var shoved = new List<Enemy>();
            foreach (var e in FoesInCone(p.Pos, aim, SgHalf, reach, by: p.Id))
                shoved.Add(e);
            foreach (var e in shoved)
            {
                V2 away = AwayFrom(e.Pos, p.Pos, V2.FromAngle(aim));
                WindHit(e, away);  // Wind.cs
                if (!Heavy(e))
                    KnockEnemy(e, away * SgShove);
            }
            float heal = SgHeal * p.Stats.FanHealMult;
            foreach (var q in Players.Values)
                if (q.Id != p.Id && !q.Downed && TtInCone(p.Pos, aim, SgHalf, reach, q))
                    Heal(q, heal, p, "Spirit Gale");
            p.Run.ShotsFired++;
            BroadcastFx(FxKind.SpiritGale, p.Pos, new V2(aim, SgHalf), SgJade, reach, SgFxDur, Sfx.TessenGust);
        }

        /// Host, from TickBot: a robot mid-dash moves itself (true: TickBot does nothing else this tick).
        bool NeBotRushing(Minion m, Player owner, float dt)
        {
            NeRush r;
            if (!neRushes.TryGetValue(m.Id, out r))
                return false;
            r.T += dt;
            Player ally = null;
            bool triage = r.Kind == WeaponAlt.Triage;
            if (triage)
            {
                if (!Players.TryGetValue(r.Ally, out ally) || ally.Downed)
                {
                    neRushes.Remove(m.Id);  // gone or down: the dash stops
                    return false;
                }
                r.To = ally.Pos;
            }
            V2 to = r.To - m.Pos;
            float stop = triage ? ally.Def.BodyR + m.Def.Radius : 0f, step = (triage ? TriageSpeed : BdzSpeed) * dt, left = to.Length - stop;
            V2 dir = to.IsZero ? V2.FromAngle(m.Aim) : to.Normalized();
            V2 was = m.Pos;
            bool there = left <= step || r.T >= NeRushMax;
            m.Pos = ClampToArena(m.Pos + dir * Math.Max(0f, Math.Min(step, left)), m.Def.Radius);
            m.Aim = dir.Angle;
            m.Wind = 0f;
            m.Stacks = (owner.NeOverdriveT > 0f ? NeBitOverdrive : 0) | (triage ? NeBitTriage : NeBitBulldoze);
            m.LinkTo = 0;
            if (!triage)
            {
                float dmg = BdzDmg * owner.Stats.DmgMult;
                foreach (var e in FoesInBox(was, m.Pos, m.Def.Radius + 6f, by: owner.Id))
                {
                    if (!r.Hit.Add(e.Id))
                        continue;
                    HurtEnemy(e, dmg, owner.Id);
                    V2 rel = e.Pos - m.Pos;
                    V2 side = dir.Orthogonal();
                    if (rel.Dot(side) < 0f)
                        side = -side;
                    if (!Heavy(e))
                        KnockEnemy(e, side * BdzAside + dir * 25f);
                    BroadcastFx(FxKind.Spark, e.Pos, BdzAmber, e.Radius + 14f, 0.25f, r.Hit.Count == 1 ? Sfx.BruteBash : Sfx.None);
                }
            }
            if (!there)
                return true;
            neRushes.Remove(m.Id);
            if (triage)
            {
                Heal(ally, TriageHeal, owner, "Triage");
                BroadcastFx(FxKind.BotTriage, r.From, m.Pos, m.Def.Color, ally.Id, 0.7f, Sfx.LightHeal);
            }
            else
            {
                foreach (var e in Enemies.Values)
                    if (Targetable(e) && !e.Def.IsBoss && e.Pos.CloserThan(m.Pos, BdzTaunt + e.Radius))
                        neTaunts[e.Id] = new KeyValuePair<int, float>(m.Id, hostClock + BdzTauntT);
                BroadcastFx(FxKind.BotBulldoze, r.From, m.Pos, BdzAmber, BdzTaunt, 0.8f, Sfx.RoarTaunt);
            }
            m.Stacks = owner.NeOverdriveT > 0f ? NeBitOverdrive : 0;
            return true;
        }

        /// Host, from TickBot: Overdrive's second share of the robot's cooldown each tick (so it fires twice as fast).
        void NeOverdriveTick(Minion m, Player owner, float dt)
        {
            if (owner.NeOverdriveT > 0f)
                m.Cd -= dt * owner.Stats.FireRateMult;
        }

        /// Host, from RobotTarget (EnemyAI): an enemy Bulldoze taunted goes for that robot while the taunt lasts.
        bool NeTauntTarget(Enemy e, out V2 at)
        {
            at = default(V2);
            KeyValuePair<int, float> t;
            Minion m;
            if (neTaunts.Count == 0 || !neTaunts.TryGetValue(e.Id, out t) || hostClock >= t.Value || !Minions.TryGetValue(t.Key, out m))
                return false;
            at = m.Pos;
            return true;
        }

        void TickNinjaEngineerAlts(float dt)
        {
            foreach (var p in Players.Values)
                if (p.NeOverdriveT > 0f)
                    p.NeOverdriveT = p.Weapon.Id == WeaponId.VectorBlade && BotOf(p) != null ? Math.Max(0f, p.NeOverdriveT - dt) : 0f;
            neDrop.Clear();
            foreach (var kv in neRushes)
                if (!Minions.ContainsKey(kv.Key))
                    neDrop.Add(kv.Key);
            foreach (int id in neDrop)
                neRushes.Remove(id);
            neDrop.Clear();
            foreach (var kv in neTaunts)
                if (hostClock >= kv.Value.Value || !Enemies.ContainsKey(kv.Key) || !Minions.ContainsKey(kv.Value.Key))
                    neDrop.Add(kv.Key);
            foreach (int id in neDrop)
                neTaunts.Remove(id);
        }

        /// The lobby preview's ALT FIRE (ShowcaseAlt.cs): it never pulls the trigger, so a robot weapon's robot is put out (built) for
        /// its Alt, and for Triage you are hurt.
        public void ShowcaseBot(Player me)
        {
            var kind = BotFor(me.Weapon.Id);
            if (kind == MinionKind.None)
                return;
            if (BotOf(me) == null)
            {
                var m = SpawnMinion(kind, me, ClampToArena(me.Pos + new V2(110f, -60f), Kits.Get(kind).Radius), -1f, true);
                m.MaxHp = m.Hp = BotMaxHp(Wave, kind);
                m.Aim = me.Aim;
                m.SentT = BotBuild;
            }
            if (kind == MinionKind.MedicBot)
                me.Hp = Math.Min(me.Hp, me.MaxHp * 0.5f);
        }

        // --- Bots (WeaponDef.BotAlt, BotWeaponAlt.cs) ---

        /// The Spirit Gale when shots are coming in, or into a crowd in front.
        static bool SpiritFanBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.NeLocalCd > 0f || v.Incoming < 2 && v.Near < 3)
                return false;
            if (v.ShootAt != null)
                aimAt = v.ShootAt.Pos;
            return g.Tap(true, 1f);
        }

        /// Bulldoze into what the bot shoots at, once its robot is out and a few enemies are about.
        static bool IronFistBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var bot = g.NeLocalCd > 0f || v.ShootAt == null ? null : g.NeReadyBot(v.Me);
            if (bot == null || g.EnemiesNear(bot.Pos, 300f) < 2)
                return false;
            aimAt = v.ShootAt.Pos;
            return g.Tap(true, 1f);
        }

        /// Triage when someone near its robot is under 60%.
        static bool StasisGunBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var bot = g.NeLocalCd > 0f ? null : g.NeReadyBot(v.Me);
            var q = bot != null ? g.NeTriagePick(bot.Pos) : null;
            return g.Tap(q != null && q.Hp < q.MaxHp * 0.6f, 1f);
        }

        /// Overdrive when its robot has enemies to shoot.
        static bool VectorBladeBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var bot = g.NeLocalCd > 0f ? null : g.NeReadyBot(v.Me);
            return g.Tap(bot != null && g.EnemiesNear(bot.Pos, 320f) >= 2, 1f);
        }
    }

    public partial class Player
    {
        public float NeAltReadyAt;  // host: the host clock when this player's Spirit Fan / robot weapon Alt is ready again (NinjaEngineerAlts.cs)
        public float NeOverdriveT;  // host: Overdrive's seconds left (the Assault Bot firing twice as fast)
    }
}
