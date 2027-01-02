using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Shoulder Minigun's Scorpion in the 3D view (rules: Core/ShoulderMinigun.cs; the machine and the body under it: MountMoves.cs): its long arm arches like a tail, reaches ahead, swings over
    /// and round for who is behind, and goes up and down into whoever is close, drilling, then flings them off.
    public partial class ArenaApp
    {
        /// One round fired: its flash, and its case falling.
        sealed class SpShot { public int Owner, Seed; public float T, Heat; public Vector3 Muzzle, Way, Side; }
        readonly List<SpShot> spShots = new List<SpShot>();

        /// Whoever it has flung, on their way.
        sealed class SpThrown { public int Id; public float T; public readonly List<Vector4> Points = new List<Vector4>(); }
        readonly List<SpThrown> spThrown = new List<SpThrown>();

        static float SpUnit(Player p) => p.Def.BodyR / 18f * MsHeroU;

        /// s since its sting began, or -1.
        static float SpSting(CwMount m, float now) => m.StingT < 0f || now < m.StingT ? -1f : now - m.StingT;

        /// From MtOf, once a frame: where the arm is, and which way the barrels point.
        void SpStep(Player p, CwMount m, float now, float dt)
        {
            bool on = p.MountSpin > 0;
            float a = SpSting(m, now), look = m.Look;
            m.Spin += 34f * p.MountSpin / 255f * dt;
            bool firing = false;
            foreach (var q in spShots)
                firing |= q.Owner == p.Id && now - q.T < 0.25f;
            m.Heat = Mathf.MoveTowards(m.Heat, a > Game.TailRise || firing ? 1f : 0f, dt / (firing || a > 0f ? 3.2f : 1.4f));
            Vector3 dir = new Vector3(Mathf.Cos(look), Mathf.Sin(look), 0f), want, face;
            float quick = 13f;
            if (a >= 0f && a < Game.TailOut + 0.4f && m.OutT < m.StingT)
            {
                if (a < Game.TailRise - 0.08f)
                {
                    want = new Vector3(0f, -6f, 46f) - dir * 12f; face = dir * 0.8f + new Vector3(0f, 0f, -0.45f); quick = 20f;  // (up and back over the head)
                }
                else
                {
                    Vector3 to = SpInto(p, m);  // (down into them)
                    face = dir * 0.34f + new Vector3(0f, 0f, -0.94f);
                    want = to - MtPad - new Vector3(0f, 0f, 6.5f) - face.normalized * 17f;
                    want = Vector3.ClampMagnitude(want, 66f);
                    if (a > Game.TailRise)
                        want += new Vector3(0.9f * Mathf.Sin(now * 130f), 0.9f * Mathf.Cos(now * 117f), 1.6f * Mathf.Sin(now * 60f));
                    quick = 34f;
                }
            }
            else if (now - m.OutT < 0.3f)
            {
                want = dir * 13f + new Vector3(0f, 0f, 42f); face = dir * 0.75f + new Vector3(0f, 0f, 0.7f); quick = 30f;  // (the fling)
            }
            else if (on)
            {
                float back = Mathf.Clamp01((Mathf.Abs(look) - 1.1f) / 0.9f);  // (behind: the arm swings over the shoulder)
                want = Vector3.Lerp(new Vector3(6f, 0f, 9f), new Vector3(-21f, 4f, 13f), back) + dir * 4f;
                face = dir + new Vector3(0f, 0f, -0.1f);
                want += new Vector3(0f, 0f, 12f * Mathf.Clamp01(Mathf.Abs(m.TurnPace) / 9f));
            }
            else
            {
                want = new Vector3(-7f, 0f, 11f + 1.2f * Mathf.Sin(now * 1.7f)); face = new Vector3(0.9f, 0.2f * Mathf.Sin(now * 0.8f), -0.25f);  // (curled up, nodding)
            }
            if (dt <= 0f)
            {
                m.Off = want; m.Face = face.normalized;
                return;
            }
            m.TurnPace = Mathf.Lerp(m.TurnPace, MathX.WrapPi(look - m.Turn) / dt, 1f - Mathf.Exp(-12f * dt));
            m.Turn = look;
            m.Off = Vector3.Lerp(m.Off, want, 1f - Mathf.Exp(-quick * dt));
            m.Face = Vector3.Lerp(m.Face, face.normalized, 1f - Mathf.Exp(-quick * 1.3f * dt));
            m.Face = m.Face.sqrMagnitude > 0.01f ? m.Face.normalized : new Vector3(1f, 0f, 0f);
        }

        /// The middle of whom it stings, the figure's units.
        Vector3 SpInto(Player p, CwMount m)
        {
            V2 to = game.Enemies.TryGetValue(m.StingIn, out var e) ? e.Disp - p.Disp : V2.FromAngle(p.MountAim) * 46f, dir = V2.FromAngle(p.Aim);
            float u = SpUnit(p);
            return new Vector3(to.Dot(dir) / u, to.Dot(new V2(-dir.Y, dir.X)) / u, 33f / u);
        }

        Vector3 SpMuzzle(Player p, CwMount m) => MtArena(p, MtPad + m.Off + new Vector3(0f, 0f, 6.5f) + m.Face * 21f);

        /// From SlTrack: a round has left it. Where its light starts.
        Vector3 SpFired(Player p, V2 dir, int id)
        {
            var m = MtOf(p);
            Vector3 at = SpMuzzle(p, m);
            spShots.Add(new SpShot { Owner = p.Id, T = KtClock, Heat = m.Heat, Muzzle = at, Way = Cw3(dir, 0f), Side = MtArena(p, MtPad + m.Off + new Vector3(0f, 0f, 6.5f)), Seed = id * 31 % 9973 });
            MtJolt(m, p, dir * -1f, 0.16f);
            if (p == game.Me)
                ClipBlow(0f, 0.8f + 0.8f * m.Heat, 0.07f);
            return at;
        }

        void SpFeel(Effect fx, bool mine)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y), id = Mathf.RoundToInt(fx.Radius);
            if (what == Game.CallTailLand)
            {
                Scorch(fx.Pos, fx.Radius);
                ripples.Add(new Ripple { Pos = fx.Pos, Power = fx.Radius / 110f });
                if (mine)
                    ClipBlow(0.05f, 8f, 0.28f);
                return;
            }
            if (!game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p) || !MtFigure(p))
                return;
            var m = MtOf(p);
            V2 way = V2.FromAngle(p.MountAim);
            switch (what)
            {
                case Game.CallTail: m.StingT = KtClock; m.StingIn = id; break;
                case Game.CallTailIn:
                    m.StingT = KtClock - Game.TailRise; m.StingIn = id;
                    MtJolt(m, p, way, 1.1f);
                    if (mine)
                        ClipBlow(0.06f, 8f, 0.25f);
                    break;
                case Game.CallTailOut:
                    m.OutT = KtClock;
                    if (id == 0)
                        break;
                    MtJolt(m, p, way * -1f, 1f);
                    spThrown.Add(new SpThrown { Id = id, T = KtClock });
                    if (mine)
                        ClipBlow(0.04f, 6f, 0.22f);
                    break;
            }
        }

        /// One of its rounds in the air.
        void SpRound(CwPath q, float since, float end, bool glow)
        {
            Vector3 head = q.Points[q.Points.Count - 1];
            Rgba c = CwAmber.Mix(FkFire, q.Heat);
            CwStreak(q.At, since, end, 0.07f, 7f + 3f * q.Heat, c, glow, 6);
            if (since > end + 0.001f || glow)
                return;
            Vector3 d = Cw3(q.Dir, 0f);
            EfBegin(Cw2(head), head.z);
            EfStick(head - d * 9f, head + d * 5f, 2.6f, 1f, CwWhite, CwWhite);
            EfEnd();
        }

        void SpDraw(float now, bool glow)
        {
            spShots.RemoveAll(q => now - q.T > 0.8f || q.T > now);
            foreach (var q in spShots)
            {
                float a = now - q.T, u = a / 0.06f;
                Rgba c = CwAmber.Mix(FkFire, q.Heat);
                if (u < 1f)
                {
                    CwLight(q.Muzzle, 22f + 10f * q.Heat, c, 0.55f * (1f - u), glow);
                    if (!glow)
                    {
                        EfBegin(Cw2(q.Muzzle), q.Muzzle.z);
                        for (int k = 0; k < 5; k++)
                        {
                            Vector3 d = (q.Way + new Vector3(0.4f * EfNoise(q.Seed + k * 3), 0.5f * EfNoise(q.Seed + k * 5), 0.5f * EfNoise(q.Seed + k * 7))).normalized;
                            EfStick(q.Muzzle, q.Muzzle + d * (k == 0 ? 25f : 16f), 6.5f * (1f - u), 0.4f, CwWhite, c.WithAlpha(0.3f));
                        }
                        EfEnd();
                    }
                }
                if (!glow)
                    SpBrass(q, a);
            }
            foreach (var p in game.Players.Values)
            {
                if (!WpReady || !MtFigure(p) || Game.CallingNow(p) != CallingId.ShoulderMinigun)
                    continue;
                var m = MtOf(p);
                CwLight(SpMuzzle(p, m), 20f * m.Heat, FkFire, 0.3f * m.Heat, glow);
                float a = SpSting(m, now) - Game.TailRise;
                if (a < -Game.TailRise || m.OutT >= m.StingT && now - m.OutT > 0.1f || a > Game.TailOut)
                    continue;
                Vector3 to = MtArena(p, SpInto(p, m)), up = SpMuzzle(p, m);
                if (a < 0f)
                {
                    if (!glow)  // (who it's for)
                    {
                        V2 at = Cw2(to); float r = 46f - 24f * KtSoft((a + Game.TailRise) / Game.TailRise);
                        EfBegin(at, 1f); EfDown();
                        Arc(at, r, 2.4f, FkFire.WithAlpha(0.8f), 30);
                        EfUp(); EfEnd();
                    }
                    continue;
                }
                float u = Mathf.Clamp01(a / (Game.TailOut - Game.TailRise));
                CwLight(to, 26f + 22f * u, FkFire, 0.4f + 0.3f * u, glow);
                CwRipple(to, a, 52f, CwAmber, glow);
                int beat = Mathf.FloorToInt(a / 0.05f);
                for (int k = 0; k < 3 && !glow; k++)  // (showers of sparks out of the hole)
                    CwSparks(to, (beat - k) * 1.3f, 1.5f, 9, 230f, a - (beat - k) * 0.05f, 0.24f, CwAmber, (beat - k) * 17, 200f);
                if (glow)
                    continue;
                EfBegin(Cw2(to), to.z);
                float flash = 0.6f + 0.4f * Mathf.Sin(now * 150f);
                EfStick(up, to, 9f * flash, 4f, CwWhite, FkFire.WithAlpha(0.7f));
                EfEnd();
                V2 f = Cw2(to);
                EfBegin(f, 1f); EfDown();
                for (int i = 0; i < 9; i++)
                    Line(f, f + V2.FromAngle(i * 0.7f) * ((18f + 12f * EfNoise(i * 3)) * (0.5f + 0.7f * u)), 2.4f, BtInk.WithAlpha(0.6f));
                EfUp(); EfEnd();
            }
            SpFly(now, glow);
        }

        void SpFly(float now, bool glow)
        {
            spThrown.RemoveAll(q => now - q.T > Game.TailAir + 0.4f || q.T > now);
            foreach (var q in spThrown)
            {
                float a = now - q.T, u = Mathf.Clamp01(a / Game.TailAir);
                if (a <= Game.TailAir && game.Enemies.TryGetValue(q.Id, out var e) && (q.Points.Count == 0 || q.Points[q.Points.Count - 1].w < now))
                    q.Points.Add(new Vector4(e.Disp.X, e.Disp.Y, 22f + 40f * 4f * u * (1f - u), now));
                if (q.Points.Count < 2)
                    continue;
                var path = new CwPath { Start = q.Points[0].w };
                path.Points.AddRange(q.Points);
                float end = q.Points[q.Points.Count - 1].w - path.Start, since = now - path.Start;
                CwStreak(path.At, since, end, 0.18f, 17f, FkFire, glow, 12);
                if (!glow)
                    CwTrail(path.At, since, end, 0.4f, 11f, CwSmoke, 0.35f);
            }
        }

        /// An empty case: out of the gun's side, over and down to the floor, where it rolls and fades.
        void SpBrass(SpShot q, float a)
        {
            float fl = Mathf.Min(a, 0.5f), h = q.Side.z + 120f * a - 420f * a * a, g = q.Seed + 26f * fl;
            Vector3 side = new Vector3(-q.Way.y, q.Way.x, 0f), at = q.Side - q.Way * ((20f + 20f * EfNoise(q.Seed)) * fl) + side * ((58f + 30f * EfNoise(q.Seed + 2)) * fl);
            at.z = Mathf.Max(1.5f, h);
            Vector3 w = new Vector3(Mathf.Cos(g), 0.5f * Mathf.Sin(g * 0.7f), h > 1.5f ? Mathf.Sin(g) : 0f).normalized * 2.4f;
            Rgba c = new Rgba(0.85f, 0.64f, 0.25f).WithAlpha(Mathf.Clamp01((0.8f - a) * 6f));
            EfBegin(Cw2(at), at.z);
            EfStick(at - w, at + w, 1.9f, 1.6f, c, c);
            EfEnd();
        }

        void SpMoment(Effect fx, bool glow)
        {
            if (Mathf.RoundToInt(fx.Pos2.Y) != Game.CallTailLand)
                return;
            FkBoom(new Effect { Pos = fx.Pos, T = fx.T, Radius = fx.Radius }, glow);
            CwRipple(Cw3(fx.Pos, 6f), fx.T, fx.Radius * 1.5f, CwAmber, glow);
            if (!glow)
                CwSparks(Cw3(fx.Pos, 8f), 0f, 3.14f, 16, 300f, fx.T, 0.45f, CwAmber, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, 190f);
        }

        /// The gun on the end of it, and the tail it rides on (MtMachine). `x`, `y`, `z`: the chest's axes.
        void SpMachine(CwMount m, Vector3 pad, Vector3 c, Vector3 x, Vector3 y, Vector3 z, Vector3 w, Vector3 s, Vector3 u)
        {
            Vector3 bow = (pad + c) * 0.5f - x * (10f + 0.15f * m.Off.magnitude) + y * 4f + z * (11f + 0.5f * Mathf.Max(0f, m.Off.magnitude - 20f)), was = pad;
            const int n = 7;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, r = 3.3f - 1.3f * t;
                Vector3 at = Vector3.Lerp(Vector3.Lerp(pad, bow, t), Vector3.Lerp(bow, c, t), t), d = (at - was).normalized, a = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                MtTube(was, at, r * 0.62f, r * 0.55f, MnDark, 8);
                MsBlob((was + at) * 0.5f, d, a, Vector3.Cross(d, a), (at - was).magnitude * 0.42f, r, r, i % 2 == 0 ? MnBright : MnSteel);
                MsBlob(at, d, a, Vector3.Cross(d, a), 1.1f, r * 0.8f, r * 0.8f, CwAmber);
                was = at;
            }
            const float q = 1.5f;
            Vector3 b = c + z * 6.5f;
            Rgba hot = new Rgba(0.34f, 0.36f, 0.41f).Mix(new Rgba(1f, 0.33f, 0.1f), Mathf.Clamp01(m.Heat * 1.5f)).Mix(new Rgba(1f, 0.86f, 0.55f), Mathf.Clamp01(m.Heat * 2f - 1f));
            MtTube(c, b, 2f, 1.7f, MnBright);
            MsBox(b - w * 1.5f, w, s, u, new Vector3(4.6f, 3.3f, 3.1f) * q, 0.7f, MnSteel);
            MsBox(b - w * 2f + s * 7.2f, w, s, u, new Vector3(3f, 1.9f, 2.6f) * q, 0.5f, new Rgba(0.42f, 0.45f, 0.3f));
            for (int k = 0; k < 6; k++)
            {
                float a = k * MathX.Tau / 6f + m.Spin;
                Vector3 d = s * Mathf.Cos(a) * 2.9f + u * Mathf.Sin(a) * 2.9f;
                MtTube(b + d + w * 3f, b + d + w * 19f, 1.1f, 1f, hot, 8, m.Heat < 0.5f);
            }
            MtTube(b + w * 9f, b + w * 10.6f, 4.3f, 4.3f, MnBright);
            MtTube(b + w * 16f, b + w * 17.6f, 4.3f, 4.3f, MnBright);
        }
    }
}
