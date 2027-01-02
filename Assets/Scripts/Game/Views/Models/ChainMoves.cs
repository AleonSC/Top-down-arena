using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Chain Light's chain of light in the 3D view (rules: Core/ChainLight.cs, Core/ChainWheel.cs; what was picked: Docs/ChainLightRework.md).
    ///   - The body's moves are SpellClips.cs's (LiveCast, CmHold.Chain while it's held, LiveLash as it's let go, ChainWheel), begun by SpellMoves.cs.
    ///   - Live Chain (ChainTick, DrawChains): from the rod's head through everyone in Player.LiveLinks, each link shot out as it joins, buzzing harder the longer
    ///     it is; let go, it's drawn from FxKind.LiveRun as the light eats its way down it, and FxKind.LiveBlast is each link going off.
    ///   - Chain Wheel: the chain swung round by the same clip the body plays, its far end trailing, then cracked down (FxKind.ChainCrack).
    /// The light itself is the Radiant Orb's pieces (OrbMoves.cs). With Visual effects off: plain lines and rings.
    public partial class ArenaApp
    {
        const float ChainShoot = 0.07f, ChainRodLong = 19f, ChainWheelLag = 0.065f;  // s for a link to reach who it's for; the hand to the rod's head; s the wheel's far end is behind
        const float ChainHeadStep = 1f / 120f;

        struct ChainNode { public int Id; public float Since; public Vector3 At; public float R; }

        sealed class ChainSeen
        {
            public readonly List<ChainNode> Nodes = new List<ChainNode>();
            public float Out;  // s it's been out with nobody on it
        }
        readonly Dictionary<int, ChainSeen> chainsSeen = new Dictionary<int, ChainSeen>();

        // --- Where it is ---------------------------------------------------------------------------------------------------------

        /// Once a frame, before the bodies (beside OrbTick): who is on each chain, and where they are on this screen.
        void ChainTick()
        {
            foreach (var p in game.Players.Values)
            {
                chainsSeen.TryGetValue(p.Id, out var c);
                if (p.Weapon == null || p.Weapon.Id != WeaponId.ChainLight || p.Downed)
                {
                    if (c != null)
                        chainsSeen.Remove(p.Id);
                    continue;
                }
                if (c == null)
                    chainsSeen[p.Id] = c = new ChainSeen();
                var nodes = c.Nodes;
                while (nodes.Count > p.LiveLinks.Count)
                    nodes.RemoveAt(nodes.Count - 1);
                for (int i = 0; i < p.LiveLinks.Count; i++)
                {
                    int id = p.LiveLinks[i];
                    if (i == nodes.Count)
                        nodes.Add(new ChainNode { Id = id, Since = juiceClock });
                    var n = nodes[i];
                    if (n.Id != id)
                        n = new ChainNode { Id = id, Since = nodes.Count > i + 1 && nodes[i + 1].Id == id ? juiceClock - 1f : juiceClock };  // (closed up over one that died: it was on already)
                    if (ChainOn(id, out V2 at, out float r))
                    {
                        n.At = Orb3(at, 24f);
                        n.R = r;
                    }
                    nodes[i] = n;
                }
                c.Out = game.HoldingFire(p) && p.LiveLinks.Count == 0 && ChainWheelNow(p) == null ? c.Out + Time.deltaTime : 0f;
            }
        }

        bool ChainOn(int id, out V2 at, out float r)
        {
            at = V2.Zero;
            r = 18f;
            if (Game.LiveAlly(id, out int ally) || id <= Game.StandBase)
            {
                if (!game.Players.TryGetValue(id <= Game.StandBase ? Game.StandBase - id : ally, out var q))
                    return false;
                at = q.Disp;
                r = q.Def.BodyR;
                return true;
            }
            if (!game.Enemies.TryGetValue(id, out var e))
                return false;
            at = e.Disp;
            r = e.Radius;
            return true;
        }

        /// The rod's head, as the body has it this frame.
        Vector3 ChainHead(Player p)
        {
            var b = CmOf(p);
            return b == null ? OrbBy(p, 27f, 5f, 30f) : ChainHeadAt(b.Now, p.Disp, p.Aim, HammerUnit(p));
        }

        static Vector3 ChainHeadAt(float[] v, V2 at, float aim, float u)
        {
            Vector3 sh = new Vector3(0f, CmShoulder.y, CmShoulder.z), d = KtV(v, KtHand) - sh;
            if (d.magnitude > 28f)
                d = d.normalized * 28f;
            return KtAt(v, at, aim, u, sh + d + KtWay(v[KtBlade], v[KtBlade + 1]) * ChainRodLong);
        }

        static Vector3[] chainWheelHeads;  // the rod's head through the Chain Wheel's clip, every ChainHeadStep: aiming right, from your feet

        /// ... `t` s into the Chain Wheel.
        static Vector3 ChainWheelHead(Player p, float t)
        {
            if (chainWheelHeads == null)
            {
                var clip = CmOfMove(CmMove.ChainWheel).Clip;
                var rest = CmCarries[WeaponId.ChainLight].Rest;
                var v = new float[KtN];
                chainWheelHeads = new Vector3[Mathf.CeilToInt(Game.ChainWheelEnd / ChainHeadStep) + 2];
                for (int i = 0; i < chainWheelHeads.Length; i++)
                {
                    for (int k = 0; k < KtN; k++)
                        v[k] = clip.At(k, i * ChainHeadStep, rest.At(k, 0f, 0f));
                    chainWheelHeads[i] = ChainHeadAt(v, V2.Zero, 0f, 1f);
                }
            }
            float at = Mathf.Clamp(t / ChainHeadStep, 0f, chainWheelHeads.Length - 1.001f);
            int j = (int)at;
            Vector3 h = Vector3.Lerp(chainWheelHeads[j], chainWheelHeads[j + 1], at - j) * HammerUnit(p);
            KtAxes(p.Aim, out V2 dir, out V2 right);
            return Orb3(p.Disp + dir * h.x + right * h.y, h.z);
        }

        /// `p`'s Chain Wheel, if it's turning.
        Effect ChainWheelNow(Player p)
        {
            var fx = CmFx(FxKind.ChainWheel, p, 0);
            return fx != null && fx.Pos2.Y < 0.5f && fx.T < Game.ChainWheelCrack ? fx : null;
        }

        /// Whoever is at that place now (the light goes after them).
        Vector3 ChainNear(V2 at)
        {
            V2 best = at;
            float near = 50f;
            foreach (var e in game.Enemies.Values)
                if (e.Disp.DistanceTo(at) < near)
                {
                    near = e.Disp.DistanceTo(at);
                    best = e.Disp;
                }
            foreach (var q in game.Players.Values)
                if (q.Disp.DistanceTo(at) < near)
                {
                    near = q.Disp.DistanceTo(at);
                    best = q.Disp;
                }
            return Orb3(best, 24f);
        }

        // --- How your own feels --------------------------------------------------------------------------------------------------

        /// Juice's new-effects pass (EffectFeel).
        void ChainFeel(Effect fx, Player me)
        {
            bool mine = (int)fx.Pos2.X == game.MyId;
            switch (fx.Kind)
            {
                case FxKind.LiveLink:
                    if (mine)
                        OrbBlow(0f, fx.Pos2.Y > 0f ? 2f : 1f);  // ClipFeel.cs
                    break;
                case FxKind.LiveBlast:
                    if (mine)
                        OrbBlow(fx.Pos2.Y > 0f ? 0.07f : 0f, fx.Pos2.Y > 0f ? 9f : 3f);
                    break;
                case FxKind.ChainCrack:
                    if (mine)
                        OrbBlow(0.07f, 8f);
                    else if (me != null && trauma < 0.3f && me.Pos.DistanceTo(fx.Pos) < 500f)
                        Shake(0.1f);
                    break;
            }
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver, beside DrawOrbs: every chain, wheel and blast of Chain Light's.
        void DrawChains()
        {
            if (!Ef3D)
            {
                DrawChainsFlat();
                return;
            }
            foreach (var p in game.Players.Values)
            {
                if (p.VanishT > 0f || !chainsSeen.TryGetValue(p.Id, out var c))
                    continue;
                var wheel = ChainWheelNow(p);
                if (wheel != null)
                    ChainWheelDrawn(p, wheel);
                else if (c.Nodes.Count > 0)
                    ChainHeld(p, c);
                else if (c.Out > 0f)
                    ChainLoose(p, c.Out);
            }
            foreach (var fx in FxOf(FxKind.LiveRun))
                ChainRunning(fx);
            foreach (var fx in FxOf(FxKind.LiveLink))
                if (fxOn && fx.T < 0.2f)
                    OrbClap(Orb3(fx.Pos, 24f), 20f, fx.T);
            foreach (var fx in FxOf(FxKind.LiveBlast))
            {
                int seed = (int)(fx.Pos.X * 3f + fx.Pos.Y * 5f) & 255;
                OrbBurst(fx.Pos, fx.Radius, fx.T, seed, fx.Pos2.Y > 0f ? 130f : 50f);
                ChainShatter(Orb3(fx.Pos, 24f), fx.T, seed, fx.Pos2.Y > 0f ? 10 : 5, fx.Radius * 1.2f);
            }
            foreach (var fx in FxOf(FxKind.ChainCrack))
            {
                OrbBurst(fx.Pos, fx.Radius, fx.T, 41, 130f);
                ChainShatter(Orb3(fx.Pos, 12f), fx.T, 7, 14, fx.Radius * 0.8f);
                if (fxOn && fx.T < 0.45f)
                    EfWave(fx.Pos, fx.Radius * OrbEase(fx.T, 0f, 0.35f), 44f * (1f - fx.T / 0.45f), OrbCore.WithAlpha(0.9f * (1f - fx.T / 0.45f)), 54);
            }
        }

        /// The view from above: lines and rings.
        void DrawChainsFlat()
        {
            foreach (var p in game.Players.Values)
            {
                if (!chainsSeen.TryGetValue(p.Id, out var c))
                    continue;
                V2 a = p.Disp;
                foreach (var n in c.Nodes)
                {
                    Line(a, OrbXY(n.At), 4f, OrbHot);
                    a = OrbXY(n.At);
                }
                var wheel = ChainWheelNow(p);
                if (wheel != null)
                    Arc(p.Disp, wheel.Radius, 3f, OrbHot.WithAlpha(0.8f), 48);
            }
            foreach (var fx in FxOf(FxKind.LiveRun))
                Line(fx.Pos, fx.Pos2, 4f, OrbHot.WithAlpha(1f - fx.T / fx.Dur));
            foreach (var kind in new[] { FxKind.LiveBlast, FxKind.ChainCrack })
                foreach (var fx in FxOf(kind))
                    if (fx.T < 0.5f)
                        Arc(fx.Pos, fx.Radius * OrbEase(fx.T, 0f, 0.32f), 5f, OrbHot.WithAlpha(1f - fx.T / 0.5f), 48);
        }

        /// The chain on everyone it's locked on to.
        void ChainHeld(Player p, ChainSeen c)
        {
            int n = Mathf.Min(6, c.Nodes.Count);
            float size = 6.5f + 0.9f * n, buzz = 1.2f + 0.45f * n, t = juiceClock;
            Vector3 a = ChainHead(p);
            ChainGlow(a, 7f + 1.6f * n, 1f, p.Id);
            for (int i = 0; i < c.Nodes.Count; i++)
            {
                var node = c.Nodes[i];
                float age = t - node.Since;
                if (age < ChainShoot)
                {
                    Vector3 e = Vector3.Lerp(a, node.At, age / ChainShoot);
                    ChainSpan(a, e, size, 1f, 0f, buzz + 4f);
                    if (fxOn)
                        EfPuff(OrbXY(e), e.z, size * 2.2f, OrbHot.WithAlpha(0.9f));
                    return;  // (the last one: nobody is past it yet)
                }
                ChainSpan(a, node.At, size, 1f, 0f, buzz, -t * 60f);
                ChainRay(a, node.At, 1.6f + 0.5f * n, 0.5f + 0.3f * Mathf.Sin(t * 50f + i));
                if (fxOn)
                    for (int j = 0; j < 2; j++)
                        ChainPulse(a, node.At, MathX.Fmod(t * 3.1f + j * 0.5f - i * 0.1f + 9f, 1f), 3.2f + 0.45f * n);
                ChainFloor(OrbXY(a), OrbXY(node.At), 24f + 3f * n, 0.34f);
                ChainWrap(node.At, Mathf.Clamp(node.R * 0.85f, 15f, 46f), 5.5f, t * 5f + i, 0.3f, 1f);
                a = node.At;
            }
        }

        /// Out with nobody on it: a length of it licking about ahead of the rod.
        void ChainLoose(Player p, float age)
        {
            Vector3 a = ChainHead(p);
            V2 dir = V2.FromAngle(p.Aim), side = dir.Orthogonal();
            float far = 78f * OrbSoft(age, 0.08f, 0.2f), t = juiceClock;
            ChainGlow(a, 7f, 1f, p.Id);
            if (far < 4f)
                return;
            ChainDraw(u =>
            {
                V2 q = OrbXY(a) + dir * (far * u) + side * (15f * u * Mathf.Sin(u * 5f - t * 9f));
                return Orb3(q, Mathf.Lerp(a.z, 8f, u * u) + 7f * u * Mathf.Sin(t * 13f - u * 4f));
            }, far * 1.1f, 6.5f, 1f, -t * 60f);
        }

        /// Let go: this link while the light is on its way to it, then while it runs along it.
        void ChainRunning(Effect fx)
        {
            Game.LiveUnpack(fx.Radius, out int owner, out int link, out _);
            float starts = Game.LiveWind + Game.LiveRunHop * link, u = OrbLin(fx.T, starts, starts + Game.LiveRunHop), t = juiceClock;
            if (u >= 1f)
                return;
            bool held = game.Players.TryGetValue(owner, out var p);
            Vector3 a = link == 0 && held ? ChainHead(p) : ChainNear(fx.Pos), b = ChainNear(fx.Pos2);
            float hot = OrbSoft(fx.T, 0f, Game.LiveWind);
            if (link == 0)
                ChainGlow(a, 10f + 5f * hot, 1f, owner);
            if (u <= 0f)
            {
                ChainSpan(a, b, 9f + 2f * hot, 1f, link == 0 ? 10f * hot : 0f, 3f + 3f * hot, -t * 60f);
                ChainRay(a, b, 3f + 2f * hot, 0.7f);
                ChainFloor(OrbXY(a), OrbXY(b), 36f, 0.4f);
            }
            else
            {
                Vector3 h = Vector3.Lerp(a, b, u);
                ChainSpan(h, b, 11f, 1f, 0f, 6f);
                if (fxOn)
                {
                    EfPuff(OrbXY(h), h.z, 24f, OrbHot.WithAlpha(0.95f));
                    EfStick(Vector3.Lerp(a, b, Mathf.Max(0f, u - 0.5f)), h, 2f, 17f, OrbMid.WithAlpha(0f), OrbCore.WithAlpha(0.95f));
                }
            }
            ChainWrap(b, 15f, 5.5f, t * 5f + link, 0.3f, 1f);
        }

        /// The Chain Wheel: the chain from the rod out to its ring, its far end behind, and whipped over your head for the crack.
        void ChainWheelDrawn(Player p, Effect fx)
        {
            float t = fx.T, R = fx.Radius, on = OrbLin(t, Game.ChainWheelFrom, 0.36f) * (1f - OrbLin(t, Game.ChainWheelTo, 1.24f));
            V2 o = p.Disp;
            ChainGlow(ChainWheelHead(p, t), 7f, OrbLin(t, 0.05f, 0.15f), p.Id);
            if (on > 0f)
            {
                EfBegin(o);
                EfDown();
                FanGradient(o, R, OrbMid.WithAlpha(0.1f * on), OrbHot.WithAlpha(0.4f * on), 48);
                Arc(o, R * on, 3f, OrbCore.WithAlpha(0.95f * on), 60);
                EfUp();
                EfEnd();
                Func<float, float, Vector3> way = (at, u) =>
                {
                    Vector3 h = ChainWheelHead(p, Mathf.Max(0.16f, at - ChainWheelLag * u));
                    V2 d = OrbXY(h) - o;
                    return Orb3(o + d.Normalized() * Mathf.Lerp(d.Length, R, u * on), Mathf.Lerp(h.z, 22f, u));
                };
                if (fxOn)
                {
                    for (int k = 7; k >= 1; k--)  // where it has just been
                    {
                        float at = t - k * 0.011f, al = on * 0.34f * (1f - k / 8f);
                        if (at < Game.ChainWheelFrom)
                            continue;
                        Vector3 a = way(at, 0.1f);
                        for (int i = 1; i <= 7; i++)
                        {
                            Vector3 b = way(at, 0.1f + 0.9f * i / 7f);
                            EfStick(a, b, 11f, 11f, OrbMid.WithAlpha(al), OrbHot.WithAlpha(al));
                            a = b;
                        }
                    }
                    EfWave(o, R, 20f, OrbHot.WithAlpha(0.4f * on), 52);
                }
                ChainDraw(u => way(t, u), R * 0.95f, 9.5f, on);
                OrbSun(way(t, 1f), 6f, t, on, false);
            }
            if (t > 1.16f)
            {
                Vector3 h = ChainWheelHead(p, t);
                float k = OrbLin(t, 1.16f, Game.ChainWheelCrack);
                V2 dir = V2.FromAngle(p.Aim);
                ChainDraw(u =>
                {
                    Vector3 b = ChainWheelHead(p, Mathf.Max(1.12f, t - 0.07f * u));
                    V2 fling = dir * (-20f + 90f * k);
                    return Vector3.Lerp(h, b + new Vector3(fling.X, fling.Y, 40f * (1f - k)), u);
                }, 100f, 9f, 1f);
            }
        }

        // --- Pieces --------------------------------------------------------------------------------------------------------------

        static readonly Vector3 ChainToYou = new Vector3(0f, 0.8f, 0.6f);

        /// A chain of light along `way` (0 to 1), `len` px of it: links flat and edge on in turn, in a soft glow. `slide`: px it has run along.
        void ChainDraw(Func<float, Vector3> way, float len, float size, float a, float slide = 0f)
        {
            if (a <= 0.01f || len < 2f)
                return;
            float pitch = size * 1.55f;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / pitch)), g = Mathf.Max(2, n / 2);
            Vector3 q = way(0f);
            for (int i = 1; i <= g; i++)
            {
                Vector3 p = way(i / (float)g);
                if (fxOn)
                    EfStick(q, p, size * 2.3f, size * 2.3f, OrbMid.WithAlpha(0.14f * a), OrbMid.WithAlpha(0.14f * a));
                float w = fxOn ? 1.1f : 0.6f, lit = fxOn ? 0.3f : 1f;
                EfStick(q, p, size * w, size * w, OrbHot.WithAlpha(lit * a), OrbHot.WithAlpha(lit * a));
                q = p;
            }
            if (!fxOn)
                return;
            float off = MathX.Fmod(slide / pitch, 2f);
            if (off < 0f)
                off += 2f;
            Rgba edge = new Rgba(1f, 0.8f, 0.3f, a), core = new Rgba(1f, 0.99f, 0.88f, a);
            float L = size * 1.02f, th = size * 0.3f, e = 0.5f * pitch / len;
            for (int i = -2; i < n; i++)
            {
                float u = (i + off + 0.5f) * pitch / len;
                if (u < 0f || u > 1f)
                    continue;
                Vector3 c = way(u), d = way(Mathf.Min(1f, u + e)) - way(Mathf.Max(0f, u - e));
                if (d.sqrMagnitude < 0.01f)
                    continue;
                d = d.normalized;
                if (i % 2 != 0)  // edge on
                {
                    EfStick(c - d * L, c + d * L, th * 1.5f, th * 1.5f, edge, edge);
                    EfStick(c - d * (L * 0.9f), c + d * (L * 0.9f), th * 0.75f, th * 0.75f, core, core);
                    continue;
                }
                Vector3 side = Vector3.Cross(d, ChainToYou);
                side = side.sqrMagnitude < 0.01f ? new Vector3(1f, 0f, 0f) : side.normalized;
                Vector3 s = side * (size * 0.5f), h = side * (size * 0.25f), m = d * (L * 0.55f), end = d * L;
                for (int k = -1; k <= 1; k += 2)
                {
                    EfStick(c - m + s * k, c + m + s * k, th, th, edge, edge);
                    EfStick(c + m + s * k, c + end + h * k, th, th, edge, core);
                    EfStick(c - m + s * k, c - end + h * k, th, th, edge, core);
                    EfStick(c + end * k - h, c + end * k + h, th, th, core, core);
                    EfStick(c - m + s * k, c + m + s * k, th * 0.45f, th * 0.45f, core, core);
                }
            }
        }

        /// A length of it from one place to another: hanging by `sag`, shaking by `buzz`.
        void ChainSpan(Vector3 a, Vector3 b, float size, float al, float sag, float buzz, float slide = 0f)
        {
            Vector3 d = b - a, side = new Vector3(-d.y, d.x, 0f).normalized;
            float t = juiceClock;
            if (fxReduced)
                buzz = 0f;
            ChainDraw(u =>
            {
                float m = Mathf.Sin(MathX.Pi * u);
                Vector3 p = a + d * u + side * (buzz * m * Mathf.Sin(u * 19f - t * 61f));
                p.z = Mathf.Max(2.5f, p.z - sag * m + buzz * 0.8f * m * Mathf.Sin(u * 15f + t * 53f));
                return p;
            }, d.magnitude + sag * 0.7f, size, al, slide);
        }

        void ChainRay(Vector3 a, Vector3 b, float w, float al)
        {
            if (!fxOn)
                return;
            Rgba hot = OrbHot.Mix(Rgba.White, 0.25f).WithAlpha(0.95f * al);
            EfStick(a, b, w * 2.4f, w * 2.4f, OrbHot.WithAlpha(0.3f * al), OrbHot.WithAlpha(0.3f * al));
            EfStick(a, b, w, w, hot, hot);
            EfStick(a, b, w * 0.4f, w * 0.4f, Rgba.White.WithAlpha(al), Rgba.White.WithAlpha(al));
        }

        /// A bead of light `u` of the way along it.
        void ChainPulse(Vector3 a, Vector3 b, float u, float r)
        {
            Vector3 p = Vector3.Lerp(a, b, u), q = Vector3.Lerp(a, b, Mathf.Max(0f, u - 0.16f));
            EfStick(q, p, 1f, r * 1.5f, OrbMid.WithAlpha(0f), OrbCore.WithAlpha(0.95f));
            EfPuff(OrbXY(p), p.z, r * 1.7f, OrbHot.WithAlpha(0.9f));
        }

        /// The chain once round somebody.
        void ChainWrap(Vector3 mid, float r, float size, float turn, float tip, float al)
        {
            if (!fxOn)
                return;
            float ct = Mathf.Cos(tip), st = Mathf.Sin(tip);
            V2 u = V2.FromAngle(turn), v = u.Orthogonal();
            ChainDraw(q =>
            {
                float an = q * MathX.Tau;
                V2 f = u * (Mathf.Cos(an) * r) + v * (Mathf.Sin(an) * r * ct);
                return new Vector3(mid.x + f.X, mid.y + f.Y, Mathf.Max(2f, mid.z + Mathf.Sin(an) * r * st));
            }, MathX.Tau * r, size, al);
        }

        /// The rod's head alight, sparks forking off it.
        void ChainGlow(Vector3 p, float r, float a, int seed)
        {
            if (a <= 0f || !fxOn)
                return;
            EfPuff(OrbXY(p), p.z, r * 1.9f, OrbMid.WithAlpha(0.5f * a));
            EfPuff(OrbXY(p), p.z, r, OrbCore.WithAlpha(0.95f * a));
            for (int i = 0; i < 4; i++)
            {
                int s = Mathf.FloorToInt(juiceClock * 22f) * 7 + i * 13 + seed;
                Vector3 d = OrbFace(OrbRnd(s) * MathX.Tau) * (r * (1.1f + 1.3f * OrbRnd(s + 1))), m = d * 0.5f + OrbFace(OrbRnd(s + 2) * MathX.Tau) * (r * 0.4f);
                EfStick(p, p + m, 1.6f, 1.3f, OrbCore.WithAlpha(a), OrbHot.WithAlpha(a));
                EfStick(p + m, p + d, 1.3f, 0.4f, OrbHot.WithAlpha(a), OrbHot.WithAlpha(0.3f * a));
            }
        }

        /// Bits of it flying, tumbling as they fall.
        void ChainShatter(Vector3 at, float age, int seed, int n, float far)
        {
            if (age < 0f || age > 0.6f || !fxOn)
                return;
            float k = age / 0.6f;
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(OrbRnd(i + seed) * MathX.Tau) * (far * (0.4f + 0.8f * OrbRnd(i + seed + 9)) * OrbEase(k, 0f, 1f));
                Vector3 p = at + new Vector3(d.X, d.Y, 0f), e = OrbFace(OrbRnd(i + seed + 29) * 6f + age * 14f) * 5f;
                p.z = Mathf.Max(2f, at.z + 120f * OrbRnd(i + seed + 19) * k - 90f * k * k);
                ChainDraw(u => p + e * (2f * u - 1f), 10f, 5.5f, 1f - k);
            }
        }

        /// Its light on the floor under it.
        void ChainFloor(V2 a, V2 b, float w, float al)
        {
            float len = (b - a).Length;
            if (len < 2f || !fxOn)
                return;
            V2 d = (b - a) / len, n = d.Orthogonal() * w;
            float cap = Mathf.Min(w * 1.2f, len * 0.45f);
            V2 p0 = a - d * (w * 0.3f), p1 = a + d * cap, p2 = b - d * cap, p3 = b + d * (w * 0.3f);
            Rgba none = OrbMid.WithAlpha(0f), lit = OrbMid.WithAlpha(al);
            EfBegin((a + b) * 0.5f);
            EfDown();
            for (int s = -1; s <= 1; s += 2)
            {
                V2 m = n * s;
                VQuad(p0, none, p1, lit, p1 + m, none, p0 + m, none);
                VQuad(p1, lit, p2, lit, p2 + m, none, p1 + m, none);
                VQuad(p2, lit, p3, none, p3 + m, none, p2 + m, none);
            }
            EfUp();
            EfEnd();
        }
    }
}
