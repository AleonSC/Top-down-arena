using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Nano Sprayer's Locusts and Statue in the 3D view (rules: Core/NanoSprayer.cs; the body and the shared pieces: CallingMoves.cs).
    ///   - Fire: tiny machines pour out of the barrel in a twisting rope, each after somebody in the cone, and circle whoever they've caught; the sprayer sweeps as it pours.
    ///   - Alt: the fist up, they close in and set into crystal; the fist shut, it shatters, and every third shard flies home to an ally.
    public partial class ArenaApp
    {
        const int LcMost = 260;              // in the air at once, a player
        const float LcRate = 210f, LcFly = 0.46f;  // a second; s from the barrel to who they're after
        static readonly Rgba LcGreen = new Rgba(0.4f, 1f, 0.62f), LcDark = new Rgba(0.07f, 0.11f, 0.1f);
        const string LcPour = "h 0 8 9 21.5|b 0 0 0,.3 -7 2,.6 0 0,.9 7 -1,1.2 0 0|g 0 1|l 0 14 -8 25|n 0 8,.3 9,.6 8,.9 9,1.2 8|c 0 5|w 0 24,.3 17,.6 24,.9 31,1.2 24|R 0 " + CwR0 + "|L 0 " + CwF0;
        static readonly string[] LcBody =
        {
            CwGuard, LcPour,
            "h 0 8 9 22,.08 4 12 18,1.58 4 12 18,1.7 " + CwH0 + "|b 0 0 0,.14 20 -24,1.5 20 -24,1.7 0 0|g 0 1,.06 0,1.55 0,1.7 1|l 0 " + CwL0 + ",.1 13 -12 36,.2 15 -11 44,.95 15 -11 45,1.05 12 -11 48,1.15 17 -10 40,1.33 16 -11 41,1.55 12 -10 32,1.68 " + CwL0
                + "|n 0 6,.1 2,1.05 -4,1.15 16,1.4 10,1.7 6|c 0 3,.2 2,1.05 1,1.15 8,1.5 3,1.7 3|w 0 24,.1 0,1.05 -6,1.15 -18,1.5 4,1.7 24|R 0 " + CwR0 + "|L 0 " + CwF0 + ",.1 14 -9 0,1.6 14 -9 0,1.7 " + CwF0,
            LcPour,
        };

        struct LcBug
        {
            public int Owner, After, Seed;  // whose; the enemy it's after, or -1 - an ally's id, or 0: nobody, out into the air
            public float Born, Out;         // Out: how far it goes with nobody to go to, px
            public Vector3 From, Way;
        }
        readonly List<LcBug> lcBugs = new List<LcBug>();
        readonly Dictionary<int, float> lcOn = new Dictionary<int, float>();  // enemies: when the swarm last reached them
        readonly List<int> lcNear = new List<int>();
        float lcAt = -1f, lcOwed;
        int lcSeed;

        /// It's pouring out of their sprayer.
        static bool LcPours(Player p) => p.Weapon.Id == WeaponId.NanoSprayer && (p.Firing || p.FiringSeen) && p.CallT <= 0f && !p.Parrying && p.StunT <= 0f;

        /// Once a frame: new ones out of every barrel, and the ones that are done gone.
        void LcStep(float now)
        {
            if (lcAt == now)
                return;
            float dt = now - lcAt;
            if (dt < 0f || dt > 0.5f)
            {
                lcBugs.Clear(); lcOn.Clear(); dt = 0f;
            }
            lcAt = now;
            lcOwed += dt * LcRate;
            int n = Mathf.Min(12, (int)lcOwed);
            lcOwed = Mathf.Min(1f, lcOwed - n);
            foreach (var p in game.Players.Values)
            {
                if (!CwOn(p) || !LcPours(p))
                    continue;
                float reach = p.Def.BodyR + Game.NanoReachOf(p), arc = Game.NanoArcOf(p);
                lcNear.Clear();
                foreach (var e in game.Enemies.Values)
                    if (e.Hp > 0f && LcCone(p, e.Disp, reach + e.Radius, arc))
                    {
                        lcNear.Add(e.Id); lcOn[e.Id] = now;
                    }
                foreach (var q in game.Players.Values)
                    if (q != p && !q.Downed && LcCone(p, q.Disp, reach, arc))
                        lcNear.Add(-1 - q.Id);
                var v = CwOf(p).K.Now;
                Vector3 from = CwGunAt(p, v, 30f);
                for (int i = 0; i < n; i++)
                {
                    int seed = ++lcSeed * 13 % 99991;
                    lcBugs.Add(new LcBug { Owner = p.Id, After = lcNear.Count > 0 ? lcNear[lcSeed % lcNear.Count] : 0, Seed = seed, Born = now - dt * i / Mathf.Max(1, n), Out = reach * (0.55f + 0.45f * CwRnd(seed)),
                        From = from, Way = Cw3(V2.FromAngle(p.Aim + arc * 0.8f * EfNoise(seed + 3)), 0f) });
                }
            }
            lcBugs.RemoveAll(b => LcGone(b, now));
            if (lcBugs.Count > LcMost * Mathf.Max(1, game.Players.Count))
                lcBugs.RemoveRange(0, lcBugs.Count - LcMost * game.Players.Count);
        }

        static bool LcCone(Player p, V2 at, float reach, float arc) => at.DistanceTo(p.Disp) < reach && Mathf.Abs(MathX.WrapPi((at - p.Disp).Angle - p.Aim)) <= arc;

        bool LcGone(LcBug b, float now)
        {
            float a = now - b.Born;
            if (!game.Players.TryGetValue(b.Owner, out var p) || p.CallT >= Game.StatueSet)
                return true;  // (it has set)
            if (b.After <= 0)
                return a > LcFly + (b.After < 0 ? 0.3f : 0.12f);
            return !game.Enemies.ContainsKey(b.After) || a > LcFly && (!lcOn.TryGetValue(b.After, out float on) || now - on > Game.NanoCling);
        }

        /// Where one is, `a` s after it left the barrel.
        Vector3 LcSpot(LcBug b, float a, float shut)
        {
            Vector3 to;
            Enemy e = null; Player q = null;
            float u = Mathf.Clamp01(a / LcFly), g = b.Seed * 2.4f + a * (7f + 4f * CwRnd(b.Seed));
            if (b.After > 0 && game.Enemies.TryGetValue(b.After, out e) || b.After < 0 && game.Players.TryGetValue(-1 - b.After, out q))
            {
                float r = ((e != null ? e.Radius : q.Def.BodyR) + 2f + 7f * CwRnd(b.Seed + 7)) * (1f - 0.55f * shut);
                if (b.After < 0)
                    r *= 1f - Mathf.Clamp01((a - LcFly) / 0.3f);  // (into an ally they go in)
                to = Cw3((e != null ? e.Disp : q.Disp) + V2.FromAngle(g) * r, 6f + 34f * CwRnd(b.Seed + 3) + 3f * Mathf.Sin(a * 11f + b.Seed));
            }
            else
                to = b.From + b.Way * b.Out + new Vector3(0f, 0f, 12f * CwRnd(b.Seed + 3) - 8f);
            Vector3 side = new Vector3(-b.Way.y, b.Way.x, 0f), mid = b.From + b.Way * Mathf.Min(62f, 0.5f * (to - b.From).magnitude) + side * (26f * (b.Seed % 2 == 0 ? 1f : -1f)) + new Vector3(0f, 0f, 18f);
            Vector3 at = Vector3.Lerp(Vector3.Lerp(b.From, mid, u), Vector3.Lerp(mid, to, u), u);
            float wob = 4f * u * (1f - u), h = u * 11f + b.Born * 13f;
            at += side * ((9f * Mathf.Sin(h) + 7f * EfNoise(b.Seed)) * wob) + new Vector3(0f, 0f, (8f * Mathf.Cos(h) + 6f * EfNoise(b.Seed + 5)) * wob);
            at.z = Mathf.Max(3f, at.z);
            return at;
        }

        void LcDraw(float now, bool glow)
        {
            LcStep(now);
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon.Id != WeaponId.NanoSprayer || !CwOn(p))
                    continue;
                var s = CwOf(p);
                if (LcPours(p))
                {
                    Vector3 m = CwGunAt(p, s.K.Now, 30f);
                    CwLight(m, 24f, LcGreen, 0.5f + 0.1f * Mathf.Sin(now * 31f), glow);
                }
                if (s.Clip == 2)
                    LcFist(p, s, glow);
            }
            if (lcBugs.Count == 0)
                return;
            if (!glow)
                foreach (var kv in lcOn)
                    if (now - kv.Value < Game.NanoCling && game.Enemies.TryGetValue(kv.Key, out var e))
                    {
                        float k = 1f - KtSoft((now - kv.Value - Game.NanoCling + 0.3f) / 0.3f);
                        EfBegin(e.Disp, 1f); EfDown();
                        FanGradient(e.Disp, e.Radius * 2.2f, LcGreen.WithAlpha(0.3f * k), LcGreen.WithAlpha(0f), 24);
                        EfUp(); EfEnd();
                    }
            int owner = 0; float shut = 0f;
            EfBegin(Cw2(lcBugs[0].From), 20f);
            foreach (var b in lcBugs)
            {
                if (b.Owner != owner)
                {
                    owner = b.Owner;
                    shut = game.Players.TryGetValue(owner, out var p) ? KtSoft((p.CallT - 0.15f) / (Game.StatueSet - 0.15f)) : 0f;
                }
                float a = now - b.Born, left = b.After > 0 ? 1f : 1f - Mathf.Clamp01((a - LcFly) / 0.3f);
                Vector3 at = LcSpot(b, a, shut);
                if (glow)
                {
                    if (b.Seed % 5 == 0)
                        EfPuff(Cw2(at), at.z, 11f, LcGreen.WithAlpha(0.2f * left));
                    continue;
                }
                Vector3 was = LcSpot(b, a - 0.022f, shut);
                EfStick(at, was, 3.6f, 1.2f, LcDark.WithAlpha(left), LcDark.WithAlpha(0.5f * left));
                EfStick(at, Vector3.Lerp(at, was, 0.6f), 2f, 0.8f, (b.Seed % 3 == 0 ? CwWhite : LcGreen).WithAlpha(left), LcGreen.WithAlpha(0.3f * left));
                if (a < LcFly && b.Seed % 2 == 0)
                    EfStick(at, LcSpot(b, a - 0.075f, shut), 5f, 0.4f, LcGreen.WithAlpha(0.28f), LcGreen.WithAlpha(0f));
            }
            EfEnd();
        }

        /// Round the raised fist: a few of them circling, brighter as the swarm sets.
        void LcFist(Player p, CwState s, bool glow)
        {
            float t = s.T;
            if (t < 0.12f || t > Game.StatueSnap)
                return;
            Vector3 h = TgArena(p, TgPx(s.K.Now, KtV(s.K.Now, KtLeft) + new Vector3(2f, 0f, 1f), p.Def.BodyR / 18f * MsHeroU));
            float u = KtSoft((t - 0.12f) / 0.28f);
            CwLight(h, 13f + 8f * u, LcGreen, 0.55f * u, glow);
            if (glow)
                return;
            EfBegin(Cw2(h), h.z);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + t * 9f, r = 13f * (1f - 0.6f * KtSoft((t - 1f) / 0.15f));
                EfStick(h + Cw3(V2.FromAngle(a) * r, 4f * Mathf.Sin(a * 2f)), h + Cw3(V2.FromAngle(a - 0.5f) * r, 4f * Mathf.Sin(a * 2f - 1f)), 2.6f, 0.6f, LcGreen.WithAlpha(u), LcGreen.WithAlpha(0f));
            }
            EfEnd();
        }

        void LcMoment(Effect fx, bool glow)
        {
            float t = fx.T;
            int seed = Mathf.RoundToInt(fx.Pos.X * 3f + fx.Pos.Y * 7f) & 1023;
            if (Mathf.RoundToInt(fx.Pos2.Y) == Game.CallStatue)
            {
                const float last = Game.StatueSnap - Game.StatueSet;
                if (t > last)
                    return;
                V2 at = fx.Pos; float size = 1f;
                if (game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Radius), out var e))
                {
                    at = e.Disp; size = Mathf.Clamp(e.Radius / 13f, 0.9f, 3.2f);
                }
                float crack = KtSoft((t - last + 0.25f) / 0.25f), shiver = 1.3f * crack;
                LcGeode(Cw3(at, 0f) + new Vector3(shiver * Mathf.Sin(t * 130f), shiver * Mathf.Cos(t * 117f), 0f), size, KnUp(Mathf.Clamp01(t / 0.16f)), seed, crack, glow);
                return;
            }
            Vector3 c = Cw3(fx.Pos, 24f);
            LcPop(c, 24f + 1.6f * fx.Radius, t, seed, glow);
            if (!game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p))
                return;
            lcNear.Clear();
            foreach (var q in game.Players.Values)
                if (Game.StatueHeals(p, q))
                    lcNear.Add(q.Id);
            if (lcNear.Count == 0)
                lcNear.Add(p.Id);
            for (int i = 0; i < 12; i++)
            {
                int k = seed + i * 31;
                V2 d = V2.FromAngle(i * 0.52f + seed);
                Vector3 at = c + Cw3(d * ((150f + 120f * CwRnd(k)) * t * (1f - 0.5f * t)), (60f + 130f * CwRnd(k + 5)) * t - 380f * t * t);
                if (i % 3 == 0)
                {
                    float u = KtSoft((t - 0.14f) / (Game.StatueHome - Game.StatueSnap - 0.12f + 0.02f * (i / 3)));
                    if (u >= 1f || !game.Players.TryGetValue(lcNear[i / 3 % lcNear.Count], out var q))
                        continue;
                    at = Vector3.Lerp(at, Cw3(q.Disp, 24f), u);
                    if (u > 0f)
                        CwLight(at, 12f, LcGreen, 0.5f, glow);
                }
                else if (at.z < 2f || t > 0.9f)
                    continue;
                if (!glow)
                    LcGem(at, new Vector3(d.X, d.Y, Mathf.Sin(t * 14f + k)), 7f + 5f * CwRnd(k), 2.6f + 1.5f * CwRnd(k + 2), LcGreen);
            }
        }

        void LcFeel(Effect fx, bool mine)
        {
            if (Mathf.RoundToInt(fx.Pos2.Y) == Game.CallShatter && mine)
                ClipBlow(0.1f, 8f, 0.25f);
        }

        /// A cut crystal, pointed at both ends, lit.
        void LcGem(Vector3 c, Vector3 d, float len, float w, Rgba col)
        {
            d = d.normalized;
            Vector3 s = Vector3.Cross(d, Mathf.Abs(d.z) < 0.9f ? Vector3.forward : Vector3.right).normalized, u = Vector3.Cross(s, d), tip = c + d * len, tail = c - d * (len * 0.5f);
            Rgba hi = col.Mix(CwWhite, 0.3f), lo = EfShade(col, 0.4f), md = EfShade(col, 0.72f);
            EfBegin(Cw2(c), Mathf.Max(1f, c.z));
            EfSolidAt(Cw2(c));
            for (int i = 0; i < 5; i++)
            {
                float g = i * MathX.Tau / 5f, h = (i + 1) * MathX.Tau / 5f;
                Vector3 q = c + (s * Mathf.Cos(g) + u * Mathf.Sin(g)) * w, r = c + (s * Mathf.Cos(h) + u * Mathf.Sin(h)) * w;
                EfFacet(q, r, tip, c, i % 2 == 0 ? hi : md, 0.4f);
                EfFacet(q, r, tail, c, i % 2 == 0 ? md : lo, 0.25f);
            }
            EfSolidDone();
            EfEnd();
        }

        /// Crystals grown round whoever stands at `c`; `crack`: light breaking out of them.
        void LcGeode(Vector3 c, float size, float k, int seed, float crack, bool glow)
        {
            if (glow)
            {
                CwLight(c + new Vector3(0f, 0f, 22f * size), (34f + 16f * crack) * size, LcGreen, 0.35f * k + 0.2f * crack, true);
                return;
            }
            for (int i = 0; i < 15; i++)
            {
                float g = i * 2.39996f + seed, e = 0.55f + 0.85f * CwRnd(seed + i * 3), l = (15f + 13f * CwRnd(seed + i * 7)) * Mathf.Clamp01(k * 1.5f - 0.5f * CwRnd(seed + i));
                if (l < 1f)
                    continue;
                Vector3 d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e)), p = c + new Vector3(Mathf.Cos(g) * 12f, Mathf.Sin(g) * 12f + (Mathf.Sin(g) > 0f ? 6f : 0f), 5f + 26f * CwRnd(seed + i * 5)) * size;
                LcGem(p, d, l * size, (4.4f + 2.6f * CwRnd(seed + i * 11)) * size, LcGreen.Mix(i % 3 == 0 ? BtCyan : LcDark, 0.3f).Mix(CwWhite, 0.45f * crack));
            }
        }

        /// It goes to pieces: a front of light and splinters.
        void LcPop(Vector3 at, float r, float a, int seed, bool glow)
        {
            float u = a / 0.45f;
            if (u >= 1f)
                return;
            float fade = (1f - u) * (1f - u), grow = KnUp(u);
            V2 c = Cw2(at);
            EfBegin(c, Mathf.Max(5f, at.z));
            if (glow)
                EfPuff(c, at.z, r * (0.45f + 0.5f * grow), LcGreen.WithAlpha(0.4f * fade));
            else
            {
                EfWave(c, r * grow, 18f * fade + 3f, LcGreen.WithAlpha(0.75f * fade));
                EfWave(c, r * 0.95f * grow, 8f * fade + 2f, CwWhite.WithAlpha(0.8f * fade));
                for (int i = 0; i < 18; i++)
                {
                    float g = i * 2.39996f + seed, e = 0.1f + 0.9f * CwRnd(seed + i * 13), far = r * (0.2f + 0.85f * grow) * (0.75f + 0.3f * EfNoise(seed + i * 7));
                    Vector3 d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), 0.75f * Mathf.Sin(e)), p = at + d * far;
                    if (p.z > 1f)
                        EfBar(p, at + d * Mathf.Max(0f, far - r * 0.3f * fade), 2.8f * fade + 0.4f, 0.3f, CwWhite.WithAlpha(fade), LcGreen.WithAlpha(0f));
                }
            }
            EfEnd();
        }
    }
}
