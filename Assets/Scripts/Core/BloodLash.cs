using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Blood Lash's host state.
    public partial class Player
    {
        public float HmLashAt;        // host: the host clock when Thousand Lashes is ready again (HemomancerAlts.cs)
        public float LashAltT;        // host: Thousand Lashes still going, s
        public int LashHitPress;      // host: the press whose first hit has been counted
        public readonly HashSet<int> LashStruck = new HashSet<int>();  // host: who Thousand Lashes has struck (a Clot for each)
    }

    /// The tank Hemomancer's Blood Lash (Docs/BloodLashRework.md). Its moves' poses, times and numbers are BloodLashMotion.cs's.
    ///   - Chain: Flay (a sweep across your front; its tip taunts), Viper (the tip bites from enemy to enemy), Crossfang (two cracks ahead), Undertow (a full circle low
    ///     down: trips them and drags them in) and the Spine Splitter (a line of thorns); LashChainWindow s after a step without a press it starts over. The step is
    ///     Player.Combo's low 3 bits, a count above them.
    ///   - Every lash that lands hooks the enemy with a blood chain: a link or two, up to LashMaxLinks an enemy (Crimson Whip: one more). The chains are the player's:
    ///     `Player.Chains` (enemy ids) and `Player.ChainLinks`, both replicated; `ChainT` (host) holds them LashLinkHold s after the enemy's last hit, then a link
    ///     drops every LashLinkFade s. A chain snaps past LashBreak px.
    ///   - The Spine Splitter rips every chain out: LashRipPer damage a link to whoever was on it, and the links become Clot (1 a link, up to ClotMax: 4% less damage
    ///     taken each, Hemomancer.cs).
    ///   - Alt (the weapon-action key), Thousand Lashes (WeaponAlt.ThousandLashes, sent and cooled down by HemomancerAlts.cs): ten lashes at everyone in front of you,
    ///     wherever you turn, then one from overhead that throws them. A Clot for each enemy struck.
    /// Each move is one effect (FxKind.LashStep), each of Viper's bites one at the press (LashMark: who it goes for), each enemy struck one (LashHit) and each chain ripped
    /// out one (LashRip): Game/BloodLashLook.cs, Game/Views/Models/LashMoves.cs.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef BloodLashDef() => new WeaponDef
        {
            Damage = 52f, FireInterval = 0.62f, Reach = 185f, Grow = 20f,
            Id = WeaponId.BloodLash, Kit = Kit.Hemomancer, Role = Role.Tank, Choice = 0, Melee = true,
            BotAlt = BloodLashBotAlt,
            Name = "Blood Lash",
            Desc = "Primary Fire: A five-step blood whip. Every hit hooks blood links; the last step rips them out for damage and Clot.\n\nAlternative Fire: Thousand Lashes, ten lashes ahead, then one that throws them (9 s cooldown).",
            ExtraDesc = "+20 px reach, +1 link per enemy and +1 max Clot",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef BloodLashCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BloodLash }, MaxStacks = 2, Name = "Crimson Whip", Desc = "The Blood Lash reaches 20% farther, each enemy holds one more link, and each Clot stack cuts 1% more damage",
            Apply = s => { s.LashReachMult += 0.2f; s.LashLinkBonus++; s.ClotCutBonus += 0.01f; } };

        public const int ClotMaxBase = 5;
        public const float ClotCutEach = 0.04f, ClotHold = 3f, ClotFade = 0.5f;  // each Clot stack; how long they hold, then one fades per ClotFade
        static readonly Rgba LashRed = new Rgba(0.85f, 0.1f, 0.18f);

        public const float LashChainWindow = 0.8f, LashFxTail = 0.5f;  // an effect outlasts its move by this much
        public const int LashMaxLinks = 4;
        public const float LashLinkHold = 3f, LashLinkFade = 0.5f, LashBreak = 400f;
        public const float LashRipPer = 20f;
        public const float LashTipFrom = 0.7f, LashTaunt = 1.5f;  // Flay: the outer 30% of its reach hooks one more link, and taunts
        public const float LashAgain = 10f, LashBiteSlack = 1.3f; // Viper: a bite on one it has bitten already; how much farther than its reach one may have got by its bite
        const float LashTug = 20f;                                // Undertow drags them in this far, px
        public const float LashAltCd = 9f;

        // FxKind.LashHit's code: the move, + LashHitMore for all but the first a lash strikes; Thousand Lashes' last has its own
        public const int LashHitMore = 20, LashHitFinale = 10;

        class LashRipRun { public int Owner; public float Wait, Dmg; }
        readonly List<LashRipRun> lashRips = new List<LashRipRun>();

        /// The Blood Lash step in `combo` (1 to 5; 0 none yet).
        public static int LashStepOf(int combo) => BloodLashMotion.StepOf(combo);

        /// The most links one enemy can hold for `p` (Crimson Whip: one more a card; each extra projectile: one more, as it raises ClotMax).
        public static int LashLinkCap(Player p) => LashMaxLinks + p.Stats.LashLinkBonus + Math.Max(0, p.ClotMax - ClotMaxBase);

        /// The links `p` has on enemy `id` (0: none).
        public static int LinksOn(Player p, int id)
        {
            int k = p.Chains.IndexOf(id);
            return k < 0 ? 0 : p.ChainLinks[k];
        }

        /// The whip's reach against its base (upgrades): its moves' px by it.
        public float LashFar(Player p) => MeleeReach(p, p.Weapon.Reach + p.Weapon.Grow * ExtraShots(p)) * p.Stats.LashReachMult / BloodLashMotion.Of(LashMove.Flay).Reach;

        /// Host: one press of Fire with the Blood Lash (from FireBloodWeapon): the next step of the chain.
        void FireBloodLash(Player p, float aim, float dmg, int extra)
        {
            p.ClotMax = ClotMaxBase + extra;
            int last = LashStepOf(p.Combo), step = last >= 1 && last < BloodLashMotion.Chain && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            var m = BloodLashMotion.Of(step);
            float rate = Math.Max(0.2f, FireRate(p)), dur = m.Len / rate, far = MeleeReach(p, p.Weapon.Reach + p.Weapon.Grow * extra) * p.Stats.LashReachMult / BloodLashMotion.Of(1).Reach;
            p.FireCd = dur;
            p.ComboT = dur + LashChainWindow;
            BroadcastFx(FxKind.LashStep, p.Pos, p.Pos + V2.FromAngle(aim) * (m.Reach * far), LashRed, p.Id * 10 + step, dur + LashFxTail, LashSound(m.Id));
            float hurt = p.Weapon.Damage / BloodLashMotion.Of(1).Dmg * dmg;
            int press = ++sweepCount;
            switch (m.Id)
            {
                case LashMove.Viper:
                    LashBites(p, m, aim, far, hurt, rate, press);
                    break;
                case LashMove.Crossfang:
                    for (int i = 0; i < m.Cracks.Length; i++)
                        LashSwing(p, m, aim, m.Half * MathX.Pi / 180f, far, m.Dmg * hurt, m.Cracks[i] / rate, press, i > 0);
                    break;
                case LashMove.SpineSplitter:
                    LashSwing(p, m, aim, 0f, far, m.Dmg * hurt, m.Cracks[0] / rate, press, false).HalfWidth = m.Wide;
                    lashRips.Add(new LashRipRun { Owner = p.Id, Wait = BloodLashMotion.RipAt / rate, Dmg = LashRipPer * hurt });
                    break;
                default:  // (a sweep: in slices, as the whip gets to them)
                {
                    bool first = true;
                    foreach (var q in m.Slices(m.From, m.To))
                    {
                        LashSwing(p, m, aim + q.Mid, q.Half, far, m.Dmg * hurt, (q.T + BloodLashMotion.Lag) / rate, press, !first).Sweep = press;
                        first = false;
                    }
                    break;
                }
            }
        }

        static Sfx LashSound(LashMove id)
        {
            switch (id)
            {
                case LashMove.Viper: return Sfx.LashViper;
                case LashMove.Crossfang: return Sfx.LashCross;
                case LashMove.Undertow: return Sfx.LashUndertow;
                case LashMove.SpineSplitter: return Sfx.LashSpine;
                case LashMove.ThousandLashes: return Sfx.LashThousand;
                default: return Sfx.LashFlay;
            }
        }

        Swing LashSwing(Player p, BloodLashMotion.Move m, float aim, float half, float far, float dmg, float delay, int press, bool later)
        {
            var s = new Swing { Owner = p.Id, Aim = aim, HalfArc = half, Reach = m.Reach * far, Dmg = dmg, Delay = delay, NoFx = true, NoCut = true, LaunchAgain = true, Lash = (byte)m.Id, LashPress = press, Links = m.Links, Slice = later };
            HalberdBlow(s, m.Push, m.Up, m.Stun);
            QueueSwing(s);
            return s;
        }

        /// Viper: the tip goes from enemy to enemy, the nearest first and each time to the one nearest the last; round again while there are bites left.
        void LashBites(Player p, BloodLashMotion.Move m, float aim, float far, float hurt, float rate, int press)
        {
            var left = new List<Enemy>();
            foreach (var e in AllFoes(by: p.Id))
            {
                float d = e.Pos.DistanceTo(p.Pos);
                if (d - e.Radius <= m.Reach * far && AngleTo(p.Pos, e.Pos, aim) <= m.Half * MathX.Pi / 180f + BodySlack(d, e.Radius) && !BlocksShot(e, p.Pos))
                    left.Add(e);
            }
            var who = new List<Enemy>();
            V2 at = p.Pos;
            while (left.Count > 0 && who.Count < BloodLashMotion.Bites)
            {
                Enemy next = left[0];
                foreach (var e in left)
                    if (e.Pos.DistanceSq(at) < next.Pos.DistanceSq(at))
                        next = e;
                left.Remove(next);
                who.Add(next);
                at = next.Pos;
            }
            if (who.Count == 0)
            {
                p.Run.ShotsFired++;  // (it bites the air)
                return;
            }
            for (int i = 0; i < BloodLashMotion.Bites; i++)
            {
                var e = who[i % who.Count];
                bool again = i >= who.Count;
                float wait = (BloodLashMotion.BiteAt + BloodLashMotion.BiteEvery * i) / rate;
                var s = LashSwing(p, m, (e.Pos - p.Pos).Angle, MathX.Pi, far * LashBiteSlack, (again ? LashAgain : m.Dmg) * hurt, wait, press, i > 0);
                s.Only = new HashSet<int> { e.Id };
                if (again)
                {
                    s.Links = 0; s.Stun = 0f; s.StarStun = false;
                }
                BroadcastFx(FxKind.LashMark, e.Pos, new V2(p.Id, i), LashRed, e.Id, BloodLashMotion.Of(LashMove.Viper).Len / rate + LashFxTail, Sfx.None);
            }
        }

        /// Host, from LandSwing: a lash struck `hits`: a mark on the nearest few. True: the first its press has struck.
        bool LashLands(Player p, Swing s, List<Enemy> hits)
        {
            bool first = p.LashHitPress != s.LashPress, sweeps = s.Lash == (int)LashMove.Flay || s.Lash == (int)LashMove.Undertow, finale = s.Circle > 0f;
            p.LashHitPress = s.LashPress;
            var m = BloodLashMotion.Of(s.Lash);
            float turn = sweeps ? MathX.Pi / 2f * Math.Sign(m.Bearing(m.To) - m.Bearing(m.From)) : 0f;
            int most = s.Lash == (int)LashMove.ThousandLashes && !finale ? 2 : 6;
            for (int i = 0; i < hits.Count && i < most; i++)
            {
                var e = hits[i];
                float way = sweeps ? s.Aim + turn : (e.Pos - p.Pos).Angle;
                BroadcastFx(FxKind.LashHit, e.Pos - V2.FromAngle(way) * (e.Radius * 0.4f), new V2(p.Id, (finale ? LashHitFinale : s.Lash) + (i == 0 && (first || !sweeps) ? 0 : LashHitMore)), LashRed, way, 0.8f, Sfx.None);
            }
            return first;
        }

        /// ... and what it does to each, besides the damage.
        void LashLanded(Player p, Enemy e, Swing s)
        {
            bool tip = s.Lash == (int)LashMove.Flay && e.Pos.DistanceTo(p.Pos) + e.Radius >= s.Reach * LashTipFrom;
            if (tip)
            {
                TauntEnemy(p, e, LashTaunt);
                BroadcastFx(FxKind.Ring, e.Pos, LashRed, e.Radius + 10f, 0.18f, Sfx.None);
            }
            if (s.Lash == (int)LashMove.Undertow)
            {
                float gap = e.Pos.DistanceTo(p.Pos) - e.Radius - p.Def.BodyR - 4f;
                if (gap > 0f)
                    PushFoe(e, (p.Pos - e.Pos).Normalized() * Math.Min(LashTug, gap));
            }
            if (s.Lash == (int)LashMove.ThousandLashes && p.LashStruck.Add(e.Id))
                AddClot(p, 1);
            AddLinks(p, e, s.Links + (tip ? 1 : 0));
        }

        void AddLinks(Player p, Enemy e, int n)
        {
            if (n <= 0 || e.Hp <= 0f)
                return;
            int k = p.Chains.IndexOf(e.Id);
            if (k < 0)
            {
                if (p.Chains.Count >= 255)
                    return;
                p.Chains.Add(e.Id);
                p.ChainLinks.Add(0);
                p.ChainT.Add(0f);
                k = p.Chains.Count - 1;
            }
            p.ChainLinks[k] = (byte)Math.Min(LashLinkCap(p), p.ChainLinks[k] + n);
            p.ChainT[k] = LashLinkHold;
        }

        /// Raising the parry starts the chain over; a step not landed yet never does (the chains stay). Thousand Lashes goes on.
        void ResetLashChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = p.LashAltT;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Lash > 0 && s.Lash != (int)LashMove.ThousandLashes && s.Delay > 0f);
            lashRips.RemoveAll(r => r.Owner == p.Id);
        }

        void DropChain(Player p, int k)
        {
            p.Chains.RemoveAt(k);
            p.ChainLinks.RemoveAt(k);
            p.ChainT.RemoveAt(k);
        }

        void ClearChains(Player p)
        {
            p.Chains.Clear();
            p.ChainLinks.Clear();
            p.ChainT.Clear();
        }

        /// The Spine Splitter's end: every chain is ripped out of whoever is on it, its links spent as Clot.
        void RipChains(Player p, float dmg)
        {
            int spent = 0;
            string was = CreditTo("weapon");
            for (int k = p.Chains.Count - 1; k >= 0; k--)
            {
                Enemy e;
                if (k >= p.Chains.Count || !TryFoe(p.Chains[k], out e) || !Targetable(e))
                    continue;
                int links = p.ChainLinks[k];
                DropChain(p, k);
                spent += links;
                BroadcastFx(FxKind.LashRip, e.Pos, new V2(p.Id, links), LashRed, e.Id, 0.9f, Sfx.None);
                HurtEnemy(e, dmg * links, p.Id);
                ModHit(e, p.Id, dmg * links, Defs.KnightSlash, (p.Pos - e.Pos).Normalized());
            }
            dmgSrc = was;
            if (spent == 0)
                return;
            BroadcastSound(Sfx.LashRip);
            AddClot(p, spent);
        }

        /// Host: Thousand Lashes (from HostHemomancerAlts).
        void HostThousandLashes(Player p)
        {
            if (hostClock < p.HmLashAt || p.SwallowT > 0f || p.ParryActive)
                return;
            p.HmLashAt = hostClock + LashAltCd - 0.1f;  // (a little slack for the caster's own timer)
            ResetLashChain(p);
            p.TapQueued = false;
            var m = BloodLashMotion.Of(LashMove.ThousandLashes);
            p.LashAltT = m.Len;
            p.FireCd = Math.Max(p.FireCd, m.Len);
            p.LashStruck.Clear();
            float far = LashFar(p), hurt = p.Weapon.Damage / BloodLashMotion.Of(1).Dmg * p.Stats.DmgMult;
            int press = ++sweepCount;
            string was = CreditTo("weapon");
            for (int i = 0; i < BloodLashMotion.Lashes; i++)
                LashSwing(p, m, 0f, m.Half * MathX.Pi / 180f, far, m.Dmg * hurt, BloodLashMotion.LashesAt + BloodLashMotion.LashesEvery * i, press, i > 0).FollowAim = true;
            var last = LashSwing(p, m, 0f, 0f, far, BloodLashMotion.FinaleDmg * hurt, BloodLashMotion.FinaleAt, press, true);
            last.FollowAim = true;
            last.Circle = BloodLashMotion.FinaleR * far;
            last.CircleAt = BloodLashMotion.FinaleAhead * far;
            HalberdBlow(last, BloodLashMotion.FinalePush, BloodLashMotion.FinaleUp, BloodLashMotion.FinaleStun);
            dmgSrc = was;
            BroadcastFx(FxKind.LashStep, p.Pos, p.Pos + V2.FromAngle(p.Aim) * (m.Reach * far), LashRed, p.Id * 10 + (int)m.Id, m.Len + LashFxTail, LashSound(m.Id));
        }

        /// Host, every tick: the chain forgets its place, blood chains fade and snap, the Spine Splitter rips them out.
        void TickBloodLash(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.LashAltT = Math.Max(0f, p.LashAltT - dt);
                if (p.Weapon.Id != WeaponId.BloodLash || p.Downed)
                {
                    if (p.Chains.Count > 0)
                        ClearChains(p);
                    continue;
                }
                if (LashStepOf(p.Combo) != 0 && (p.ComboT -= dt) <= 0f)
                    p.Combo &= ~7;  // back to Flay (the count stays)
                for (int k = p.Chains.Count - 1; k >= 0; k--)
                {
                    Enemy e;
                    if (!TryFoe(p.Chains[k], out e) || e.Hp <= 0f || e.Pos.DistanceTo(p.Pos) > LashBreak + e.Radius)
                    {
                        DropChain(p, k);
                        continue;
                    }
                    if ((p.ChainT[k] -= dt) > 0f)
                        continue;
                    if (p.ChainLinks[k] <= 1)
                        DropChain(p, k);
                    else
                    {
                        p.ChainLinks[k]--;
                        p.ChainT[k] = LashLinkFade;
                    }
                }
            }
            for (int i = lashRips.Count - 1; i >= 0; i--)
            {
                var r = lashRips[i];
                Player p;
                bool gone = !Players.TryGetValue(r.Owner, out p) || p.Downed || p.Weapon.Id != WeaponId.BloodLash;
                if (!gone && (r.Wait -= dt) > 0f)
                    continue;
                lashRips.RemoveAt(i);
                if (!gone)
                    RipChains(p, r.Dmg);
            }
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int lashCountSeen = -1;

        /// Your own game, every tick: a step carries you in a little if you're standing still.
        void LocalBloodLash(Player me, V2 move, float dt)
        {
            if (me.Weapon.Id != WeaponId.BloodLash)
            {
                lashCountSeen = -1;
                return;
            }
            TickStepIn(me, move, dt);
            int count = me.Combo >> 3, step = LashStepOf(me.Combo);
            bool news = lashCountSeen >= 0 && count != lashCountSeen && step >= 1 && step <= BloodLashMotion.Chain;
            lashCountSeen = count;
            if (!news)
                return;
            var m = BloodLashMotion.Of(step);
            StepIn(m.StepIn > 0f ? m.StepAt : -1f, m.StepTime, m.StepIn);
        }

        // --- Network: the player's Blood Lash fields (SyncPlayer) ---

        void SyncBloodLash(NetSync s, Player p)
        {
            int chained = Math.Min(255, p.Chains.Count);  // the Blood Lash's chains
            s.Byte(ref chained);
            if (s.Reading)
            {
                p.Chains.Clear();
                p.ChainLinks.Clear();
            }
            for (int k = 0; k < chained; k++)
            {
                int chainId = s.Reading ? 0 : p.Chains[k];
                byte links = s.Reading ? (byte)0 : p.ChainLinks[k];
                s.Int(ref chainId);
                s.Byte(ref links);
                if (s.Reading)
                {
                    p.Chains.Add(chainId);
                    p.ChainLinks.Add(links);
                }
            }
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Thousand Lashes with a few in front of it, or a boss.
        static bool BloodLashBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            var e = v.ShootAt;
            float reach = BloodLashMotion.Of(LashMove.ThousandLashes).Reach * g.LashFar(me);
            if (g.HemomancerAltCd(WeaponId.BloodLash) > 0f || e == null || v.ShootD - e.Radius > reach * 0.85f)
                return false;
            float aim = (e.Pos - me.Pos).Angle;
            int n = 0;
            foreach (var q in g.Enemies.Values)
                if (Targetable(q) && q.Pos.CloserThan(me.Pos, reach + q.Radius) && AngleTo(me.Pos, q.Pos, aim) < 0.9f)
                    n++;
            if (n < 2 && !e.Def.IsBoss && e.Hp < 150f || !g.Tap(true, 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }

        /// Blood Lash's Clot (from the links the Spine Splitter rips out): each stack takes 4% off the damage you take.
        public static float ClotCut(Player p) => Math.Min(0.5f, (ClotCutEach + p.Stats.ClotCutBonus) * p.Clot);  // (Crimson Whip: more a stack)

        void AddClot(Player p, int n)
        {
            p.Clot = Math.Min(p.ClotMax, p.Clot + n);
            p.ClotT = ClotHold;
        }
    }
}
