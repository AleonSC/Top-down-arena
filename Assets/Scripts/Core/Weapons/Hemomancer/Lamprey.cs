using System;
using System.Collections.Generic;

namespace Arena
{
    /// Lamprey, Vein Tether's Alt (picked from Docs/VeinTetherRework.md; WeaponAlt.Lamprey, LampreyCd): the vein swells into a giant lamprey that bursts out of your
    /// arms along your aim (LampreyReach), swallows everyone on the line (LampreyHalfW to each side) and drags them to its mouth, drinks LampreyGulps times
    /// (LampreyGulpDmg to each), lets them drop, rears up and pours the blood over the most hurt ally near, healing everyone there (LampreyHeal in LampreyHealR).
    ///   - Heavies, bosses and what never moves are drunk from as hard, while they're on the line, but stay where they are.
    ///   - The line is settled at LampreyLock, the one it pours over at LampreyAim: you, if nobody else near is hurt more.
    ///   - No Fire meanwhile (a Heartline under way bursts at the press). Going down or putting the weapon away lets them go, with nothing poured.
    /// Its key and cooldown: HemomancerAlts.cs. The look: FxKind.Lamprey (Game/Views/Models/VeinMoves.cs).
    public partial class Game
    {
        public const float LampreyCd = 9f, LampreyReach = 300f, LampreyHalfW = 34f, LampreyGulpDmg = 12f, LampreyHeal = 35f, LampreyHealR = 90f, LampreyAllyFar = 320f;
        public const float LampreyLock = 0.2f, LampreyBurst = 0.25f, LampreyFull = 0.46f, LampreyDrop = 1.24f, LampreyAim = 1.44f, LampreyPour = 1.56f, LampreyOver = 2.1f;  // s after the press
        public static readonly float[] LampreyGulps = { 0.66f, 0.86f, 1.06f };
        public const float LampreyMouth = 38f, LampreyFxTail = 0.6f;  // how far short of the line's end its mouth is
        const float LampreyNear = 90f, LampreyRest = 1.95f, LampreyAir = 0.3f, LampreyDaze = 0.35f;
        /// FxKind.Lamprey's Pos2.Y: the press; where the line ends, and where it pours, as they're settled; broken off; from LampreyFxIn on: one swallowed (Radius: its id), the how manieth; LampreyFxHeavy: one too heavy to drag.
        public const int LampreyFxStart = 0, LampreyFxLine = 1, LampreyFxPour = 2, LampreyFxCut = 3, LampreyFxIn = 10, LampreyFxHeavy = 60;

        class LampreyBite { public int Id; public bool Held; public float At; public V2 From; }
        class LampreyRun
        {
            public int Owner, Beat, Held;
            public float T, Power;
            public V2 Root, End, Spot;
            public readonly List<LampreyBite> Caught = new List<LampreyBite>();
        }
        readonly List<LampreyRun> lampreys = new List<LampreyRun>();
        static readonly float[] LampreyBeats = { LampreyLock, LampreyGulps[0], LampreyGulps[1], LampreyGulps[2], LampreyDrop, LampreyAim, LampreyPour };

        public static float LampreyWide(Player p) => LampreyHalfW * AreaMult(p);
        public static float LampreyPourR(Player p) => LampreyHealR * AreaMult(p);
        float LampreyPower(Player p) => p.Stats.DmgMult * (1f + p.Weapon.Grow * ExtraShots(p) + ThreshMore * p.Stats.Fan);

        /// How much of the line it has run down `t` s after the press (0 to 1).
        public static float LampreyOut(float t) { float u = 1f - MathX.Clamp01((t - LampreyBurst) / (LampreyFull - LampreyBurst)); return 1f - u * u * u; }

        /// Where the one caught `k`th is held, off its mouth.
        public static V2 LampreyHolds(int k) => V2.FromAngle(k * 2.4f) * (7f * (float)Math.Sqrt(k));

        /// Where its mouth is once the line is settled.
        public static V2 LampreyLips(V2 root, V2 end) { float far = end.DistanceTo(root); return V2.Lerp(root, end, Math.Max(0.5f, 1f - LampreyMouth / Math.Max(1f, far))); }

