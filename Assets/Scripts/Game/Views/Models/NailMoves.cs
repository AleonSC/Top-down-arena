using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Railspike's Nailed Down in the 3D view (rules: Core/NailedDown.cs; the body and the shared pieces: CallingMoves.cs).
    ///   - Fire: the spike on its real way, a line of light behind it; it stays in who it hits, and brackets on the floor mark who has any.
    ///   - Alt, Magnet: braced, the gun up and its coils alight; every spike rattles, tears out and flies home, they ring the barrel, and all go out again in a fan.
    public partial class ArenaApp
    {
        static readonly Rgba NlBlue = new Rgba(0.45f, 0.72f, 1f), NlSteel = new Rgba(0.62f, 0.68f, 0.78f);
        static readonly string[] NlBody =
        {
            CwGuard,
            "h 0 2 9 22,.1 4 9 22,.32 " + CwH0 + "|b 0 0 9,.1 0 4,.32 0 0|g 0 1|l 0 " + CwL0 + "|n 0 -2,.12 4,.32 6|c 0 6,.32 3|w 0 12,.3 24|R 0 -12 9 0,.3 " + CwR0 + "|L 0 " + CwF0,
            "h 0 " + CwH0 + ",.16 9 10 25,.3 7 10 32,.62 7 10 32,.7 1 11 27,.94 0 11 25,1.05 9 8 23,1.35 " + CwH0 + "|b 0 0 0,.16 0 10,.3 0 26,.62 0 26,.74 0 0,1.05 0 0,1.35 0 0|g 0 1|l 0 " + CwL0
                + "|n 0 6,.3 -6,.62 -10,.7 -12,.94 8,1.05 22,1.35 6|c 0 3,.3 2,.64 8,.94 9,1.05 7,1.35 3|w 0 24,.3 8,.94 30,1.05 8,1.35 24|R 0 " + CwR0 + ",.2 -14 10 0,1.22 -14 10 0,1.35 " + CwR0
                + "|L 0 " + CwF0 + ",.1 12 -8 0,.84 12 -8 0,.96 15 -9 4,1.05 19 -9 0,1.2 19 -9 0,1.35 " + CwF0,
        };

        /// One that is out: in an enemy, or on the floor where they died; then on its way home.
        sealed class NlNail
        {
            public int In, Owner, Seed;
            public V2 At, Way;       // where who it's in was last seen; the way it went in
            public float T, Out = -1f, Lain = -1f;
            public Vector3 From;     // where it tore out of
            public int K, N;         // its place in the ring round the barrel
        }
        readonly List<NlNail> nlNails = new List<NlNail>();
        float nlClock = -1f;

        /// From CwFeel: each of its moments, once.
        void NlFeel(Effect fx, bool mine)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y), owner = Mathf.RoundToInt(fx.Pos2.X);
            if (!game.Players.TryGetValue(owner, out var p))
                return;
            if (what == Game.CallNail)
            {
                bool alive = game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Radius), out var e);
                V2 way = alive && e.Disp.DistanceTo(fx.Pos) > 1f ? (e.Disp - fx.Pos).Normalized() : (fx.Pos - p.Disp).Normalized();
                int has = 0;
                NlNail first = null;
                foreach (var q in nlNails)
                    if (q.Owner == owner && q.Out < 0f)
                    {
                        has++;
                        first = first ?? q;
                    }
                if (has >= Game.NailMax)
                    nlNails.Remove(first);
                nlNails.Add(new NlNail { In = alive ? e.Id : 0, Owner = owner, At = alive ? e.Disp : fx.Pos, Way = way, T = KtClock, Seed = nlNails.Count * 37 + owner, Lain = alive ? -1f : KtClock });
                if (mine)
                    ClipBlow(0.03f, 2.5f, 0.16f);
            }
            else if (what == Game.CallNailRip)
            {
                int k = 0;
                foreach (var q in nlNails)
                    if (q.Owner == owner && q.Out < 0f)
                    {
                        q.Out = KtClock + 0.016f * k;
                        q.From = NlStuck(q, KtClock);
                        q.K = k++;
                    }
                foreach (var q in nlNails)
                    if (q.Owner == owner && q.Out >= KtClock)
                        q.N = k;
                if (mine && k > 0)
                    ClipBlow(0.07f, 6f, 0.3f);
            }
            else
            {
                nlNails.RemoveAll(q => q.Owner == owner && q.Out >= 0f);
                if (mine)
                {
                    ClipBlow(0.06f, 11f, 0.34f); Recoil(V2.FromAngle(fx.Radius), FlakPushPx * 1.8f, FlakPushTime * 1.2f, true);
                }
            }
        }

        /// Once a frame: they go with who they're in.
        void NlTrack(float now)
        {
            if (nlClock == now)
                return;
            nlClock = now;
            foreach (var q in nlNails)
                if (q.In != 0 && game.Enemies.TryGetValue(q.In, out var e))
                    q.At = e.Disp;
                else if (q.In != 0)
                {
                    q.In = 0; q.Lain = now;
                }
            nlNails.RemoveAll(q => q.T > now || q.Out >= 0f && now - q.Out > 1.1f || q.Out < 0f && q.Lain >= 0f && now - q.Lain > Game.NailLie
                || !game.Players.TryGetValue(q.Owner, out var p) || p.Weapon.Id != WeaponId.Railspike || p.Downed);
        }

        /// Where its tail is while it's stuck: in their middle, or fallen over on the floor.
        Vector3 NlStuck(NlNail q, float now)
        {
            if (q.In != 0)
                return Cw3(q.At + q.Way * 1.5f, 24f + 5f * EfNoise(q.Seed));
            float u = Mathf.Clamp01((now - q.Lain) / 0.3f);
            return Cw3(q.At + new V2(16f * EfNoise(q.Seed + 3), 16f * EfNoise(q.Seed + 7)) * u, 24f + (2f - 24f) * u * u);
        }

        /// The barrel of whoever's move it is: a place `along` it, and its way.
        Vector3 NlGun(Player p, float along, out Vector3 way)
        {
            var v = CwOf(p).K.Now;
            Vector3 a = CwGunAt(p, v, 10f);
            way = (CwGunAt(p, v, 40f) - a).normalized;
            return CwGunAt(p, v, along);
        }

        /// Its place in the ring round the barrel, `s` s after they tore out.
        static Vector3 NlRing(NlNail q, Vector3 at, Vector3 way, float s)
        {
            Vector3 side = Vector3.Cross(way, Vector3.forward).normalized, up = Vector3.Cross(side, way);
            float a = q.K * MathX.Tau / Mathf.Max(1, q.N) + 13f * s, r = 24f - 7f * KtSoft((s - (Game.NailFan - Game.NailRip) + 0.2f) / 0.2f);
            return at + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r;
        }

        /// Called home: where it is `s` s after it tore out.
        static Vector3 NlHome(NlNail q, Vector3 at, Vector3 way, float s)
        {
            float u = Mathf.Clamp01(s / (Game.NailHome - Game.NailRip)), k = u * u * (1.6f - 0.6f * u);
            return Vector3.Lerp(q.From, NlRing(q, at, way, s), k) + new Vector3(0f, 0f, 20f * 4f * u * (1f - u));
        }

        void NlDraw(float now, bool glow)
        {
            NlTrack(now);
            foreach (var q in nlNails)
            {
                if (!game.Players.TryGetValue(q.Owner, out var p) || !CwOn(p))
                    continue;
                if (q.Out < 0f || now < q.Out)
                {
                    float pull = p.CallT > 0f ? KtSoft(p.CallT / Game.NailRip) : 0f;
                    Vector3 at = NlStuck(q, now), d = q.In != 0 ? Cw3(q.Way, -0.25f + 0.2f * EfNoise(q.Seed + 5)).normalized : Cw3(V2.FromAngle(q.Seed * 2.3f), 0f);
                    if (pull > 0f)
                        at += new Vector3(2.2f * Mathf.Sin(now * 120f + q.Seed), 2.2f * Mathf.Cos(now * 97f + q.Seed), 1.6f * Mathf.Sin(now * 140f)) * pull;
                    float new1 = Mathf.Clamp01(1f - (now - q.T) / 0.35f);
                    NlSpike(at - d * 3f, d, 1f, Mathf.Max(0.35f + 0.65f * pull, new1), glow);
                    if (pull > 0.2f)
                        BtZap(NlGun(p, 40f, out _), at, 1.5f, NlBlue, 0.25f + 0.55f * pull, q.Seed, glow);
                    if (!glow && q.In != 0)
                        NlBrackets(q, now, pull);
                    continue;
                }
                float s = now - q.Out;
                Vector3 gun = NlGun(p, 44f, out Vector3 way), c = NlHome(q, gun, way, s), next = NlHome(q, gun, way, s + 0.012f);
                float trip = Game.NailHome - Game.NailRip;
                bool flying = s < trip;
                if (flying)
                {
                    CwStreak(x => NlHome(q, gun, way, x), s, trip, 0.12f, 13f, NlBlue, glow, 12);
                    BtZap(gun, c, 1.5f, NlBlue, 0.7f, q.Seed, glow);
                    if (!glow)
                        CwSparks(q.From, 0f, 3.14f, 7, 230f, s, 0.3f, NlBlue, q.Seed, 120f);
                }
                CwRipple(q.From, s, 30f, NlBlue, glow);
                NlSpike(c, flying ? (next - c).normalized : way, 1f, flying ? 0.7f : 0.25f, glow);
            }
            foreach (var p in game.Players.Values)
                if (p.Weapon != null && p.Weapon.Id == WeaponId.Railspike && CwOn(p))
                    NlCoils(p, now, glow);
        }

        /// Brackets on the floor round who has one in them.
        void NlBrackets(NlNail q, float now, float pull)
        {
            float u = KnUp(Mathf.Clamp01((now - q.T) / 0.16f)), r = 34f - 14f * u, turn = 0.785f + 0.6f * (1f - u) + now * 0.5f;
            Rgba col = NlBlue.WithAlpha((0.55f + 0.4f * pull) * u);
            EfBegin(q.At, 1f); EfDown();
            Arc(q.At, r - 1f, 1.8f, col.WithAlpha(col.A * 0.7f), 32);
            for (int k = 0; k < 4; k++)
            {
                V2 d = V2.FromAngle(turn + k * MathX.Pi / 2f);
                Line(q.At + d * (r - 4f), q.At + d * (r + 6f), 2.6f, col);
            }
            EfUp(); EfEnd();
        }

        /// The coils: brighter as it charges, hoops of pull running in while the Magnet is on.
        void NlCoils(Player p, float now, bool glow)
        {
            float c = p.Id == game.MyId ? game.LiveDraw(p) : 0f, t = p.CallT;
            if (c > 0.02f)
            {
                Vector3 tip = NlGun(p, 38f, out Vector3 way);
                CwLight(tip, 12f + 18f * c, NlBlue, 0.3f + 0.5f * c, glow);
                if (c > 0.3f)
                    BtZap(NlGun(p, 14f, out _), tip, 1.1f + c, NlBlue, 0.7f * c, p.Id, glow);
                if (c >= 0.999f)
                    NlHoop(tip - way * (16f * MathX.Fmod(now * 4f, 1f)), way, 10f, 2f, 0.8f, glow);
            }
            if (t <= 0f || t > Game.NailFan)
                return;
            float u = KtSoft(t / Game.NailHome);
            Vector3 gun = NlGun(p, 44f, out Vector3 to);
            CwLight(gun, 22f + 12f * u, NlBlue, 0.3f, glow);
            if (t < Game.NailHome)
                for (int k = 0; k < 3; k++)
                {
                    float q = MathX.Fmod(t * 2.6f + k / 3f, 1f);
                    NlHoop(gun + to * (70f * (1f - q)), to, 8f + 30f * (1f - q), 2.6f, 3.2f * q * (1f - q) * u, glow);
                }
            else
                NlHoop(gun, to, 24f - 7f * KtSoft((t - Game.NailFan + 0.2f) / 0.2f), 3f, 0.8f, glow);
        }

        void NlHoop(Vector3 c, Vector3 way, float r, float w, float a, bool glow)
        {
            if (a < 0.03f)
                return;
            if (glow)
            {
                CwLight(c, r * 1.1f, NlBlue, 0.28f * a, true);
                return;
            }
            Vector3 side = Vector3.Cross(way, Vector3.forward).normalized, up = Vector3.Cross(side, way), was = c + side * r;
            EfBegin(Cw2(c), c.z);
            for (int i = 1; i <= 20; i++)
            {
                float g = i * MathX.Tau / 20f;
                Vector3 q = c + (side * Mathf.Cos(g) + up * Mathf.Sin(g)) * r;
                EfStick(was, q, w, w, NlBlue.WithAlpha(0.8f * a), NlBlue.WithAlpha(0.8f * a));
                EfStick(was, q, w * 0.4f, w * 0.4f, CwWhite.WithAlpha(a), CwWhite.WithAlpha(a));
                was = q;
            }
            EfEnd();
        }

        /// A spike, `k` times its size, its point ahead; `lit`: how hot it is (0-1).
        void NlSpike(Vector3 p, Vector3 d, float k, float lit, bool glow)
        {
            if (glow)
            {
                CwLight(p, 17f * k, NlBlue, 0.5f * lit, true);
                return;
            }
            Vector3 s = Vector3.Cross(d, Mathf.Abs(d.z) < 0.9f ? Vector3.forward : Vector3.right).normalized;
            Rgba hot = NlSteel.Mix(NlBlue, 0.5f * lit), head = NlSteel.Mix(CwWhite, 0.4f);
            EfBegin(Cw2(p), p.z);
            EfStick(p - d * (20f * k), p + d * (3f * k), 5.6f * k, 5.6f * k, NlBlue.WithAlpha(0.45f * lit), NlBlue.WithAlpha(0.45f * lit));
            EfStick(p - d * (19f * k), p + d * (3f * k), 3.6f * k, 3.6f * k, hot, hot.Mix(CwWhite, 0.3f * lit));
            EfStick(p + d * (3f * k), p + d * (12f * k), 3.8f * k, 0.3f, head, CwWhite);
            EfStick(p - d * (18f * k), p + d * (8f * k), 1.1f * k, 0.6f * k, CwWhite, CwWhite);
            for (int i = 0; i < 2; i++)
            {
                Vector3 q = p - d * ((19f - 4.5f * i) * k);
                EfStick(q - s * (3.6f * k), q + s * (3.6f * k), 2.2f * k, 2.2f * k, hot, hot);
            }
            EfEnd();
        }

        /// One in the air (SlTrack has its real way).
        void NlShot(CwPath q, float since, float end, bool glow)
        {
            Vector3 last = q.Points[q.Points.Count - 1];
            CwStreak(q.At, since, end, 0.14f, q.Gold ? 24f : 15f, NlBlue, glow, 12);
            if (since <= end + 0.001f)
                NlSpike(last, new Vector3(q.Dir.X, q.Dir.Y, 0f), q.Gold ? 1.5f : 1.2f, 1f, glow);
        }

        void NlMoment(Effect fx, bool glow)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y), seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
            Vector3 at = Cw3(fx.Pos, 25f);
            if (what == Game.CallNail)
            {
                CwRipple(at, fx.T, 34f, NlBlue, glow);
                CwLight(at, 26f, NlBlue, 0.7f * (1f - fx.T / 0.16f), glow);
                if (!glow && game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p))
                    CwSparks(at, (p.Disp - fx.Pos).Angle, 0.9f, 10, 300f, fx.T, 0.3f, NlBlue, seed, 110f);
            }
            else if (what == Game.CallNailFan)
            {
                at = Cw3(fx.Pos + V2.FromAngle(fx.Radius) * 22f, 30f);
                CwBlast(at, Cw3(V2.FromAngle(fx.Radius), 0f), 1.7f, NlBlue, fx.T, seed, glow);
                CwRipple(at, fx.T, 84f, CwWhite, glow); CwRipple(at, fx.T - 0.06f, 56f, NlBlue, glow);
            }
        }
    }
}
