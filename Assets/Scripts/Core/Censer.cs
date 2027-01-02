using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Censer (Healer Knight; Docs/CenserRework.md). Its moves' poses, times and numbers are CenserMotion.cs's.
    ///   - Chain: Sweep, Return Sweep, Rising Swing (everyone in front up in the air), Benediction (the chain let out for a full turn), then it starts over;
    ///     CenserChainWindow after a step without a press it does too. Every step hurts, heals everyone near you and leaves incense; the Benediction heals 1 more
    ///     for each enemy it hit. The step is Player.Combo's low 3 bits, a count above them.
    ///   - Embers (Player.Embers, replicated): each enemy a step hits lights one, up to EmberBase plus one per extra projectile. They never fade.
    ///   - Alt (the weapon-action key): Lifeline, which needs an Ember and spends them all, each one making it stronger. The head flies to the ally you point at
    ///     (LifelineTarget), heals them and hauls them along the chain to your side, safe; enemies in the way are struck and knocked aside; where they land they are
    ///     healed again in a cloud of incense, and a shockwave goes out from you. A downed ally gets a fifth of their revive at once and the cloud revives them
    ///     twice as fast. Pointed at nobody, the head goes to the cursor and is hauled back through whoever is in the way.
    ///     Your game sends Msg.WeaponDash (WeaponAlt.Lifeline, aimed at the cursor); the host does the rest.
    /// Each step is one effect (FxKind.CenserStep), each Lifeline one (FxKind.CenserLifeline), and each enemy struck one (FxKind.CenserHit): Game/CenserLook.cs,
    /// Game/Views/Models/CenserMoves.cs.
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef CenserDef() => new WeaponDef
        {
            Damage = 18f, FireInterval = 0.26f, Reach = 104f, Grow = 18f,
            Id = WeaponId.Censer, Kit = Kit.Knight, Role = Role.Healer, Choice = 2, Melee = true,
            BotAlt = CenserBotAlt,
            Name = "Censer",
            Desc = "Primary Fire: A four-step censer chain that heals allies, throws enemies in the air and leaves incense that makes enemy shots stray.\n\nAlternative Fire: Lifeline: haul an ally to your side through the crowd, heal them and send out a shockwave.",
            ExtraDesc = "+18 px reach, +1 HP on every heal and +1 Ember",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef CenserCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Censer }, MaxStacks = 2, Name = "Thick Incense", Desc = "The Censer's incense clouds are 30% bigger and last 2 s longer",
            Apply = s => { s.IncenseSizeMult += 0.3f; s.IncenseBonusTime += 2f; } };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef IncenseZone() => new ZoneDef { Name = "Incense", Color = new Rgba(0.85f, 0.8f, 0.6f), HealRate = 4f };  // the Censer's puffs and clouds (Censer.cs); enemy shots fired inside it stray

        public const float IncenseStray = 0.35f;  // enemy shots fired inside the Censer's incense stray this far either side

        public const float CenserChainWindow = 0.6f, CnFxTail = 0.3f;  // after a step, until the chain forgets its place; an effect outlasts its move by this much
        public const float BenedictionBonus = 4f;  // the Benediction heals +1 per enemy hit, up to this
        public const float PuffRadius = 42f, PuffTime = 2.5f, BenedictionCloudR = 78f, BenedictionCloudT = 4f, RisePuffAhead = 80f;
        public const int EmberBase = 5;
        public const float LifelineReach = 280f, LifelineCooldown = 6f, LifelinePerEmber = 0.15f;  // each Ember after the first: damage and healing up by this much
        public const float LifelineDmg = 16f, LifelineWaveDmg = 20f, LifelineWaveR = 116f, LifelineHalfW = 20f;  // to those on the way, and by the wave; how far off the line the head strikes (and its body)
        public const float LifelineCatchHeal = 4f, LifelineHeal = 8f, LifelineHealR = 90f, LifelineCloudR = 60f, LifelineCloudT = 4f;
        public const float LifelineReviveKick = 0.2f, LifelineReviveBoost = 1f;  // a downed ally: this share of the revive as they land; in the cloud revived this much faster (1 = twice as fast)
        public const float LifelinePickR = 120f, LifelinePickArc = 0.35f;        // an ally is the one you point at within this of the cursor, or this far off your aim (radians)
        public static readonly V2 LifelineSpot = new V2(26f, -46f);              // where an ally is set down: px ahead, to your right
        public static readonly Rgba CenserGold = new Rgba(1f, 0.81f, 0.43f);

        // FxKind.CenserHit's code: the move, + CnHitMore for all but the first a move strikes; the Lifeline's wave has its own
        public const int CnHitMore = 20, CnHitWave = 10;

        enum CnDue : byte { Heal, Smoke }
        class CnEvent { public int Owner, Extra; public float Wait, Far, Aim; public CnDue Kind; public CenserMotion.Move Move; }
        readonly List<CnEvent> cnEvents = new List<CnEvent>();

        class LifelineRun
        {
            public int Owner, Ally = -1, Stage;     // Stage: 0 flying out, 1 caught, 2 hauling, 3 home
            public float T, Mult;
            public V2 From, To, At;                 // the haul: from, to, and how far it has got
            public readonly HashSet<int> Struck = new HashSet<int>();
        }
        readonly List<LifelineRun> lifelines = new List<LifelineRun>();

        float censerLocalCd;   // your own game: until the key throws it again (the host checks its own)
        public float LifelineCd => censerLocalCd;

        /// How many Embers the Censer can hold: five, and one more for each extra projectile.
        public int EmberCap(Player p) => EmberBase + ExtraShots(p);

        /// The Censer's reach against its base (upgrades), and its moves' px by it.
        public float CenserFar(Player p) => MeleeReach(p, p.Weapon.Reach + p.Weapon.Grow * ExtraShots(p)) / CenserMotion.BaseReach;

        /// Host: one press of Fire with the Censer: the next step of the chain.
        void FireCenser(Player p, float aim, float dmg, int extra)
        {
            int last = CenserMotion.StepOf(p.Combo);
            int step = last >= 1 && last < CenserMotion.Chain && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            var m = CenserMotion.Of(step);
            float rate = Math.Max(0.2f, FireRate(p)), far = CenserFar(p), dur = m.Len / rate;
            p.FireCd = dur;
            p.ComboT = dur + CenserChainWindow;
            p.CnHits = 0;
            BroadcastFx(FxKind.CenserStep, p.Pos, p.Pos + V2.FromAngle(aim) * (CenserMotion.BaseReach * far), CenserGold, p.Id * 10 + step, dur + CnFxTail, m.Sound);
            float hurt = m.Dmg * p.Weapon.Damage / CenserMotion.Of(1).Dmg * dmg;
            int group = ++sweepCount;
            if (m.Half > 0f)
                CenserSwing(p, m, aim, m.Half * MathX.Pi / 180f, far, hurt, m.From / rate, group, false);
            else
            {
                bool first = true;
                foreach (var q in m.Slices(m.From, m.To))
                {
                    CenserSwing(p, m, aim + q.Mid, q.Half, far, hurt, q.T / rate, group, !first);
                    first = false;
                }
            }
            cnEvents.Add(new CnEvent { Owner = p.Id, Kind = CnDue.Heal, Move = m, Wait = m.HealAt / rate, Far = far, Aim = aim, Extra = extra });
            cnEvents.Add(new CnEvent { Owner = p.Id, Kind = CnDue.Smoke, Move = m, Wait = m.SmokeAt / rate, Far = far, Aim = aim });
        }

        Swing CenserSwing(Player p, CenserMotion.Move m, float aim, float half, float far, float dmg, float delay, int group, bool slice)
        {
            var s = new Swing { Owner = p.Id, Aim = aim, HalfArc = half, Reach = m.Reach * far, Dmg = dmg, Delay = delay, NoFx = true, LaunchAgain = true, CenserStep = (byte)m.Id, Sweep = group, Slice = slice };
            HalberdBlow(s, m.Push, m.Up, m.Stun);
            QueueSwing(s);
            return s;
        }

        /// Host, from LandSwing: a step struck `hits`: an Ember for each, a mark on the nearest few. True: the first it has struck.
        bool CenserLands(Player p, Swing s, List<Enemy> hits)
        {
            bool first = p.CnHitSweep != s.Sweep, wave = s.CenserStep == (int)CnMove.Lifeline;
            p.CnHitSweep = s.Sweep;
            if (!wave)
            {
                p.Embers = (byte)Math.Min(EmberCap(p), p.Embers + hits.Count);
                p.CnHits += hits.Count;
            }
            if (first)
                BroadcastSound(wave || s.CenserStep == (int)CnMove.Benediction ? Sfx.CenserHitHeavy : Sfx.CenserHit);
            var m = CenserMotion.Of(s.CenserStep);
            float turn = m.Half > 0f || wave ? 0f : MathX.Pi / 2f * Math.Sign(m.Bearing(m.To) - m.Bearing(m.From));
            for (int i = 0; i < hits.Count && i < 6; i++)
            {
                float way = wave ? (hits[i].Pos - p.Pos).Angle : s.Aim + turn;
                CenserHitCue(p, hits[i], way, (wave ? CnHitWave : s.CenserStep) + (first && i == 0 ? 0 : CnHitMore));
            }
            return first;
        }

        void CenserHitCue(Player p, Enemy e, float way, int code) =>
            BroadcastFx(FxKind.CenserHit, e.Pos - V2.FromAngle(way) * (e.Radius * 0.4f), new V2(p.Id, code), CenserGold, way, 0.6f, Sfx.None);

        /// A step's heal goes out: everyone within its reach, you too.
        void CenserMend(Player p, CnEvent h)
        {
            bool bell = h.Move.Id == CnMove.Benediction, blessed = false;  // blessed: an ally (not you) in reach: it chimes
            float heal = h.Move.Heal + h.Extra + (bell ? Math.Min(BenedictionBonus, p.CnHits) : 0f);
            foreach (var q in Players.Values)
            {
                if (q.Downed || q.Pos.FartherThan(p.Pos, h.Move.HealR))
                    continue;
                blessed |= q.Id != p.Id;
                Heal(q, heal, p);
            }
            if (bell || blessed)
                BroadcastSound(bell ? Sfx.CenserBell : Sfx.CenserBless);
        }

        /// A step's incense: a puff where the sweeps end and ahead of the Rising Swing, a cloud at your feet for the Benediction.
        void CenserSmoke(Player p, CnEvent h)
        {
            V2 at = p.Pos;
            if (h.Move.Id == CnMove.Benediction)
            {
                AddZone(ZoneKind.Incense, p, at, BenedictionCloudR, BenedictionCloudT);
                return;
            }
            if (h.Move.Id == CnMove.RisingSwing)
                at += V2.FromAngle(h.Aim) * (RisePuffAhead * h.Far);
            else
            {
                var b = h.Move.HeadAt(h.Move.SmokeAt);
                at += V2.FromAngle(h.Aim + b.Deg * MathX.Pi / 180f) * (b.Out * h.Far);
            }
            AddZone(ZoneKind.Incense, p, ClampToArena(at, 10f), PuffRadius, PuffTime);
        }

        /// Host, every tick: the chain forgets its place, heals and incense come due, Lifelines run.
        void TickCenser(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.CenserCd = Math.Max(0f, p.CenserCd - dt);
                if (p.Weapon.Id != WeaponId.Censer)
                    continue;
                if (CenserMotion.StepOf(p.Combo) != 0 && ((p.ComboT -= dt) <= 0f || p.Downed))
                    p.Combo &= ~7;  // back to the Sweep (the count stays)
            }
            for (int i = cnEvents.Count - 1; i >= 0; i--)
            {
                var h = cnEvents[i];
                Player p;
                bool gone = !Players.TryGetValue(h.Owner, out p) || p.Downed || p.Weapon.Id != WeaponId.Censer;
                if (!gone && (h.Wait -= dt) > 0f)
                    continue;
                cnEvents.RemoveAt(i);
                if (gone)
                    continue;
                if (h.Kind == CnDue.Heal)
                    CenserMend(p, h);
                else
                    CenserSmoke(p, h);
            }
            for (int i = lifelines.Count - 1; i >= 0; i--)
                if (!TickLifeline(lifelines[i], dt))
                    lifelines.RemoveAt(i);
        }

        // --- Lifeline -----------------------------------------------------------------------------------------------

        /// The ally a Lifeline aimed at `aimAt` goes to: the one nearest the cursor, if they're in reach and you point at them; null: nobody.
        public Player LifelineTarget(Player p, V2 aimAt)
        {
            Player best = null;
            V2 d = aimAt - p.Pos;
            float aim = d.Length > 1f ? d.Angle : p.Aim;
            foreach (var q in Players.Values)
            {
                if (q.Id == p.Id || q.Pos.FartherThan(p.Pos, LifelineReach + q.Def.BodyR))
                    continue;
                if (q.Pos.FartherThan(aimAt, LifelinePickR) && Math.Abs(MathX.WrapPi((q.Pos - p.Pos).Angle - aim)) > LifelinePickArc)
                    continue;
                if (best == null || q.Pos.DistanceSq(aimAt) < best.Pos.DistanceSq(aimAt))
                    best = q;
            }
            return best;
        }

        /// Host: the weapon-action key with the Censer, aimed at `aimAt`: Lifeline, if it's ready and there is an Ember.
        void HostLifeline(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.Censer || p.CenserCd > 0f || p.Embers == 0 || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || State == MatchState.GameOver)
                return;
            ResetCenserChain(p);
            p.TapQueued = false;
            var ally = LifelineTarget(p, aimAt);
            V2 to = aimAt - p.Pos, dir = to.Length > 1f ? to.Normalized() : V2.FromAngle(p.Aim);
            V2 at = ally != null ? ally.Pos : ClampToArena(p.Pos + dir * Math.Min(LifelineReach, Math.Max(60f, to.Length)), 10f);
            float mult = 1f + LifelinePerEmber * (p.Embers - 1);
            p.Embers = 0;
            p.CenserCd = LifelineCooldown - 0.05f;  // (slack for a guest's trip, which keeps the real cooldown)
            p.FireCd = Math.Max(p.FireCd, CenserMotion.LineBack);  // no swings until the head is back
            lifelines.Add(new LifelineRun { Owner = p.Id, Ally = ally != null ? ally.Id : -1, Mult = mult, To = at, At = at });
            string was = CreditTo("weapon");
            var wave = CenserSwing(p, CenserMotion.Of(CnMove.Lifeline), p.Aim, MathX.Pi, 1f, LifelineWaveDmg * mult * p.Stats.DmgMult, CenserMotion.LineWave, ++sweepCount, false);
            dmgSrc = was;
            wave.Reach = LifelineWaveR * CenserFar(p);
            HalberdBlow(wave, 22f, 10f, 0.6f);
            BroadcastFx(FxKind.CenserLifeline, p.Pos, at, CenserGold, p.Id + 1000 * (ally != null ? ally.Id + 1 : 0), CenserMotion.Of(CnMove.Lifeline).Len + CnFxTail, Sfx.CenserThrow);
        }

        /// Host, every tick of a Lifeline; false: it's over.
        bool TickLifeline(LifelineRun r, float dt)
        {
            Player p, ally = null;
            if (!Players.TryGetValue(r.Owner, out p) || p.Downed)
                return false;
            if (r.Ally >= 0)
                Players.TryGetValue(r.Ally, out ally);
            r.T += dt;
            if (r.Stage == 0 && r.T >= CenserMotion.LineLand)
            {
                r.Stage = 1;
                if (ally != null)
                {
                    ally.InvulnT = Math.Max(ally.InvulnT, CenserMotion.LineHome - r.T + 0.4f);  // nothing touches them on the way in
                    if (!ally.Downed)
                        Heal(ally, LifelineCatchHeal * r.Mult, p);
                    BroadcastSound(Sfx.CenserBless);
                }
                else
                    LifelineStrike(p, r, r.To, r.To);
            }
            if (r.Stage == 1 && r.T >= CenserMotion.LinePull)
            {
                r.Stage = 2;
                V2 dir = V2.FromAngle(p.Aim);
                r.From = r.At = ally != null ? ally.Pos : r.To;
                r.To = ally != null ? ClampToArena(p.Pos + dir * LifelineSpot.X + new V2(-dir.Y, dir.X) * LifelineSpot.Y, ally.Def.BodyR) : p.Pos;
                if (ally != null && !ally.Downed)
                    CarryPlayer(ally, r.To, CenserMotion.LineHome - CenserMotion.LinePull);
            }
            if (r.Stage == 2)
            {
                V2 was = r.At;
                r.At = r.From + (r.To - r.From) * MathX.Clamp01((r.T - CenserMotion.LinePull) / (CenserMotion.LineHome - CenserMotion.LinePull));
                if (ally != null && ally.Downed)
                    MovePlayer(ally, r.At);  // (a downed ally can't be carried by their own game)
                LifelineStrike(p, r, was, r.At);
                if (r.T >= CenserMotion.LineHome)
                {
                    r.Stage = 3;
                    LifelineHome(p, ally, r);
                }
            }
            if (r.T < CenserMotion.LineBack)
                return true;
            BroadcastSound(Sfx.CenserCatch);  // the head back on its chain
            return false;
        }

        /// The head (and whoever it has hold of) goes from `a` to `b`: everyone it meets is struck and knocked aside, once.
        void LifelineStrike(Player p, LifelineRun r, V2 a, V2 b)
        {
            V2 way = (r.To - r.From).IsZero || r.Stage < 2 ? (r.To - p.Pos).Normalized() : (r.To - r.From).Normalized(), side = new V2(-way.Y, way.X);
            string was = CreditTo("weapon");
            foreach (var e in FoesInCircle((a + b) * 0.5f, a.DistanceTo(b) * 0.5f + LifelineHalfW + 8f, by: p.Id))
            {
                float u = MathX.Clamp01(Dot(e.Pos - a, b - a) / Math.Max(0.01f, a.DistanceSq(b)));
                if (e.Pos.FartherThan(a + (b - a) * u, LifelineHalfW + e.Radius) || !r.Struck.Add(e.Id))
                    continue;
                float dmg = LifelineDmg * r.Mult * p.Stats.DmgMult;
                V2 go = side * (Dot(e.Pos - a, side) >= 0f ? 1f : -1f);
                HurtEnemy(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.KnightSlash, go);
                Daze(e);
                if (!e.Def.IsBoss)
                    Stun(e, 0.5f);
                PushFoe(e, go * 42f + way * 10f);
                if (!Heavy(e))
                {
                    Launch(e, HbAir(14f), e.Stand == null);
                }
                CenserHitCue(p, e, go.Angle, (int)CnMove.Lifeline + (r.Struck.Count == 1 ? 0 : CnHitMore));
                if (r.Struck.Count == 1)
                    BroadcastSound(Sfx.CenserHit);
            }
            dmgSrc = was;
        }

        /// They land by you: everyone near them is healed, in a cloud of incense (the wave is a swing of its own).
        void LifelineHome(Player p, Player ally, LifelineRun r)
        {
            var z = AddZone(ZoneKind.Incense, p, r.To, LifelineCloudR, LifelineCloudT);
            z.ExtraRevive = LifelineReviveBoost;  // as in Guardian's Oath's ward
            foreach (var q in Players.Values)
            {
                if (q != ally && q.Pos.FartherThan(r.To, LifelineHealR))
                    continue;
                if (!q.Downed)
                    Heal(q, LifelineHeal * r.Mult, p);
                else if (q == ally)
                {
                    q.Revive = Math.Min(0.99f, q.Revive + LifelineReviveKick);
                    q.ReviveBy = p.Id;
                }
            }
            BroadcastSound(Sfx.CenserLand);
        }

        /// Raising the parry starts the chain over: what hasn't landed yet never does (a Lifeline already out comes home all the same).
        void ResetCenserChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.CenserStep > 0 && s.CenserStep != (int)CnMove.Lifeline && s.Delay > 0f);
            cnEvents.RemoveAll(h => h.Owner == p.Id);
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int cnCountSeen = -1;
        float cnStepWait = -1f, cnStepTime, cnStepIn;

        /// Your own game, every tick: Lifeline's cooldown and key, and a step carries you in a little if you're standing still.
        /// True while the Censer is out (nothing else uses the key then).
        bool LocalCenser(Player me, V2 move, V2 aimAt, bool pressed, float dt)
        {
            censerLocalCd = Math.Max(0f, censerLocalCd - dt);
            if (me.Weapon.Id != WeaponId.Censer)
            {
                cnCountSeen = -1;
                cnStepWait = -1f;
                return false;
            }
            if (cnStepWait >= 0f && (cnStepWait -= dt) < 0f && move.IsZero)
                StepAhead(me, cnStepIn, cnStepTime);
            int count = me.Combo >> 3, step = CenserMotion.StepOf(me.Combo);
            bool news = cnCountSeen >= 0 && count != cnCountSeen && step >= 1 && step <= CenserMotion.Chain;
            cnCountSeen = count;
            if (news)
            {
                var m = CenserMotion.Of(step);
                cnStepWait = m.StepIn > 0f ? m.StepAt : -1f;
                cnStepTime = m.StepTime;
                cnStepIn = m.StepIn;
            }
            if (!pressed || censerLocalCd > 0f || me.Embers == 0 || me.Downed || me.StunT > 0f || me.Parrying)
                return true;
            censerLocalCd = LifelineCooldown;
            cnStepWait = -1f;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Lifeline, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Lifeline);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Lifeline to an ally who's down or hurt, else through a crowd once a few Embers are lit.
        static bool CenserBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (me.Embers == 0 || g.LifelineCd > 0f)
                return false;
            var help = v.Downed ?? (v.Lowest != null && v.Lowest.Hp < v.Lowest.MaxHp * 0.6f ? v.Lowest : null);
            if (help != null && (help.Id == me.Id || help.Pos.FartherThan(me.Pos, LifelineReach)))
                help = null;
            var e = v.ShootAt;
            if (help == null && (e == null || v.ShootD > LifelineReach || me.Embers < 3))
                return false;
            if (!g.Tap(true, 1f))
                return false;
            aimAt = help != null ? help.Pos : e.Pos;
            return true;
        }

        bool InIncense(V2 pos)
        {
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.Incense && pos.WithinReach(z.Pos, z.Radius))
                    return true;
            return false;
        }
    }
}
