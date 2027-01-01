using System;
using System.Collections.Generic;

namespace Arena
{
    /// Full Draw, the Transfusion Darts' Alt (picked from Docs/TransfusionDartsRework.md; WeaponAlt.FullDraw, 9 s): blood off the floor makes a syringe as long as
    /// you, and you dash in and drive it into the enemy nearest your cursor (DrawStabDmg). You haul its plunger back: DrawDrinkDmg drunk out of it and out of
    /// everyone within DrawRound of it. Then you kick off it, spin the syringe round and ram the whole barrel out at your cursor: DrawRamDmg in a cone DrawCone
    /// long, throwing them up, and DrawHeal to the most hurt player near you, you included.
    ///   - Nobody within DrawReach of you: nothing, and no cooldown. Who is stabbed is held until you kick off; heavies and bosses take the damage only.
    ///   - Your own game moves you (LocalFullDraw: a dash whose speed it sets, as Downpour's); a dodge lets go of it early (the rest still
    ///     comes), and so does a stun.
    ///   - Fire waits for it. The parry, going down or putting the weapon away drops it (and costs the cooldown).
    /// One of the Hemomancer's late Alts (HemomancerAlts.cs: the press, the message and the cooldown). Every screen draws it from FxKind.FullDraw,
    /// FxKind.DrawDrink (each it drinks from) and FxKind.DrawRam (Game/Views/Models/DartMoves.cs).
    public partial class Game
    {
        public const float DrawCd = 9f, DrawReach = 300f, DrawRound = 110f, DrawCone = 205f, DrawConeHalf = 0.42f;
        public const float DrawStabDmg = 20f, DrawDrinkDmg = 20f, DrawRamDmg = 55f, DrawHeal = 30f;
        public const int DrawMost = 7;  // the most it drinks from
        public const float DrawDashAt = 0.23f, DrawStabAt = 0.345f, DrawHaulAt = 0.54f, DrawFullAt = 0.95f, DrawKickAt = 0.99f, DrawRamAt = 1.37f, DrawGiveAt = 1.46f, DrawHealAt = 1.74f;  // s after the press
        public const float DrawTime = 2.05f, DrawFireWait = 1.75f, DrawRamTime = 1.3f, DrawGiveTime = 0.44f;  // the whole move; until Fire may go on; how long the cone is seen, and the blood on its way to who is healed
        public const float DrawOff = 88f;  // you stand this far from who you stab (past its body: the needle's length)
        const int DrawGulps = 4;
        const float DrawPush = 10f, DrawKick = 34f, DrawBack = 9f, DrawShove = 60f, DrawAir = 0.5f, DrawHop = 0.2f;

        class DrawRun
        {
            public int Owner, At, Done, Mend;
            public float T;
        }
        readonly List<DrawRun> draws = new List<DrawRun>();

        DrawRun DrawOf(Player p)
        {
            foreach (var d in draws)
                if (d.Owner == p.Id)
                    return d;
            return null;
        }

        /// Who would be stabbed: the one nearest your cursor of those in reach.
        Enemy DrawPick(Player p, V2 aimAt)
        {
            Enemy best = null;
            float near = float.MaxValue;
            foreach (var e in AllFoes(by: p.Id))
            {
                float d = e.Pos.DistanceTo(aimAt) - e.Radius;
                if (!Targetable(e) || d >= near || !e.Pos.CloserThan(p.Pos, DrawReach + e.Radius))
                    continue;
                near = d;
                best = e;
            }
            return best;
        }

        // --- On the host ---------------------------------------------------------------------------------------------------------------

        void HostFullDraw(Player p, V2 target)
        {
            if (AltBlocked(p, WeaponId.TransfusionDarts, p.HmDrawAt) || p.SwallowT > 0f || p.ParryActive)
                return;
            var e = DrawPick(p, target);
            if (e == null)
                return;
            p.HmDrawAt = hostClock + DrawCd - 0.1f;  // (a little slack for the caster's own timer)
            ResetThirstyDarts(p);
            p.FireCd = DrawFireWait;
            draws.Add(new DrawRun { Owner = p.Id, At = e.Id });
            BroadcastFx(FxKind.FullDraw, p.Pos, new V2(p.Id, e.Id), DartRed, e.Radius, DrawTime, Sfx.DrawGather);
            p.Run.ShotsFired++;
        }

        /// s after the press that its `k`th thing happens: the stab, DrawGulps gulps, the kick, the ram, the blood off to who is healed, and there.
        static float DrawWhen(int k) => k == 0 ? DrawStabAt : k <= DrawGulps ? DrawHaulAt + (DrawFullAt - DrawHaulAt) * k / DrawGulps
            : k == DrawGulps + 1 ? DrawKickAt : k == DrawGulps + 2 ? DrawRamAt : k == DrawGulps + 3 ? DrawGiveAt : DrawHealAt;

