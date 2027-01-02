using System;
using System.Collections.Generic;

namespace Arena
{
    /// Locusts: the Nano Sprayer's rework (Docs/CallingWeaponsRework.md, `nano-a`).
    ///   - Fire, held: the swarm finds everyone in the cone. Allies heal; on an enemy it clings, and goes on biting for NanoCling s after you've turned away.
    ///   - Alt, Statue (CallingAlts.cs): the fist up, and at StatueSet the swarm sets into crystal round every enemy it's on (or who's in the cone): held still. At StatueSnap the fist closes:
    ///     it shatters, hurts them, and its shards fly to the allies near, healing and shielding them (you, if there's nobody). You can walk all through it.
    /// Its look: Game/Views/Models/LocustMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierCallingWeapons, SoldierCallings.cs): its numbers and its text.
        static WeaponDef NanoSprayerDef() => new WeaponDef
        {
            Damage = NanoDmg, FireInterval = 0.12f, Reach = NanoReach, BotRange = 150f,
            Id = WeaponId.NanoSprayer, Calling = CallingId.NanoSprayer, Kit = Kit.Soldier, Role = Role.Healer, Cone = true, Sound = Sfx.NanoSpray,
            BotAlt = NanoBotAlt,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireNano(p, aim, dmg, extra),
            Range = (g, p, w, x) => p.Def.BodyR + NanoReachOf(p),
            Name = "Nano Sprayer",
            Desc = "Primary Fire: Locusts. A swarm of tiny machines that heals allies and hunts enemies: it clings to them and keeps biting after you turn away.\n\nAlternative Fire: Statue. Raise a fist and the swarm sets into crystal round everyone it's on; close it and the crystal shatters, its shards flying to allies as healing and a shield.",
            ExtraDesc = "+20% wider swarm, 15% stronger",
        };

        /// Its cards (SoldierCallingCards, SoldierCallings.cs): the Calling, its two cards, the capstone.
        static UpgradeDef[] NanoSprayerCards() => new[]
        {
            Call(Role.Healer, CallingId.NanoSprayer, "Call the Nano Sprayer", "Calling: a Nano Sprayer joins your weapon: press Swap weapon to switch. A swarm of tiny machines that heals allies and clings to enemies"),
            CallCard(Role.Healer, CallingId.NanoSprayer, "Dense Mist", "The Nano Sprayer's swarm reaches 30% further", s => s.NanoReachMult += 0.3f),
            CallCard(Role.Healer, CallingId.NanoSprayer, "Nanite Boost", "The Nano Sprayer heals and bites 30% more", s => s.NanoMult += 0.3f),
            Capstone(Role.Healer, CallingId.NanoSprayer, "Gray Goo", "Enemies that die with your swarm on them burst, healing allies near them for 15", s => s.GrayGoo = true),
        };

        public const float NanoReach = 200f, NanoHalfArc = 0.44f, NanoDmg = 2.2f, NanoHeal = 1.6f, GooHeal = 15f, GooReach = 90f;
        const float NanoHissEvery = 0.3f;  // (NanoSpray's takes are 0.5 s, so they overlap into one mist)

        public const float NanoCling = 1.2f, NanoBite = 0.12f;
        public const float StatueCd = 9f, StatueSet = 0.4f, StatueSnap = 1.15f, StatueHome = 1.45f, StatueDone = 1.7f;  // s after the press
        public const float StatueDmg = 45f, StatueShove = 40f, StatueAfter = 0.45f, StatueReach = 420f, StatueHeal = 25f, StatueShield = 15f, StatueShieldT = 5f;

        readonly List<Enemy> locustsOn = new List<Enemy>();

