using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Golem Staff (Tank Summoner). Fire: hold and let go, a boulder that lands farther and harder the longer you held. Alt, Rally: every Golem
    /// leaps to your cursor (RallyReach) over RallyLeapT with its fists up and slams: RallyDamage within RallySlam, and regular enemies within
    /// RallyTaunt go for it for RallyTauntT. Its Golem's own numbers: GolemMinion below; its moves: Titan.cs. Look: Game/SummonerAltsLook.cs.
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef GolemStaffDef() => new WeaponDef
        {
            Damage = 40f, FireInterval = 0.5f, CompanionCount = 1, BotRange = 380f,
            Id = WeaponId.GolemStaff, Charge = true, Kit = Kit.Summoner, Role = Role.Tank, Choice = 0, Sound = Sfx.GolemHurl, Companion = MinionKind.Golem,
            BotAlt = GolemStaffBotAlt,
            Range = (g, p, w, x) => BoulderDistance(g.LiveDraw(p)) * p.Stats.ShotSpeedMult,
            Name = "Golem Staff",
            Desc = "Primary Fire: Hold to heave a boulder that crushes where it lands; a stone Golem fights beside you.\n\nAlternative Fire: Rally, your Golem leaps to your cursor and slams, taunting enemies round it.",
            ExtraDesc = "+1 Golem (up to 3)",
            AreaDesc = "the boulder crushes 25% wider",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef GolemStaffCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.GolemStaff }, MaxStacks = 2, Name = "Granite Golem", Desc = "The Golem Staff's Golem takes 40% more before it breaks, and the boulder crushes 20% wider",
            Apply = s => { s.StaffGolemTough += 0.4f; s.BoulderSplashMult += 0.2f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef GolemMinion() => new MinionDef { Name = "Golem", Radius = 18f, Sides = 6, Color = new Rgba(0.44f, 0.89f, 1f), Move = MinionMove.Chase, Speed = 110f,
            Attack = MinionAttack.Slam, Interval = 1.2f, Damage = 130f, Range = 190f, BlockRadius = 140f, BlockCapacity = 1250f };  // a small Titan (Game.GolemScale): Titan.cs walks, slams and soaks for it; the numbers are for Scale 1

        /// The Golem Staff's boulder: how far it lands (from your centre, before Velocity Rounds) and how long it
        /// flies for a charge `c` (0 = a tap, 1 = held to full).
        public const float BoulderMin = 140f, BoulderMax = 460f, BoulderSplash = 75f, BoulderTap = 0.5f;
        public const float RallyCd = 7f, RallyReach = 450f, RallySlam = 100f, RallyTaunt = 150f, RallyTauntT = 3f, RallyDamage = 40f, RallyLeapT = 0.5f, RallyLinger = 1.1f;
        public const float RallyGolemRing = 46f;  // extra Golems land round the first
        public static readonly Rgba RallyColor = new Rgba(0.44f, 0.89f, 1f);

        /// Fire: hold and let go, a boulder lobbed over enemies, landing farther (and harder) the longer you held.
        void FireGolemStaff(Player p, float aim, float dmg)
        {
            float c = BowCharge(p, p.BowShotDraw), flight = BoulderFlight(c);
            V2 vel = V2.FromAngle(aim) * (BoulderDistance(c) / flight);  // SpawnBullet adds Velocity Rounds, which throw it farther
            var b = SpawnBullet(Defs.BoulderShot, p.Pos, vel, 0f, flight, p.Weapon.Damage * (BoulderTap + (1f - BoulderTap) * c) * dmg, p.Id);
            b.Splash = BoulderSplash * AreaMult(p) * p.Stats.BoulderSplashMult;  // (Granite Golem: wider)
            b.Burst = 1;  // marks it as landing (MoveBullets)
        }

        public static float BoulderDistance(float c) => BoulderMin + (BoulderMax - BoulderMin) * c;
        public static float BoulderFlight(float c) => 0.4f + 0.3f * c;

        /// A boulder landed: it crushes every enemy under it (weapon mods apply to each, as on a melee hit).
        void LandBoulder(Bullet b)
        {
            foreach (var e in FoesInCircle(b.Pos, b.Splash, b.Pos, by: b.Owner))
            {
                HurtEnemy(e, b.Dmg, b.Owner);
                OnBulletHit(b, e);
            }
            GateLockBlast(b.Pos, b.Splash, b.Owner);  // Warden.cs
            BroadcastFx(FxKind.Boom, b.Pos, Defs.BulletColor(Defs.BoulderShot), b.Splash, 0.35f, Sfx.Explode);
            BroadcastFx(FxKind.Ring, b.Pos, new Rgba(0.85f, 0.78f, 0.65f), b.Splash * 1.2f, 0.3f, Sfx.None);
        }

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

        /// Rally onto the enemy it's fighting when a few are bunched round it.
        static bool GolemStaffBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.rallyLocalCd > 0f || v.ShootAt == null || v.ShootD > RallyReach || g.EnemiesNear(v.ShootAt.Pos, RallyTaunt) < 3 || !g.OwnsMinion(v.Me, MinionKind.Golem))
                return false;
            aimAt = v.ShootAt.Pos;
            return g.Tap(true, 1f);
        }
    }
}
