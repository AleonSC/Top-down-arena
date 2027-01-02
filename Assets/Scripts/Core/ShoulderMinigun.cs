using System;

namespace Arena
{
    /// Scorpion: the Shoulder Minigun's rework (Docs/CallingWeaponsRework.md, `mini-b`). It works by itself, on a long arm like a scorpion's tail.
    ///   - It spins up and sprays the nearest enemy in reach, all round you.
    ///   - Every TailEvery s, whoever gets close (TailReach px from you) is stung: the arm goes up (TailRise s), the barrels go into them and drill (TailStab, then TailBite every TailGnaw s:
    ///     50 in all, held still), and at TailOut they are flung away, hurting whoever is near where they land. Heavies and bosses take the damage and rock back.
    ///   - Bullet Storm (capstone): after StormAfter s of non-stop fire it fires two streams.
    /// Its look: Game/Views/Models/ScorpionMoves.cs.
    public partial class Game
    {
        /// Its cards (SoldierCallingCards, SoldierCallings.cs): the Calling, its two cards, the capstone.
        static UpgradeDef[] ShoulderMinigunCards() => new[]
        {
            Call(Role.Dps, CallingId.ShoulderMinigun, "Call the Shoulder Minigun", "Calling: a minigun on a long arm over your shoulder for the rest of the run: it sprays the nearest enemy on its own, all round you, and stings who gets close, drilling in and flinging them away"),
            CallCard(Role.Dps, CallingId.ShoulderMinigun, "Belt Feed", "The Shoulder Minigun fires 25% faster", s => s.MinigunRate += 0.25f),
            CallCard(Role.Dps, CallingId.ShoulderMinigun, "Tracer Rounds", "The Shoulder Minigun hits 25% harder and reaches 80 px further", s => { s.MinigunDmgMult += 0.25f; s.MinigunReach += 80f; }),
            Capstone(Role.Dps, CallingId.ShoulderMinigun, "Bullet Storm", "After 3 s of non-stop fire, the Shoulder Minigun fires two streams", s => s.BulletStorm = true),
        };

        public const float MinigunReach = 420f, MinigunEvery = 0.09f, MinigunSpinUp = 0.6f, MinigunDmg = 4f, StormAfter = 3f;

        public const float TailEvery = 5f, TailReach = 52f, TailRise = 0.3f, TailOut = 0.95f, TailGnaw = 0.1f;
        public const float TailStab = 20f, TailBite = 5f, TailFling = 150f, TailAir = 0.45f, TailLandR = 62f, TailLandDmg = 20f;

        public static float MinigunReachOf(Player p) => MinigunReach + p.Stats.MinigunReach;

        void TickMinigun(Player p, float dt)
        {
            TickTailLands(p, dt);
            var e = NearestEnemy(p.Pos, MinigunReachOf(p), by: p.Id);
            float spin = p.MountSpin / 255f;
            spin = e != null || p.TailT > 0f ? Math.Min(1f, spin + dt / MinigunSpinUp) : Math.Max(0f, spin - dt / MinigunSpinUp);
            p.MountSpin = (byte)Math.Round(spin * 255f);
            p.TailCd = Math.Max(0f, p.TailCd - dt);
            if (p.TailT > 0f)
            {
                TickTail(p, dt);
                return;
            }
            if (e == null)
            {
                p.ChanceT = 0f;  // (the Bullet Storm's heat)
                return;
            }
            p.MountAim = (e.Pos - MountPos(p)).Angle;
            if (p.TailCd <= 0f && Targetable(e) && e.Pos.DistanceTo(p.Pos) - e.Radius - p.Def.BodyR < TailReach)
            {
                p.TailT = 0.001f;
                p.TailIn = e.Id;
                CallFx(p, CallTail, e.Pos, e.Id, Sfx.TailRise);
                return;
            }
            if (spin < 1f || (p.CallingCd -= dt) > 0f)
                return;
            p.CallingCd += MinigunEvery / p.Stats.MinigunRate;
            if (p.CallingCd < 0f)
                p.CallingCd = 0f;
            p.ChanceT += MinigunEvery / p.Stats.MinigunRate;
            int streams = p.Stats.BulletStorm && p.ChanceT >= StormAfter ? 2 : 1;
            V2 from = MountPos(p);
            for (int i = 0; i < streams; i++)
            {
                float a = p.MountAim + Rand(-0.05f, 0.05f) + (streams == 2 ? (i - 0.5f) * 0.16f : 0f);
                SpawnBullet(Defs.MinigunRound, from, V2.FromAngle(a) * 900f, 0f, MinigunReachOf(p) / 900f, MinigunDmg * p.Stats.DmgMult * p.Stats.MinigunDmgMult, p.Id);
            }
        }

