using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Censer's moves on the figure (Docs/CenserRework.md). Each move's poses are Core/CenserMotion.cs's, laid on from wherever the last move left off
    /// (KnightMoves.cs KmLay): the body by the move's clip, the head on the end of the chain by its own line (CnBall). The haft always points at the head.
    ///   - CnPoint (KmTick), CnSample (the wake is the head's), CnChain (WpFlush: the chain from the haft's end, bowed by its own speed, and the head).
    ///   - CnDraw (KtTrails): the smoke off the head, every heal's ring and motes, the Benediction's bell, Lifeline's shell and shockwave, and a mark on each
    ///     enemy struck (FxKind.CenserHit). CnCloud: the incense (WorldEnemies.cs).
    ///   - CnBlow, CnFeel: your own moves' hit-stop and shake (ClipFeel.cs).
    public partial class ArenaApp
    {
        static readonly Rgba CnCream = new Rgba(0.95f, 0.91f, 0.82f), CnGreen = new Rgba(0.55f, 0.97f, 0.66f), CnWarm = new Rgba(1f, 0.84f, 0.46f), CnBell = new Rgba(1f, 0.8f, 0.36f);

        static KmSet CnSet()
        {
            var clips = new string[1 + CenserMotion.Count];
            clips[0] = ShTurned(CenserMotion.Guard);  // (the left hand goes round with the body)
            for (int i = 1; i < clips.Length; i++)
                clips[i] = ShTurned(CenserMotion.Of(i).Body);
            return new KmSet(clips) { Laid = true, OneHand = true, Slip = 2f, Wide = 22f, Light = new Rgba(1f, 0.93f, 0.72f), Deep = new Rgba(0.62f, 0.5f, 0.3f) };
        }

        void KmCenser(Player p, ref KmMove o)
        {
            var fx = CnPlaying(p, out var m);
            if (fx == null)
                return;
            o.Clip = (int)m.Id; o.T = CnShown(fx, m); o.By = fx;
        }

        // --- The head ------------------------------------------------------------------------------------------------------------

        struct CnWas { public Vector3 At; public float T; }

        /// One knight's head on its chain (KmBody.Ball).
        sealed class CnBall
        {
            public KtClip Lay;             // its line, from where it was: b the degrees off the aim and the height, g how far out
            public object By;
            public bool Begun;
            public float Set, Clock, Round, Fast;  // when Lay began; the last tick; the haft's bearing, turns and all; the head's speed, 0 to 1
            public Vector3 Now, Vel;       // from the knight's feet, px; px/s
            public Vector3 Haft;           // the haft's end, in the arena
            public int HaftAt = -9;
            public V2 Sway, SwayVel, Disp; // a slack chain swings as its knight walks
            public readonly List<CnWas> Smoke = new List<CnWas>();
        }

        const int CnDeg = KtBlade, CnUp = KtBlade + 1, CnOut = KtGrip;

        static void CnKey(KtClip c, int i, float t, float v)
        {
            if (c.T[i] == null)
            {
                c.T[i] = new List<float>(); c.V[i] = new List<float>();
            }
            c.T[i].Add(t); c.V[i].Add(v);
        }

        /// The head's line for `m` (null: back to the guard) from where it is now.
        static void CnLay(CnBall w, CenserMotion.Move m, CenserMotion.Ball now)
        {
            var lay = w.Lay = new KtClip("");
            float first = m == null ? CenserMotion.Rest.Deg : m.Keys['H'][0][1];
            CnKey(lay, CnDeg, 0f, now.Deg - 360f * Mathf.Round((now.Deg - first) / 360f)); CnKey(lay, CnOut, 0f, now.Out); CnKey(lay, CnUp, 0f, now.Up);
            if (m != null)
                foreach (var k in m.Keys['H'])
                {
                    CnKey(lay, CnDeg, k[0], k[1]); CnKey(lay, CnOut, k[0], k[2]); CnKey(lay, CnUp, k[0], k[3]);
                }
            float end = m == null ? 0f : Mathf.Max(m.Len, m.Keys['H'][m.Keys['H'].Count - 1][0]), last = lay.V[CnDeg][lay.V[CnDeg].Count - 1];
            CnKey(lay, CnDeg, end + KmEase, CenserMotion.Rest.Deg + 360f * Mathf.Round((last - CenserMotion.Rest.Deg) / 360f));
            CnKey(lay, CnOut, end + KmEase, CenserMotion.Rest.Out); CnKey(lay, CnUp, end + KmEase, CenserMotion.Rest.Up);
        }

        /// Where the head is `s` into its line, from the knight's feet (px).
        Vector3 CnAt(Player p, CnBall w, Effect fx, CenserMotion.Move m, float s, float far)
        {
            V2 q = V2.FromAngle(p.Aim + w.Lay.At(CnDeg, s, 0f) * Mathf.Deg2Rad) * (w.Lay.At(CnOut, s, 0f) * far);
            var at = new Vector3(q.X, q.Y, w.Lay.At(CnUp, s, 0f));
            if (m != null && m.Id == CnMove.Lifeline)
            {
                V2 to = CnLineAt(fx, p, s) - p.Disp;
                at = Vector3.Lerp(at, new Vector3(to.X, to.Y, 26f), CnLineOn(s));
            }
            at.z = Mathf.Max(12.5f, at.z);
            return at;
        }

        /// KmTick, after the clip: where the head has got to, and the haft pointed at it. The wake shows by the head's speed.
        void CnPoint(Player p, KmBody b)
        {
            var w = b.Ball ?? (b.Ball = new CnBall());
            var fx = CnPlaying(p, out var m);
            float now = KtClock, dt = Mathf.Clamp(now - w.Clock, 0f, 0.1f), far = game.CenserFar(p), u = p.Def.BodyR / 18f * MsHeroU;
            bool fresh = !w.Begun || now - w.Clock > 0.3f || now < w.Clock;
            if (fresh || !ReferenceEquals(fx, w.By))
            {
                var was = fresh ? CenserMotion.Rest : new CenserMotion.Ball { Deg = Mathf.Atan2(w.Now.y, w.Now.x) * Mathf.Rad2Deg - p.Aim * Mathf.Rad2Deg, Out = new Vector2(w.Now.x, w.Now.y).magnitude / far, Up = w.Now.z };
                CnLay(w, fx == null ? null : m, was);
                w.Set = now; w.By = fx; w.Begun = true;
                if (fresh)
                {
                    w.Smoke.Clear(); w.Sway = w.SwayVel = V2.Zero; w.Disp = p.Disp;
                }
            }
            w.Clock = now;
            float s = fx == null ? now - w.Set : CnShown(fx, m);
            Vector3 at = CnAt(p, w, fx, m, s, far);
            w.Vel = (at - CnAt(p, w, fx, m, s - 0.01f, far)) / 0.01f;
            w.Fast = Mathf.Clamp01(w.Vel.magnitude / 900f);
            if (dt > 0f)
            {
                V2 v = (p.Disp - w.Disp) / dt;
                w.SwayVel += (v.LimitLength(300f) * -0.07f - w.Sway) * (90f * dt) - w.SwayVel * (4.5f * dt);
                w.Sway = (w.Sway + w.SwayVel * dt).LimitLength(22f);
            }
            w.Disp = p.Disp;
            float slack = fx == null ? 1f : Mathf.Clamp01((s - m.Len) / Game.CnFxTail);
            at += new Vector3(w.Sway.X + 2f * Mathf.Sin(now * 1.7f), w.Sway.Y + 2f * Mathf.Sin(now * 2.4f), 0f) * slack;
            w.Now = at;
            // the haft's bearing and tilt, in the turned body's frame
            var n = b.K.Now;
            V2 dir = V2.FromAngle(p.Aim + n[KtYaw] * Mathf.Deg2Rad), side = new V2(-dir.Y, dir.X), q = new V2(at.x + w.Vel.x * 0.012f, at.y + w.Vel.y * 0.012f);
            Vector3 d = new Vector3(Dot2(q, dir), Dot2(q, side), at.z + w.Vel.z * 0.012f + 10f) - new Vector3(b.Held[0], b.Held[1], b.Held[2] + n[KtUp]) * u;
            float round = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, up = Mathf.Clamp(Mathf.Atan2(d.z, Mathf.Sqrt(d.x * d.x + d.y * d.y)) * Mathf.Rad2Deg, -62f, 74f);
            w.Round = round - 360f * Mathf.Round((round - w.Round) / 360f);
            b.Held[KtBlade] = w.Round; b.Held[KtBlade + 1] = up;
            n[KtCut] = Mathf.Clamp01((w.Vel.magnitude - 750f) / 600f);
        }

        static float Dot2(V2 a, V2 b) => a.X * b.X + a.Y * b.Y;
        static Vector3 CnArena(Player p, Vector3 at) => new Vector3(p.Disp.X + at.x, p.Disp.Y + at.y, at.z);

        /// KmSample: the haft's end is where the chain begins, and the wake is the head's.
        void CnSample(Player p, KmBody b, ref Vector3 tip, ref Vector3 mid)
        {
            var w = b.Ball;
            if (w == null)
                return;
            w.Haft = tip; w.HaftAt = DrawnFrame;
            tip = CnArena(p, w.Now);
            Vector3 d = w.Haft - tip;
            mid = tip + d.normalized * Mathf.Min(d.magnitude * 0.8f, 30f);
        }

        /// WpFlush, after its body: the chain, sagging when it's slack, and the head hanging from it.
        void CnChain(Player p, float alpha)
        {
            if (p.Weapon.Id != WeaponId.Censer || !KmOn(p))
                return;
            var w = KmOf(p).Ball;
            if (w == null || w.HaftAt != DrawnFrame)
                return;
            Vector3 o = new Vector3(p.Disp.X, p.Disp.Y, 0f), h = CnArena(p, w.Now), pull = (w.Haft - h).normalized;
            Vector3 up = Vector3.Lerp(new Vector3(0f, 0f, 1f), pull, 0.25f + 0.75f * w.Fast).normalized;
            WpBegin(p.Disp, 0f, MsHeroU, MsHeroEdge(p.Def.Color), out var keep);
            mAlpha = alpha;
            CnLinks(w.Haft, h + up * 14f, w.Vel, w.Fast, o);
            float spin = KtClock * (0.8f + 5f * w.Fast);
            Vector3 x = Vector3.Cross(up, new Vector3(Mathf.Cos(spin), Mathf.Sin(spin), 0.01f)).normalized, y = KmAcross(x), z = Vector3.Cross(x, y);
            WpDraw(new WpItem { G = WpFind("Censer", Kit.Knight), Sx = 1f, Tint = Rgba.White, Hot = CnWarm.WithAlpha(0.22f), Roll = Mathf.Atan2(-Vector3.Dot(up, y), Vector3.Dot(up, z)) }, (h - o) / mU, x, 1f / mU);
            MsEnd(MsHeroKey(p.Id, 3), 0f, 0);
            WpEnd(keep);
        }

        void CnLinks(Vector3 a, Vector3 b, Vector3 v, float fast, Vector3 o)
        {
            Vector3 d = b - a;
            float len = Mathf.Max(1f, d.magnitude);
            Vector3 w = d / len, bow = (v - w * Vector3.Dot(v, w)) * (-len * 0.00011f);
            if (bow.magnitude > len * 0.24f)
                bow = bow.normalized * (len * 0.24f);
            bow.z -= (1f - fast) * (4f + len * 0.1f);
            int n = Mathf.Clamp(Mathf.RoundToInt(len * 1.04f / 4.6f), 2, 70);
            var g = WpFind("ChainLink", Kit.Knight);
            Vector3 p = a;
            for (int i = 0; i < n; i++)
            {
                float u = (i + 1f) / n;
                Vector3 q = a + d * u + bow * (4f * u * (1f - u));
                q.z = Mathf.Max(1.5f, q.z);
                Vector3 x = q - p;
                WpDraw(new WpItem { G = g, Roll = i % 2 * 1.57f, Sx = Mathf.Clamp(x.magnitude / 4f, 0.6f, 1.8f), Tint = Rgba.White, Hot = CnWarm.WithAlpha(0.15f) }, ((p + q) * 0.5f - o) / mU, x.normalized, 1.15f / mU);
                p = q;
            }
        }

        // --- What the moves do ----------------------------------------------------------------------------------------------------

        /// KtTrails: the Censer's effects; `glow`: the additive pass.
        void CnDraw(bool glow)
        {
            if (!fxOn)
                return;
            foreach (var p in game.Players.Values)
                if (p.Weapon != null && p.Weapon.Id == WeaponId.Censer && KmOn(p))
                    CnHead(p, glow);
            foreach (var fx in FxOf(FxKind.CenserStep))
            {
                var m = fx.Kind == FxKind.CenserStep ? CenserMotion.Of(CnMoveOf(fx)) : null;
                if (m == null || !game.Players.TryGetValue(CnOwnerOf(fx), out var p) || CnPlaying(p, out _) != fx)
                    continue;
                bool bell = m.Id == CnMove.Benediction;
                float a = CnShown(fx, m) - m.HealAt;
                var h = m.HeadAt(m.HealAt);
                V2 from = p.Disp + V2.FromAngle((fx.Pos2 - fx.Pos).Angle + h.Deg * Mathf.Deg2Rad) * (h.Out * game.CenserFar(p));
                CnMend(p.Disp, new Vector3(from.X, from.Y, h.Up), m.HealR, p, a, bell, glow);
                if (bell)
                    CnToll(p.Disp, a, m.HealR, 2, glow);
            }
            foreach (var fx in FxOf(FxKind.CenserLifeline))
                if (fx.Kind == FxKind.CenserLifeline && fx.T < fx.Dur && game.Players.TryGetValue(CnOwnerOf(fx), out var p))
                    CnLine(fx, p, glow);
            foreach (var fx in FxOf(FxKind.CenserHit))
            {
                if (fx.Kind != FxKind.CenserHit || fx.T >= fx.Dur)
                    continue;
                int kind = Mathf.RoundToInt(fx.Pos2.Y) % Game.CnHitMore;
                oaCol = CnWarm;
                EfBegin(fx.Pos, 26f);
                OaHit(EfV(fx.Pos, 26f), fx.Radius, kind >= (int)CnMove.RisingSwing ? 1.15f : 1f, fx.T, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, glow);
                EfEnd();
            }
        }

        void CnLine(Effect fx, Player p, bool glow)
        {
            float s = CnShown(fx, CenserMotion.Of(CnMove.Lifeline));
            var ally = CnHauled(fx);
            Vector3 head = new Vector3(p.Disp.X, p.Disp.Y, 30f);
            if (ally != null)
            {
                CnMend(ally.Disp, EfV(ally.Disp, 50f), 30f, null, s - CenserMotion.LineLand, false, glow);
                if (s < CenserMotion.LineHome + 0.1f)
                    CnMotes(EfV(ally.Disp, 60f), ally, s - CenserMotion.LineLand, 3, 7, glow);
                CnShell(ally, s, glow);
            }
            V2 home = ally != null ? ally.Disp : p.Disp;
            CnMend(home, head, Game.LifelineHealR, ally ?? p, s - CenserMotion.LineHome, true, glow);
            if (ally != null)
                CnMotes(head, ally, s - CenserMotion.LineHome, 6, 3, glow);
            float a = s - CenserMotion.LineWave;
            CnToll(p.Disp, a, Game.LifelineWaveR * game.CenserFar(p), 1, glow);
            HbBurst(p.Disp + V2.FromAngle(p.Aim) * 30f, 44f, a, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 997, glow);
            if (!glow && p.Id == game.MyId && a >= 0f && !ReferenceEquals(cnFelt, fx))
            {
                cnFelt = fx;
                ClipBlow(0.05f, 8f);  // the shockwave shakes whether or not it hits
            }
        }

        object cnFelt;

        /// What comes off the head: a glow, and smoke where it has been, risen and spread.
        void CnHead(Player p, bool glow)
        {
            var w = KmOf(p).Ball;
            if (w == null)
                return;
            Vector3 h = CnArena(p, w.Now);
            V2 c = new V2(h.x, h.y);
            if (glow)
            {
                EfBegin(c, h.z);
                EfPuff(c, h.z + 3f, 15f, CnWarm.WithAlpha(0.3f));
                EfEnd();
                return;
            }
            const float every = 0.028f, life = 0.73f;
            float now = KtClock;
            if (w.Smoke.Count == 0 || now - w.Smoke[w.Smoke.Count - 1].T >= every)
                w.Smoke.Add(new CnWas { At = h, T = now });
            while (w.Smoke.Count > 0 && (now - w.Smoke[0].T > life || now < w.Smoke[0].T))
                w.Smoke.RemoveAt(0);
            foreach (var q in w.Smoke)
            {
                float u = (now - q.T) / life;
                int seed = (int)(q.T * 997f);
                V2 at = new V2(q.At.x + 3f * EfNoise(seed), q.At.y + 3f * EfNoise(seed + 5));
                float z = q.At.z + 6f + 26f * u;
                EfBegin(at, z);
                EfPuff(at, z, 4f + 11f * u, CnCream.WithAlpha(0.24f * (1f - u)));
                EfEnd();
            }
        }

        /// A bank of incense of `r` px, `a` s old of its `life`: it swells, drifts up and thins.
        void CnCloud(V2 c, float r, float a, float life, int id)
        {
            const float grow = 0.18f;
            float u = KnUp(a / grow), fade = Mathf.Clamp01(a / 0.06f) * (1f - KtSoft((a - life * 0.6f) / (life * 0.4f))), seed = id * 1.7f;
            float thick = Mathf.Lerp(0.2f, 0.075f, KtSoft((a - 0.25f) / 0.6f));  // (it settles over the floor, so whoever is in it shows)
            int n = r > 70f ? 26 : 12;
            EfBegin(c, 8f);
            EfWave(c, r * u, 5f, CnGreen.WithAlpha(0.3f * fade));
            for (int i = 0; i < n; i++)
            {
                float g = i * 2.4f + seed, d = Mathf.Sqrt((i + 0.5f) / n) * r * 0.86f * u, rise = 7f * Mathf.Sin(Mathf.Min(a, 2f) * 0.8f);
                V2 q = c + V2.FromAngle(g + 0.25f * Mathf.Sin(a * 0.9f + i)) * d;
                EfPuff(q, 7f + 9f * (0.5f + 0.5f * EfNoise(id * 31 + i)) + rise, (r > 70f ? 20f : r * 0.4f) * (0.75f + 0.25f * u) + Mathf.Min(5f * a, 8f), CnCream.Mix(CnGreen, 0.16f).WithAlpha(thick * fade));
            }
            EfEnd();
        }

        /// A heal going out `a` s ago from `c`: a ring of green, and motes off `from` to every ally of `healer` in reach (null: the ring alone).
        void CnMend(V2 c, Vector3 from, float r, Player healer, float a, bool big, bool glow)
        {
            if (a < 0f || a > 1f)
                return;
            if (a < 0.5f)
            {
                float fade = 1f - a / 0.5f;
                EfBegin(c, 4f);
                EfWave(c, r * KnUp(a / 0.34f), (big ? 15f : 8f) * fade + 1f, CnGreen.WithAlpha((glow ? 0.25f : big ? 0.6f : 0.4f) * fade), 56);
                EfEnd();
            }
            if (healer == null)
                return;
            foreach (var q in game.Players.Values)
                if (q.Id != healer.Id && !q.Downed && q.Disp.DistanceTo(c) <= r)
                    CnMotes(from, q, a, big ? 6 : 3, q.Id * 7, glow);
        }

        /// Motes of green light to an ally, who lights up as they arrive.
        void CnMotes(Vector3 from, Player ally, float a, int n, int seed, bool glow)
        {
            if (a < 0f || a > 0.85f)
                return;
            Vector3 to = EfV(ally.Disp, 26f);
            for (int i = 0; i < n; i++)
            {
                float u = (a - 0.025f * i) / (0.3f + 0.03f * i), side = EfNoise(seed + i * 11);
                if (u < 0f || u >= 1f)
                    continue;
                Vector3 h = CnMoteAt(from, to, side, u);
                V2 c = new V2(h.x, h.y);
                EfBegin(c, h.z);
                if (glow)
                    EfPuff(c, h.z, 9f, CnGreen.WithAlpha(0.5f));
                else
                {
                    Vector3 was = h;
                    for (int j = 1; j <= 6 && u - 0.03f * j >= 0f; j++)
                    {
                        Vector3 q = CnMoteAt(from, to, side, u - 0.03f * j);
                        float k = 1f - j / 7f;
                        EfBar(was, q, 3f * k, 2.4f * k, CnGreen.WithAlpha(0.8f * k), CnGreen.WithAlpha(0.6f * k));
                        was = q;
                    }
                    EfBall(c, h.z, 2.6f, Rgba.White.Mix(CnGreen, 0.3f), 8);
                }
                EfEnd();
            }
            float b = a - 0.3f;
            if (b < 0f || b > 0.5f)
                return;
            V2 f = ally.Disp;
            float fade = 1f - b / 0.5f;
            EfBegin(f, 12f);
            if (glow)
                EfPuff(f, 24f, 24f, CnGreen.WithAlpha(0.4f * fade));
            else
            {
                EfWave(f, 17f + 8f * (1f - fade), 10f * fade, CnGreen.WithAlpha(0.7f * fade));
                for (int i = 0; i < n + 2; i++)  // (small crosses rising round them)
                {
                    V2 q = f + V2.FromAngle(i * 2.4f) * 12f;
                    float z = 8f + 46f * (1f - fade) + 5f * i;
                    EfBar(new Vector3(q.X - 3.4f, q.Y, z), new Vector3(q.X + 3.4f, q.Y, z), 2.2f, 2.2f, CnGreen.WithAlpha(fade), CnGreen.WithAlpha(fade));
                    EfBar(new Vector3(q.X, q.Y, z - 3.4f), new Vector3(q.X, q.Y, z + 3.4f), 2.2f, 2.2f, CnGreen.WithAlpha(fade), CnGreen.WithAlpha(fade));
                }
            }
            EfEnd();
        }

        static Vector3 CnMoteAt(Vector3 from, Vector3 to, float side, float v)
        {
            float e = v * v * (3f - 2f * v), arc = Mathf.Sin(MathX.Pi * v);
            Vector3 d = to - from, q = from + d * e + new Vector3(-d.y, d.x, 0f).normalized * (34f * side * arc);
            q.z += 30f * arc;
            return q;
        }

        /// The bell: rings of gold rolling out over the floor, thin hoops rising off the knight.
        void CnToll(V2 c, float a, float r, int rings, bool glow)
        {
            if (a < 0f || a > 1f)
                return;
            EfBegin(c, 8f);
            for (int i = 0; i < rings; i++)
            {
                float v = (a - 0.09f * i) / 0.55f, fade = 1f - v, at = r * KnUp(v);
                if (v < 0f || v >= 1f)
                    continue;
                if (glow)
                    EfWave(c, at, 16f * fade + 2f, CnBell.WithAlpha(0.45f * fade));
                else
                {
                    EfWave(c, at, 17f * fade + 3f, CnBell.WithAlpha(0.85f * fade), 56, 0f, MathX.Tau, 0.1f);
                    EfWave(c, at * 0.94f, 7f * fade + 1f, CnCream.WithAlpha(0.85f * fade), 56, 0f, MathX.Tau, 0.1f);
                }
            }
            for (int i = 0; i < 3 && !glow; i++)
            {
                float v = (a - 0.08f * i) / 0.45f;
                if (v >= 0f && v < 1f)
                    EfHoop(c, 10f + 62f * KnUp(v) + 6f * i, 8f + 30f * KnUp(v) * (0.6f + 0.2f * rings), 2.2f * (1f - v), CnWarm.WithAlpha(0.9f * (1f - v)), 22);
            }
            EfEnd();
        }

        /// The ally in the chain: a shell of light about them while they're hauled.
        void CnShell(Player ally, float s, bool glow)
        {
            float k = Mathf.Clamp01((s - CenserMotion.LineLand) / 0.08f) * Mathf.Clamp01((CenserMotion.LineHome + 0.5f - s) / 0.2f);
            if (k <= 0f)
                return;
            V2 c = ally.Disp;
            EfBegin(c, 20f);
            if (glow)
                EfPuff(c, 22f, 30f, CnGreen.WithAlpha(0.35f * k));
            else
            {
                EfDome(c, 27f, 50f, CnGreen.WithAlpha(0.42f * k));
                EfWave(c, 27f, 6f, CnGreen.WithAlpha(0.8f * k));
            }
            EfEnd();
        }

        // --- The feel --------------------------------------------------------------------------------------------------------------

        /// FxKind.CenserHit, your own: an enemy struck, the first a move strikes harder than the rest.
        void CnBlow(int code)
        {
            bool first = code < Game.CnHitMore;
            switch (code % Game.CnHitMore)
            {
                case (int)CnMove.RisingSwing: ClipBlow(first ? 0.05f : 0.008f, first ? 5f : 1f); break;
                case (int)CnMove.Benediction: ClipBlow(first ? 0.06f : 0.012f, first ? 7f : 1.5f); break;
                case (int)CnMove.Lifeline: ClipBlow(first ? 0.04f : 0.008f, first ? 5f : 2f); break;
                case Game.CnHitWave: break;  // (with the wave itself: CnLine)
                default: ClipBlow(first ? 0.03f : 0.008f, first ? 3.5f : 1f); break;
            }
        }
    }
}
