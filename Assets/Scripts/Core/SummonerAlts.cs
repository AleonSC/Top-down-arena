using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Summoner's late Alts (hub: LateAlts.cs), each over Msg.WeaponDash with its WeaponAlt kind, a cooldown on the host clock
    /// (Player.*ReadyAt) and one on your own screen (*LocalCd, for the ring under you):
    ///   - Golem Staff, Rally (WeaponAlt.Rally): every Golem leaps to your cursor (RallyReach) over RallyLeapT with its fists up and
    ///     slams: RallyDamage within RallySlam, and regular enemies within RallyTaunt go for it for RallyTauntT (Enemy.ImpTauntId,
    ///     BloodRitual.cs ImpTarget). No standing Golem: nothing happens, no cooldown. The Golem is a small Titan (Titan.cs): while it
    ///     flies its slam timer (SlamT) is held in the wind-up, so TickTitan neither walks it nor slams on its own.
    ///   - Sprite Staff, Bloom (WeaponAlt.Bloom): every enemy you seeded pops at once for BloomDamage and frees a healing sprite as a
    ///     kill on it would (SeededKill, up to FreedCap out); the seeds are used up.
    ///   - Treant Rod, Replant (WeaponAlt.Replant): the Treant sinks and regrows at your cursor (ReplantReach: inside the vine's
    ///     VineMax, past which it would walk straight back), rooting enemies within ReplantRoot of it for ReplantRootT (a full slow:
    ///     they still shoot; heavy enemies and bosses shrug slows off).
    ///   - Wisp Lantern, Nova (WeaponAlt.WispNova): every wisp flies out at once in an even ring to the wisps' reach, hitting each enemy
    ///     it passes through once for a full wisp hit (wispNovaHits), then comes home (MoveSent flies it; Homing Rounds don't bend it).
    ///   - Imp Caller, Sacrifice (WeaponAlt.Sacrifice): every imp waiting by you blows up: SacrificeDamage per imp to enemies within
    ///     SacrificeReach of you, shoved SacrificeShove away; the imps come back at the usual rate.
    /// Looks: Game/SummonerAltsLook.cs (FxKind.GolemRally, SeedBloom, TreantReplant, RootSnare, WispNova, ImpSacrifice).
    public partial class Game
    {
        public const float RallyCd = 7f, RallyReach = 450f, RallySlam = 100f, RallyTaunt = 150f, RallyTauntT = 3f, RallyDamage = 40f, RallyLeapT = 0.5f, RallyLinger = 1.1f;
        public const float BloomCd = 6f, BloomDamage = 12f, BloomFxT = 0.8f;
        public const float ReplantCd = 8f, ReplantReach = 350f, ReplantRoot = 110f, ReplantRootT = 1.5f, ReplantFxT = 1.1f;
        public const float WispNovaCd = 6f, WispNovaFxT = 0.75f;
        public const float SacrificeCd = 5f, SacrificeDamage = 35f, SacrificeReach = 120f, SacrificeShove = 80f, SacrificeFxT = 0.8f;
        public const float RallyGolemRing = 46f;  // extra Golems land round the first

        public static readonly Rgba RallyColor = new Rgba(0.44f, 0.89f, 1f), BloomColor = new Rgba(0.62f, 1f, 0.45f), ReplantColor = new Rgba(0.35f, 0.77f, 0.42f),
            WispNovaColor = new Rgba(0.85f, 1f, 0.95f), SacrificeColor = new Rgba(1f, 0.35f, 0.2f);

        // --- your own game -------------------------------------------------------------------------------------------------------

        float rallyLocalCd, bloomLocalCd, replantLocalCd, wispNovaLocalCd, sacrificeLocalCd;
        public float RallyLocalCd => rallyLocalCd;
        public float BloomLocalCd => bloomLocalCd;
        public float ReplantLocalCd => replantLocalCd;
        public float WispNovaLocalCd => wispNovaLocalCd;
        public float SacrificeLocalCd => sacrificeLocalCd;

        bool LocalSummonerAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt)
        {
            rallyLocalCd = Math.Max(0f, rallyLocalCd - dt);
            bloomLocalCd = Math.Max(0f, bloomLocalCd - dt);
            replantLocalCd = Math.Max(0f, replantLocalCd - dt);
            wispNovaLocalCd = Math.Max(0f, wispNovaLocalCd - dt);
            sacrificeLocalCd = Math.Max(0f, sacrificeLocalCd - dt);
            if (!pressed)
                return false;
            switch (me.Weapon.Id)
            {
                case WeaponId.GolemStaff:
                    if (rallyLocalCd > 0f || !OwnsMinion(me, MinionKind.Golem))
                        return false;  // (no Golem out: nothing happens)
                    rallyLocalCd = RallyCd;
                    return SendSummonerAlt(WeaponAlt.Rally, aimAt);
                case WeaponId.SpriteStaff:
                    if (bloomLocalCd > 0f)
                        return false;
                    bloomLocalCd = BloomCd;
                    return SendSummonerAlt(WeaponAlt.Bloom, aimAt);
                case WeaponId.TreantRod:
                    if (replantLocalCd > 0f || !OwnsMinion(me, MinionKind.Treant))
                        return false;
                    replantLocalCd = ReplantCd;
                    return SendSummonerAlt(WeaponAlt.Replant, aimAt);
                case WeaponId.WispLantern:
                    if (wispNovaLocalCd > 0f || !OwnsMinion(me, MinionKind.Wisp))
                        return false;
                    wispNovaLocalCd = WispNovaCd;
                    return SendSummonerAlt(WeaponAlt.WispNova, aimAt);
                case WeaponId.ImpCaller:
                    if (sacrificeLocalCd > 0f || WaitingImps(me) == 0)
                        return false;  // (no imp waiting by you)
                    sacrificeLocalCd = SacrificeCd;
                    return SendSummonerAlt(WeaponAlt.Sacrifice, aimAt);
            }
            return false;
        }

        bool SendSummonerAlt(byte kind, V2 aimAt)
        {
            SendWeaponAlt(kind, aimAt);  // Msg.WeaponDash: the kind and the cursor (FlameStream.cs)
            return true;
        }

        bool OwnsMinion(Player p, MinionKind kind)
        {
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == kind)
                    return true;
            return false;
        }

        /// Imps waiting by you: the host knows which were sent; another screen counts those close to you (waiting imps hang 36 px behind).
        int WaitingImps(Player p)
        {
            int n = 0;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Imp && (IsHost ? m.Companion && !m.Sent : m.Pos.CloserThan(p.Pos, 90f)))
                    n++;
            return n;
        }

        public float SummonerAltCd(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.GolemStaff: return rallyLocalCd / RallyCd;
                case WeaponId.SpriteStaff: return bloomLocalCd / BloomCd;
                case WeaponId.TreantRod: return replantLocalCd / ReplantCd;
                case WeaponId.WispLantern: return wispNovaLocalCd / WispNovaCd;
                case WeaponId.ImpCaller: return sacrificeLocalCd / SacrificeCd;
            }
            return 0f;
        }

        public static Rgba? SummonerAltColor(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.GolemStaff: return RallyColor;
                case WeaponId.SpriteStaff: return BloomColor;
                case WeaponId.TreantRod: return ReplantColor;
                case WeaponId.WispLantern: return WispNovaColor;
                case WeaponId.ImpCaller: return SacrificeColor;
            }
            return null;
        }

        // --- host -----------------------------------------------------------------------------------------------------------------

        bool HostSummonerAlts(Player p, int kind, V2 target)
        {
            WeaponId want;
            switch (kind)
            {
                case WeaponAlt.Rally: want = WeaponId.GolemStaff; break;
                case WeaponAlt.Bloom: want = WeaponId.SpriteStaff; break;
                case WeaponAlt.Replant: want = WeaponId.TreantRod; break;
                case WeaponAlt.WispNova: want = WeaponId.WispLantern; break;
                case WeaponAlt.Sacrifice: want = WeaponId.ImpCaller; break;
                default: return false;
            }
            if (p.Weapon.Id != want || p.Downed || p.StunT > 0f || State == MatchState.GameOver)
                return true;
            switch (kind)
            {
                case WeaponAlt.Rally: HostRally(p, target); break;
                case WeaponAlt.Bloom: HostBloom(p); break;
                case WeaponAlt.Replant: HostReplant(p, target); break;
                case WeaponAlt.WispNova: HostWispNova(p); break;
                case WeaponAlt.Sacrifice: HostSacrifice(p); break;
            }
            return true;
        }

        void TickSummonerAlts(float dt)
        {
            TickRallyLeaps(dt);
            TickNovaWisps();
        }

        // Rally -----------------------------------------------------------------------------------------------------------------

        class RallyLeap
        {
            public int Golem, Owner;
            public V2 From, To;
            public float T;
            public bool Lead;  // the first Golem: its landing is the slam
        }

        readonly List<RallyLeap> rallyLeaps = new List<RallyLeap>();

        void HostRally(Player p, V2 target)
        {
            if (hostClock < p.RallyReadyAt)
                return;
            var golems = new List<Minion>();
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Golem && m.Companion && m.Stood && !Leaping(m))
                    golems.Add(m);
            if (golems.Count == 0)
                return;  // no Golem standing: nothing happens, and the cooldown isn't spent
            p.RallyReadyAt = hostClock + RallyCd;
            V2 at = ClampToArena(p.Pos + (target - p.Pos).LimitLength(RallyReach), 40f);
            golems.Sort((a, b) => a.Pos.DistanceSq(at).CompareTo(b.Pos.DistanceSq(at)));
            for (int i = 0; i < golems.Count; i++)
            {
                var m = golems[i];
                V2 to = i == 0 ? at : ClampToArena(at + V2.FromAngle((m.Pos - at).Angle) * RallyGolemRing, 40f);  // the others land beside it, on their side
                rallyLeaps.Add(new RallyLeap { Golem = m.Id, Owner = p.Id, From = m.Pos, To = to, Lead = i == 0 });
                if ((to - m.Pos).Length > 1f)
                    m.Aim = (to - m.Pos).Angle;
                m.SlamT = 0f;
                m.SlamHit = true;  // (its own slam doesn't go off: the landing is the slam)
                BroadcastFx(FxKind.GolemRally, to, m.Pos, RallyColor, i == 0 ? RallyTaunt : 0f, RallyLeapT + RallyLinger, i == 0 ? Sfx.GolemHurl : Sfx.None);
            }
        }

        bool Leaping(Minion m)
        {
            foreach (var l in rallyLeaps)
                if (l.Golem == m.Id)
                    return true;
            return false;
        }

        void TickRallyLeaps(float dt)
        {
            for (int i = rallyLeaps.Count - 1; i >= 0; i--)
            {
                var l = rallyLeaps[i];
                Minion m;
                Player owner;
                if (!Minions.TryGetValue(l.Golem, out m) || !Players.TryGetValue(l.Owner, out owner))
                {
                    rallyLeaps.RemoveAt(i);
                    continue;
                }
                l.T += dt;
                float k = Math.Min(1f, l.T / RallyLeapT);
                m.Pos = l.From + (l.To - l.From) * (k * k * (3f - 2f * k));  // eased: a heave, a glide and a drop
                m.SlamT = k * TitanWindup * 0.95f;  // fists up in the air (TickTitan adds this tick's dt and holds it there)
                m.SlamHit = true;
                if (k < 1f)
                    continue;
                rallyLeaps.RemoveAt(i);
                m.Pos = l.To;
                m.SlamT = TitanWindup;  // the follow-through plays out in TickTitan, then its slam timer starts over
                if (l.Lead)
                    RallySlamAt(m, owner, l.To);
            }
        }

        void RallySlamAt(Minion m, Player owner, V2 at)
        {
            float dmg = RallyDamage * owner.Stats.DmgMult;
            foreach (var e in FoesInCircle(at, RallySlam, by: owner.Id))
                WeaponHurt(e, dmg, owner.Id);
            foreach (var e in Enemies.Values)
                if (Targetable(e) && !e.Def.IsBoss && e.Pos.WithinReach(at, RallyTaunt + e.Radius))
                {
                    e.ImpTauntId = m.Id;  // they go for the Golem (BloodRitual.cs ImpTarget)
                    e.ImpTauntT = Math.Max(e.ImpTauntT, RallyTauntT);
                }
            BroadcastFx(FxKind.TitanSlam, at, new V2(0f, 0f), m.Def.Color, RallySlam, TitanCrackTime, Sfx.Shockwave);  // the slam's ring, cracks and chunks (TitanLook.cs)
        }

        // Bloom ----------------------------------------------------------------------------------------------------------------------

        void HostBloom(Player p)
        {
            if (hostClock < p.BloomReadyAt)
                return;
            p.BloomReadyAt = hostClock + BloomCd;
            var seeded = new List<Enemy>();
            foreach (var e in Enemies.Values)
                if (e.SeededT > 0f && e.SeededBy == p.Id && e.Hp > 0f)
                    seeded.Add(e);
            float dmg = BloomDamage * p.Stats.DmgMult;
            foreach (var e in seeded)
            {
                SeededKill(e);  // a sprite springs out, as a kill would free (up to FreedCap out)
                e.SeededT = 0f;  // (used up first, so a pop that kills doesn't free a second sprite)
                BroadcastFx(FxKind.SeedBloom, e.Pos, p.Pos, BloomColor, e.Radius, BloomFxT, Sfx.None);
                WeaponHurt(e, dmg, p.Id);
            }
            BroadcastFx(FxKind.SeedBloom, p.Pos, p.Pos, BloomColor, -1f, BloomFxT * 0.6f, Sfx.SpriteRise);  // the call: a ring of pollen off the staff
        }

        // Replant ------------------------------------------------------------------------------------------------------------------

        void HostReplant(Player p, V2 target)
        {
            if (hostClock < p.ReplantReadyAt)
                return;
            Minion treant = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Treant && m.Companion)
                    treant = m;
            if (treant == null)
                return;
            p.ReplantReadyAt = hostClock + ReplantCd;
            V2 at = ClampToArena(p.Pos + (target - p.Pos).LimitLength(ReplantReach), treant.Def.Radius * treant.Scale);
            V2 from = treant.Pos;
            treant.Pos = at;
            treant.Returning = false;
            BroadcastFx(FxKind.TreantReplant, at, from, ReplantColor, ReplantRoot, ReplantFxT, Sfx.TreantRise);
            foreach (var e in FoesInCircle(at, ReplantRoot, by: p.Id))
            {
                Slow(e, ReplantRootT, 0f);  // rooted: no walking (they still shoot)
                if (!Heavy(e))
                    BroadcastFx(FxKind.RootSnare, e.Pos, at, ReplantColor, e.Radius, ReplantRootT, Sfx.None);
            }
        }

        // Nova -------------------------------------------------------------------------------------------------------------------

        readonly Dictionary<int, HashSet<int>> wispNovaHits = new Dictionary<int, HashSet<int>>();  // host: each wisp out on a Nova, and the enemies it has hit

        /// MoveSent: a wisp out on a Nova doesn't bend onto enemies (Homing Rounds); it passes through them on a straight line.
        bool WispOnNova(Minion m) => wispNovaHits.ContainsKey(m.Id);

        void HostWispNova(Player p)
        {
            if (hostClock < p.NovaReadyAt)
                return;
            var wisps = new List<Minion>();
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Wisp && m.Companion)
                    wisps.Add(m);
            if (wisps.Count == 0)
                return;
            p.NovaReadyAt = hostClock + WispNovaCd;
            float a0 = wisps[0].Ang;
            wisps.Sort((a, b) => MathX.WrapPi(a.Ang - a0).CompareTo(MathX.WrapPi(b.Ang - a0)));  // round the ring in order, so none cross
            float reach = WispReach * PierceReach(p);
            for (int i = 0; i < wisps.Count; i++)
            {
                var m = wisps[i];
                V2 dir = V2.FromAngle(a0 + MathX.Tau * i / wisps.Count);
                m.Goal = ClampToArena(p.Pos + dir * reach, 10f);
                m.GoalEnemy = 0;
                m.Sent = true;
                m.Returning = false;
                m.SentT = 0f;
                wispNovaHits[m.Id] = new HashSet<int>();
            }
            p.Run.ShotsFired += wisps.Count;
            BroadcastFx(FxKind.WispNova, p.Pos, new V2(wisps.Count, a0), WispNovaColor, reach, WispNovaFxT, Sfx.WispSend);
        }

        void TickNovaWisps()
        {
            if (wispNovaHits.Count == 0)
                return;
            List<int> done = null;
            foreach (var kv in wispNovaHits)
            {
                Minion m;
                Player owner;
                if (!Minions.TryGetValue(kv.Key, out m) || !m.Sent || !Players.TryGetValue(m.Owner, out owner) || owner.Weapon.Id != WeaponId.WispLantern)
                {
                    (done ?? (done = new List<int>())).Add(kv.Key);
                    continue;
                }
                float dmg = owner.Weapon.Damage * owner.Stats.DmgMult * m.Power;
                foreach (var e in AllFoes(by: owner.Id))
                {
                    if (!Targetable(e) || kv.Value.Contains(e.Id) || e.Pos.FartherThan(m.Pos, e.Radius + m.Def.Radius * m.Scale + 6f))
                        continue;
                    kv.Value.Add(e.Id);
                    V2 dir = (m.Goal - m.Pos).Normalized();
                    WeaponHurt(e, dmg, owner.Id);
                    ModHit(e, owner.Id, dmg, Defs.ArcaneShot, dir);
                    BroadcastFx(FxKind.Spark, e.Pos, m.Def.Color, e.Radius + 10f, 0.25f, Sfx.None);
                    owner.Run.ShotsHit++;
                }
            }
            if (done != null)
                foreach (int id in done)
                    wispNovaHits.Remove(id);
        }

        // Sacrifice ------------------------------------------------------------------------------------------------------------------

        void HostSacrifice(Player p)
        {
            if (hostClock < p.SacrificeReadyAt)
                return;
            var imps = new List<Minion>();
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Imp && m.Companion && !m.Sent)
                    imps.Add(m);
            if (imps.Count == 0)
                return;  // none waiting: nothing happens, and the cooldown isn't spent
            p.SacrificeReadyAt = hostClock + SacrificeCd;
            float dmg = SacrificeDamage * imps.Count * p.Stats.DmgMult;
            foreach (var e in FoesInCircle(p.Pos, SacrificeReach, by: p.Id))
            {
                WeaponHurt(e, dmg, p.Id);
                V2 away = e.Pos - p.Pos;
                if (!Heavy(e))
                    KnockEnemy(e, (away.Length < 1f ? V2.FromAngle(p.Aim) : away.Normalized()) * SacrificeShove);
            }
            for (int i = 0; i < imps.Count; i++)
            {
                var m = imps[i];
                BroadcastFx(FxKind.Boom, m.Pos, m.Def.Color, 34f, 0.35f, i == 0 ? Sfx.Explode : Sfx.None);
                Minions.Remove(m.Id);
            }
            BroadcastFx(FxKind.ImpSacrifice, p.Pos, new V2(imps.Count, p.Aim), SacrificeColor, SacrificeReach, SacrificeFxT, Sfx.ImpMerge);
            var w = p.Weapon;
            p.CompanionCd = w.CompanionRespawn / (1f + 0.5f * ExtraShots(p)) / p.Stats.ImpRateMult;  // they come back one at a time, at the usual rate
        }

        // Bots (WeaponDef.BotAlt, BotWeaponAlt.cs) ----------------------------------------------------------------------------------

        /// Rally onto the enemy it's fighting when a few are bunched round it.
        static bool GolemStaffBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.rallyLocalCd > 0f || v.ShootAt == null || v.ShootD > RallyReach || g.EnemiesNear(v.ShootAt.Pos, RallyTaunt) < 3 || !g.OwnsMinion(v.Me, MinionKind.Golem))
                return false;
            aimAt = v.ShootAt.Pos;
            return g.Tap(true, 1f);
        }

        /// Bloom once a few enemies near are likely seeded and a teammate (or you) could use the sprites.
        static bool SpriteStaffBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return g.Tap(g.bloomLocalCd <= 0f && v.Near >= 3 && v.Lowest != null && v.Lowest.Hp < v.Lowest.MaxHp * 0.85f, 1f);
        }

        /// Replant the Treant into a knot of enemies in reach.
        static bool TreantRodBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.replantLocalCd > 0f || v.ShootAt == null || v.ShootD > ReplantReach || g.EnemiesNear(v.ShootAt.Pos, ReplantRoot) < 2)
                return false;
            aimAt = v.ShootAt.Pos;
            return g.Tap(true, 1f);
        }

        /// The Nova when enemies are all round.
        static bool WispLanternBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return g.Tap(g.wispNovaLocalCd <= 0f && g.EnemiesNear(v.Me.Pos, WispReach) >= 4, 1f);
        }

        /// Sacrifice the imps when enemies crowd in close.
        static bool ImpCallerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return g.Tap(g.sacrificeLocalCd <= 0f && g.EnemiesNear(v.Me.Pos, SacrificeReach) >= 2 && g.WaitingImps(v.Me) >= 2, 1f);
        }
    }

    public partial class Player
    {
        public float RallyReadyAt, BloomReadyAt, ReplantReadyAt, NovaReadyAt, SacrificeReadyAt;  // host clock: when each Summoner late Alt is ready (SummonerAlts.cs)
    }
}
