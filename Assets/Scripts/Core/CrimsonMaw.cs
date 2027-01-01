using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Crimson Maw, the Sanguine Orb's Alt (picked from Docs/SanguineOrbRework.md; WeaponAlt.CrimsonMaw, CrimsonMawCd): you slam the orb down, its blood runs
    /// along the floor to your cursor (within CrimsonMawReach), and toothed jaws rise round whoever is there. They drag them in and bite three times
    /// (CrimsonMawBites, CrimsonMawDmg each), then throw them out and up and spit a clot of blood at every hurt ally within CrimsonMawSpitReach, and a strand at
    /// you, healing each by the whole heal reserve (BloodVolley.cs); with nobody hurt the reserve is kept. Heavies and bosses only take the bites.
    /// It works with an empty reserve, and each bite that finds someone adds CrimsonMawGain. No Fire meanwhile; the chain starts over.
    /// Its key, cooldown and bots: HemomancerAlts.cs. The look: one FxKind.CrimsonMaw from the press (Game/Views/Models/SanguineMoves.cs).
    public partial class Game
    {
        public const float CrimsonMawCd = 8f, CrimsonMawReach = 300f, CrimsonMawR = 104f, CrimsonMawDmg = 25f, CrimsonMawGain = 10f, CrimsonMawSpitReach = 400f;
        public const float CrimsonMawSlam = 0.26f, CrimsonMawRise = 0.6f, CrimsonMawSpit = 1.6f, CrimsonMawTime = 2.5f;  // s after the press: the slam, the jaws closing in, the throw and the spit, the last of it
        public static readonly float[] CrimsonMawBites = { 0.83f, 1.09f, 1.35f };
        const float CrimsonMawNear = 50f, CrimsonMawPull = 0.5f, CrimsonMawThrow = 92f, CrimsonMawAir = 0.62f, CrimsonMawRest = 1.7f;  // the nearest it opens; how far in it drags them; until you can Fire again

        class CrimsonMawRun
        {
            public int Owner, Bites;
            public float T, R, Power;
            public bool Closed, Spat, Hit;
            public V2 At;
            public readonly List<int> Held = new List<int>();
            public readonly List<MawGift> Gifts = new List<MawGift>();
        }

        struct MawGift
        {
            public int To;
            public float Amount;
        }
        readonly List<CrimsonMawRun> crimsonMaws = new List<CrimsonMawRun>();

        public static float CrimsonMawRadius(Player p) => CrimsonMawR * AreaMult(p);

        /// Where the jaws rise.
        public V2 CrimsonMawSpot(Player p, V2 aimAt)
        {
            V2 d = aimAt - p.Pos;
            V2 dir = d.Length > 1f ? d.Normalized() : V2.FromAngle(p.Aim);
            return ClampToArena(p.Pos + dir * Math.Max(CrimsonMawNear, Math.Min(CrimsonMawReach * PierceReach(p), d.Length)), 10f);
        }

        /// From HostHemomancerAlts.
        void HostCrimsonMaw(Player p, V2 aimAt)
        {
            if (hostClock < p.HmMawAt)
                return;
            p.HmMawAt = hostClock + CrimsonMawCd - 0.1f;  // (a little slack for the caster's own timer)
            ClearBloodVolley(p);
            p.FireCd = Math.Max(p.FireCd, CrimsonMawRest);
            p.Run.ShotsFired++;
            var r = new CrimsonMawRun { Owner = p.Id, At = CrimsonMawSpot(p, aimAt), R = CrimsonMawRadius(p), Power = p.Stats.DmgMult * VolleyPower(p) };
            crimsonMaws.Add(r);
            BroadcastFx(FxKind.CrimsonMaw, p.Pos, r.At, BvRed, p.Id, CrimsonMawTime, Sfx.CrimsonMaw);
        }

        /// Host, every tick. Once it's in the floor it goes on without you.
        void TickCrimsonMaws(float dt)
        {
            for (int i = crimsonMaws.Count - 1; i >= 0; i--)
            {
                var r = crimsonMaws[i];
                Player p;
                if (!Players.TryGetValue(r.Owner, out p) || r.T < CrimsonMawSlam && (p.Downed || p.Weapon.Id != WeaponId.SanguineOrb))
                {
                    crimsonMaws.RemoveAt(i);
                    continue;
                }
                r.T += dt;
                if (!r.Closed && r.T >= CrimsonMawRise)
                    MawCloses(p, r);
                if (r.Bites < CrimsonMawBites.Length && r.T >= CrimsonMawBites[r.Bites])
                    MawBites(p, r);
                if (!r.Spat && r.T >= CrimsonMawSpit)
                    MawSpits(p, r);
                if (r.T < CrimsonMawSpit + BvGiftTime)
                    continue;
                foreach (var g in r.Gifts)
                {
                    Player q;
                    if (!Players.TryGetValue(g.To, out q) || q.Downed)
                        continue;
                    Heal(q, g.Amount, p, "Crimson Maw");
                }
                if (r.Gifts.Count > 0)
                    BroadcastSound(Sfx.CrimsonMawClot);
                crimsonMaws.RemoveAt(i);
            }
        }

        /// The jaws close round whoever is there: dragged halfway in, and held till they're thrown.
        void MawCloses(Player p, CrimsonMawRun r)
        {
            r.Closed = true;
            foreach (var e in FoesInCircle(r.At, r.R, by: r.Owner))
            {
                if (!Targetable(e) || e.Stand != null)
                    continue;
                if (StaysDown(e))
                {
                    RockBack(e, (r.At - e.Pos) * CrimsonMawPull);
                    continue;
                }
                r.Held.Add(e.Id);
                KnockEnemy(e, (r.At - e.Pos) * CrimsonMawPull);
                Stun(e, CrimsonMawSpit - CrimsonMawRise);
            }
        }

        void MawBites(Player p, CrimsonMawRun r)
        {
            r.Bites++;
            bool was = firingWeapon, any = false;
            string src = CreditTo("weapon");
            firingWeapon = true;  // (credited to the weapon)
            foreach (var e in FoesInCircle(r.At, r.R, by: r.Owner))
            {
                if (!Targetable(e))
                    continue;
                any = true;
                float dmg = CrimsonMawDmg * r.Power;
                HurtEnemy(e, dmg, r.Owner);
                ApplyBleed(e, p.Weapon.Damage * BvBleed * r.Power, r.Owner);
            }
            firingWeapon = was;
            dmgSrc = src;
            GateLockBlast(r.At, r.R, r.Owner);  // Warden.cs
            PropBlast(r.At, r.R, r.Owner);
            if (!any)
                return;
            FillReserve(p, CrimsonMawGain);
            if (!r.Hit)
                p.Run.ShotsHit++;
            r.Hit = true;
        }

        /// Out they go, and what it chewed off them goes to the hurt.
        void MawSpits(Player p, CrimsonMawRun r)
        {
            r.Spat = true;
            V2 ahead = V2.FromAngle(p.Aim);
            foreach (int id in r.Held)
            {
                Enemy e;
                if (!TryFoe(id, out e) || !Targetable(e) || !e.Pos.CloserThan(r.At, r.R + e.Radius))
                    continue;
                ShoveFrom(e, r.At, CrimsonMawThrow, ahead);
                Launch(e, CrimsonMawAir, true);
            }
            if (p.BloodReserve < 1f)
                return;
            foreach (var q in Players.Values)
                if (!q.Downed && q.Hp < q.MaxHp - 0.5f && (q == p || q.Pos.CloserThan(r.At, CrimsonMawSpitReach) || q.Pos.CloserThan(p.Pos, CrimsonMawSpitReach)))
                {
                    r.Gifts.Add(new MawGift { To = q.Id, Amount = p.BloodReserve });
                    GiveBlood(r.At, q, q == p ? 2 : 1);
                }
            if (r.Gifts.Count > 0)
                p.BloodReserve = 0f;
        }

        /// WeaponDef.BotAlt: a crowd by the one it's shooting at, or somebody badly hurt with a good reserve to give them.
        static bool SanguineOrbBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (g.HemomancerAltCd(WeaponId.SanguineOrb) > 0f || v.ShootAt == null || !v.ShootAt.Pos.CloserThan(me.Pos, CrimsonMawReach))
                return false;
            int n = 0;
            foreach (var e in g.Enemies.Values)
                if (Targetable(e) && e.Pos.CloserThan(v.ShootAt.Pos, CrimsonMawRadius(me) * 0.8f))
                    n++;
            bool hurt = false;
            foreach (var q in g.Players.Values)
                hurt |= !q.Downed && q.Hp < q.MaxHp * 0.6f && q.Pos.CloserThan(me.Pos, CrimsonMawSpitReach);
            if (n < 3 && !v.ShootAt.Def.IsBoss && !(hurt && me.BloodReserve >= 30f))
                return false;
            if (!g.Tap(true, 1f))
                return false;
            aimAt = v.ShootAt.Pos;
            return true;
        }
    }
}