        /// Everyone in the cone, every FireInterval. Its look draws the swarm from FiringSeen.
        void FireNano(Player p, float aim, float dmg, int extra)
        {
            HeldCue(p, p.Weapon.Sound, NanoHissEvery);  // its buzz (GunWeaponSoundBank.cs): no bullet raises it
            float reach = p.Def.BodyR + NanoReachOf(p), arc = NanoArcOf(p, extra), bite = NanoDmg * dmg * p.Stats.NanoMult * (1f + 0.15f * extra);
            foreach (var e in FoesInCircle(p.Pos, reach, by: p.Id))
                if (InArc(p.Pos, aim, arc, e.Pos))
                {
                    HurtEnemy(e, bite, p.Id);
                    e.NanoT = NanoCling;
                    e.NanoBy = p.Id;
                    e.NanoHit = bite;
                    e.NanoNext = NanoBite * 1.5f;
                }
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Pos.CloserThan(p.Pos, reach) && InArc(p.Pos, aim, arc, q.Pos))
                    Heal(q, NanoHeal * p.Stats.NanoMult * (1f + 0.15f * extra), p, "Nano Sprayer");
        }

        public static float NanoArcOf(Player p, int extra = 0) => NanoHalfArc * (1f + 0.2f * extra) * AreaMult(p);

        /// Host, every tick: it goes on biting whom you've turned away from.
        void TickLocusts(float dt)
        {
            locustsOn.Clear();
            foreach (var e in Enemies.Values)
                if (e.NanoT > 0f)
                {
                    e.NanoT -= dt;
                    e.NanoNext -= dt;
                    if (e.NanoNext <= 0f)
                        locustsOn.Add(e);
                }
            if (locustsOn.Count == 0)
                return;
            string src = CreditTo("weapon");
            foreach (var e in locustsOn)
            {
                e.NanoNext += NanoBite;
                if (Targetable(e))
                    HurtEnemy(e, e.NanoHit, e.NanoBy);
            }
            dmgSrc = src;
        }

        void TickStatue(Player p, float was)
        {
            if (was < StatueSet && p.CallT >= StatueSet)
            {
                p.Statues.Clear();
                float reach = p.Def.BodyR + NanoReachOf(p), arc = NanoArcOf(p);
                foreach (var e in Enemies.Values)
                    if (Targetable(e) && (e.NanoT > 0f && e.NanoBy == p.Id || e.Pos.CloserThan(p.Pos, reach + e.Radius) && InArc(p.Pos, p.Aim, arc, e.Pos)))
                        p.Statues.Add(e.Id);
                for (int i = 0; i < p.Statues.Count; i++)
                {
                    var e = Enemies[p.Statues[i]];
                    e.NanoT = Math.Max(e.NanoT, StatueSnap - StatueSet);  // (Gray Goo still counts)
                    e.NanoBy = p.Id;
                    e.NanoNext = 9f;
                    StunFor(e, StatueSnap - StatueSet + StatueAfter);
                    CallFx(p, CallStatue, e.Pos, e.Id, i == 0 ? Sfx.StatueSet : Sfx.None);
                }
            }
            if (was < StatueSnap && p.CallT >= StatueSnap)
            {
                float dmg = StatueDmg * p.Stats.DmgMult * p.Stats.NanoMult;
                int broke = 0;
                string src = CreditTo("weapon");
                foreach (int id in p.Statues)
                {
                    Enemy e;
                    if (!Enemies.TryGetValue(id, out e) || e.Hp <= 0f)
                        continue;
                    CallFx(p, CallShatter, e.Pos, e.Radius, broke++ == 0 ? Sfx.StatueSnap : Sfx.None);
                    V2 away = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim));
                    HurtEnemy(e, dmg, p.Id);
                    ModHit(e, p.Id, dmg, Defs.DefibBolt, away);
                    Shove(e, away * StatueShove);
                }
                dmgSrc = src;
                if (broke > 0)
                    p.Run.ShotsHit++;
                else
                    p.Statues.Clear();
            }
            if (was < StatueHome && p.CallT >= StatueHome && p.Statues.Count > 0)
            {
                bool any = false;
                foreach (var q in Players.Values)
                    if (StatueHeals(p, q))
                    {
                        any = true;
                        ShardsHome(p, q);
                    }
                if (!any)
                    ShardsHome(p, p);
            }
        }

        /// Whom the shards fly to: every ally near (nobody: back to you).
        public static bool StatueHeals(Player p, Player q) => q != p && !q.Downed && q.Pos.CloserThan(p.Pos, StatueReach);

        void ShardsHome(Player p, Player q)
        {
            Heal(q, StatueHeal * p.Stats.NanoMult, p, "Nano Sprayer");
            q.ShieldHp = Math.Max(q.ShieldHp, StatueShield * p.Stats.NanoMult);
            q.ShieldT = Math.Max(q.ShieldT, StatueShieldT);
        }

        /// WeaponDef.BotAlt: two or more close together in front of it, or one big one.
        static bool NanoBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || g.callLocalCd > 0f || v.ShootD > NanoReachOf(v.Me) * 0.9f)
                return false;
            return g.Tap(Heavy(e) || g.EnemiesNear(e.Pos, 90f) >= 2, 1f);
        }

        public static float NanoReachOf(Player p) => NanoReach * p.Stats.NanoReachMult * PierceReach(p);

        /// Gray Goo (the Soldier's OnKill): an enemy that died with a Nano Sprayer's swarm on it bursts, healing allies near it.
        internal void SoldierCallingKill(Enemy e)
        {
            Player p;
            if (e.NanoT <= 0f || !Players.TryGetValue(e.NanoBy, out p) || !p.Stats.GrayGoo)
                return;
            foreach (var q in Players.Values)
                if (!q.Downed && q.Pos.CloserThan(e.Pos, GooReach))
                    Heal(q, GooHeal * p.Stats.NanoMult, p, "Gray Goo");
            BroadcastFx(FxKind.Ring, e.Pos, new Rgba(0.55f, 1f, 0.8f), GooReach, 0.4f, Sfx.LightHeal);
        }
    }

    public partial class Enemy
    {
        public float NanoT, NanoHit, NanoNext;  // host: a Nano Sprayer's swarm is on it this much longer, what a bite does, until the next (NanoSprayer.cs)
        public int NanoBy;                      // host: whose swarm
    }

    public partial class Player
    {
        public readonly List<int> Statues = new List<int>();  // host: the enemies its Statue has set in crystal (NanoSprayer.cs)
    }
}