        void TickFullDraws(float dt)
        {
            for (int i = draws.Count - 1; i >= 0; i--)
            {
                var d = draws[i];
                Player p;
                bool here = Players.TryGetValue(d.Owner, out p);
                if (!here || p.Downed || p.ParryActive || p.Weapon.Id != WeaponId.TransfusionDarts || State == MatchState.GameOver)
                {
                    draws.RemoveAt(i);
                    if (here)
                    {
                        p.FireCd = 0f;
                        BroadcastFx(FxKind.FullDraw, p.Pos, new V2(p.Id, 0f), DartRed, 0f, 0.3f, Sfx.None);  // (dropped)
                    }
                    continue;
                }
                d.T += dt;
                while (d.Done < DrawGulps + 5 && d.T >= DrawWhen(d.Done) - 0.0001f)
                    DrawDoes(p, d, d.Done++);
                if (d.Done >= DrawGulps + 5)
                    draws.RemoveAt(i);
            }
        }

        void DrawDoes(Player p, DrawRun d, int k)
        {
            Enemy e;
            bool on = TryFoe(d.At, out e) && Targetable(e) && e.Hp > 0f && e.Pos.CloserThan(p.Pos, DrawOff + e.Radius + 110f);
            V2 dir = on ? AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)) : V2.FromAngle(p.Aim);
            if (k == 0)
            {
                BroadcastSound(Sfx.DrawStab);
                if (!on)
                    return;
                DrawHurts(p, e, DrawStabDmg, dir);
                p.Run.ShotsHit++;
                if (!Heavy(e))
                    Stun(e, DrawKickAt - DrawStabAt + 0.15f);
            }
            else if (k <= DrawGulps)
            {
                if (k == 1)
                    BroadcastSound(Sfx.DrawDrink);
                V2 mid = on ? e.Pos : p.Pos + dir * DrawOff;  // (it died on the needle: what's round it still feeds it)
                int left = DrawMost;
                foreach (var f in FoesInCircle(mid, DrawRound * AreaMult(p), by: p.Id))
                {
                    if (!Targetable(f) || f.Hp <= 0f || left-- <= 0)
                        continue;
                    if (k == 1)
                        BroadcastFx(FxKind.DrawDrink, f.Pos, new V2(p.Id, f.Id), DartRed, f.Radius, DrawKickAt - DrawWhen(1) + 0.1f, Sfx.None);
                    DrawHurts(p, f, DrawDrinkDmg / DrawGulps, dir * -1f);
                }
            }
            else if (k == DrawGulps + 1)
            {
                BroadcastSound(Sfx.DrawKick);
                if (on && StaysDown(e))
                    RockBack(e, dir * DrawShove);
                else if (on)
                {
                    KnockEnemy(e, dir * 14f);
                    Launch(e, DrawHop);
                }
            }
            else if (k == DrawGulps + 2)
            {
                float far = DrawCone * AreaMult(p);
                V2 way = V2.FromAngle(p.Aim);
                BroadcastFx(FxKind.DrawRam, p.Pos, new V2(p.Id, p.Aim), DartRed, far, DrawRamTime, Sfx.DrawRam);
                PropBlast(p.Pos + way * (far * 0.55f), far * 0.4f, p.Id);  // sets barrels off (Props.cs)
                foreach (var f in FoesInCircle(p.Pos, far + DrawOff * 0.5f, by: p.Id))  // (out of the needle's end, ahead of you)
                {
                    V2 rel = f.Pos - p.Pos;
                    if (!Targetable(f) || f.Hp <= 0f || Math.Abs(MathX.WrapPi(rel.Angle - p.Aim)) > DrawConeHalf + BodySlack(rel.Length, f.Radius))
                        continue;
                    BroadcastFx(FxKind.DartLand, f.Pos, new V2(p.Id, f.Id), DartRed, f.Radius, DartLandTime, Sfx.None);
                    DrawHurts(p, f, DrawRamDmg, way);
                    if (StaysDown(f) || f.Hp <= 0f)
                    {
                        RockBack(f, AwayFrom(f.Pos, p.Pos, way) * DrawShove);
                        continue;
                    }
                    ShoveFrom(f, p.Pos, DrawShove, way);
                    Launch(f, DrawAir, again: true);
                }
            }
            else if (k == DrawGulps + 3)
            {
                var q = MostHurt(p, DartHealReach);
                if (q == null)
                    return;
                d.Mend = q.Id;
                BroadcastFx(FxKind.DartGive, p.Pos + V2.FromAngle(p.Aim) * (DrawOff + 40f), new V2(q.Id, 0f), DartRed, p.Aim, DrawGiveTime, Sfx.None);
            }
            else if (d.Mend != 0)
            {
                var q = PlayerOrNull(d.Mend);
                if (q != null && !q.Downed)
                    DartsHeal(p, q, DrawHeal);
            }
        }

        void DrawHurts(Player p, Enemy e, float dmg, V2 way)
        {
            dmg *= p.Stats.DmgMult;
            WeaponHurt(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.TransfuseShot, way);
        }

        // --- Your own game: the dash in, the haul and the kick off ---------------------------------------------------------------------

        float drawT = -1f, drawRun;  // s since you pressed it, under 0: not in it; how far you dash in
        V2 drawDir;
        int drawAt;                  // who you go for

        /// How far into your own Full Draw's moves you are, s (under 0: not in it).
        public float DrawNow => drawT;

        /// How far along it you are `t` s after the press, px, with `run` of it the dash.
        public static float DrawAlong(float t, float run)
        {
            float a = MathX.Clamp01((t - DrawDashAt) / 0.11f), b = MathX.Clamp01((t - DrawStabAt) / 0.115f), c = MathX.Clamp01((t - DrawKickAt) / 0.17f), d = MathX.Clamp01((t - DrawRamAt + 0.01f) / 0.24f);
            return run * a * a * (3f - 2f * a) + DrawPush * DrawEase(b) - DrawKick * DrawEase(c) - DrawBack * DrawEase(d);
        }
        static float DrawEase(float u) => 1f - (1f - u) * (1f - u) * (1f - u);

        /// Your own game: would the press go off?
        bool CanFullDraw(Player me, V2 aimAt) => drawT < 0f && DashT <= 0f && !me.Parrying && !HoldControls && DrawPick(me, aimAt) != null;

        /// It went off (LocalHemomancerAlts): you walk on while the syringe grows, and then you're dashing.
        void StartFullDraw(Enemy e)
        {
            drawT = 0f;
            drawAt = e.Id;
        }

        void AimFullDraw(Player me, Enemy e)
        {
            drawDir = AwayFrom(e.Pos, me.Pos, V2.FromAngle(me.Aim));
            drawRun = Math.Max(0f, Math.Min(DrawReach, e.Pos.DistanceTo(me.Pos)) - DrawOff - Math.Max(0f, e.Radius - 16f) - DrawPush);
        }

        /// A dodge pressed once the needle is in (Dodge.cs): you let go of it and are off. What's left of it still comes.
        void LetGoFullDraw()
        {
            if (drawT < DrawStabAt)
                return;
            drawT = -1f;
            DashT = 0f;
        }

        /// Every tick (LocalHemomancerAlts).
        void LocalFullDraw(Player me, float dt)
        {
            if (drawT < 0f)
                return;
            float was = drawT;
            drawT += dt;
            if (me.Weapon.Id != WeaponId.TransfusionDarts || me.Downed || me.StunT > 0f || me.Parrying || drawT > DrawRamAt + 0.25f)
            {
                if (was > DrawDashAt && DashDir.DistanceTo(drawDir) < 0.01f)
                    DashT = 0f;
                drawT = -1f;
                return;
            }
            if (drawT < DrawDashAt)
                return;
            if (was < DrawDashAt)
            {
                if (DashT > 0f)
                {
                    drawT = -1f;  // (a dodge or an ability's dash came first)
                    return;
                }
                Enemy e;
                if (!TryFoe(drawAt, out e))
                    e = DrawPick(me, me.AimAt);
                if (e == null)
                {
                    drawT = -1f;
                    return;
                }
                AimFullDraw(me, e);
                DashDir = drawDir;
                kickDash = false;
            }
            else if (DashT <= 0f || DashDir.DistanceTo(drawDir) > 0.01f)
            {
                drawT = -1f;  // (cut short, or another dash has taken over)
                return;
            }
            DashT = DrawRamAt + 0.3f - drawT;
            dashSpeed = dt > 0f ? (DrawAlong(drawT, drawRun) - DrawAlong(Math.Max(was, DrawDashAt), drawRun)) / dt : 0f;
        }

        /// WeaponDef.BotAlt: into two enemies together, or something big, with enough health to be that close.
        static bool TransfusionDartsBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || v.ShootD > DrawReach * 0.9f || v.Me.Hp < v.Me.MaxHp * 0.35f || g.BotDanger > 2f)
                return false;
            if (!g.Tap(g.HemomancerAltCd(WeaponId.TransfusionDarts) <= 0f && (Heavy(e) || g.EnemiesNear(e.Pos, DrawRound) >= 2), 1f))
                return false;
            aimAt = e.Pos;  // (Fire may be aimed at a hurt teammate)
            return true;
        }
    }
}
