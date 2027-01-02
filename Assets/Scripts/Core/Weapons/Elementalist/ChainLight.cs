using System;
using System.Collections.Generic;

namespace Arena
{
    /// Live Chain, Chain Light's Fire (Elementalist Healer; picked from Docs/ChainLightRework.md): a chain of light, held.
    ///   - Hold: after LiveThrow it locks on to the enemy nearest your cursor within LiveReachOf you (none there: the most hurt ally), and every LiveGrow s it
    ///     grows a link, to LiveLinksOf of them: a hurt ally within LiveHop of its end first, else the nearest enemy. Every weapon tick (FireInterval, 0.2 s)
    ///     each enemy on it takes the weapon's damage, LivePerLink more for every link past the first, and each ally LiveHeal a second.
    ///   - A link dies: the chain closes over the gap. It's pulled too far (LiveStretch x its reach or its hop): what's past there drops off.
    ///   - Let go: LiveWind s later the light runs down it, LiveRunHop s a link, and each enemy's link goes off (LiveBurst x the damage in LiveBurstR px; the
    ///     last one in LiveEndR), throwing the enemy on it; an ally on its way is healed LiveRunHeal.
    /// A parry, a stun, going down or putting it away drops it with nothing going off. The Alt (ChainWheel.cs) takes it in.
    /// On the wire: Player.LiveLinks (who is on it, in order), FxKind.LiveLink as each joins, one FxKind.LiveRun a link when it's let go, FxKind.LiveBlast where
    /// each goes off; healing shows as FxKind.OrbHeal. Looks: Game/Views/Models/ChainMoves.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef ChainLightDef() => new WeaponDef
        {
            Damage = 10f, FireInterval = 0.2f, BotRange = 240f,
            Id = WeaponId.ChainLight, Kit = Kit.Elementalist, Role = Role.Healer, Choice = 1, Sound = Sfx.LiveChainThrow,
            Range = (g, p, w, x) => LiveReachOf(p),
            BotAlt = ChainLightBotAlt,
            Name = "Chain Light",
            Desc = "Primary Fire: Live Chain: hold to lock a chain of light on an enemy; it grows link by link, up to 5, through enemies and hurt allies, burning harder the longer it is and healing allies on it. Let go and each link goes off.\n\nAlternative Fire: Chain Wheel: swing the chain round you three times, breaking shots, shoving enemies out and healing allies inside, then crack it down (9 s cooldown).",
            ExtraDesc = "+20% damage",
            AreaDesc = "each link's blast and the Chain Wheel 25% bigger",
            BarrageDesc = "+2 links a stack (up to 9), and the chain burns harder with them",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef ChainLightCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.ChainLight }, MaxStacks = 2, Name = "Prism", Desc = "Chain Light locks on from 20% farther, and its chain grows 1 link longer",
            Apply = s => { s.LiveReachMult += 0.2f; s.LiveLinkBonus += 1; } };

        public const float LiveReach = 320f, LiveHop = 150f, LiveStretch = 1.35f;
        public const float LiveThrow = 0.15f, LiveGrow = 0.36f, LivePerLink = 0.1f, LiveHeal = 12f;
        public const float LiveWind = 0.2f, LiveRunHop = 0.06f, LiveRest = 0.3f;  // until the light leaves your hand; a link; until you can throw it again
        public const float LiveBurst = 3f, LiveBurstR = 44f, LiveEndR = 82f, LiveRunHeal = 6f;
        public const float LiveRunTail = 0.25f, LiveBlastTime = 0.95f, LiveLinkTime = 0.3f;  // how long the effects outlast what they show
        public const int LiveLinkMax = 5, LiveLinkCap = 9, LiveFanLinks = 2;
        const float LiveMore = 0.2f, LiveSeek = 90f, LiveShove = 38f, LiveAir = 0.4f, LiveBurnEvery = 0.45f, LiveMendEvery = 1f;  // damage for an extra projectile; how near your cursor is "on" it
        static Rgba LiveLight => Defs.BulletColor(Defs.HolyShot);

        /// How far from you it can lock on (Piercing Rounds, Prism).
        public static float LiveReachOf(Player p) => LiveReach * PierceReach(p) * p.Stats.LiveReachMult;

        /// How many links it grows to (Barrage, Prism).
        public static int LiveLinksOf(Player p) => Math.Min(LiveLinkCap, LiveLinkMax + LiveFanLinks * p.Stats.Fan + p.Stats.LiveLinkBonus);

        /// What the chain's hits are multiplied by: your upgrades, and extra projectiles.
        float LivePower(Player p) => p.Stats.DmgMult * HomingCost(p) * (1f + LiveMore * ExtraShots(p));

        /// A link's id: an enemy's own, or an ally's as minus the player's (a PvP stand-in's are past StandBase).
        public static bool LiveAlly(int link, out int player)
        {
            player = -link;
            return link < 0 && link > StandBase;
        }

        /// Host: who is on the chain there, if they still are.
        bool LiveOn(int link, out Enemy e, out Player q)
        {
            e = null;
            q = null;
            if (LiveAlly(link, out int id))
                return Players.TryGetValue(id, out q) && !q.Downed && q.WarpT <= 0f;
            return TryFoe(link, out e) && Targetable(e);
        }

        /// Host, from TickPlayers with the weapon in hand and nothing in its way.
        void TickLiveChain(Player p, float dt)
        {
            p.ChainLive = true;
            if (p.WheelT >= 0f)
            {
                TickChainWheel(p, dt);
                return;
            }
            bool stop = p.ParryActive || p.StunT > 0f || State == MatchState.GameOver;
            if (stop || !p.Firing)
            {
                if (!stop && p.LiveHeld)
                    LetGoLiveChain(p);
                ClearLiveChain(p);
                return;
            }
            if (!p.LiveHeld)
            {
                if (p.FireCd > 0f)
                    return;
                p.LiveHeld = true;
                p.LiveGrowT = LiveThrow / FireRate(p);
                p.LiveTickT = p.LiveMendT = 0f;
                BroadcastSound(Sfx.LiveChainThrow);
            }
            KeepLiveLinks(p);
            p.LiveGrowT -= dt;
            if (p.LiveGrowT <= 0f && p.LiveLinks.Count < LiveLinksOf(p))
                GrowLiveChain(p);
            if (p.LiveLinks.Count == 0)
                return;
            p.LiveTickT -= dt;
            if (p.LiveTickT > 0.0001f)
                return;
            p.LiveTickT += p.Weapon.FireInterval / FireRate(p);
            BurnLiveChain(p);
        }

        /// The dead come off it, and whoever has been pulled too far from the link before takes the rest along.
        void KeepLiveLinks(Player p)
        {
            V2 from = p.Pos;
            float far = LiveReachOf(p) * LiveStretch;
            for (int i = 0; i < p.LiveLinks.Count;)
            {
                if (!LiveOn(p.LiveLinks[i], out var e, out var q))
                {
                    p.LiveLinks.RemoveAt(i);
                    continue;
                }
                V2 at = e != null ? e.Pos : q.Pos;
                if (!at.WithinReach(from, far + (e != null ? e.Radius : q.Def.BodyR)))
                {
                    p.LiveLinks.RemoveRange(i, p.LiveLinks.Count - i);
                    return;
                }
                from = at;
                far = LiveHop * LiveStretch;
                i++;
            }
        }

        void GrowLiveChain(Player p)
        {
            var links = p.LiveLinks;
            Enemy e = null;
            Player q = null;
            if (links.Count == 0)
            {
                e = LiveFirst(p);
                if (e == null)
                    q = LiveHurt(p, p.Pos, LiveReachOf(p));
            }
            else
            {
                LiveOn(links[links.Count - 1], out var last, out var mate);
                V2 from = last != null ? last.Pos : mate.Pos;
                q = LiveHurt(p, from, LiveHop);
                if (q == null)
                    e = NearestEnemy(from, x => Targetable(x) && !links.Contains(x.Id) && x.Pos.WithinReach(from, LiveHop + x.Radius), LiveHop + 60f, by: p.Id);
            }
            if (e == null && q == null)
                return;  // (it keeps looking)
            links.Add(e != null ? e.Id : -q.Id);
            p.LiveGrowT = LiveGrow / FireRate(p);
            BroadcastFx(FxKind.LiveLink, e != null ? e.Pos : q.Pos, new V2(p.Id, links.Count), LiveLight, e != null ? e.Radius : q.Def.BodyR, LiveLinkTime, Sfx.LiveChainLink);
        }

        /// The enemy your cursor is on or by; none there: the one nearest you along your aim's half of the floor.
        Enemy LiveFirst(Player p)
        {
            Enemy best = null;
            float bestD = float.MaxValue, reach = LiveReachOf(p);
            V2 dir = (p.AimAt - p.Pos).Normalized();
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e) || !e.Pos.WithinReach(p.Pos, reach + e.Radius))
                    continue;
                float d = e.Pos.DistanceTo(p.AimAt) - e.Radius;
                if (d > LiveSeek)
                {
                    if ((e.Pos - p.Pos).Dot(dir) < 0f)
                        continue;  // (behind you)
                    d = 1000f + d;
                }
                if (d < bestD)
                {
                    bestD = d;
                    best = e;
                }
            }
            return best;
        }

        /// The most hurt ally within `r` of there who isn't on it yet.
        Player LiveHurt(Player p, V2 from, float r)
        {
            Player best = null;
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.WarpT <= 0f && q.Hp < q.MaxHp - 0.5f && !p.LiveLinks.Contains(-q.Id) && q.Pos.WithinReach(from, r) && MoreHurt(q, best))
                    best = q;
            return best;
        }

        /// One tick of it: everyone on the chain at once.
        void BurnLiveChain(Player p)
        {
            float every = p.Weapon.FireInterval, dmg = p.Weapon.Damage * (1f + LivePerLink * (p.LiveLinks.Count - 1)) * LivePower(p);
            string was = CreditTo("weapon");
            p.LiveMendT -= every;
            bool hit = false, show = p.LiveMendT <= 0f;
            V2 from = p.Pos;
            foreach (int link in p.LiveLinks.ToArray())
            {
                if (!LiveOn(link, out var e, out var q))
                    continue;
                if (q != null)
                {
                    LiveMend(p, q, LiveHeal * every, show);
                    from = q.Pos;
                    continue;
                }
                V2 at = e.Pos;
                hit |= LiveHits(p, e, dmg, from);
                from = at;
            }
            if (show)
                p.LiveMendT = LiveMendEvery;
            p.Run.ShotsFired++;
            if (hit)
                p.Run.ShotsHit++;
            HeldCue(p, Sfx.LiveChainBurn, LiveBurnEvery);
            dmgSrc = was;
        }

        bool LiveHits(Player p, Enemy e, float dmg, V2 from)
        {
            if (BlocksShot(e, from))
            {
                WearShield(e, dmg);
                return false;
            }
            V2 at = e.Pos;
            Dazzle(e);  // light (Dazzled.cs)
            HurtEnemy(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.HolyShot, AwayFrom(at, from, V2.FromAngle(p.Aim)));  // weapon mods ride it
            WetArcs(at, e, dmg, p.Id);  // Tsunami.cs
            return true;
        }

        void LiveMend(Player p, Player q, float amount, bool show)
        {
            Heal(q, amount * p.Stats.DmgMult, p);
            if (show)
                BroadcastFx(FxKind.OrbHeal, q.Pos, new V2(q.Id, 0f), LiveLight, q.Def.BodyR, OrbHealTime, Sfx.None);
        }

        // --- Let go ------------------------------------------------------------------------------------------------------------

        class LiveRun
        {
            public int Owner, Next;     // the link the light reaches next
            public float T, Dmg, Area;
            public readonly List<int> Links = new List<int>();
            public readonly List<V2> At = new List<V2>();  // where each was last seen
        }
        readonly List<LiveRun> liveRuns = new List<LiveRun>();

        /// FxKind.LiveRun's Radius: whose chain, which of its links, and whether it's the last.
        static float LivePack(int owner, int link, bool last) => owner * 1000 + link * 10 + (last ? 1 : 0);
        public static void LiveUnpack(float packed, out int owner, out int link, out bool last)
        {
            int n = (int)packed;
            owner = n / 1000; link = n / 10 % 100; last = n % 10 == 1;
        }

        void LetGoLiveChain(Player p)
        {
            KeepLiveLinks(p);
            int n = p.LiveLinks.Count;
            if (n == 0)
                return;
            var run = new LiveRun { Owner = p.Id, Dmg = p.Weapon.Damage * LiveBurst * LivePower(p), Area = AreaMult(p) };
            V2 from = p.Pos;
            for (int i = 0; i < n; i++)
            {
                LiveOn(p.LiveLinks[i], out var e, out var q);
                V2 at = e != null ? e.Pos : q.Pos;
                run.Links.Add(p.LiveLinks[i]);
                run.At.Add(at);
                BroadcastFx(FxKind.LiveRun, from, at, LiveLight, LivePack(p.Id, i, i == n - 1), LiveWind + LiveRunHop * (i + 1) + LiveRunTail, i == 0 ? Sfx.LiveChainRun : Sfx.None);
                from = at;
            }
            liveRuns.Add(run);
            p.FireCd = LiveWind + LiveRest / FireRate(p);
            p.Run.ShotsFired++;
        }

        void TickLiveRuns(float dt)
        {
            for (int i = liveRuns.Count - 1; i >= 0; i--)
            {
                var run = liveRuns[i];
                run.T += dt;
                if (!Players.TryGetValue(run.Owner, out var p))
                {
                    liveRuns.RemoveAt(i);
                    continue;
                }
                while (run.Next < run.Links.Count && run.T >= LiveWind + LiveRunHop * (run.Next + 1) - 0.0001f)
                    LiveReached(p, run, run.Next++);
                if (run.Next >= run.Links.Count)
                    liveRuns.Remove(run);
            }
        }

        /// The light reaches link `i`: an ally is healed, an enemy's link goes off, where it fell if it's dead.
        void LiveReached(Player p, LiveRun run, int i)
        {
            bool there = LiveOn(run.Links[i], out var on, out var q), last = i == run.Links.Count - 1;
            string was = CreditTo("weapon");
            if (LiveAlly(run.Links[i], out _))
            {
                if (there)
                    LiveMend(p, q, LiveRunHeal, true);
                dmgSrc = was;
                return;
            }
            V2 at = there ? on.Pos : run.At[i];
            float r = (last ? LiveEndR : LiveBurstR) * run.Area;
            BroadcastFx(FxKind.LiveBlast, at, new V2(p.Id, last ? 1f : 0f), LiveLight, r, LiveBlastTime, last ? Sfx.LiveChainEnd : Sfx.LiveChainBlast);
            V2 from = i > 0 ? run.At[i - 1] : p.Pos;
            bool hit = false;
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                hit |= LiveHits(p, e, run.Dmg, from);
                if (e != on || e.Hp <= 0f)
                    continue;
                PushFoe(e, AwayFrom(e.Pos, from, V2.FromAngle(p.Aim)) * LiveShove);
                Launch(e, LiveAir);
            }
            PropBlast(at, r, p.Id);
            if (hit && last)
                p.Run.ShotsHit++;
            dmgSrc = was;
        }

        /// Taken out of the hand: nothing goes off.
        void ClearLiveChain(Player p)
        {
            p.LiveHeld = false;
            p.LiveLinks.Clear();
        }

        /// Host, every tick for every player before the triggers: down, riding, or another weapon out last tick: the chain and the wheel are gone.
        void KeepChainLight(Player p)
        {
            if (!p.ChainLive && (p.LiveHeld || p.LiveLinks.Count > 0 || p.WheelT >= 0f))
            {
                ClearLiveChain(p);
                BreakChainWheel(p);
            }
            p.ChainLive = false;
        }

        // --- Network: who is on the chain (SyncPlayer) ---

        void SyncLiveChain(NetSync s, Player p)
        {
            int n = Math.Min(LiveLinkCap, p.LiveLinks.Count);
            s.Byte(ref n);
            if (s.Reading)
                p.LiveLinks.Clear();
            for (int k = 0; k < n; k++)
            {
                int id = s.Reading ? 0 : p.LiveLinks[k];
                s.Int(ref id);
                if (s.Reading)
                    p.LiveLinks.Add(id);
            }
        }
    }

    public partial class Player
    {
        public readonly List<int> LiveLinks = new List<int>();  // who is on your Live Chain, from your hand out: an enemy's id, or minus an ally's (replicated; ChainLight.cs)
        public bool LiveHeld, ChainLive;                        // host: the chain is out; Chain Light had its tick
        public float LiveGrowT, LiveTickT, LiveMendT;           // host: until the next link, the next hit, the next showing of the healing
    }
}
