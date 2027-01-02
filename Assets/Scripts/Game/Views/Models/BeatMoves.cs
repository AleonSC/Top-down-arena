using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Defib Cannon's Heartbeat and CLEAR! in the 3D view (rules: Core/DefibCannon.cs; the body and the shared pieces: CallingMoves.cs).
    ///   - Fire: a heart monitor's line across the floor: flat, and the spike at every body it has met, green at an ally.
    ///   - Alt: the gun slung on its back, the paddles on their leads, rubbed till they spark; up, and both into the floor: a dome of lightning.
    public partial class ArenaApp
    {
        static readonly Rgba BtCyan = new Rgba(0.35f, 0.95f, 1f), BtGreen = new Rgba(0.4f, 1f, 0.62f), BtInk = new Rgba(0.03f, 0.03f, 0.05f);
        static readonly string[] BtBody =
        {
            CwGuard,
            "h 0 9 8 23,.35 " + CwH0 + "|b 0 0 5,.35 0 0|g 0 1|l 0 " + CwL0 + "|n 0 14,.35 6|c 0 9,.35 3|w 0 10,.35 24|R 0 -12 9 0,.3 -12 9 0,.45 " + CwR0 + "|L 0 17 -9 0,.3 17 -9 0,.45 " + CwF0,
            "h 0 2 13 22,.11 -4 13 16,.24 11 5 26,.34 15 5 27,.4 11 5 28,.46 16 5 27,.53 11 5 28,.59 15 5 27,.7 4 12 46,.77 4 12 47,.82 16 8 4,1.06 16 8 4,1.17 4 12 16,1.28 2 12 20,1.41 " + CwH0
                + "|b 0 0 0,.11 60 40,1.2 50 30,1.41 0 0|g 0 1,.06 0,1.28 0,1.39 1"
                + "|l 0 14 -8 25,.11 -4 -13 16,.24 15 -5 26,.34 11 -5 28,.4 16 -5 27,.46 11 -5 28,.53 16 -5 27,.59 12 -5 28,.7 4 -12 46,.77 4 -12 47,.82 16 -8 4,1.06 16 -8 4,1.2 8 -10 20,1.36 " + CwL0
                + "|n 0 6,.16 2,.59 10,.72 -14,.77 -16,.82 44,1.06 42,1.23 4,1.44 6|c 0 3,.59 4,.72 0,.77 0,.82 17,1.06 17,1.23 4,1.44 3|w 0 24,.16 0,1.2 0,1.41 24|u .62 0,.74 9,.78 7,.82 0"
                + "|R 0 -12 9 0,.16 -6 9 0,.66 -6 9 0,.75 -4 8 8,.82 -6 11 0,1.28 -6 11 0,1.41 " + CwR0 + "|L 0 " + CwF0 + ",.16 4 -8 0,.66 4 -8 0,.75 4 -7 8,.82 8 -11 0,1.28 8 -11 0,1.41 " + CwF0,
        };

        static bool BtBare(float t) => t > Game.ClearDraw && t < Game.ClearBack;

        /// A beat on its way, and for a moment after.
        sealed class BtLine
        {
            public V2 From, Dir;
            public float Start, Seen, Head;
            public bool Full;
            public readonly List<Vector2> Bodies = new List<Vector2>();  // (how far along; 1 an ally, 0 an enemy)
        }
        readonly Dictionary<int, BtLine> btLines = new Dictionary<int, BtLine>();
        float btTracked = -1f;

        /// Once a frame: where each of them is, and whom it has passed.
        void BtTrack(float now)
        {
            if (btTracked == now)
                return;
            if (now < btTracked || now - btTracked > 0.5f)
                btLines.Clear();
            btTracked = now;
            foreach (var b in game.Bullets.Values)
            {
                if (b.Kind != Defs.DefibBolt)
                    continue;
                if (!btLines.TryGetValue(b.Id, out var q))
                {
                    btLines[b.Id] = q = new BtLine { From = b.Pos, Dir = b.Vel.Normalized(), Start = now, Full = b.Full };
                    if (cwStates.TryGetValue(unchecked(b.Owner + pwSalt), out var s) && s.Shots.Count > 0)
                        q.From = Cw2(s.Shots[s.Shots.Count - 1].Muzzle);
                }
                float head = Mathf.Max(q.Head, (b.Pos - q.From).Dot(q.Dir));
                foreach (var e in game.Enemies.Values)
                    BtMeets(q, e.Disp, e.Radius + b.Radius, head, 0f);
                foreach (var p in game.Players.Values)
                    if (p.Id != b.Owner)
                        BtMeets(q, p.Disp, p.Def.HitR + b.Radius + 10f, head, 1f);
                q.Head = head; q.Seen = now;
            }
            slGone.Clear();
            foreach (var kv in btLines)
                if (now - kv.Value.Seen > 0.6f)
                    slGone.Add(kv.Key);
            foreach (int id in slGone)
                btLines.Remove(id);
        }

        static void BtMeets(BtLine q, V2 at, float r, float head, float ally)
        {
            V2 d = at - q.From;
            float along = d.Dot(q.Dir), off = Mathf.Abs(d.X * q.Dir.Y - d.Y * q.Dir.X);
            if (off < r && along > q.Head - 1f && along <= head)
                q.Bodies.Add(new Vector2(along, ally));
        }

        /// How high the line is, `x` px along it: as on a heart monitor.
        static float BtHigh(BtLine q, float x, float k)
        {
            float z = 0f;
            foreach (var b in q.Bodies)
            {
                float u = (x - b.x) / 16f;
                if (u < -1f || u > 1f)
                    continue;
                z += k * (u < -0.55f ? 10f * Mathf.Sin((u + 1f) / 0.45f * MathX.Pi) : u < -0.25f ? -12f * (u + 0.55f) / 0.3f : u < 0.05f ? -12f + 66f * (u + 0.25f) / 0.3f
                    : u < 0.35f ? 54f - 72f * (u - 0.05f) / 0.3f : u < 0.65f ? -18f * (1f - (u - 0.35f) / 0.3f) : 0f);
            }
            return Mathf.Max(3f, 23f + z);
        }

        void BtDraw(float now, bool glow)
        {
            BtTrack(now);
            foreach (var q in btLines.Values)
            {
                float k = q.Full ? 1.5f : 0.75f, fade = 1f - KtSoft((now - q.Start - 0.28f) / 0.5f), w = 3f + 2.4f * k;
                if (fade <= 0f)
                    continue;
                Vector3 was = Cw3(q.From, BtHigh(q, 0f, k));
                EfBegin(Cw2(was), was.z);
                for (float d = 5f; d <= q.Head; d += 5f)
                {
                    Vector3 at = Cw3(q.From + q.Dir * d, BtHigh(q, d, k));
                    float hot = Mathf.Clamp01(1f - (q.Head - d) / 130f);
                    Rgba c = BtCyan;
                    foreach (var b in q.Bodies)
                        if (b.y > 0.5f && Mathf.Abs(d - b.x) < 26f)
                            c = BtGreen;
                    if (glow)
                    {
                        if ((int)d % 15 == 0)
                            EfPuff(Cw2(at), at.z, 9f + 5f * k, c.WithAlpha(0.2f * fade));
                    }
                    else
                    {
                        float a = (0.4f + 0.55f * hot) * fade;
                        EfStick(was, at, w, w, c.WithAlpha(a), c.WithAlpha(a));
                        EfStick(was, at, w * 0.42f, w * 0.42f, CwWhite.WithAlpha(fade), CwWhite.WithAlpha(fade));
                    }
                    was = at;
                }
                EfEnd();
                if (now - q.Seen < 0.03f)
                {
                    CwLight(was, 22f + 12f * k, BtCyan, 0.6f, glow);
                    if (!glow)
                        CwPuff(was, 4f + 2.5f * k, CwWhite);
                }
                if (!glow)
                {
                    EfBegin(q.From, 1f); EfDown();
                    Line(q.From, q.From + q.Dir * q.Head, 9f + 12f * k, BtCyan.WithAlpha(0.16f * fade));
                    EfUp(); EfEnd();
                }
                if (!q.Full)
                    continue;
                foreach (var b in q.Bodies)  // (a full one crawls over whoever it has met)
                {
                    float a = now - q.Start - b.x / Game.BeatSpeed;
                    Vector3 at = Cw3(q.From + q.Dir * b.x, 4f);
                    if (a > 0f && a < 0.4f)
                        for (int j = 0; j < 2; j++)
                            BtZap(at + new Vector3(0f, 0f, 42f), at + new Vector3(16f * EfNoise((int)b.x + j), 0f, 0f), 1.6f, b.y > 0.5f ? BtGreen : BtCyan, 1f - a / 0.4f, (int)b.x + j, glow);
                }
            }
        }

        /// Lightning from a to b, another shape every 1/24 s.
        void BtZap(Vector3 a, Vector3 b, float w, Rgba col, float alpha, int seed, bool glow)
        {
            if (alpha <= 0.02f)
                return;
            float len = (b - a).magnitude, jag = Mathf.Clamp(len * 0.11f, 3f, 18f);
            Vector3 mid = (a + b) * 0.5f;
            if (glow)
            {
                CwLight(mid, 8f + len * 0.25f, col, 0.18f * alpha, true);
                return;
            }
            int shape = seed * 131 + Mathf.FloorToInt(KtClock * 24f) * 977;
            EfBegin(Cw2(mid), mid.z);
            EfBolt(a, b, w, jag, col.WithAlpha(0.55f * alpha), CwWhite.Mix(col, 0.15f).WithAlpha(alpha), shape, Mathf.Clamp((int)(len / 16f), 3, 12));
            if (len > 60f)
                EfBolt(a, b, w * 0.45f, jag * 1.7f, col.WithAlpha(0.3f * alpha), col.WithAlpha(0.8f * alpha), shape + 51, Mathf.Clamp((int)(len / 14f), 3, 12));
            EfEnd();
        }

        /// How charged the paddles are, `t` s into the Alt.
        static float BtLit(float t) => OaS(t, Game.ClearRub, Game.ClearSlam) * (1f - OaS(t, Game.ClearSlam + 0.1f, Game.ClearBack));

        /// With the figure (CwSoldier): the gun on its back, a paddle in each fist on its curly lead.
        void BtPaddles(Vector3 rh, Vector3 lh, Vector3 sr, Vector3 sl, float t)
        {
            if ((sl - sr).sqrMagnitude < 1f)
            {
                sr = new Vector3(0f, -8f, 27f); sl = new Vector3(0f, 8f, 27f);
            }
            Vector3 neck = (sr + sl) * 0.5f, across = (sl - sr).normalized, spine = (neck - new Vector3(0f, 0f, 14f)).normalized, ahead = Vector3.Cross(across, spine).normalized;
            if (ahead.x < 0f)
                ahead = -ahead;
            Vector3 sling = (spine * 0.8f + across * 0.6f).normalized, mid = neck - spine * 7f - ahead * 12f;  // (slung across its pack, and bending with it)
            OaPart("DefibCannon", mid - sling * (13f * SdK), sling, -ahead, SdK, 1f);
            bool rubs = t > 0.2f && t < 0.66f;  // (face to face; else faces down)
            Rgba face = new Rgba(0.12f, 0.5f, 0.56f).Mix(CwWhite.Mix(BtCyan, 0.6f), BtLit(t));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 p = (s > 0 ? rh : lh) + new Vector3(2f, 0f, 1f), n = rubs ? new Vector3(0f, -s, 0f) : Vector3.back, x = Vector3.right, y = Vector3.Cross(n, x);
                MsBox(p + n * 2f, x, y, n, new Vector3(8f, 6f, 1.8f), 0.8f, MnSteel);
                MsBox(p + n * 4.5f, x, y, n, new Vector3(6.4f, 4.6f, 0.9f), 0.5f, face);
                Vector3 back = mid + sling * (10f * s), was = back;
                for (int i = 1; i <= 12; i++)
                {
                    float u = i / 12f, hang = 4f * u * (1f - u);
                    Vector3 q = Vector3.Lerp(back, p, u) + new Vector3(0f, s * 8f * hang, -5f * hang + 2f * Mathf.Sin(i * 2.1f) * hang);
                    MtTube(was, q, 1.1f, 1.1f, MnDark, 6);
                    was = q;
                }
            }
        }

        /// In the air round them: sparks between the paddles as they rub, an arc from one to the other on the way down.
        void BtAlt(Player p, CwState s, bool glow)
        {
            float t = s.T, u = p.Def.BodyR / 18f * MsHeroU;
            if (!BtBare(t))
                return;
            var v = s.K.Now;
            Vector3 r = TgArena(p, TgPx(v, KtV(v, KtHand) + new Vector3(2f, 0f, 1f), u)), l = TgArena(p, TgPx(v, KtV(v, KtLeft) + new Vector3(2f, 0f, 1f), u)), mid = (r + l) * 0.5f;
            float lit = BtLit(t);
            if (t < Game.ClearSlam + 0.25f)
            {
                CwLight(r, 15f + 12f * lit, BtCyan, 0.2f + 0.4f * lit, glow); CwLight(l, 15f + 12f * lit, BtCyan, 0.2f + 0.4f * lit, glow);
            }
            if (t > Game.ClearRub && t < 0.66f)
            {
                int beat = Mathf.FloorToInt(KtClock * 20f);
                for (int i = 0; i < 4; i++)
                    BtZap(mid, mid + Cw3(V2.FromAngle(i * 1.7f + beat) * 20f, 10f * EfNoise(i + beat)), 1.5f, BtCyan, 0.9f, i, glow);
                if (!glow)
                    CwSparks(mid, 0f, 3.1f, 10, 150f, MathX.Fmod(t, 0.1f), 0.12f, BtCyan, beat * 3, 120f);
            }
            if (t >= 0.62f && t < Game.ClearSlam)
            {
                BtZap(r, l, 2.6f, BtCyan, 1f, 3, glow);
                BtZap(r, l, 1.6f, BtCyan, 1f, 9, glow);
            }
        }

        void BtMoment(Effect fx, bool glow)
        {
            float t = fx.T;
            if (Mathf.RoundToInt(fx.Pos2.Y) == Game.CallBeatHeal)
            {
                CwRipple(Cw3(fx.Pos, 24f), t, fx.Radius, BtGreen, glow);
                return;
            }
            Vector3 c = Cw3(fx.Pos, 5f);
            BtDome(c, fx.Radius, t, glow);
            foreach (var e in game.Enemies.Values)
                if (t < 0.45f && e.Disp.DistanceTo(fx.Pos) < fx.Radius + 110f && !e.Spawning)
                    BtZap(c, Cw3(e.Disp, 24f), 2.4f, BtCyan, 1f - t / 0.45f, e.Id, glow);
            foreach (var p in game.Players.Values)
                if (t < 0.6f && Mathf.RoundToInt(fx.Pos2.X) != p.Id && p.Disp.DistanceTo(fx.Pos) < fx.Radius)
                    BtZap(c, Cw3(p.Disp, 24f), 2f, BtGreen, 1f - t / 0.6f, 700 + p.Id, glow);
            float fade = 1f - KtSoft((t - 0.2f) / 0.8f);
            if (glow || fade <= 0f)
                return;
            EfBegin(fx.Pos, 1f); EfDown();
            FanGradient(fx.Pos, fx.Radius * 0.9f, BtCyan.WithAlpha(0.3f * fade), BtCyan.WithAlpha(0f), 32);
            for (int i = 0; i < 11; i++)  // (the floor cracked, and lit from under)
            {
                V2 was = fx.Pos;
                for (int k = 1; k <= 6; k++)
                {
                    V2 q = fx.Pos + V2.FromAngle(i * 0.571f + 0.22f * EfNoise(i * 9 + k)) * (fx.Radius / 7f * k * Mathf.Min(1f, t * 9f));
                    Line(was, q, 2.6f, BtInk.WithAlpha(0.6f * fade));
                    Line(was, q, 1.2f, BtCyan.WithAlpha(fade));
                    was = q;
                }
            }
            EfUp(); EfEnd();
        }

        /// A dome of lightning thrown up round `c`.
        void BtDome(Vector3 c, float r, float age, bool glow)
        {
            float u = age / 0.75f;
            if (u < 0f || u >= 1f)
                return;
            float q = r * KnUp(Mathf.Clamp01(u * 2.2f)), al = (1f - u) * (1f - u);
            if (glow)
            {
                CwLight(c + new Vector3(0f, 0f, 20f), r * 0.7f, BtCyan, 0.35f * al, true);
                return;
            }
            EfBegin(Cw2(c), c.z);
            EfWave(Cw2(c), q, 26f * al + 4f, BtCyan.WithAlpha(0.8f * al));
            EfWave(Cw2(c), q * 0.97f, 10f * al + 2f, CwWhite.WithAlpha(al));
            for (int k = 1; k <= 3; k++)
            {
                float e = k * 0.4f, rr = q * Mathf.Cos(e), z = q * 0.72f * Mathf.Sin(e);
                Vector3 was = c + new Vector3(rr, 0f, z);
                for (int i = 1; i <= 30; i++)
                {
                    float g = i * MathX.Tau / 30f;
                    Vector3 p = c + new Vector3(Mathf.Cos(g) * rr, Mathf.Sin(g) * rr, z);
                    EfStick(was, p, 3f, 3f, BtCyan.WithAlpha(0.5f * al), BtCyan.WithAlpha(0.5f * al));
                    was = p;
                }
            }
            for (int i = 0; i < 9; i++)
            {
                float g = i * MathX.Tau / 9f + 0.3f;
                Vector3 was = c + new Vector3(Mathf.Cos(g) * q, Mathf.Sin(g) * q, 2f);
                for (int k = 1; k <= 6; k++)
                {
                    float e = k * 0.26f + 0.02f;
                    Vector3 p = c + new Vector3(Mathf.Cos(g) * q * Mathf.Cos(e), Mathf.Sin(g) * q * Mathf.Cos(e), q * 0.72f * Mathf.Sin(e));
                    EfStick(was, p, 3.4f, 3f, BtCyan.WithAlpha(0.65f * al), BtCyan.WithAlpha(0.5f * al));
                    EfStick(was, p, 1.2f, 1.2f, CwWhite.WithAlpha(0.9f * al), CwWhite.WithAlpha(0.7f * al));
                    was = p;
                }
            }
            EfEnd();
        }

        void BtFeel(Effect fx, bool mine)
        {
            if (Mathf.RoundToInt(fx.Pos2.Y) != Game.CallClear)
                return;
            ripples.Add(new Ripple { Pos = fx.Pos, Power = fx.Radius / 110f });
            if (mine)
                ClipBlow(0.13f, 13f, 0.35f);
        }
    }
}
