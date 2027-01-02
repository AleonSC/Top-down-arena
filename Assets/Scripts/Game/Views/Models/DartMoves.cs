using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Transfusion Darts in the 3D view (rules: Core/TransfusionDarts.cs, Core/FullDraw.cs; what was picked: Docs/TransfusionDartsRework.md).
    ///   - The body: ThirstWhole is the whole of Thirsty Darts, cut into its four moves (HemoClips.cs) that DtSee plays as FxKind.DartSwing comes in, as fast as the
    ///     host's, so the hands let go when its do; DrawGo is Full Draw's (FxKind.FullDraw), turned to face who is stabbed until the kick off (DtFace).
    ///   - DartTick, once a frame: where everyone with a dart in them is, or was last; the blows of your own Full Draw.
    ///   - DrawDarts: the glass darts held, in the air, in bodies (filling), torn out into their ring and diving; the syringe, what it drinks, and the cone rammed
    ///     out of it; the blood on its way to who is healed.
    /// With Visual effects off: the darts, the syringe, and plain rings and a cone on the floor.
    public partial class ArenaApp
    {
        static readonly Rgba DtRed = Game.DartRed, DtDeep = new Rgba(0.34f, 0.008f, 0.045f), DtHot = new Rgba(1f, 0.3f, 0.32f), DtPale = new Rgba(1f, 0.8f, 0.78f), DtGlass = new Rgba(0.8f, 0.94f, 1f), DtIron = new Rgba(0.8f, 0.85f, 0.9f);

        // --- What the body does (KatanaMoves.cs's language, as HemoMoves.cs reads it) ------------------------------------------------

        /// A pair off each hand, a low run-up and five let go upward out of both; wrists crossed and dragged in, torn open and up; the whole flock thrown down with both arms.
        const string ThirstWhole =
            "h 0 15 5 26,.08 -8 16 40,.12 -11 15 40,.17 26 4 30,.27 20 9 28,.4 6 15 27,.52 -12 14 14,.57 -13 13 12,.64 24 12 36,.72 20 17 46,.86 22 9 34,1.0 13 -5 29,1.09 11 -7 27,1.18 8 24 44,1.28 6 20 56,1.42 4 15 59,1.48 24 9 30,1.53 24 10 14,1.8 22 11 15,2.15 15 5 26"
            + "|l 0 14 -2 23,.14 0 -15 26,.28 -7 -16 40,.33 -9 -15 41,.4 26 -3 31,.5 -10 -15 15,.57 -13 -13 12,.64 24 -12 36,.72 20 -17 46,.86 22 -9 34,1.0 14 5 31,1.09 12 7 29,1.18 8 -24 44,1.28 6 -20 56,1.42 4 -15 59,1.48 24 -9 30,1.53 24 -10 14,1.8 22 -11 15,2.15 14 -2 23"
            + "|w 0 12,.12 42,.17 -28,.3 -36,.4 32,.52 6,.64 0,1.5 0,2.15 12|n 0 8,.12 -8,.17 24,.3 8,.4 24,.55 40,.64 2,.72 -14,.86 10,1.0 26,1.09 30,1.19 -16,1.3 -20,1.42 -26,1.5 38,1.8 30,2.15 8|c 0 2.5,.17 6,.3 4,.4 6,.55 11.5,.64 2,.72 0,.86 5,1.09 9,1.19 0,1.42 -1,1.5 11,1.8 9,2.15 2.5"
            + "|u 0 0,.57 0,.68 9,.8 0,1.1 0,1.24 4,1.34 4,1.42 8,1.49 0|R 0 -5 6.5 0,.12 -8 7 0,.34 -8 8 0,.4 7 9 0,.55 -12 9 0,.68 -7 8 3,.82 -6 8 0,1.42 -5 8 3,1.5 -11 9 0,1.8 -11 9 0,2.15 -5 6.5 0|L 0 5.5 -6 0,.12 8 -6 4,.17 14 -6 0,.34 12 -6 0,.4 -6 -7 0,.55 10 -8 0,.68 8 -7 7,.82 8 -8 0,1.42 8 -8 5,1.5 14 -8 0,1.8 14 -8 0,2.15 5.5 -6 0"
            + "|e 0 0,.12 1,.2 1,.28 0,.55 0,.6 1,.74 1,.82 0,1.1 0,1.14 1,1.3 1,1.4 .5,1.46 1,1.55 1,1.62 0|E .28 0,.34 1,.43 1,.5 0,.55 0,.6 1,.74 1,.82 0,1.1 0,1.14 1,1.3 1,1.4 .5,1.46 1,1.55 1,1.62 0|g .86 0,1.05 .8,1.12 0";
        static readonly KtClip ThirstClip = new KtClip(ThirstWhole);

        /// s into each of its moves that it lands, and how far into the last one the flock is down.
        static readonly float[] DartMeets = { 0.12f, 0.12f, 0.185f, 0.26f };

        /// Blood off the floor into a syringe, the dash and the stab; the plunger hauled back with a foot on them; the kick off, a spin overhead, and all of it rammed home.
        const string DrawGo =
            "h 0 15 5 26,.1 4 12 22,.2 -9 13 24,.26 -10 13 24,.34 9 7 27,.46 9 7 27,.54 11 7 28,.7 1 9 28,.86 -9 11 29,.96 -13 12 30,1.04 6 10 44,1.12 4 6 57,1.2 2 8 54,1.27 -11 10 31,1.31 -12 10 31,1.36 12 5 29,1.7 12 5 29,2.05 15 5 26"
            + "|l 0 14 -2 23,.1 12 4 22,.2 10 4 24,.26 9 4 24,.34 25 1 27,.96 24 1 28,1.04 20 -6 30,1.12 6 -16 30,1.2 12 -10 34,1.28 24 0 31,1.7 25 0 30,2.05 14 -2 23"
            + "|w 0 12,.2 52,.27 54,.35 8,.54 8,.96 46,1.06 -10,1.18 20,1.29 48,1.36 2,1.7 4,2.05 12|n 0 8,.1 20,.26 20,.35 32,.5 26,.7 -6,.96 -28,1.06 -8,1.16 -14,1.29 -4,1.36 30,1.44 12,1.56 8,1.7 10,2.05 8|c 0 2.5,.1 9,.26 9,.35 10,.5 7,.7 8,.96 11,1.06 1,1.18 1,1.29 8,1.37 11,1.7 9,2.05 2.5"
            + "|u 0 0,.24 0,.29 3,.34 0,.98 0,1.05 8,1.15 0|R 0 -5 6.5 0,.2 -10 9 0,.28 10 7 5,.34 -9 9 0,.5 -9 9 0,1.0 -11 9 0,1.07 -8 9 6,1.16 -9 10 0,1.7 -12 10 0,2.05 -5 6.5 0|L 0 5.5 -6 0,.2 8 -7 0,.28 -10 -7 5,.34 14 -7 0,.48 12 -6 0,.58 22 -4 17,.93 21 -4 17,1.0 28 -4 20,1.08 8 -8 6,1.16 11 -8 0,1.7 12 -8 0,2.05 5.5 -6 0"
            + "|g .02 0,.12 1,.2 .3,.28 0|e .2 0,.27 1,.36 1,.44 0,1.02 0,1.08 1,1.2 1,1.28 0|E .2 0,.27 .7,.36 .7,.44 0";

        /// HmSee: a move of the chain, or Full Draw, begins (or is dropped).
        void DtSee(Effect fx)
        {
            var p = BlbOwner((int)fx.Pos2.X);
            if (p == null)
                return;
            if (fx.Kind == FxKind.FullDraw)
            {
                HmPlay(p, fx.Pos2.Y == 0f ? HmMove.None : HmMove.FullDraw, fx.T);
                return;
            }
            int step = (int)fx.Pos2.Y;
            if (step >= Game.DartBroken)
                HmPlay(p, HmMove.None);  // (for a parry)
            else
                HmPlay(p, HmMove.DartRight + step, fx.T, DartMeets[step] / Mathf.Max(0.03f, fx.Radius));
        }

        /// HmTick, `t` s into Full Draw: it faces who it stabs, whatever you aim at, until it's off them.
        void DtFace(Player p, float[] v, float t)
        {
            var fx = DtDraw(p);
            if (fx != null)
                v[KtYaw] += MathX.WrapPi(DtWay(p, fx, t) - p.Aim) * Mathf.Rad2Deg;
        }

        // --- What this screen keeps -------------------------------------------------------------------------------------------------------

        struct DtSpot { public V2 At; public float R, Mid; public bool Here; }  // where somebody is, how big, how high their middle; gone: where they were
        readonly Dictionary<int, DtSpot> dtSpots = new Dictionary<int, DtSpot>();
        float dtBlowAt = -9f, dtDrawT = -1f;

        void DtKeep(int id, V2 at, float r)
        {
            if (game.Enemies.TryGetValue(id, out var e))
                dtSpots[id] = new DtSpot { At = e.Disp, R = e.Radius, Mid = NdMid(e.Radius) + LiftOf(e), Here = true };
            else if (id < Game.StandBase && game.Players.TryGetValue(Game.StandBase - id, out var q) && !q.Downed)
                dtSpots[id] = new DtSpot { At = q.Disp, R = q.Def.BodyR, Mid = 24f, Here = true };
            else if (dtSpots.TryGetValue(id, out var was))
                dtSpots[id] = new DtSpot { At = was.At, R = was.R, Mid = 4f };
            else
                dtSpots[id] = new DtSpot { At = at, R = r, Mid = 4f };
        }

        DtSpot DtOn(int id, V2 at, float r) => dtSpots.TryGetValue(id, out var s) ? s : new DtSpot { At = at, R = r, Mid = 4f };

        /// Once a frame, before the bodies.
        void DartTick()
        {
            bool any = false;
            foreach (var fx in game.Effects)
                switch (fx.Kind)
                {
                    case FxKind.DartIn:
                        foreach (var tear in game.Effects)  // (those torn out aren't in anybody any more)
                            if (tear.Kind == FxKind.DartTear && (int)fx.Radius / 100 == (int)tear.Pos2.X && fx.T >= tear.T)
                                fx.T = Mathf.Max(fx.T, fx.Dur);
                        any = true;
                        DtKeep((int)fx.Pos2.X, fx.Pos, 16f);
                        break;
                    case FxKind.DartDive: case FxKind.DrawDrink: case FxKind.FullDraw:
                        if (fx.Pos2.Y == 0f)
                            break;
                        any = true;
                        DtKeep((int)fx.Pos2.Y, fx.Pos, fx.Radius);
                        break;
                }
            if (!any)
                dtSpots.Clear();

            var mine = game.Me == null ? null : DtDraw(game.Me);
            float t = mine == null ? -1f : mine.T;
            if (dtDrawT >= 0f && t >= 0f)
            {
                if (dtDrawT < Game.DrawStabAt && t >= Game.DrawStabAt) DtBlow(0.08f, 8f);
                if (dtDrawT < Game.DrawKickAt && t >= Game.DrawKickAt) DtBlow(0.05f, 6f);
            }
            dtDrawT = t;
        }

        /// Its Full Draw now; null: none, or dropped.
        Effect DtDraw(Player p)
        {
            var fx = CmFx(FxKind.FullDraw, p, 0);
            return fx == null || fx.Pos2.Y == 0f || p.Weapon == null || p.Weapon.Id != WeaponId.TransfusionDarts ? null : fx;
        }

        /// The way the syringe points, `t` s in: at who it goes for, and round to your aim once it's off them.
        float DtWay(Player p, Effect fx, float t)
        {
            var on = DtOn((int)fx.Pos2.Y, fx.Pos, fx.Radius);
            float to = (on.At - p.Disp).IsZero ? p.Aim : (on.At - p.Disp).Angle, much = OrbSoft(t, 0.1f, 0.3f) * (1f - OrbSoft(t, Game.DrawKickAt, 1.2f));
            return p.Aim + MathX.WrapPi(to - p.Aim) * much;
        }

        // --- How your own feels ---------------------------------------------------------------------------------------------------------------

        /// One however many it lands on.
        void DtBlow(float hold, float px)
        {
            if (juiceClock - dtBlowAt < 0.06f && juiceClock >= dtBlowAt)
                return;
            dtBlowAt = juiceClock;
            ClipBlow(hold, px);  // ClipFeel.cs
        }

        /// Juice's new-effects pass (EffectFeel).
        void DartFeel(Effect fx, Player me)
        {
            if (me == null)
                return;
            switch (fx.Kind)
            {
                case FxKind.DartIn:
                    if ((int)fx.Radius / 100 != me.Id)
                        return;
                    var swing = CmFx(FxKind.DartSwing, me, 0);
                    bool five = swing != null && (int)swing.Pos2.Y == Game.DartRun;
                    DtBlow(five ? 0.03f : 0.02f, five ? 3f : 1.5f);
                    break;
                case FxKind.DartTear: if ((int)fx.Pos2.X == me.Id && fx.Pos2.Y > 0f) DtBlow(0.06f, 5f); break;
                case FxKind.DrawRam: if ((int)fx.Pos2.X == me.Id) DtBlow(0.09f, 10f); break;
                case FxKind.DartLand: if ((int)fx.Pos2.X == me.Id) DtBlow(0.09f, 9f); break;
            }
        }

        // --- Drawn ------------------------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything of theirs.
        void DrawDarts(float t)
        {
            if (!Ef3D)
                return;
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.TransfuseShot)
                    DtFlying(b);
            foreach (var fx in FxOf(FxKind.DartIn))
                if (fx.Kind == FxKind.DartIn && fx.T < fx.Dur)
                    DtStuck(fx, t);
            foreach (var p in game.Players.Values)
            {
                if (p.Downed || p.Weapon == null || p.Weapon.Id != WeaponId.TransfusionDarts || p.VanishT > 0f)
                    continue;
                DtHeld(p);
                DtPull(p, t);
                var draw = DtDraw(p);
                if (draw != null)
                    DtSyringeOf(p, draw, t);
            }
            foreach (var fx in FxOf(FxKind.DartTear))
                if (fx.Kind == FxKind.DartTear && fx.Pos2.Y > 0f)
                    DtRing(fx, t);
            foreach (var fx in FxOf(FxKind.DartDive))
                if (fx.Kind == FxKind.DartDive)
                    DtDive(fx);
            foreach (var fx in FxOf(FxKind.DartLand))
                if (fx.Kind == FxKind.DartLand)
                    DtBoom(fx.Pos, NdMid(fx.Radius), 26f + fx.Radius, fx.T, (int)fx.Pos2.Y * 13 + 7, fxOn ? 20 : 0);
            foreach (var fx in FxOf(FxKind.DartHeal))
                if (fx.Kind == FxKind.DartHeal)
                    OrbMended(game.Players.TryGetValue((int)fx.Pos2.X, out var q) && !q.Downed ? q.Disp : fx.Pos, fx.T, (int)fx.Pos2.X * 13);  // (OrbMoves.cs)
            foreach (var fx in FxOf(FxKind.DartGive))
                if (fx.Kind == FxKind.DartGive && fxOn && game.Players.TryGetValue((int)fx.Pos2.X, out var q))
                    for (int i = 0; i < 3; i++)
                    {
                        V2 o = fx.Pos + V2.FromAngle(fx.Radius) * (20f * (i - 1)) + V2.FromAngle(fx.Radius).Orthogonal() * (18f * (i - 1));
                        DtGive(Orb3(o, 30f), Orb3(q.Disp, 24f), fx.T - 0.04f * i, i * 5 + 2);
                    }
        }

        /// A hand of its body, in the arena.
        Vector3 DtHand(Player p, int s) => HmPosed(p) ? HmHand(p, HmBodyOf(p), s) : OrbBy(p, 14f, s * 8f, 28f);

        /// Empty ones fanned between the fingers, gone as they're thrown and drawn out of the sleeve again.
        void DtHeld(Player p)
        {
            if (!HmPosed(p))
                return;
            var draw = DtDraw(p);
            if (draw != null && draw.T < 1.9f)
                return;
            var fx = CmFx(FxKind.DartSwing, p, 0);
            KtAxes(p.Aim, out V2 dir, out V2 side);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = 1f;
                if (fx != null && (int)fx.Pos2.Y < Game.DartBroken)
                {
                    int step = (int)fx.Pos2.Y;
                    float since = fx.T - fx.Radius;  // (let go at 0)
                    if (step == Game.DartRip)
                        a = OrbLin(since, 0.45f, 0.5f);
                    else if (since >= 0f && (step == Game.DartRun || (step == Game.DartRight) == (s > 0)))
                        a = step == Game.DartRun ? 0f : OrbLin(since, 0.1f, 0.2f);
                }
                if (a <= 0.01f)
                    continue;
                Vector3 h = DtHand(p, s);
                for (int i = 0; i < 2; i++)
                {
                    float f = (i - 0.5f) * 0.32f, x = Mathf.Cos(f), y = Mathf.Sin(f) - 0.12f * s;
                    var d = new Vector3(dir.X * x + side.X * y, dir.Y * x + side.Y * y, 0.16f);
                    DtDart(h + d.normalized * (13f * a), d, 20f * a, 0f, 1f, 0.75f);
                }
            }
        }

        /// One in the air, its wet streak behind it.
        void DtFlying(Bullet b)
        {
            if (b.Vel.IsZero)
                return;
            V2 dir = b.Vel.Normalized();
            float age = Mathf.Max(0f, b.Life0 - b.Life), back = Mathf.Min(b.Vel.Length * Mathf.Min(age, 0.05f), 74f);
            Vector3 d = new Vector3(dir.X, dir.Y, -0.05f), tip = Orb3(b.Pos + dir * 4f, 28f), h = tip - d * 14f;
            if (fxOn && back > 4f)
            {
                EfStick(h - d * back, h, 0.6f, 7f, EfShade(DtGlass, 0.5f).WithAlpha(0f), EfShade(DtGlass, 0.5f).WithAlpha(0.6f));
                EfStick(h - d * back, h, 0.4f, 3.2f, DtGlass.WithAlpha(0f), Rgba.White.WithAlpha(0.9f));
            }
            DtDart(tip, d, 24f, 0f, 1f, 1f);
        }

        /// One in a body, filling with what it drinks; in an ally, emptying. Nobody there any more: it lies where they were.
        void DtStuck(Effect fx, float t)
        {
            int id = (int)fx.Pos2.X, slot = (int)fx.Radius % 100;
            var on = DtOn(id, fx.Pos, 16f);
            bool mate = id < Game.StandBase;
            float a = 1f - OrbLin(fx.T, fx.Dur - 0.25f, fx.Dur), fill = mate ? 1f - OrbSoft(fx.T, 0.05f, 0.5f) : OrbSoft(fx.T, 0.05f, 0.45f);
            if (mate && (!game.Players.TryGetValue(Game.StandBase - id, out var q) || q.VanishT > 0f))
                return;
            Vector3 dir, tip = NdIn(on.At, on.Mid, on.R, fx.Pos2.Y, slot, out dir);
            if (slot >= 5)
                tip += new Vector3(0f, 0f, 4f * (slot / 5)) + dir * -2f;
            if (!on.Here)
            {
                float an = slot * 2.4f + id;
                dir = new Vector3(Mathf.Cos(an), Mathf.Sin(an), -0.08f);
                tip = Orb3(on.At + V2.FromAngle(an) * (10f + 3f * (slot % 3)), 3f);
            }
            DtDart(tip, dir, 25f, fill, a, 1.15f);
            if (!fxOn)
                return;
            NdPop(tip, 14f, fx.T, mate ? DtHot : DtGlass);
            Vector3 b = tip - dir * 16f;
            if (fill > 0.02f && fill < 0.98f)
                EfPuff(OrbXY(b), b.z, 8f, DtHot.WithAlpha(0.35f * a));
            else if (fill >= 0.98f && !mate)
                EfPuff(OrbXY(b), b.z, 7f + 3f * (0.5f + 0.5f * Mathf.Sin(t * 26f + slot)), DtRed.WithAlpha(0.5f * a));
        }

        /// The wrists crossed and dragged in: veins from both hands to everybody with one of its darts in them.
        void DtPull(Player p, float t)
        {
            var fx = CmFx(FxKind.DartSwing, p, 0);
            if (fx == null || (int)fx.Pos2.Y != Game.DartRip || fx.T >= fx.Radius || !fxOn)
                return;
            float a = 0.75f * OrbSoft(fx.T, 0f, fx.Radius * 0.5f);
            foreach (var d in FxOf(FxKind.DartIn))
            {
                if (d.Kind != FxKind.DartIn || (int)d.Radius / 100 != p.Id || d.T >= d.Dur || (int)d.Radius % 100 > 1)
                    continue;
                var on = DtOn((int)d.Pos2.X, d.Pos, 16f);
                int s = (int)d.Radius % 100 == 0 ? 1 : -1;
                DtVein(Orb3(on.At, on.Mid), DtHand(p, s), -8f, 5f, t + d.Pos2.X, t, 0.8f, a, 0.8f, 2.6f, 14);
            }
        }

        // --- The ring overhead ---------------------------------------------------------------------------------------------------------------

        static Vector3 DtRingAt(V2 mid, int i, int n, float g)
        {
            float an = i * MathX.Tau / Mathf.Max(1, n) + g * 11f, r = 48f - 10f * OrbLin(g, 0.14f, Game.DartDiveAt);
            return new Vector3(mid.X + Mathf.Cos(an) * r, mid.Y + Mathf.Sin(an) * r * 0.75f, Game.DartRingHigh + 5f * Mathf.Sin(an * 2f + g * 9f));
        }

        void DtRing(Effect fx, float t)
        {
            float g = fx.T * fx.Radius, a = OrbLin(g, 0.08f, 0.18f) * (1f - OrbLin(g, Game.DartDiveAt, 0.37f));
            if (a <= 0.01f)
                return;
            NdGlow(fx.Pos, 74f, DtRed.WithAlpha(0.4f * a));
            if (!fxOn)
                return;
            for (int i = 0; i < 2; i++)
                OrbHoop(Orb3(fx.Pos, Game.DartRingHigh), 46f - 9f * i, t * 9f, 0.06f, 2.4f, DtRed.WithAlpha(0.5f * a), 30, 0.8f);
        }

        /// One of them: torn out, up into the ring, round it, and down into whoever it's for.
        void DtDive(Effect fx)
        {
            int owner = (int)fx.Pos2.X / 100, i = (int)fx.Pos2.X % 100, to = (int)fx.Pos2.Y;
            Effect ring = null;
            foreach (var r in FxOf(FxKind.DartTear))
                if (r.Kind == FxKind.DartTear && (int)r.Pos2.X == owner && (ring == null || Mathf.Abs(r.T - fx.T) < Mathf.Abs(ring.T - fx.T)))
                    ring = r;
            if (ring == null)
                return;
            float g = fx.T * ring.Radius, from = game.Players.TryGetValue(owner, out var p) ? (p.Disp - fx.Pos).Angle : 0f;
            int n = (int)ring.Pos2.Y;
            V2 mid = ring.Pos;
            Vector3 dir, was = NdIn(fx.Pos, NdMid(fx.Radius), fx.Radius, from, i, out dir), end;
            bool gives = to < Game.StandBase && !(game.PvpOn && i % 3 != 1);
            if (to == 0)
                end = Orb3(mid + V2.FromAngle(i * 2.4f) * 26f, 1f);
            else
            {
                var on = DtOn(to, mid, 16f);
                V2 off = V2.FromAngle(i * 2.4f) * (on.R * 0.4f);
                end = Orb3(on.At + off, on.Mid);
            }
            if (fxOn)
                DtSpray(was, -dir, 0.5f, 130f, fx.T, 7, 40 + i * 5, 2.4f, 0.8f);
            if (g < Game.DartLandAt)
            {
                Vector3 q = DtDiveAt(was, dir, mid, end, i, n, g);
                for (int j = 1; j <= 9 && fxOn; j++)
                {
                    float s = g - 0.011f * j;
                    if (s < 0f)
                        break;
                    Vector3 o = DtDiveAt(was, dir, mid, end, i, n, s);
                    float u = 1f - (j - 1f) / 9f, v = 1f - j / 9f;
                    EfStick(o, q, 7f * v, 7f * u, DtDeep.WithAlpha(0.8f * v), DtDeep.WithAlpha(0.8f * u));
                    EfStick(o, q, 4f * v, 4f * u, DtRed.WithAlpha(v), DtHot.WithAlpha(u));
                    q = o;
                }
                DtDart(DtDiveAt(was, dir, mid, end, i, n, g), DtDiveAt(was, dir, mid, end, i, n, g + 0.008f) - DtDiveAt(was, dir, mid, end, i, n, Mathf.Max(0f, g - 0.008f)), 25f, 1f, 1f, 1.15f);
            }
            else if (gives)  // (it stays in them while it empties)
            {
                float since = g - Game.DartLandAt;
                DtDart(end, end - DtRingAt(mid, i, n, Game.DartDiveAt), 25f, 1f - OrbSoft(since, 0f, 0.34f), 1f - OrbLin(since, 0.36f, 0.5f), 1.1f);
            }
        }

        static Vector3 DtDiveAt(Vector3 was, Vector3 dir, V2 mid, Vector3 end, int i, int n, float g)
        {
            if (g < Game.DartDiveAt)
                return Vector3.Lerp(was - dir * (40f * OrbEase(g, 0f, 0.1f)), DtRingAt(mid, i, n, g), OrbSoft(g, 0.03f, 0.2f));
            float u = OrbLin(g, Game.DartDiveAt, Game.DartLandAt);
            return Vector3.Lerp(DtRingAt(mid, i, n, Game.DartDiveAt), end, u * u);
        }

        // --- Full Draw -----------------------------------------------------------------------------------------------------------------------------

        void DtSyringeOf(Player p, Effect fx, float t)
        {
            const float L = 92f;
            const float stab = Game.DrawStabAt, off = Game.DrawKickAt, ram = Game.DrawRamAt;
            float s = fx.T;
            if (s > Game.DrawTime)
                return;
            float way = DtWay(p, fx, s);
            V2 dir = V2.FromAngle(way);
            KtAxes(way, out V2 ahead, out V2 side);
            Func<float, float, float, Vector3> turned = (x, y, z) => new Vector3(ahead.X * x + side.X * y, ahead.Y * x + side.Y * y, z);
            Vector3 r = DtHand(p, 1), l = DtHand(p, -1);
            var on = DtOn((int)fx.Pos2.Y, fx.Pos, fx.Radius);
            float grow = OrbSoft(s, 0.05f, 0.21f), fill = s < ram - 0.02f ? OrbSoft(s, Game.DrawHaulAt, Game.DrawFullAt) : 1f - OrbLin(s, ram - 0.02f, ram + 0.26f);
            float a = 1f - OrbLin(s, 1.85f, 2.05f), spin = OrbSoft(s, 1f, 1.22f) * MathX.Tau, far = on.At.DistanceTo(p.Disp) - Mathf.Max(0f, on.R - 16f);
            float len = L * (s > stab - 0.05f && s < off ? Mathf.Clamp(far / Game.DrawOff, 0.55f, 1.25f) : 1f);  // (it reaches who it's in, and no farther)
            Vector3 d = s < stab ? Vector3.Lerp(turned(1f, 0f, 0.28f), turned(1f, 0f, -0.07f), OrbSoft(s, 0.24f, 0.34f)) : turned(1f, 0f, -0.05f);
            if (spin > 0f)
                d = turned(Mathf.Cos(spin), 0.15f * Mathf.Sin(spin), Mathf.Sin(spin));
            Vector3 grip = (s < 1f || s >= 1.24f ? l : Vector3.Lerp(l, r, OrbSoft(s, 1f, 1.06f) * (1f - OrbSoft(s, 1.17f, 1.24f)))) + turned(0f, -5f, 0f);
            Vector3 tip = grip + d.normalized * (len * 0.86f), f0 = Orb3(on.At, on.Mid);

            if (s < 0.3f && fxOn)
                DtGather(Vector3.Lerp(r, l, 0.5f) + turned(18f, 0f, 4f), 58f, t, 1f - OrbLin(s, 0.2f, 0.3f), 8, 24);
            if (s > 0.24f && s < 0.5f && fxOn)  // the dash's streaks
            {
                float f = 1f - OrbLin(s, 0.34f, 0.5f);
                for (int i = 0; i < 9; i++)
                {
                    float y = (i - 4) * 4f, z = 6f + 28f * OrbRnd(i + 3);
                    V2 back = V2.Lerp(fx.Pos, p.Disp, OrbLin(s, 0.28f + 0.08f * OrbRnd(i), 0.5f));
                    EfStick(Orb3(back + side * y, z), Orb3(p.Disp - dir * 8f + side * (y * 0.6f), z), 0.5f, (i % 3 == 0 ? 6f : 3f) * f, DtDeep.WithAlpha(0f), (i % 2 == 0 ? DtRed : DtHot).WithAlpha(0.9f * f));
                }
            }
            DtSyringe(tip, d, len * grow, fill, t, a);
            if (!fxOn)
                return;
            NdPop(f0, 32f, s - stab, DtHot);
            DtSpray(f0 + turned(8f, 0f, 0f), turned(1f, 0f, 0.3f), 0.4f, 220f, s - stab, 26, 5, 2.8f, 0.9f);
            if (s > 0.56f && s < off)  // the others' blood, through the one it's in
            {
                float much = OrbSoft(s, 0.56f, 0.7f);
                foreach (var k in FxOf(FxKind.DrawDrink))
                {
                    if (k.Kind != FxKind.DrawDrink || (int)k.Pos2.X != p.Id || (int)k.Pos2.Y == (int)fx.Pos2.Y)
                        continue;
                    var from = DtOn((int)k.Pos2.Y, k.Pos, k.Radius);
                    DtVein(Orb3(from.At, from.Mid), f0, -10f, 4f, t + k.Pos2.Y, t, 2.2f, OrbSoft(k.T, 0f, 0.1f), 1f, 3f, 16);
                }
                for (int i = 0; i < 10; i++)
                {
                    float u = MathX.Fmod(OrbRnd(i) + t * 4f, 1f);
                    Vector3 q = f0 - turned(18f * u, 0f, 2f);
                    EfPuff(OrbXY(q), q.z, 4f, DtRed.WithAlpha(0.6f * much * (1f - u)));
                }
                NdGlow(on.At, 36f + on.R, DtRed.WithAlpha(0.5f * much));
            }
            NdPop(f0 - turned(10f, 0f, 0f), 28f, s - off, DtPale);
            DtSpray(f0, turned(-1f, 0f, 0.8f), 0.5f, 150f, s - off, 20, 31, 2.8f, 0.9f);
            if (s > 1f && s < 1.26f)  // the sweep of its spin
            {
                float f = Mathf.Min(1f, 6f * (s - 1f)) * (1f - OrbLin(s, 1.2f, 1.26f));
                Vector3 q = Vector3.zero;
                for (int i = 0; i <= 12; i++)
                {
                    float an = spin - i * 0.24f * f;
                    if (an < 0f)
                        break;
                    Vector3 o = grip + turned(Mathf.Cos(an), 0.15f * Mathf.Sin(an), Mathf.Sin(an)) * (L * 0.86f);
                    if (i > 0)
                    {
                        float w = 1f - i / 12f;
                        EfStick(o, q, 13f * w, 13f * (w + 0.08f), DtRed.WithAlpha(0.7f * w * f), DtHot.WithAlpha(0.8f * f * (w + 0.08f)));
                    }
                    q = o;
                }
            }
            var shot = CmFx(FxKind.DrawRam, p, 0);
            if (shot != null && s >= ram - 0.05f)
                DtRam(shot, tip, t);
        }

        /// The whole barrel at once, out of the needle's end.
        void DtRam(Effect fx, Vector3 tip, float t)
        {
            float g = fx.T + 0.01f, on = OrbLin(g, 0f, 0.05f) * (1f - OrbLin(g, 0.24f, 0.44f)), far = (fx.Radius - 40f) * OrbEase(g, 0f, 0.13f);
            KtAxes(fx.Pos2.Y, out V2 dir, out V2 side);
            V2 o = OrbXY(tip);
            Func<float, float, float, Vector3> turned = (x, y, z) => new Vector3(dir.X * x + side.X * y, dir.Y * x + side.Y * y, z);
            if (on > 0.01f)
            {
                EfBegin(o);
                EfDown();
                VQuad(o - side * 8f, DtRed.WithAlpha(0.7f * on), o + side * 8f, DtRed.WithAlpha(0.7f * on), o + dir * far + side * 74f, DtDeep.WithAlpha(0f), o + dir * far - side * 74f, DtDeep.WithAlpha(0f));
                EfUp();
                EfEnd();
                for (int pass = 0; pass < 2; pass++)  // (all the dark first, so it's one body of blood and not pipes)
                    for (int i = 0; i < 15; i++)
                    {
                        float an = (i - 7) * 0.05f + 0.025f * Mathf.Sin(t * 30f + i * 2f), ln = far * (0.7f + 0.34f * OrbRnd(i + 7)) * (1f - 0.022f * Mathf.Abs(i - 7)), w = 4f * on;
                        Vector3 q = tip;
                        const int m = 11;
                        for (int j = 1; j <= m; j++)
                        {
                            float u = j / (float)m, lump = 1f + 0.28f * Mathf.Sin(u * 17f - t * 70f + i * 1.7f), wb = ((5f + 17f * u) * (1f - u * u * u) * lump + 1f) * on, al = on * (1f - 0.6f * u * u);
                            Vector3 p = tip + turned(Mathf.Cos(an) * ln * u, Mathf.Sin(an) * ln * u + 3f * Mathf.Sin(u * 8f - t * 40f + i), 22f * Mathf.Sin(u * 2.6f) * (OrbRnd(i + 20) - 0.25f) - 12f * u);
                            if (pass == 0)
                                EfStick(q, p, w + 3.5f * on, wb + 3.5f * on * (1f - u), DtDeep.WithAlpha(al), DtDeep.WithAlpha(al));
                            else
                                EfStick(q, p, w * 0.72f, wb * 0.72f, (i % 3 == 0 ? DtRed.Mix(DtHot, 0.7f) : DtRed).WithAlpha(al), DtRed.WithAlpha(al));
                            w = wb;
                            q = p;
                        }
                        if (pass == 1)
                            EfBall(OrbXY(q), q.z, 3.4f * on, DtRed, 7);
                    }
                for (int i = 0; i < 9; i++)
                {
                    float u = MathX.Fmod(OrbRnd(i + 4) + t * 6f, 1f);
                    Vector3 p = tip + turned(far * u, (OrbRnd(i) - 0.5f) * 60f * u, 2f - 8f * u);
                    EfStick(p - turned(22f, 0f, 0f), p, 0.6f, 5f * on, DtPale.WithAlpha(0f), DtPale.WithAlpha(0.9f * on * (1f - u)));
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float u = OrbLin(g, 0.02f * i, 0.13f + 0.05f * i);
                if (u > 0f && u < 1f)
                    NdGust(tip + turned(8f + 90f * u, 0f, -4f * u), dir, 8f + 30f * u, 5f * (1f - u) + 0.6f, DtPale.WithAlpha(0.9f * (1f - u)));
            }
            NdPop(tip, 34f, g, DtHot);
            DtSpray(tip, turned(1f, 0f, 0.35f), 0.45f, 330f, g - 0.02f, 46, 61, 3.6f, 1f);
        }

        // --- Pieces ---------------------------------------------------------------------------------------------------------------------------------

        /// A glass dart: a hollow steel needle, a glass barrel with `fill` of blood in it behind, its plunger drawn out as far as it's filled.
        void DtDart(Vector3 tip, Vector3 dir, float len, float fill, float a, float k)
        {
            if (a <= 0.01f || len < 1f || dir.sqrMagnitude < 0.0001f)
                return;
            dir = dir.normalized;
            fill = Mathf.Clamp01(fill);
            var up = new Vector3(0f, 0f, 1.2f * k);
            Rgba dark = EfShade(DtRed, 0.4f), cap = DtRed.Mix(Rgba.White, 0.25f).WithAlpha(a), steel = DtIron.WithAlpha(a), shine = Rgba.White.WithAlpha(0.85f * a);
            float rear = 0.94f + 0.16f * fill;
            EfStick(tip - dir * (len * 0.3f), tip, 1.9f * k, 0.5f * k, steel, Rgba.White.WithAlpha(a));
            EfStick(tip - dir * (len * 0.84f), tip - dir * (len * 0.3f), 7f * k, 7f * k, dark.WithAlpha(0.9f * a), dark.WithAlpha(0.9f * a));
            EfStick(tip - dir * (len * 0.83f), tip - dir * (len * 0.31f), 5.4f * k, 5.4f * k, DtGlass.Mix(dark, 0.45f).WithAlpha(0.85f * a), DtGlass.Mix(dark, 0.3f).WithAlpha(0.85f * a));
            if (fill > 0.02f)
                EfStick(tip - dir * (len * (0.31f + 0.51f * fill)), tip - dir * (len * 0.31f), 5.2f * k, 5.2f * k, DtRed.WithAlpha(a), DtRed.Mix(Rgba.White, 0.12f).WithAlpha(a));
            EfStick(tip - dir * (len * 0.8f) + up, tip - dir * (len * 0.34f) + up, 1.1f * k, 1.1f * k, shine, shine);
            EfStick(tip - dir * (len * 0.34f), tip - dir * (len * 0.28f), 7.8f * k, 5f * k, steel, steel);
            EfStick(tip - dir * (len * 0.88f), tip - dir * (len * 0.82f), 8f * k, 8f * k, EfShade(DtIron, 0.8f).WithAlpha(a), steel);
            EfStick(tip - dir * (len * rear), tip - dir * (len * 0.84f), 2f * k, 2f * k, steel, steel);
            EfStick(tip - dir * (len * (rear + 0.03f)), tip - dir * (len * rear), 6f * k, 6f * k, cap, cap);
        }

        /// The great syringe: `tip` its needle's end, `len` all of it but the plunger, `fill` how full and how far the plunger's out.
        void DtSyringe(Vector3 tip, Vector3 dir, float len, float fill, float t, float a)
        {
            if (a <= 0.01f || len < 2f)
                return;
            dir = dir.normalized;
            Func<float, Vector3> at = u => tip - dir * (len * u);
            const float b0 = 0.4f, b1 = 0.96f;
            float k = len / 92f, pl = Mathf.Lerp(b0 + 0.04f, b1 - 0.03f, fill);
            var up = new Vector3(0f, 0f, 4.2f * k);
            Rgba brass = new Rgba(0.86f, 0.62f, 0.26f), lit = new Rgba(1f, 0.88f, 0.55f).WithAlpha(a), edge = new Rgba(0.1f, 0.03f, 0.06f, a), steel = DtIron.WithAlpha(a), shine = Rgba.White.WithAlpha(0.8f * a);
            EfStick(at(0.34f), at(0f), 3.4f * k, 0.7f * k, steel, Rgba.White.WithAlpha(a));
            EfStick(at(0.4f), at(0.3f), 12f * k, 5f * k, EfShade(brass, 0.75f).WithAlpha(a), brass.WithAlpha(a));
            EfStick(at(b1), at(b0), 21f * k, 21f * k, edge, edge);
            EfStick(at(b1), at(b0), 17.5f * k, 17.5f * k, new Rgba(0.42f, 0.5f, 0.56f, 0.95f * a), new Rgba(0.36f, 0.42f, 0.5f, 0.95f * a));
            if (fill > 0.01f)
            {
                var near = new Vector3(0f, 2.5f * k, 2f * k);
                EfStick(at(pl) + near, at(b0) + near, 16.5f * k, 16.5f * k, DtRed.WithAlpha(a), DtRed.Mix(DtDeep, 0.3f).WithAlpha(a));
                EfStick(at(pl) - up * 0.9f, at(b0) - up * 0.9f, 8f * k, 8f * k, DtDeep.WithAlpha(0.6f * a), DtDeep.WithAlpha(0.6f * a));
                for (int i = 0; i < 7; i++)
                {
                    Vector3 p = Vector3.Lerp(at(b0), at(pl), MathX.Fmod(OrbRnd(i) + t * 1.4f, 1f));
                    EfBall(OrbXY(p), p.z + (OrbRnd(i + 7) - 0.5f) * 9f * k, 1.5f * k, DtHot.WithAlpha(a), 6);
                }
            }
            EfStick(at(pl + 0.035f), at(pl), 17f * k, 17f * k, new Rgba(0.12f, 0.1f, 0.12f, a), new Rgba(0.2f, 0.18f, 0.2f, a));
            EfStick(at(pl + 0.5f), at(pl + 0.03f), 4f * k, 4f * k, steel, steel);
            Vector3 e = at(pl + 0.5f), s = Vector3.Cross(dir, new Vector3(0f, 0f, 1f)), high = new Vector3(0f, 0f, 8f * k);
            s = (s.sqrMagnitude < 0.01f ? new Vector3(1f, 0f, 0f) : s.normalized) * (10f * k);
            EfStick(e - s, e + s, 5.5f * k, 5.5f * k, brass.WithAlpha(a), lit);
            EfStick(e - high, e + high, 5f * k, 5f * k, brass.WithAlpha(a), lit);
            for (int i = 1; i < 8; i++)
            {
                Vector3 p = at(Mathf.Lerp(b0, b1, i / 8f)) - up * 1.2f;
                EfStick(p, p + new Vector3(0f, 0f, (i % 2 == 0 ? 6.5f : 4f) * k), 1.1f * k, 1.1f * k, shine, shine);
            }
            EfStick(at(b1 - 0.02f) + up, at(b0 + 0.02f) + up, 2.6f * k, 2.6f * k, shine, shine);
            EfStick(at(b0 + 0.025f), at(b0 - 0.02f), 24f * k, 24f * k, EfShade(brass, 0.8f).WithAlpha(a), lit);
            EfStick(at(b1 + 0.025f), at(b1 - 0.02f), 24f * k, 24f * k, EfShade(brass, 0.8f).WithAlpha(a), lit);
        }

        /// A wet line of vein hanging from `a` to `b` (`sag` under 0: bowed up): dark skin, red in it, a run of light on top, beats running along it.
        void DtVein(Vector3 a, Vector3 b, float sag, float sway, float seed, float t, float w, float alpha, float pump, float rate, int n)
        {
            if (alpha <= 0.01f)
                return;
            Func<float, Vector3> way = u =>
            {
                Vector3 p = Vector3.Lerp(a, b, u);
                float h = 4f * u * (1f - u);
                p.z = Mathf.Max(1.5f, p.z - sag * h + sway * 0.6f * h * Mathf.Sin(seed * 13f + u * 9f));
                p.y += sway * h * Mathf.Sin(seed * 9f + u * 7f);
                return p;
            };
            Func<float, float> fat = u =>
            {
                float m = 0f;
                for (int i = 0; i < 3; i++)
                {
                    float d = (u - MathX.Fmod(t * rate + i / 3f, 1f)) / 0.055f;
                    m = Mathf.Max(m, Mathf.Exp(-d * d));
                }
                return 1f + 1.7f * pump * m;
            };
            var up = new Vector3(0f, 0f, w * 0.3f);
            for (int pass = 0; pass < 3; pass++)
            {
                Vector3 q = way(0f);
                float fq = fat(0f);
                for (int i = 1; i <= n; i++)
                {
                    float u = i / (float)n, f = fat(u);
                    Vector3 p = way(u);
                    if (pass == 0)
                        EfStick(q, p, w * 1.75f * fq, w * 1.75f * f, DtDeep.WithAlpha(alpha), DtDeep.WithAlpha(alpha));
                    else if (pass == 1)
                        EfStick(q, p, w * 1.1f * fq, w * 1.1f * f, DtRed.Mix(DtHot, 0.35f * (fq - 1f)).WithAlpha(alpha), DtRed.Mix(DtHot, 0.35f * (f - 1f)).WithAlpha(alpha));
                    else
                        EfStick(q + up * fq, p + up * f, w * 0.26f * fq, w * 0.26f * f, DtPale.WithAlpha(0.8f * alpha), DtPale.WithAlpha(0.8f * alpha));
                    q = p;
                    fq = f;
                }
            }
        }

        readonly List<Vector3> dtLie = new List<Vector3>();

        /// Drops flung from `o` about `dir`: they fly, fall and lie there.
        void DtSpray(Vector3 o, Vector3 dir, float spread, float speed, float age, int n, int seed, float size, float fade)
        {
            if (age < 0f || age > fade)
                return;
            const float fall = 620f;
            dtLie.Clear();
            dir = dir.sqrMagnitude < 0.01f ? dir : dir.normalized;
            Rgba dark = EfShade(DtRed, 0.45f), lit = DtRed.Mix(Rgba.White, 0.2f);
            for (int i = 0; i < n; i++)
            {
                Vector3 j = new Vector3(OrbRnd(i + seed) - 0.5f, OrbRnd(i + seed + 41) - 0.5f, OrbRnd(i + seed + 83) - 0.42f) * (2f * spread), v = (dir + j) * (speed * (0.45f + 0.75f * OrbRnd(i + seed + 127)));
                float s = size * (0.45f + 0.8f * OrbRnd(i + seed + 163)), land = (v.z + Mathf.Sqrt(Mathf.Max(0f, v.z * v.z + 2f * fall * Mathf.Max(0f, o.z - 1f)))) / fall;
                if (age >= land)
                {
                    Vector3 l = o + v * land;
                    dtLie.Add(new Vector3(l.x, l.y, s));
                    continue;
                }
                Vector3 p = o + v * age - new Vector3(0f, 0f, 0.5f * fall * age * age), w = v - new Vector3(0f, 0f, fall * age), b = p - w.normalized * Mathf.Min(s * 5f, w.magnitude * 0.035f + s);
                EfStick(b, p, s * 0.3f, s * 1.5f, dark.WithAlpha(0.9f), dark);
                EfStick(b, p, s * 0.15f, s * 0.95f, DtRed.WithAlpha(0.9f), lit);
                if (s > 1.5f)
                {
                    EfBall(OrbXY(p), p.z, s * 0.78f, dark, 7);
                    EfBall(OrbXY(p), p.z + s * 0.1f, s * 0.52f, lit, 6);
                }
            }
            if (dtLie.Count == 0)
                return;
            float a = 1f - OrbLin(age, fade * 0.55f, fade);
            EfBegin(OrbXY(o));
            EfDown();
            foreach (var l in dtLie)
            {
                Circle(new V2(l.x, l.y), l.z * 1.25f, EfShade(DtRed, 0.4f).WithAlpha(0.85f * a), 8);
                Circle(new V2(l.x, l.y), l.z * 0.75f, DtRed.WithAlpha(0.9f * a), 7);
            }
            EfUp();
            EfEnd();
        }

        /// A puddle on the floor.
        void DtPool(V2 c, float r, float a, int seed)
        {
            if (a <= 0.01f || r < 1f)
                return;
            EfBegin(c);
            EfDown();
            for (int pass = 0; pass < 2; pass++)
            {
                V2 q = V2.Zero;
                Rgba ink = EfShade(DtRed, pass == 0 ? 0.3f : 0.72f).WithAlpha((pass == 0 ? 0.85f : 0.9f) * a);
                for (int i = 0; i <= 34; i++)
                {
                    float an = i * MathX.Tau / 34f, k = 1f + 0.1f * Mathf.Sin(an * 3f + seed) + 0.08f * Mathf.Sin(an * 7f + seed * 2f) + 0.05f * Mathf.Sin(an * 13f + seed);
                    V2 p = c + V2.FromAngle(an) * (r * (pass == 0 ? 1f : 0.86f) * k * 0.86f);
                    if (i > 0)
                        VTri(c, ink, q, ink, p, ink);
                    q = p;
                }
            }
            Arc(c + new V2(-r * 0.1f, -r * 0.06f), r * 0.55f, Mathf.Clamp(r * 0.05f, 1.2f, 2.6f), DtPale.Mix(DtRed, 0.5f).WithAlpha(0.4f * a), 20, 3.4f, 1.3f);
            EfUp();
            EfEnd();
        }

        /// Blood thrown up off the floor in a crown, and what's left of it.
        void DtCrown(V2 c, float R, float age, int seed)
        {
            DtPool(c, R * 0.72f * OrbEase(age, 0f, 0.22f), 1f - OrbLin(age, 0.6f, 1.05f), seed);
            if (age > 0.48f || !fxOn)
                return;
            const int n = 11, m = 6;
            float k = age / 0.48f, e = OrbEase(k, 0f, 0.8f), high = R * 0.85f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.12f + 0.88f * k)), thin = 1f - k * k;
            Rgba dark = EfShade(DtRed, 0.42f), lit = DtRed.Mix(Rgba.White, 0.28f);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)  // wide at the foot, so they run together into a wall, each drawn out to a neck and a drop
                {
                    float an = (i + 0.45f * OrbRnd(i + seed)) * MathX.Tau / n, hh = high * (i % 2 == 0 ? 0.75f + 0.45f * OrbRnd(i + seed + 17) : 0.35f + 0.3f * OrbRnd(i + seed + 17)), wq = 0f;
                    V2 d = V2.FromAngle(an), side = d.Orthogonal();
                    Vector3 q = Vector3.zero;
                    for (int j = 0; j <= m; j++)
                    {
                        float u = j / (float)m, w = R * (0.34f * (1f - u) * (1f - u) + 0.045f) * thin;
                        Vector3 p = Orb3(c + d * (R * (0.3f + 0.3f * e + (0.08f + 0.36f * e) * u * u)) + side * (R * 0.05f * Mathf.Sin(u * 5f + i + seed)), 1f + hh * (1f - (1f - u) * (1f - u)));
                        if (j > 0 && pass == 0)
                            EfStick(q, p, wq + 2.6f * thin, w + 2.2f * thin, dark, dark);
                        else if (j > 0)
                            EfStick(q, p, wq * 0.9f, w * 0.9f, DtRed.Mix(dark, 0.35f * (1f - u)), DtRed.Mix(lit, 0.6f * u));
                        q = p;
                        wq = w;
                    }
                    float ball = (R * 0.045f + 0.8f) * (1f - 0.5f * k);
                    q.z += 3f * k * ball;
                    EfBall(OrbXY(q), q.z, pass == 0 ? ball + 1f : ball, pass == 0 ? dark : DtRed.Mix(Rgba.White, 0.12f), 8);
                }
        }

        /// It bursts at `at`, `z` up: a flash, the crown, the drops.
        void DtBoom(V2 at, float z, float R, float age, int seed, int drops)
        {
            if (age < 0f || age > Game.DartLandTime)
                return;
            if (age < 0.16f && fxOn)
            {
                float q = age / 0.16f;
                EfPuff(at, z, R * (0.4f + 0.3f * q), DtPale.Mix(DtRed, 0.25f).WithAlpha(0.8f * (1f - OrbLin(q, 0f, 0.7f))));
                NdPop(Orb3(at, z), R * 0.6f, age, DtRed.Mix(Rgba.White, 0.25f));
            }
            float e = OrbEase(age, 0f, 0.3f), k = OrbLin(age, 0f, 0.4f);
            if (k < 1f)
            {
                EfBegin(at);
                EfDown();
                Arc(at, R * 1.15f * e, 7f * (1f - k) + 1f, DtRed.Mix(Rgba.White, 0.3f).WithAlpha(1f - k), 52);
                EfUp();
                if (fxOn)
                    EfWave(at, R * 1.1f * e, 40f * (1f - k) + 2f, DtRed.WithAlpha(0.75f * (1f - k)), 48);
                EfEnd();
            }
            DtCrown(at, R, age, seed);
            DtSpray(Orb3(at, Mathf.Max(6f, z)), new Vector3(0f, 0f, 0.7f), 0.9f, 110f + R * 1.5f, age, drops, seed + 5, 2.2f + R * 0.02f, 1.1f);
        }

        /// Blood running through the air from `a` to `b`.
        void DtGive(Vector3 a, Vector3 b, float age, int seed)
        {
            const float took = 0.28f;
            const int n = 10;
            if (age < 0f || age > took + 0.12f)
                return;
            V2 side = (OrbXY(b) - OrbXY(a)).Normalized().Orthogonal() * ((OrbRnd(seed) - 0.5f) * 80f);
            var bow = new Vector3(side.X, side.Y, 34f + 20f * OrbRnd(seed + 3));
            Func<float, Vector3> way = u => Vector3.Lerp(a, b, u) + bow * (4f * u * (1f - u));
            Vector3 q = way(OrbSoft(age, 0f, took)), head = q;
            for (int i = 1; i <= n; i++)
            {
                float k = 1f - (i - 1f) / n, j = 1f - i / (float)n;
                Vector3 p = way(OrbSoft(age - 0.012f * i, 0f, took));
                if ((p - q).sqrMagnitude > 0.2f)
                {
                    EfStick(p, q, 9f * j, 9f * k, DtDeep.WithAlpha(j), DtDeep.WithAlpha(k));
                    EfStick(p, q, 6f * j, 6f * k, DtRed.WithAlpha(j), DtRed.Mix(DtPale, 0.25f).WithAlpha(k));
                }
                q = p;
            }
            if (age < took)
            {
                EfBall(OrbXY(head), head.z, 5f, DtRed, 10);
                EfBall(OrbXY(head), head.z + 1.6f, 1.8f, DtPale, 7);
            }
        }

        /// Blood drawn in to `p` out of the air and off the floor.
        void DtGather(Vector3 p, float far, float t, float a, int seed, int n)
        {
            for (int i = 0; i < n && a > 0.01f; i++)
            {
                float u = MathX.Fmod(OrbRnd(i + seed) + t * 2.1f, 1f), v = u * u, an = OrbRnd(i + seed + 30) * MathX.Tau + 3f * v, w = Mathf.Max(0f, v - 0.09f);
                Vector3 head = p + OrbFace(an + 2f * v) * (far * (1f - v)), tail = p + OrbFace(an + 2f * w) * (far * (1f - w));
                head.z = Mathf.Max(1f, head.z);
                tail.z = Mathf.Max(1f, tail.z);
                EfStick(tail, head, 0.5f, 3.2f * a, DtDeep.WithAlpha(0.3f * a), DtRed.WithAlpha(a * Mathf.Min(1f, 5f * u)));
            }
        }
    }
}
