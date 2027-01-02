using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Slug Breacher's Return to Sender and Both Boots in the 3D view (rules: Core/ReturnToSender.cs; the body and the shared pieces: CallingMoves.cs).
    ///   - Fire: the slug on its real way from one to the next, hotter with each; the gun goes up over the shoulder as it flies home (clip 3: when it's up, click) and comes round like a
    ///     bat (clip 4); the golden one bursts.
    ///   - Alt: a hop, both boots out in front and both barrels between them: a fan of hot slugs, and you thrown back.
    public partial class ArenaApp
    {
        static readonly Rgba SlBlue = new Rgba(0.42f, 0.72f, 1f), SlSteel = new Rgba(0.5f, 0.54f, 0.62f), SlBright = new Rgba(0.86f, 0.9f, 0.96f);
        const string SlUp = "h 0 7 9 23,.09 2 12 28,.2 -7 15 34,.28 -8 15 34|b 0 0 0,.09 40 20,.2 120 34,.28 124 34|g 0 1|l 0 " + CwL0 + "|n 0 6,.09 2,.2 -6,.28 -8|c 0 3,.2 8|w 0 26,.2 62,.28 66|R 0 " + CwR0
            + ",.2 -14 9 0|L 0 " + CwF0;
        static readonly string[] SlBody =
        {
            CwGuard,
            "h 0 7 9 22,.3 " + CwH0 + "|b 0 0 0|g 0 1|l 0 " + CwL0 + "|n 0 8,.3 6|c 0 4,.3 3|w 0 26,.3 24|R 0 " + CwR0 + "|L 0 " + CwF0,
            "h 0 " + CwH0 + ",.07 4 10 18,.16 6 8 30,.44 4 7 26,.5 0 8 24,.69 -2 10 26,.86 8 12 10,1.1 " + CwH0 + "|b 0 0 0,.07 0 -6,.16 0 24,.44 0 6,.5 0 4,.86 20 -24,1.1 0 0|g 0 1|l 0 " + CwL0
                + "|n 0 6,.07 22,.16 -4,.44 -40,.5 -52,.69 -30,.86 30,1.1 6|c 0 3,.07 13,.14 0,.74 0,.86 14,1.1 3|w 0 24,.14 8,.74 8,1.1 24|u .05 0,.24 16,.44 24,.5 24,.69 14,.84 0"
                + "|R 0 " + CwR0 + ",.24 -2 7 6,.42 4 5 18,.5 27 6 26,.64 24 6 22,.84 -8 9 0,1.1 " + CwR0 + "|L 0 " + CwF0 + ",.24 4 -6 8,.42 7 -5 18,.5 28 -5 25,.64 25 -5 21,.84 11 -9 0,1.1 " + CwF0,
            SlUp,
            "h 0 -8 15 34,.05 15 5 26,.14 15 -9 26,.36 8 -12 28,.62 " + CwH0 + "|b 0 124 34,.05 6 0,.14 -74 -4,.36 -96 10,.62 0 0|g 0 1|l 0 " + CwL0 + "|n 0 -8,.05 18,.14 20,.36 12,.62 6|c 0 8,.05 7,.62 3"
                + "|w 0 66,.05 -6,.14 -50,.36 -44,.62 24|y 0 0,.14 -30,.5 0|R 0 -14 9 0,.09 2 11 0,.45 2 11 0,.62 " + CwR0 + "|L 0 " + CwF0,
        };
        const float SlWatch = 300f;  // px: it's that close on its way home when the gun goes up

        /// A slug's real way through the air, for its streak.
        sealed class CwPath
        {
            public readonly List<Vector4> Points = new List<Vector4>();  // (x, y, z, when)
            public float Heat, Start;
            public V2 Dir;
            public bool Gold, Caught, Nail, Pod, Round;  // (Round: a Shoulder Minigun's, ScorpionMoves.cs; Caught: one of the Flak Mount's, MittMoves.cs; Nail: a Railspike's spike, NailMoves.cs; Pod: a Rocket Pod's rocket, CircusMoves.cs)
            public int K; public V2 Dir0; public float Apart = -1f;  // (a rocket: its place in the plait, the way that went, s till it parted)
            public int Owner;

            public Vector3 At(float since)
            {
                float t = Start + since;
                int i = Points.Count - 1;
                while (i > 0 && Points[i - 1].w > t)
                    i--;
                if (i == 0)
                    return Points[0];
                Vector4 a = Points[i - 1], b = Points[i];
                return Vector3.Lerp(a, b, b.w - a.w < 0.0001f ? 1f : Mathf.Clamp01((t - a.w) / (b.w - a.w)));
            }
        }
        readonly Dictionary<int, CwPath> slPaths = new Dictionary<int, CwPath>();
        readonly List<int> slGone = new List<int>();
        float slTracked = -1f;

        static Rgba SlHot(CwPath q) => q.Gold ? CwAmber.Mix(FkFire, 0.35f) : SlBlue.Mix(CwAmber, q.Heat);

        /// Once a frame: where each of them is now.
        void SlTrack(float now)
        {
            if (slTracked == now)
                return;
            if (now < slTracked || now - slTracked > 0.5f)
                slPaths.Clear();
            slTracked = now;
            foreach (var b in game.Bullets.Values)
            {
                if (b.Kind != Defs.SlugRound && b.Kind != Defs.CaughtShot && b.Kind != Defs.RailSpikeShot && b.Kind != Defs.PodRocket && b.Kind != Defs.MinigunRound)
                    continue;
                V2 dir = b.Vel.Normalized();
                Vector3 at = Cw3(b.Pos, 24f);
                if (!slPaths.TryGetValue(b.Id, out var q))
                {
                    slPaths[b.Id] = q = new CwPath { Start = now, Dir = dir, Gold = b.Full, Owner = b.Owner, Heat = b.Full ? 1f : 0f, Caught = b.Kind == Defs.CaughtShot, Nail = b.Kind == Defs.RailSpikeShot, Pod = b.Kind == Defs.PodRocket, Round = b.Kind == Defs.MinigunRound, K = b.Id % 6, Dir0 = dir };
                    if (q.Round && game.Players.TryGetValue(b.Owner, out var gunner) && MtFigure(gunner))
                    {
                        Vector3 from = SpFired(gunner, dir, b.Id);
                        q.Heat = MtOf(gunner).Heat;
                        q.Points.Add(new Vector4(from.x, from.y, from.z, now));
                    }
                    else if (q.Caught && cwMounts.TryGetValue(b.Owner, out var mt) && mt.Hub.sqrMagnitude > 0.01f)
                        q.Points.Add(new Vector4(mt.Hub.x, mt.Hub.y, mt.Hub.z, now));
                    else if (!q.Round && (!b.Full || q.Nail) && cwStates.TryGetValue(unchecked(b.Owner + pwSalt), out var s) && s.Shots.Count > 0 && now - s.Shots[s.Shots.Count - 1].T < 0.2f)
                        q.Points.Add(new Vector4(s.Shots[s.Shots.Count - 1].Muzzle.x, s.Shots[s.Shots.Count - 1].Muzzle.y, s.Shots[s.Shots.Count - 1].Muzzle.z, now));
                }
                if (!q.Caught && !q.Round && dir.Dot(q.Dir) < 0.94f)  // (it has bounced)
                    q.Heat = Mathf.Min(1f, q.Heat + 0.3f);
                if (q.Pod && q.Apart < 0f && (dir.Dot(q.Dir0) < 0.9995f || now - q.Start > Game.PodTogether))
                    q.Apart = now - q.Start;
                q.Dir = dir;
                if (q.Points.Count > 0 && now - q.Start < (q.Caught ? 0.2f : 0.05f))
                    at = Vector3.Lerp(q.Points[0], at, (now - q.Start) / (q.Caught ? 0.2f : 0.05f));  // (out of the barrel, not out of the body)
                q.Points.Add(new Vector4(at.x, at.y, at.z, now));
                if (q.Points.Count > 90)
                    q.Points.RemoveAt(0);
            }
            slGone.Clear();
            foreach (var kv in slPaths)
                if (now - kv.Value.Points[kv.Value.Points.Count - 1].w > 0.4f)
                    slGone.Add(kv.Key);
            foreach (int id in slGone)
                slPaths.Remove(id);
        }

        void SlDraw(float now, bool glow)
        {
            SlTrack(now);
            foreach (var q in slPaths.Values)
            {
                var last = q.Points[q.Points.Count - 1];
                float end = last.w - q.Start, since = now - q.Start;
                if (q.Nail)
                {
                    NlShot(q, since, end, glow);
                    continue;
                }
                if (q.Round)
                {
                    SpRound(q, since, end, glow);
                    continue;
                }
                if (q.Pod)
                {
                    PdShot(q, since, end, glow);
                    continue;
                }
                Rgba hot = SlHot(q);
                if (q.Caught)
                {
                    float apart = Mathf.Clamp01((since - 0.06f) / 0.16f);  // (their lights come up as they spread: all in one place they'd be a white ball)
                    if (!glow || apart > 0.5f)
                        CwStreak(q.At, since, end, 0.13f, 9f, MnBlue, glow, 12);
                    if (since <= end + 0.001f)
                        MtOrb(last, 1.15f, MnBlue, glow, 0.4f * apart);
                    continue;
                }
                if (!glow && q.Heat > 0.2f)
                    CwTrail(q.At, since, end, 0.3f, 4f + 4f * q.Heat, CwSmoke, 0.28f * q.Heat);
                CwStreak(q.At, since, end, 0.1f + 0.1f * q.Heat, 13f + 12f * q.Heat, hot, glow, 14);
                if (since <= end + 0.001f)
                    SlSlug(last, new Vector3(q.Dir.X, q.Dir.Y, 0f), 1.2f + (q.Gold ? 0.8f : 0.45f * q.Heat), hot, glow);
            }
        }

        /// The slug: a fat steel round, its band as hot as it is.
        void SlSlug(Vector3 p, Vector3 d, float k, Rgba hot, bool glow)
        {
            if (glow)
            {
                CwLight(p, 20f * k, hot, 0.65f, true);
                return;
            }
            EfBegin(Cw2(p), p.z);
            EfBar(p - d * (9f * k), p - d * (34f * k), 6f * k, 0.3f, hot, hot.WithAlpha(0f));
            EfBar(p - d * (9f * k), p + d * (4f * k), 8.4f * k, 8.4f * k, SlSteel, SlBright);
            EfBar(p + d * (4f * k), p + d * (11f * k), 8.2f * k, 1.6f * k, SlBright, CwWhite);
            EfBar(p - d * (6f * k), p - d * (3f * k), 9.4f * k, 9.4f * k, hot, hot);
            EfEnd();
        }

        /// Juice: a swing at it, or the two have met.
        void SlSwung(Effect fx)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y);
            if (!game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p) || !CwHas(p) || p.Weapon.Id != WeaponId.SlugBreacher)
                return;
            if (what == Game.CallSlugSwing && game.SlugComing(p, Game.SlugMeets(p)))
                return;  // (it's on its way into the swing: that one plays as they meet)
            CwGo(CwOf(p), 4, 0f, KtClock, 0.03f);
        }

        void SlMoment(Effect fx, bool glow)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y), seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
            Vector3 at = Cw3(fx.Pos, 24f);
            switch (what)
            {
                case Game.CallSlugHit:
                {
                    Rgba hot = SlBlue.Mix(CwAmber, Mathf.Clamp01(fx.Radius * 0.3f));
                    CwRipple(at, fx.T, 22f + 11f * fx.Radius, hot, glow);
                    if (!glow)
                        CwSparks(at, 0f, 3.14f, 9, 260f, fx.T, 0.3f, hot, seed);
                    break;
                }
                case Game.CallSlugCaught:
                    CwLight(at, 22f, SlBlue, 0.7f * (1f - fx.T / 0.2f), glow);
                    break;
                case Game.CallSlugBatted:
                    CwRipple(at, fx.T, 76f, CwAmber, glow);
                    CwRipple(at, fx.T - 0.05f, 46f, CwWhite, glow);
                    CwLight(at, 34f, CwAmber, 0.7f * (1f - fx.T / 0.14f), glow);
                    if (!glow)
                        CwSparks(at, fx.Radius, 0.7f, 22, 480f, fx.T, 0.36f, CwAmber, seed, 120f);
                    break;
                case Game.CallSlugBoom:
                    FkBoom(new Effect { Pos = fx.Pos, T = fx.T, Radius = fx.Radius }, glow);
                    if (!glow)
                        CwSparks(Cw3(fx.Pos, 12f), 0f, 3.14f, 16, 300f, fx.T, 0.5f, CwAmber, seed, 190f);
                    break;
                case Game.CallBoots:
                    SlBoots(fx, seed, glow);
                    break;
            }
        }

        /// Both barrels between the boots: a fan of hot slugs, and its light on the floor.
        void SlBoots(Effect fx, int seed, bool glow)
        {
            float t = fx.T, dir = fx.Radius, reach = Game.BootR;
            Vector3 on = Cw3(V2.FromAngle(dir), 0f), side = Cw3(V2.FromAngle(dir + MathX.Pi / 2f), 0f), from = Cw3(fx.Pos, 32f) + on * 34f;
            for (int k = -1; k <= 1; k += 2)
                CwBlast(from + side * (4f * k), on, 1.1f, CwAmber, t, seed + k * 50, glow);
            CwRipple(from + on * 22f, t, 70f, CwAmber, glow);
            const float fly = 0.3f;
            if (t < fly)
                for (int i = -4; i <= 4; i++)
                {
                    Vector3 d = Cw3(V2.FromAngle(dir + i * Game.BootHalf / 4.4f), 0f);
                    CwFly way = s => from + d * ((reach - 34f) * Mathf.Pow(Mathf.Clamp01(s / fly), 0.75f)) - Vector3.forward * (18f * Mathf.Clamp01(s / fly));
                    CwStreak(way, t, fly, 0.1f, 10f, FkFire, glow);
                    if (i % 2 == 0 && t < fly)
                        SlSlug(way(t), d, 0.9f, CwAmber, glow);
                }
            float fade = 1f - t / 0.7f;
            if (glow || fade <= 0f)
                return;
            EfBegin(fx.Pos, 1f); EfDown();
            for (int i = -2; i <= 2; i++)
            {
                V2 d = V2.FromAngle(dir + i * Game.BootHalf / 2.4f);
                Line(fx.Pos + d * 46f, fx.Pos + d * (46f + (reach - 46f) * KnUp(Mathf.Clamp01(t / fly))), 15f, FkFire.WithAlpha(0.2f * fade));
            }
            EfUp(); EfEnd();
        }

        void SlFeel(Effect fx, bool mine)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y);
            if (what == Game.CallSlugSwing || what == Game.CallSlugBatted)
                SlSwung(fx);
            if (what == Game.CallSlugBoom)
            {
                Scorch(fx.Pos, fx.Radius * 1.2f);
                ripples.Add(new Ripple { Pos = fx.Pos, Power = fx.Radius / 110f });
            }
            if (!mine)
                return;
            switch (what)
            {
                case Game.CallSlugHit: ClipBlow(0.02f + 0.008f * fx.Radius, 2f + fx.Radius, 0.2f); break;
                case Game.CallSlugBatted: ClipBlow(0.1f, 9f, 0.3f); break;
                case Game.CallSlugBoom: ClipBlow(0.05f, 8f, 0.3f); break;
                case Game.CallBoots: ClipBlow(0.11f, 13f, 0.35f); Recoil(V2.FromAngle(fx.Radius), FlakPushPx * 2.2f, FlakPushTime * 1.3f, true); break;
            }
        }
    }
}
