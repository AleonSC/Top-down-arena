using UnityEngine;

namespace Arena
{
    /// The Flak Mount's Catcher's Mitt in the 3D view (rules: Core/CatchersMitt.cs; the machine and the body under it: MountMoves.cs).
    ///   - Every bullet it catches is pulled out of its way, red going blue, into a ring of lights over the shoulder that turns faster the more there are.
    ///   - Full: the ring draws in, crackling, while the body winds up like a pitcher; then the lot goes out in a fan, each on its own way to somebody (CwPath, SlugMoves.cs).
    public partial class ArenaApp
    {
        sealed class MtLight { public float T; public Vector3 From; public int Slot; }

        const float MtPull = 0.3f;  // s from where it was caught to its place in the ring

        /// Once a frame (MtOf): what the mitt itself is doing.
        void MtMitt(Player p, CwMount m, float now, float dt)
        {
            int have = m.Lights.Count;
            m.Odd = have == p.CallingN || MtWound(m) > 0f || now - m.LetT < 0.5f ? 0f : m.Odd + dt;
            if (m.Odd > 0.5f)  // (seen for the first time, or a message that came late)
            {
                while (m.Lights.Count > p.CallingN)
                    m.Lights.RemoveAt(m.Lights.Count - 1);
                while (m.Lights.Count < p.CallingN)
                    m.Lights.Add(new MtLight { T = now - MtPull, From = m.Hub, Slot = m.Lights.Count });
                m.Odd = 0f;
            }
            float full = Mathf.Clamp01(have / (float)Game.MittHolds), wind = MtWound(m), let = MtLet(m), k = MtJolted(m);
            m.Heat = Mathf.MoveTowards(m.Heat, full, dt * 4f);
            m.TurnPace = 2.6f + 7f * full * full + 12f * wind;
            m.Turn += m.TurnPace * dt;
            m.Spin += (1.5f + 9f * full + 20f * wind) * dt;
            m.Off = new Vector3(m.KickWay.x, m.KickWay.y, 0f) * (2.2f * k) + new Vector3(-15f, 5f, 3f) * wind + new Vector3(15f, -3f, 1f) * let + new Vector3(0f, 0f, 14f * Mathf.Sin(MathX.Pi * Mathf.Clamp01((now - m.LetT) / 0.12f)));
            Vector3 over = m.At + new Vector3(0f, 0f, 20f);
            m.Hub = Vector3.Lerp(m.Hub, over, 1f - Mathf.Exp(-13f * dt));
            if ((m.Hub - over).magnitude > 40f)
                m.Hub = over;
        }

        /// A light's place in the ring, `back` s ago.
        Vector3 MtRing(CwMount m, int slot, float back)
        {
            float a = slot * MathX.Tau / Game.MittHolds + m.Turn - m.TurnPace * back, r = Mathf.Lerp(26f, 15f, MtWound(m));
            return m.Hub + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.75f, Mathf.Sin(a + 0.6f) * 9f);
        }

        /// A light, `t` s after it was caught.
        Vector3 MtWay(CwMount m, MtLight q, float t, float now)
        {
            Vector3 to = MtRing(m, q.Slot, now - q.T - t);
            if (t >= MtPull)
                return to;
            float u = KtSoft(t / MtPull);
            Vector3 d = to - q.From, side = new Vector3(-d.y, d.x, 0f) * (q.Slot % 2 == 0 ? 0.26f : -0.26f);
            return q.From + d * (u * u * 0.6f + u * 0.4f) + side * (4f * u * (1f - u)) + Vector3.forward * (26f * u * (1f - u));
        }

