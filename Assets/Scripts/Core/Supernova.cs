using System;
using System.Collections.Generic;

namespace Arena
{
    /// Supernova, the Radiant Orb's Alt (picked from Docs/RadiantOrbRework.md; WeaponAlt.Supernova, 8 s): the ball is shoved out to your cursor, within
    /// its reach, and hangs there. It drags every enemy within SupernovaRadius in and holds them (not Heavies and bosses: they aren't moved), shrinks to a
    /// point, and at SupernovaBoom goes off: SupernovaDmg to all of them, thrown up and out, and SupernovaHeal to allies there. The next ball gathers in
    /// your hand once it's over (OrbPlay.GoneT), and the chain starts again at the Serve.
    /// The look: FxKind.Supernova (gathering) and FxKind.SupernovaBlast, both in Game/Views/Models/OrbMoves.cs.
    public partial class Game
    {
        public const float SupernovaCd = 8f, SupernovaRadius = 130f, SupernovaDmg = 70f, SupernovaHeal = 25f;
        public const float SupernovaFly = 0.2f, SupernovaPullFrom = 0.26f, SupernovaPullTo = 0.86f, SupernovaBoom = 0.94f;  // s after the press
        public const float SupernovaReform = 1.2f, SupernovaBlastTime = 0.95f;
        const float SupernovaPull = 0.68f, SupernovaShove = 60f, SupernovaAir = 0.6f;  // how much of the way in; how far out

        float supernovaLocalCd;  // your own game: until it's ready again (LocalSoldierElementAlts)
        public float SupernovaLocalCd => supernovaLocalCd;

        class SupernovaRun
        {
            public int Owner;
            public V2 At;
            public float R, Dmg, Heal, T;
        }
        readonly List<SupernovaRun> supernovas = new List<SupernovaRun>();

        public static float SupernovaRadiusOf(Player p) => SupernovaRadius * RadiantSize(p) / RadiantRadius;

        void HostSupernova(Player p, V2 target)
        {
            if (AltBlocked(p, WeaponId.RadiantOrb, p.SupernovaReadyAt))
                return;
            p.SupernovaReadyAt = hostClock + SupernovaCd - 0.1f;  // (a little slack for the caster's own timer)
            var run = new SupernovaRun
            {
                Owner = p.Id, At = ClampToArena(RadiantGoal(p, target), 14f), R = SupernovaRadiusOf(p),
                Dmg = SupernovaDmg * p.Stats.DmgMult, Heal = SupernovaHeal,
            };
            ClearRadiantOrb(p);
            p.Orb.GoneT = SupernovaReform;
            supernovas.Add(run);
            BroadcastFx(FxKind.Supernova, run.At, p.Pos, OrbLight, p.Id * 1000 + run.R, SupernovaBoom + 0.06f, Sfx.Supernova);  // (Radius: whose, and its reach)
            p.Run.ShotsFired++;
        }

        /// How much of its way from the middle an enemy has left, `t` s in.
        static float SupernovaLeft(float t)
        {
            float u = MathX.Clamp01((t - SupernovaPullFrom) / (SupernovaPullTo - SupernovaPullFrom));
            return 1f - SupernovaPull * u * u * (3f - 2f * u);
        }

        void TickSupernovas(float dt)
        {
            for (int i = supernovas.Count - 1; i >= 0; i--)
            {
                var s = supernovas[i];
                float was = s.T;
                s.T += dt;
                Player p;
                if (!Players.TryGetValue(s.Owner, out p))
                {
                    supernovas.RemoveAt(i);
                    continue;
                }
                if (s.T >= SupernovaPullFrom && s.T < SupernovaBoom)
                {
                    float k = SupernovaLeft(s.T) / SupernovaLeft(was);
                    foreach (var e in AllFoes(by: p.Id))
                    {
                        if (!Targetable(e) || e.Stand != null || !e.Pos.WithinReach(s.At, s.R + e.Radius))
                            continue;
                        RockBack(e, (s.At - e.Pos) * (1f - k));  // (only the ones too heavy to draw in)
                        if (StaysDown(e))
                            continue;
                        e.Pos = ClampToArena(s.At + (e.Pos - s.At) * k, e.Radius);
                        if (LayoutOn)
                            e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
                        Stun(e, 0.12f);
                    }
                }
                if (s.T < SupernovaBoom)
                    continue;
                supernovas.RemoveAt(i);
                SupernovaBurst(p, s);
            }
        }

        void SupernovaBurst(Player p, SupernovaRun s)
        {
            BroadcastFx(FxKind.SupernovaBlast, s.At, new V2(p.Id, 0f), OrbLight, s.R, SupernovaBlastTime, Sfx.SupernovaBlast);
            bool hit = false;
            foreach (var e in FoesInCircle(s.At, s.R, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                hit = true;
                Dazzle(e);  // light (Dazzled.cs)
                WeaponHurt(e, s.Dmg, p.Id);
                if (e.Hp <= 0f)
                    continue;
                PushFoeFrom(e, s.At, SupernovaShove);
                Launch(e, SupernovaAir);
            }
            PropBlast(s.At, s.R, p.Id);
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Pos.WithinReach(s.At, s.R + q.Def.BodyR))
                    OrbHeals(p, q, s.Heal);
            if (hit)
                p.Run.ShotsHit++;
        }

        /// WeaponDef.BotAlt: on two enemies together, or something big.
        static bool RadiantOrbBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || v.ShootD > g.RadiantReach(v.Me) || !g.Tap(g.SupernovaLocalCd <= 0f && (Heavy(e) || g.EnemiesNear(e.Pos, SupernovaRadius) >= 2), 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }
    }

    public partial class Player
    {
        public readonly OrbPlay Orb = new OrbPlay();  // host: the Radiant Orb's ball (RadiantOrb.cs)
        public float SupernovaReadyAt;                // host: when Supernova is ready again, on the host clock
    }
}