        /// Whether `p`'s lamprey is out and the beam is off for it: on any screen, from what has been sent.
        public bool LampreyBusy(Player p)
        {
            bool on = false;
            foreach (var fx in Effects)
            {
                if (fx.Kind != FxKind.Lamprey || (int)fx.Pos2.X != p.Id)
                    continue;
                if ((int)fx.Pos2.Y == LampreyFxCut)
                    return false;
                on |= (int)fx.Pos2.Y == LampreyFxStart && fx.T < LampreyRest;
            }
            return on;
        }

        bool IsDrunk(int id)
        {
            foreach (var r in lampreys)
                if (r.T < LampreyDrop)
                    foreach (var c in r.Caught)
                        if (c.Id == id && c.Held)
                            return true;
            return false;
        }

        /// From HostHemomancerAlts.
        void HostLamprey(Player p)
        {
            if (hostClock < p.HmLampreyAt)
                return;
            p.HmLampreyAt = hostClock + LampreyCd - 0.1f;  // (a little slack for the caster's own timer)
            HlLetsGo(p);
            p.FireCd = Math.Max(p.FireCd, LampreyRest);
            p.Run.ShotsFired++;
            lampreys.Add(new LampreyRun { Owner = p.Id, Power = LampreyPower(p) });
            LampreySays(p, p.Pos, LampreyFxStart, 0f, 0f, Sfx.LampreyLunge);
        }

        void LampreySays(Player p, V2 at, int code, float r, float since, Sfx sfx = Sfx.None) =>
            BroadcastFx(FxKind.Lamprey, at, new V2(p.Id, code), Defs.BulletColor(Defs.VeinShot), r, LampreyOver + LampreyFxTail - since, sfx);

        /// Host, every tick.
        void TickLampreys(float dt)
        {
            for (int i = lampreys.Count - 1; i >= 0; i--)
            {
                var r = lampreys[i];
                Player p;
                Players.TryGetValue(r.Owner, out p);
                if (p == null || p.Downed || p.Weapon.Id != WeaponId.VeinTether)
                {
                    if (r.T < LampreyDrop)
                        LampreyFrees(r);
                    lampreys.RemoveAt(i);
                    if (p != null)
                        BroadcastFx(FxKind.Lamprey, p.Pos, new V2(p.Id, LampreyFxCut), Defs.BulletColor(Defs.VeinShot), 0f, LampreyOver, Sfx.None);
                    continue;
                }
                r.T += dt;
                while (r.Beat < LampreyBeats.Length && r.T >= LampreyBeats[r.Beat])
                    LampreyDoes(p, r, r.Beat++);
                if (r.T >= LampreyBurst && r.T < LampreyDrop)
                    LampreyDrags(p, r);
                if (r.T >= LampreyPour)
                    lampreys.RemoveAt(i);
            }
        }

        void LampreyDoes(Player p, LampreyRun r, int beat)
        {
            switch (beat)
            {
                case 0:
                {
                    V2 d = p.AimAt - p.Pos, dir = d.Length > 1f ? d.Normalized() : V2.FromAngle(p.Aim);
                    r.Root = p.Pos;
                    r.End = LeechLanding(p.Pos, p.Pos + dir * (LampreyReach * (1f + p.Weapon.Grow * ExtraShots(p)) * p.Stats.ShotSpeedMult * PierceReach(p)));  // (short of a wall)
                    if (r.End.DistanceTo(r.Root) < LampreyNear)
                        r.End = r.Root + dir * LampreyNear;
                    LampreySays(p, r.End, LampreyFxLine, LampreyWide(p), LampreyLock);
                    break;
                }
                case 1: case 2: case 3: LampreyDrinks(p, r, beat == 1); break;
                case 4: LampreyFrees(r); break;
                case 5:
                    r.Spot = LampreyPatient(p).Pos;
                    LampreySays(p, r.Spot, LampreyFxPour, LampreyPourR(p), LampreyAim);
                    break;
                default:
                    BroadcastSound(Sfx.LampreyPour);
                    foreach (var q in Players.Values)
                        if (!q.Downed && q.Pos.CloserThan(r.Spot, LampreyPourR(p)))
                            Heal(q, LampreyHeal, p, "Lamprey");
                    break;
            }
        }

        /// Whom it pours over: the most hurt ally near; you, if none of them is hurt.
        Player LampreyPatient(Player p)
        {
            Player best = p;
            float low = 0.995f;
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Hp / q.MaxHp < low && q.Pos.CloserThan(p.Pos, LampreyAllyFar))
                {
                    best = q;
                    low = q.Hp / q.MaxHp;
                }
            return best;
        }

