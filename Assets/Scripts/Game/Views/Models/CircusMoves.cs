using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Rocket Pod's Missile Circus in the 3D view (rules: Core/MissileCircus.cs; the body and the shared pieces: CallingMoves.cs).
    ///   - Fire: the salvo wound round itself in a plait of smoke, which comes undone as the rockets part.
    ///   - Alt: the laser hops from mark to mark; the pod swings up and the rockets climb, loop over, corkscrewing, and come down one on each mark, each with its own smoke.
    public partial class ArenaApp
    {
        static readonly Rgba PdRed = new Rgba(1f, 0.3f, 0.24f), PdBlue = new Rgba(0.42f, 0.68f, 1f), PdShell = new Rgba(0.78f, 0.8f, 0.82f), PdFin = new Rgba(0.4f, 0.43f, 0.48f);
        static readonly string[] PdBody =
        {
            CwGuard,
            "h 0 5 9 22,.24 5 9 23,.55 " + CwH0 + "|b 0 0 7,.24 0 3,.55 0 0|g 0 1|l 0 " + CwL0 + "|n 0 -3,.16 4,.55 6|c 0 8,.24 7,.55 3|w 0 12,.55 24|R 0 -13 9 0,.45 -13 9 0,.58 " + CwR0 + "|L 0 14 -9 0,.45 14 -9 0,.58 " + CwF0,
            "h 0 " + CwH0 + ",.46 7 9 23,.6 5 9 24,1.2 4 9 23,1.5 " + CwH0 + "|b 0 0 0,.12 -20 -6,.3 20 -6,.46 0 -4,.62 0 64,1.22 0 70,1.5 0 0|g 0 1|l 0 " + CwL0 + "|n 0 6,.46 8,.62 -8,1.2 -12,1.5 6|c 0 3,.46 5,.64 15,1.22 16,1.5 3|w 0 24,.62 12,1.5 24|R 0 "
                + CwR0 + ",.46 -10 9 0,.6 -15 10 0,1.34 -15 10 0,1.5 " + CwR0 + "|L 0 " + CwF0 + ",.46 10 -8 0,.6 15 -9 0,1.34 15 -9 0,1.5 " + CwF0,
        };

        /// One of the Alt's: marked, then on its way.
        sealed class PdRocket
        {
            public int Owner, In, K;
            public V2 At;
            public float T, Go;          // when it was marked; when it leaves (its flight is Game.CircusFlight)
            public Vector3 From; public bool Off;
        }
        readonly List<PdRocket> pdRockets = new List<PdRocket>();
        float pdClock = -1f;

        static Rgba PdBand(int k) => k % 3 == 0 ? PdRed : k % 3 == 1 ? PdBlue : CwAmber;
        static Rgba PdSmoke(int k) => k % 3 == 0 ? CwSmoke.Mix(PdRed, 0.3f) : k % 3 == 1 ? CwSmoke : CwSmoke.Mix(CwAmber, 0.4f);

        void PdFeel(Effect fx, bool mine)
        {
            int owner = Mathf.RoundToInt(fx.Pos2.X);
            if (Mathf.RoundToInt(fx.Pos2.Y) == Game.CallMark)
            {
                int code = Mathf.RoundToInt(fx.Radius), k = code % 32;
                pdRockets.Add(new PdRocket { Owner = owner, In = code / 32, K = k, At = fx.Pos, T = KtClock, Go = KtClock + Game.CircusWait(k) });
                return;
            }
            Scorch(fx.Pos, fx.Radius * 0.9f);
            ripples.Add(new Ripple { Pos = fx.Pos, Power = fx.Radius / 150f });
            if (mine)
                ClipBlow(0.012f, 3.4f, 0.18f);
        }

        void PdTrack(float now)
        {
            if (pdClock == now)
                return;
            pdClock = now;
            foreach (var q in pdRockets)
            {
                if (q.In != 0 && now < q.Go + Game.CircusFlight)
                {
                    if (game.Enemies.TryGetValue(q.In, out var e))
                        q.At = e.Disp;
                    else
                        q.In = 0;
                }
                if (q.Off || now < q.Go || !game.Players.TryGetValue(q.Owner, out var p))
                    continue;
                q.Off = true;
                if (CwOn(p) && p.Weapon.Id == WeaponId.RocketPod && p.CallT > 0f)
                {
                    var s = CwOf(p);
                    q.From = CwGunAt(p, s.K.Now, 21f);
                    Vector3 up = (q.From - CwGunAt(p, s.K.Now, 4f)).normalized;
                    s.Shots.Add(new CwShot { T = now, Kick = 0.5f, Muzzle = q.From, Way = up, Seed = q.K * 41 });
                    if (p == game.Me)
                        ClipBlow(0f, 2f, 0.1f);
                }
                else
                    q.From = Cw3(p.Disp, 40f);
            }
            pdRockets.RemoveAll(q => q.T > now || now > q.Go + Game.CircusFlight + 0.5f || !q.Off && game.Players.TryGetValue(q.Owner, out var p) && p.CallT <= 0f && now - q.T > 0.15f);
        }

        /// Where one of them is `s` s after it left: up, over the top, corkscrewing, and down on its mark.
        static Vector3 PdWay(PdRocket q, float s)
        {
            float u = Mathf.Clamp01(s / Game.CircusFlight), w = u * u * 0.35f + u * 0.65f;
            Vector3 to = Cw3(q.At, 3f), flat = to - q.From; flat.z = 0f;
            Vector3 side = Vector3.Cross(flat.normalized, Vector3.forward);
            Vector3 b = q.From + flat * 0.22f + side * (75f * EfNoise(q.K * 3 + 1)) + new Vector3(0f, 0f, 100f + 24f * EfNoise(q.K * 5)), c = to - flat.normalized * 26f + new Vector3(0f, 0f, 104f);
            Vector3 p = Vector3.Lerp(q.From, b, w), r = Vector3.Lerp(b, c, w), t = Vector3.Lerp(c, to, w);
            float cork = 9f * Mathf.Sin(MathX.Pi * Mathf.Clamp01((w - 0.05f) / 0.75f));
            return Vector3.Lerp(Vector3.Lerp(p, r, w), Vector3.Lerp(r, t, w), w) + side * (cork * Mathf.Sin(w * 26f + q.K)) + new Vector3(0f, 0f, cork * Mathf.Cos(w * 26f + q.K));
        }

        void PdDraw(float now, bool glow)
        {
            PdTrack(now);
            foreach (var q in pdRockets)
            {
                float s = now - q.Go;
                if (s < Game.CircusFlight && !glow)
                    PdMark(q, now);
                if (!q.Off)
                    continue;
                CwFly way = x => PdWay(q, x);
                if (!glow)
                    CwTrail(way, s, Game.CircusFlight, 0.42f, 6.5f, PdSmoke(q.K), 0.36f);
                if (s >= Game.CircusFlight)
                    continue;
                Vector3 at = way(s), d = (way(s + 0.008f) - at).normalized;
                CwStreak(way, s, Game.CircusFlight, 0.06f, 8f, FkFire, glow, 5);
                PdShape(at, d, 0.95f, PdBand(q.K), glow);
            }
            foreach (var p in game.Players.Values)  // the laser
            {
                if (p.Weapon == null || p.Weapon.Id != WeaponId.RocketPod || !CwOn(p) || p.CallT <= 0f)
                    continue;
                PdRocket last = null, before = null;
                foreach (var q in pdRockets)
                    if (q.Owner == p.Id && now - q.T < 0.12f)
                    {
                        before = last; last = q;
                    }
                if (last == null)
                    continue;
                Vector3 gun = CwGunAt(p, CwOf(p).K.Now, 20f);
                PdBeam(gun, Cw3(last.At, 2f), 1.9f, 0.9f, glow);
                if (before != null)
                    PdBeam(gun, Cw3(before.At, 2f), 1.1f, 0.45f, glow);
            }
        }

        void PdBeam(Vector3 a, Vector3 b, float w, float al, bool glow)
        {
            CwLight(b, 16f, PdRed, 0.5f * al, glow);
            if (glow)
                return;
            EfBegin(Cw2((a + b) * 0.5f), 24f);
            EfStick(a, b, w * 2.2f, w * 2.2f, PdRed.WithAlpha(0.45f * al), PdRed.WithAlpha(0.45f * al));
            EfStick(a, b, w * 0.8f, w * 0.8f, CwWhite.WithAlpha(al), CwWhite.WithAlpha(al));
            EfEnd();
        }

        /// A mark on the floor: it snaps on, and its white ring closes as its rocket comes.
        void PdMark(PdRocket q, float now)
        {
            float pop = 1f + 1.2f * (1f - KnUp(Mathf.Clamp01((now - q.T) / 0.14f))), near = Mathf.Clamp01((now - q.Go) / Game.CircusFlight), r = (15f + 3.5f * (q.K % 3)) * pop;
            Rgba c = PdRed.Mix(CwAmber, near);
            EfBegin(q.At, 1f); EfDown();
            FanGradient(q.At, r, c.WithAlpha(0.06f), c.WithAlpha(0.16f), 24);
            Arc(q.At, r, 2f, c.WithAlpha(0.85f), 30);
            Arc(q.At, r * (1f - near) + 2f, 1.4f, CwWhite.WithAlpha(0.5f), 24);
            for (int k = 0; k < 4; k++)
            {
                V2 d = V2.FromAngle(k * MathX.Pi / 2f + now * 2.4f + q.K);
                Line(q.At + d * (r * 0.75f), q.At + d * (r * 1.35f), 2f, c);
            }
            EfUp(); EfEnd();
        }

        /// A rocket, its nose along `d`.
        void PdShape(Vector3 p, Vector3 d, float k, Rgba band, bool glow)
        {
            if (glow)
            {
                CwLight(p - d * (9f * k), 15f * k, FkFire, 0.7f, true);
                return;
            }
            Vector3 s = Vector3.Cross(d, Mathf.Abs(d.z) < 0.95f ? Vector3.forward : Vector3.right).normalized, u = Vector3.Cross(s, d);
            float f = 0.8f + 0.2f * Mathf.Sin(KtClock * 90f + p.y);
            EfBegin(Cw2(p), p.z);
            for (int i = 0; i < 4; i++)
            {
                Vector3 o = i == 0 ? s : i == 1 ? -s : i == 2 ? u : -u;
                EfStick(p - d * (3f * k), p - d * (8f * k) + o * (4.6f * k), 2.2f * k, 1.6f * k, PdFin, PdFin);
            }
            EfStick(p - d * (8f * k), p - d * ((8f + 17f * f) * k), 4.4f * k, 0.3f, CwAmber, FkFire.WithAlpha(0f));
            EfStick(p - d * (8f * k), p - d * ((8f + 9f * f) * k), 2.4f * k, 0.3f, CwWhite, CwAmber.WithAlpha(0f));
            EfStick(p - d * (8f * k), p + d * (5f * k), 5f * k, 5f * k, PdShell, CwWhite);
            EfStick(p + d * (1.5f * k), p + d * (4f * k), 5.6f * k, 5.6f * k, band, band);
            EfStick(p + d * (5f * k), p + d * (11f * k), 4.9f * k, 0.6f, band, band);
            EfEnd();
        }

        /// A salvo's rocket `s` s after it left, wound round the others until they part.
        static Vector3 PdPlait(CwPath q, float s)
        {
            Vector3 at = q.At(s);
            float in1 = KtSoft(s / 0.14f) * (q.Apart < 0f ? 1f : 1f - KtSoft((s - q.Apart) / 0.14f)), r = 17f * in1, a = (q.K % 3) * MathX.Tau / 3f + (q.K / 3) * 0.5f + s * 24f;
            if (r < 0.1f)
                return at;
            return at + Cw3(new V2(-q.Dir0.Y, q.Dir0.X) * (r * Mathf.Sin(a)) - q.Dir0 * (9f * q.K * in1), 3f + 0.75f * r * Mathf.Cos(a));  // (three strands, one rocket behind the other)
        }

        void PdShot(CwPath q, float since, float end, bool glow)
        {
            CwFly way = s => PdPlait(q, s);
            if (!glow)
                CwTrail(way, since, end, 0.55f, 5f, q.K % 2 == 0 ? CwSmoke : CwSmoke.Mix(CwAmber, 0.35f), 0.4f);
            if (since > end + 0.001f)
                return;
            Vector3 at = way(since), was = way(Mathf.Max(0f, since - 0.02f));
            CwStreak(way, since, end, 0.3f, 5.5f, q.K % 3 == 0 ? PdRed : q.K % 3 == 1 ? CwAmber : FkFire, glow, 20);
            PdShape(at, (at - was).sqrMagnitude > 0.01f ? (at - was).normalized : Cw3(q.Dir, 0f), 1f, PdBand(q.K), glow);
        }

        void PdMoment(Effect fx, bool glow)
        {
            if (Mathf.RoundToInt(fx.Pos2.Y) != Game.CallCircusHit)
                return;
            FkBoom(new Effect { Pos = fx.Pos, T = fx.T, Radius = fx.Radius }, glow);
            if (!glow)
                CwSparks(Cw3(fx.Pos, 8f), 0f, 3.14f, 9, 250f, fx.T, 0.4f, CwAmber, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, 170f);
        }
    }
}