        void MtDraw(Player p, float now, bool glow)
        {
            var m = MtOf(p);
            int have = m.Lights.Count;
            float full = have / (float)Game.MittHolds, wind = MtWound(m);
            foreach (var q in m.Lights)
            {
                float age = now - q.T;
                if (age < 0f)
                    continue;
                Rgba col = MnRed.Mix(MnBlue, KtSoft((age - 0.1f) / 0.22f));
                Vector3 at = MtWay(m, q, age, now);
                if (age < MtPull + 0.1f || !glow)
                    CwStreak(s => MtWay(m, q, s, now), age, age, age < MtPull + 0.1f ? 0.14f : 0.06f + 0.05f * full, age < MtPull ? 7f : 4.5f, col, glow, 7);
                MtOrb(at, 0.8f + 0.2f * wind, col, glow, age < MtPull ? 0.5f : 0.16f);
            }
            if (have == 0)
                return;
            CwLight(m.Hub, 22f + 14f * full, MnBlue, 0.06f + 0.1f * full + 0.2f * wind, glow);
            if (glow || wind <= 0.05f)
                return;
            int beat = Mathf.FloorToInt(now * 24f) * 977;
            EfBegin(Cw2(m.Hub), m.Hub.z);
            for (int i = 0; i < 4; i++)
                EfBolt(m.Hub, MtRing(m, i * 3 % Game.MittHolds, 0f), 1.5f, 4f, MnBlue.WithAlpha(0.55f * wind), CwWhite.WithAlpha(wind), beat + i * 131, 4);
            EfEnd();
        }

        /// A bullet, held: a ball of light with a white heart.
        void MtOrb(Vector3 at, float k, Rgba col, bool glow, float light = 0.4f)
        {
            if (glow)
            {
                CwLight(at, 11f * k, col, light, true);
                return;
            }
            EfBegin(Cw2(at), at.z);
            EfBall(Cw2(at), at.z, 4.6f * k, col, 10);
            EfBall(Cw2(at), at.z + 0.8f, 2.4f * k, CwWhite.Mix(col, 0.2f), 8);
            EfEnd();
        }

        void MtMoment(Effect fx, bool glow)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y), seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
            Vector3 at = Cw3(fx.Pos, 24f);
            switch (what)
            {
                case Game.CallMittCatch:
                    CwRipple(at, fx.T, 20f, MnRed, glow);
                    break;
                case Game.CallMittThrow:
                {
                    Vector3 on = Cw3(V2.FromAngle(fx.Radius), 0f), from = Cw3(fx.Pos, 58f) + on * 12f;
                    CwBlast(from, on, 1f, MnBlue, fx.T, seed, glow);
                    CwRipple(from, fx.T, 78f, MnBlue, glow);
                    CwRipple(from, fx.T - 0.05f, 46f, CwWhite, glow);
                    break;
                }
                case Game.CallMittHit:
                    if (fx.Radius > 0f)
                        FkBoom(new Effect { Pos = fx.Pos, T = fx.T, Radius = fx.Radius }, glow);
                    CwRipple(at, fx.T, 30f, MnBlue, glow);
                    if (!glow)
                        CwSparks(at, 0f, 3.14f, 8, 250f, fx.T, 0.3f, MnBlue, seed);
                    break;
            }
        }

        /// Juice: a new one of them. Every screen moves the body by it.
        void MtFeel(Effect fx, bool mine)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y);
            if (what == Game.CallMittHit || !game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p) || !MtHas(p))
                return;
            var m = MtOf(p);
            switch (what)
            {
                case Game.CallMittCatch:
                    if (m.Lights.Count < Game.MittHolds)
                        m.Lights.Add(new MtLight { T = KtClock, From = Cw3(fx.Pos, 24f), Slot = m.Lights.Count });
                    MtJolt(m, p, (p.Disp - fx.Pos).Normalized(), 0.55f + 0.05f * fx.Radius);
                    break;
                case Game.CallMittWind:
                    m.WindT = KtClock;
                    break;
                case Game.CallMittThrow:
                    m.LetT = KtClock;
                    m.Lights.Clear();
                    if (mine)
                    {
                        ClipBlow(0.05f, 8f, 0.3f);
                        Recoil(V2.FromAngle(fx.Radius), FlakPushPx * 1.3f, FlakPushTime, true);
                    }
                    break;
            }
        }
    }
}