        void TickTail(Player p, float dt)
        {
            float was = p.TailT, k = p.Stats.DmgMult * p.Stats.MinigunDmgMult;
            p.TailT += dt;
            Enemy e;
            if (!Enemies.TryGetValue(p.TailIn, out e) || !Targetable(e) || was < TailRise && e.Pos.DistanceTo(p.Pos) - e.Radius - p.Def.BodyR > TailReach * 2f)
            {
                if (was < TailRise)
                    p.TailCd = 0.6f;  // (gone before it came down)
                else
                    p.TailCd = TailEvery;
                CallFx(p, CallTailOut, p.Pos + V2.FromAngle(p.MountAim) * 40f, 0f);
                p.TailT = 0f;
                return;
            }
            p.MountAim = (e.Pos - p.Pos).Angle;
            if (p.TailT < TailRise)
                return;
            string src = CreditTo("weapon");
            if (was < TailRise)
            {
                CallFx(p, CallTailIn, e.Pos, e.Id, Sfx.TailStab);
                StunFor(e, TailOut - TailRise + 0.1f);
                HurtEnemy(e, TailStab * k, p.Id);
                ModHit(e, p.Id, TailStab * k, Defs.MinigunRound, V2.FromAngle(p.MountAim));
            }
            else if (Math.Floor((was - TailRise) / TailGnaw) < Math.Floor((p.TailT - TailRise) / TailGnaw) && p.TailT < TailOut)
                HurtEnemy(e, TailBite * k, p.Id);
            if (p.TailT >= TailOut)
            {
                V2 away = V2.FromAngle(p.MountAim);
                p.TailT = 0f;
                p.TailCd = TailEvery;
                p.CallingCd = 0.45f;  // (the arm comes back first)
                bool flies = e.Hp > 0f && !StaysDown(e);
                CallFx(p, CallTailOut, e.Pos, flies ? e.Id : 0f, Sfx.TailFling);
                BlowAway(e, p.Pos, TailFling, TailAir, away);
                if (flies)
                {
                    p.TailThrew = e.Id;
                    p.TailLands = TailAir;
                }
            }
            dmgSrc = src;
        }

        /// Whoever it flung comes down.
        void TickTailLands(Player p, float dt)
        {
            if (p.TailLands <= 0f || (p.TailLands -= dt) > 0f)
                return;
            Enemy e;
            if (!Enemies.TryGetValue(p.TailThrew, out e))
                return;
            float dmg = TailLandDmg * p.Stats.DmgMult * p.Stats.MinigunDmgMult, r = TailLandR * AreaMult(p);
            CallFx(p, CallTailLand, e.Pos, r, Sfx.CircusLand);
            string src = CreditTo("weapon");
            foreach (var o in FoesInCircle(e.Pos, r, by: p.Id))
            {
                if (o.Id == e.Id || !Targetable(o))
                    continue;
                HurtEnemy(o, dmg, p.Id);
                BlowAway(o, e.Pos, 26f, 0.25f, AwayFrom(o.Pos, e.Pos, V2.FromAngle(p.MountAim)));
            }
            dmgSrc = src;
        }
    }

    public partial class Player
    {
        public float TailT, TailCd, TailLands;  // host: s into the Scorpion's sting (0: not in one), until the next, until who it flung comes down
        public int TailIn, TailThrew;           // host: who it stings, and whom it flung
    }
}