        bool LampreyOnLine(LampreyRun r, Enemy e, float far, float wide)
        {
            V2 dir = (r.End - r.Root).Normalized(), rel = e.Pos - r.Root;
            float along = Dot(rel, dir);
            return along > -e.Radius && along < far + e.Radius && Math.Abs(Dot(rel, dir.Orthogonal())) < wide + e.Radius;
        }

        /// It runs down the line, taking everyone it comes to; whoever can be moved goes to its mouth.
        void LampreyDrags(Player p, LampreyRun r)
        {
            if (r.T < LampreyFull + 0.02f)
            {
                float far = r.End.DistanceTo(r.Root) * LampreyOut(r.T);
                foreach (var e in AllFoes(by: p.Id))
                {
                    if (!Targetable(e) || !LampreyOnLine(r, e, far, LampreyWide(p)) || r.Caught.Exists(c => c.Id == e.Id))
                        continue;
                    bool held = Skewerable(e);
                    LampreySays(p, e.Pos, held ? LampreyFxIn + r.Held++ : LampreyFxHeavy, e.Id, r.T);
                    r.Caught.Add(new LampreyBite { Id = e.Id, Held = held, At = r.T, From = e.Pos });
                    if (!held)
                        RockBack(e, (p.Pos - e.Pos).Normalized() * RockHaul);  // (too heavy to drag: hauled at all the same)
                }
            }
            V2 lips = LampreyLips(r.Root, r.End);
            int k = 0;
            foreach (var c in r.Caught)
            {
                Enemy e;
                if (!c.Held)
                    continue;
                V2 to = lips + LampreyHolds(k++);
                if (!TryFoe(c.Id, out e) || e.Hp <= 0f)
                    continue;
                float u = 1f - MathX.Clamp01((r.T - c.At) / 0.16f);
                e.Pos = ClampToArena(V2.Lerp(to, c.From, u * u), e.Radius);
                LeechHolds(e, 12f);
            }
        }

        void LampreyDrinks(Player p, LampreyRun r, bool first)
        {
            bool any = false, was = firingWeapon;
            string src = CreditTo("weapon");
            firingWeapon = true;  // (credited to the weapon)
            foreach (var c in r.Caught)
            {
                Enemy e;
                if (!TryFoe(c.Id, out e) || !Targetable(e) || !c.Held && !LampreyOnLine(r, e, r.End.DistanceTo(r.Root), LampreyWide(p)))
                    continue;
                any = true;
                HurtEnemy(e, LampreyGulpDmg * r.Power, p.Id);
            }
            firingWeapon = was;
            dmgSrc = src;
            V2 lips = LampreyLips(r.Root, r.End);
            GateLockBlast(lips, LampreyWide(p), p.Id);  // Warden.cs
            PropBlast(lips, LampreyWide(p), p.Id);
            if (any && first)
                p.Run.ShotsHit++;
            BroadcastSound(Sfx.LampreyGulp);
        }

        void LampreyFrees(LampreyRun r)
        {
            foreach (var c in r.Caught)
            {
                Enemy e;
                if (!c.Held || !TryFoe(c.Id, out e) || e.Hp <= 0f)
                    continue;
                e.AirT = 0f;
                if (LayoutOn)
                    e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
                Launch(e, LampreyAir, true);
                Stun(e, LampreyAir + LampreyDaze);
            }
        }

        /// WeaponDef.BotAlt: two or more on the line, a boss, or somebody near badly hurt.
        static bool VeinTetherBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (g.HemomancerAltCd(WeaponId.VeinTether) > 0f || v.ShootAt == null || !v.InReach)
                return false;
            V2 dir = (v.ShootAt.Pos - me.Pos).Normalized();
            int n = 0;
            foreach (var e in g.Enemies.Values)
            {
                V2 rel = e.Pos - me.Pos;
                float along = Dot(rel, dir);
                if (Targetable(e) && along > 0f && along < LampreyReach && Math.Abs(Dot(rel, dir.Orthogonal())) < LampreyWide(me))
                    n++;
            }
            bool hurt = false;
            foreach (var q in g.Players.Values)
                hurt |= !q.Downed && q.Hp < q.MaxHp * 0.55f && q.Pos.CloserThan(me.Pos, LampreyAllyFar);
            if (n < 2 && !v.ShootAt.Def.IsBoss && !hurt || !g.Tap(true, 1f))
                return false;
            aimAt = v.ShootAt.Pos;
            return true;
        }
    }
}
