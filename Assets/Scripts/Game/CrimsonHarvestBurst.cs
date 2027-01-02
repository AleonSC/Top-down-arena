using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Crimson Harvest in the 3D view: Bloodburst (Docs/CrimsonHarvestLooks.md; the rules and times: Core/CrimsonHarvest.cs; the other views: CrimsonHarvestLook.cs).
    ///   - The rip: a thick artery out of everyone, lumps of blood running up it, dripping. It goes on to its end if they die of it.
    ///   - The ball: a heaving drop of liquid over its owner, arches thrown off it, a heartbeat in the hold, strings of it running down into a pool under them.
    ///   - The throw: it stretches and streams out behind. It lands as a wave that rolls out to the edge of the blast, a crown, a column; a pool is left that dries up.
    /// Each cast and each throw is a VbShow (BloodBlastFxLook.cs), which VbFloor and VbDraw3D draw. CbCastOf starts a cast's (from DrawHarvest), CbSee a throw's (HmSee);
    /// CbTick, once a frame, does what happens once: the kick and the blood out of whoever it hits, a ball lost, casts that are over.
    /// The solids (CbPut: faces sorted far to near) are in the lower half.
    public partial class ArenaApp
    {
        sealed class CbTear { public int Id; public float Start, W; public V2 At; }

        sealed class CbCast
        {
            public VbShow Show;
            public int Id;
            public float R, Blood, Lost;  // (R: the ball's, catching up with the blood in it; Lost: s since it was last up)
            public V2 At;
            public readonly List<CbTear> Tears = new List<CbTear>();
        }

        sealed class CbThrown { public VbShow Show; public Effect Fx; public bool Landed; }

        readonly Dictionary<int, CbCast> cbCasts = new Dictionary<int, CbCast>();
        readonly List<CbThrown> cbThrown = new List<CbThrown>();
        readonly List<int> cbGone = new List<int>();

        const float CbPoolR = 62f, CbWave = 0.78f, CbStain = 4.5f;  // the pool under its owner, px; how long the wave rolls and the pool lies, s

        // --- What is up -------------------------------------------------------------------------------------------------------------------

        static Vector3 CbV(V2 p, float z) => new Vector3(p.X, p.Y, z);

        /// How high its middle hangs: clear of its owner's head, however big it gets.
        static float CbHigh(float R) => Mathf.Max(Game.HarvestLift + 24f, 52f + 0.94f * R);

        /// Whose cast it is: null once the ball is no longer up.
        Player CbOwner(CbCast c)
        {
            var p = BlbOwner(c.Id);
            return p != null && !p.Downed && Game.HarvestActive(p) ? p : null;
        }

        /// A player's cast as this screen shows it, from DrawHarvest. Its clock runs by itself between the host's words (a guest hears it only now and then).
        void CbCastOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            float el = p.HarvestClock;
            if (!cbCasts.TryGetValue(key, out var c) || c.Show.End < 0f || el < KtClock - c.Show.At - 1f)
            {
                if (c != null)
                    c.Show.End = -1f;
                var s = vbNew = new VbShow { Salt = pwSalt, At = KtClock - el, Seed = p.Id * 31 + 5, Here = VbFrame.Plain };
                cbCasts[key] = c = new CbCast { Show = s, Id = p.Id };
                vbPin = VbFree;
                vbReach = 1f;
                var me = c;
                VbAdd(s.Floor, 0f, 99f, glow => CbCastFloor(me));
                VbAdd(s.Air, 0f, 99f, glow => CbCastAir(me, glow));
                vbShows.Add(s);
            }
            if (Mathf.Abs(KtClock - c.Show.At - el) > 0.2f)
                c.Show.At = KtClock - el;
            el = KtClock - c.Show.At;
            c.Lost = 0f;
            c.At = p.Disp;
            c.Blood = p.HarvestBlood;
            c.R += (Game.HarvestBallR(c.Blood) * VbS(el, 0f, 0.4f) - c.R) * Mathf.Min(1f, 9f * Time.deltaTime);
            foreach (var e in game.Enemies.Values)
            {
                if (e.SpawnT > 0f || e.Hp <= 0f)
                    continue;
                var tear = c.Tears.Find(q => q.Id == e.Id);
                if (tear != null)
                    tear.At = e.Disp;
                else if (el < Game.HarvestRip - 0.6f && el >= Game.HarvestStart(e.Pos.DistanceTo(p.Disp + new V2(0f, -Game.HarvestLift)), e.Id))
                    CbTearOut(c, e, el);
            }
            if (Game.HarvestHolding(p))
                IndClock(p.Disp, Game.HarvestBallR(c.Blood) + 22f, 6f, HvAmber.WithAlpha(0.95f), Mathf.Clamp01(Game.HarvestLeft(p) / Mathf.Max(0.1f, p.HarvestHold)), 48);
        }

        /// A throw (HmSee, before anything of it is drawn, so the ball is never gone for a frame).
        void CbSee(Effect fx)
        {
            if (cbThrown.Exists(q => q.Fx == fx))
                return;
            var s = vbNew = new VbShow { Salt = pwSalt, At = KtClock - fx.T, Seed = (int)Mathf.Abs(fx.Pos2.X * 3f + fx.Pos2.Y * 7f) % 997, Here = VbFrame.Plain };
            var b = new CbThrown { Show = s, Fx = fx, Landed = fx.T > Game.HarvestThrowT + 0.3f };
            vbPin = VbFree;
            vbReach = 1f;
            CbLay(b);
            cbThrown.Add(b);
            vbShows.Add(s);
        }

        /// Once a frame (Juice.cs).
        void CbTick()
        {
            if (cbCasts.Count == 0 && cbThrown.Count == 0)
                return;
            for (int i = cbThrown.Count - 1; i >= 0; i--)
            {
                var b = cbThrown[i];
                float t = KtClock - b.Show.At;
                if (t > b.Show.End || t < -0.5f)
                    cbThrown.RemoveAt(i);
                else if (!b.Landed && t >= Game.HarvestThrowT)
                {
                    b.Landed = true;
                    if (b.Show.Salt == pwSalt)
                        CbLand(b);
                }
            }
            cbGone.Clear();
            foreach (var k in cbCasts)
            {
                var c = k.Value;
                if (c.Show.Salt != pwSalt)
                    continue;
                if (CbOwner(c) != null)
                    continue;
                c.Lost += Time.deltaTime;
                var p = BlbOwner(c.Id);
                if (c.Lost > 0.15f || p != null && p.Downed)  // (a throw's effect may reach a guest a moment after the ball is gone from their hands)
                    cbGone.Add(k.Key);
            }
            foreach (int key in cbGone)
            {
                var c = cbCasts[key];
                c.Show.End = -1f;
                cbCasts.Remove(key);
                if (c.R > 15f && !cbThrown.Exists(b => b.Show.Salt == pwSalt && b.Fx.Pos.DistanceTo(c.At) < 90f && KtClock - b.Show.At < 1f))
                    CbSpill(c);
            }
        }

        /// It lands: a kick for whoever is near, blood out of everyone it reaches.
        void CbLand(CbThrown b)
        {
            V2 at = b.Fx.Pos2;
            float R = Game.HarvestRadius(b.Fx.Radius), t = Game.HarvestThrowT;
            if (pwSalt == 0 && game.Me != null)
                Rattle(17f * Mathf.Clamp01(1.6f - game.Me.Pos.DistanceTo(at) / (R + 250f)), 0.3f);
            vbNew = b.Show;
            vbPin = VbFree;
            vbReach = 1f;
            int n = 0;
            foreach (var e in game.Enemies.Values)
            {
                float d = e.Disp.DistanceTo(at);
                if (e.SpawnT > 0f || d > R + e.Radius || ++n > 24)
                    continue;
                V2 away = d < 1f ? V2.FromAngle(e.Id) : (e.Disp - at) * (1f / d);
                float w = CbWide(e), hit = t + 0.1f * d / R;
                VbSpurt(hit, CbV(e.Disp, 24f * w), CbV(away, 0.6f), FxCalm ? 5 : 12, 260f);
                VbAddPool(hit + 0.1f, hit + 2.4f, CbV(e.Disp + away * 30f, 0f), 13f * w);
            }
        }

        /// Its owner went down with it: it falls out of the air.
        void CbSpill(CbCast c)
        {
            var s = vbNew = new VbShow { Salt = pwSalt, At = KtClock, Seed = c.Id * 7 + 3, Here = VbFrame.Plain };
            vbPin = VbFree;
            vbReach = 1f;
            float R = c.R, high = CbHigh(R);
            for (int i = 0; i < 90; i++)
            {
                float g = i * 2.4f, q = R * Mathf.Sqrt(VbR(i, 1));
                VbDropAt(0.06f * VbR(i, 2), CbV(c.At, high + 0.6f * R * VbN(i, 3)) + VbV(q * Mathf.Cos(g), q * Mathf.Sin(g)), VbV(60f * VbN(i, 4), 60f * VbN(i, 5), 20f), 2f + 4f * VbR(i, 6) * VbR(i, 7));
            }
            V2 at = c.At;
            VbAdd(s.Air, 0f, 0.26f, glow =>
            {
                float u = vbT / 0.26f;
                if (glow)
                    return;
                Vector3 mid = CbV(at, high * (1f - 0.8f * u * u));
                CbBegin(mid, false);
                CbLiquid(mid, R * (1f - 0.55f * u), vbT + 2f, 0.1f, Vector3.forward, 1f + 0.5f * u, 0.5f);
                CbEnd();
            });
            VbAddCrown(0.4f, CbV(at, 0f), 0.6f * R, 40f);
            VbAdd(s.Floor, 0.3f, 2.6f, glow => CbPool(at, R * 1.1f * KnUp((vbT - 0.3f) / 0.3f) * (1f - VbS(vbT, 1.8f, 2.6f)), s.Seed, vbT));
            vbShows.Add(s);
        }

        static float CbWide(Enemy e) => e.Def.IsBoss ? 2f : e.Def.Heavy ? 1.5f : 1f;
        static Vector3 CbBez(Vector3 a, Vector3 b, Vector3 c, float u) => a * ((1f - u) * (1f - u)) + b * (2f * u * (1f - u)) + c * (u * u);

        /// Thump-thump: 0 to 1.
        static float CbBeat(float t)
        {
            float q = Mathf.Repeat(t * 1.15f, 1f);
            return Mathf.Exp(-60f * (q - 0.12f) * (q - 0.12f)) + 0.6f * Mathf.Exp(-70f * (q - 0.36f) * (q - 0.36f));
        }

        /// The ball's way through the air: `p` 0 to 1, from `high` over `from` up and down onto `to`.
        static Vector3 CbFly(V2 from, V2 to, float high, float p) => CbV(V2.Lerp(from, to, p), high * (1f - p) + 440f * p * (1f - p));

        // --- The cast ---------------------------------------------------------------------------------------------------------------------

        /// The moment it has hold of someone: blood out of them, and what falls on the way.
        void CbTearOut(CbCast c, Enemy e, float t)
        {
            vbNew = c.Show;
            vbPin = VbFree;
            vbReach = 1f;
            float w = CbWide(e);
            c.Tears.Add(new CbTear { Id = e.Id, Start = t, W = w, At = e.Disp });
            Vector3 from = CbV(e.Disp, 24f * w), to = CbV(c.At, Game.HarvestLift + 24f), way = (to - from).normalized, mid = CbSag(from, to, e.Id, t + 0.6f);
            VbAddFlash(t, from, 20f * w);
            int few = c.Tears.Count > 12 ? 3 : 1;  // (a crowd: fewer drops off each)
            VbSpurt(t, from, way + Vector3.forward * 0.5f, 14 / few, 190f);
            VbAddPool(t, t + 2.2f, CbV(e.Disp, 0f), 15f * w);
            for (int i = 0; i < 16; i += few)  // dripping off the artery
                VbDropAt(t + 0.3f + 0.9f * VbR(i + e.Id, 4), CbBez(from, mid, to, 0.1f + 0.8f * VbR(i + e.Id, 3)), VbV(20f * VbN(i + e.Id, 5), 20f * VbN(i + e.Id, 6), 10f), 1.2f + 1.8f * VbR(i + e.Id, 7));
            Vector3 o = (mid - to).normalized;
            for (int i = 0; i < Game.HarvestDrops; i += 2 * few)  // each lump's splash as it goes in
                VbSpurt(t + 0.77f + i * 0.08f, to + o * (Game.HarvestBallR(6f) * 0.95f), o + Vector3.forward * 0.4f, 4, 130f);
        }

        void CbCastFloor(CbCast c)
        {
            var p = CbOwner(c);
            if (p == null)
                return;
            float el = vbT, k = VbS(el, 0.5f, 2f);
            Circle(p.Disp, c.R * 0.72f, new Rgba(0f, 0f, 0f, 0.3f), 24);
            CbPool(p.Disp, CbPoolR * k, 3, el);
            for (int i = 0; i < 3 && k > 0.5f; i++)  // what falls into it
            {
                float q = Mathf.Repeat(el * 0.9f + i / 3f, 1f);
                Arc(p.Disp, 46f * q * k, 1.8f * (1f - q), VbHot.WithAlpha(0.5f * (1f - q)), 28);
            }
            if (!Game.HarvestHolding(p) || p.Id != game.MyId)
                return;
            float a = VbS(el, Game.HarvestRip, Game.HarvestRip + 0.3f), R = Game.HarvestRadius(c.Blood);
            V2 at = game.HarvestAimPoint(p, p.AimAt);
            CbMark(at, R, el, a);
            foreach (var e in game.Enemies.Values)  // who it would reach
                if (e.SpawnT <= 0f && e.Hp > 0f && e.Disp.DistanceTo(at) <= R + e.Radius)
                    Arc(e.Disp, e.Radius + 6f, 3f, HvAmber.WithAlpha(0.9f * a), 16);
        }

        void CbCastAir(CbCast c, bool glow)
        {
            var p = CbOwner(c);
            if (p == null)
                return;
            float el = vbT;
            Vector3 ball = CbV(p.Disp, CbHigh(c.R) + 6f * Mathf.Sin(el * 2.2f));
            if (el < Game.HarvestRip + 0.1f)
            {
                int crowd = c.Tears.Count > 24 ? 2 : c.Tears.Count > 12 ? 1 : 0;
                if (!glow)
                    CbBegin(CbV(p.Disp, 20f), true);
                foreach (var tear in c.Tears)
                    CbArtery(tear, ball, c.R, el, crowd, glow);
                if (!glow)
                    CbEnd();
            }
            bool hold = Game.HarvestHolding(p);
            float heat = hold ? Mathf.Clamp01((el - Game.HarvestRip) / Mathf.Max(0.1f, p.HarvestHold)) : 0.15f, beat = hold ? CbBeat(el) : 0.3f * Mathf.Max(0f, Mathf.Sin(el * 16f)), R = c.R * (1f + 0.06f * beat);
            if (glow)
            {
                VbPuff(ball, R * 1.5f, VbGlowC.WithAlpha(0.14f + 0.16f * beat + 0.1f * heat));
                return;
            }
            CbBegin(ball, false);
            CbLiquid(ball, R, el, heat * 0.6f + 0.4f * beat, Vector3.forward, 1f - 0.05f * beat, 0.75f);
            CbArches(ball, R, el, FxCalm ? 3 : 6, 1f + 0.5f * heat);
            if (R > 20f)
                CbStrings(ball, R, el);
            CbEnd();
            if (!hold || p.Id != game.MyId)
                return;
            V2 at = game.HarvestAimPoint(p, p.AimAt);  // the way it would go: blood running along it
            float a = VbS(el, Game.HarvestRip, Game.HarvestRip + 0.3f);
            EfAir();
            for (int i = 2; i < 24; i++)
            {
                float run = 0.5f + 0.5f * Mathf.Sin(i * 1.25f - el * 9f);
                Vector3 dot = CbFly(p.Disp, at, ball.z, i / 24f);
                if ((dot - ball).magnitude > 1.4f * c.R)
                    EfBall(VbXY(dot), dot.z, 2.4f + 2.4f * run, VbHot.Mix(VbPale, 0.5f * run).WithAlpha(0.75f * a), 6);
            }
            EfEnd();
        }

        // --- The throw --------------------------------------------------------------------------------------------------------------------

        void CbLay(CbThrown b)
        {
            var s = b.Show;
            V2 from = b.Fx.Pos, to = b.Fx.Pos2;
            float R = Game.HarvestRadius(b.Fx.Radius), ballR = Game.HarvestBallR(b.Fx.Radius), high = CbHigh(ballR), land = Game.HarvestThrowT, over = land + CbStain;
            Vector3 c = CbV(to, 0f);
            VbAdd(s.Floor, 0f, land, glow =>
            {
                float p = vbT / land;
                CbMark(to, R, vbT, 1f);
                CbPool(from, CbPoolR * (1f - p), 3, vbT);
                Circle(V2.Lerp(from, to, p), ballR * (0.5f + 0.4f * p), new Rgba(0f, 0f, 0f, 0.35f), 24);
            });
            VbAdd(s.Air, 0f, land, glow => CbFlight(from, to, high, ballR, vbT, vbT / land, glow));
            for (int i = 0; i < 70; i++)  // shed on the way
            {
                float p = (i + 0.5f) / 70f, g = i * 2.4f;
                VbDropAt(land * p, CbFly(from, to, high, p) + VbV(ballR * 0.7f * Mathf.Cos(g), ballR * 0.7f * Mathf.Sin(g), ballR * 0.4f * VbN(i, 1)), VbV(70f * VbN(i, 2), 70f * VbN(i, 3), 90f * VbR(i, 4)), 1.8f + 3.6f * VbR(i, 5) * VbR(i, 6));
            }
            // it lands
            VbAdd(s.Floor, land, over, glow => CbSplat(to, R, s.Seed, vbT - land, VbS(vbT, over - 1.3f, over)));
            VbAdd(s.Air, land, land + 0.1f, glow =>
            {
                float u = (vbT - land) / 0.1f;
                if (glow)
                    return;
                CbBegin(c, false);  // (flattened by the floor, out into the wave)
                CbLiquid(c + VbV(0f, 0f, 0.3f * ballR * (1f - u)), ballR * (1f + 0.7f * u), vbT * 2.5f + 3f, 0.6f, Vector3.forward, 0.75f - 0.6f * u, 0.3f);
                CbEnd();
            });
            VbAddFlash(land, c + VbV(0f, 0f, 40f), R * 0.5f);
            VbAddRipple(land, c, R * 0.95f);
            VbAdd(s.Air, land, land + CbWave, glow => CbSurge(c, R, vbT - land, glow));
            VbAdd(s.Air, land + 0.03f, land + 0.68f, glow => CbCrown(c, R * 0.42f, 60f + 0.2f * R, (vbT - land - 0.03f) / 0.65f, s.Seed, glow));
            VbAdd(s.Air, land + 0.14f, land + 1f, glow => CbColumn(c, 90f + 0.25f * R, (vbT - land - 0.14f) / 0.86f, glow));
            VbSpray(land, c + VbV(0f, 0f, 20f), 150, R * 0.95f, 420f);
            VbSpray(land + 0.05f, c + VbV(0f, 0f, 20f), 80, R * 0.5f, 560f);
            for (int i = 0; i < 9; i++)  // gobs of it coming down after
            {
                V2 d = V2.FromAngle(i * 2.4f + 0.4f) * (R * (0.2f + 0.5f * VbR(i, 8)));
                VbAddCrown(land + 0.6f + 0.5f * VbR(i, 9), c + CbV(d, 0f), 8f + 4f * VbR(i, 10), 20f);
            }
        }

        void CbFlight(V2 from, V2 to, float high, float R, float t, float p, bool glow)
        {
            Vector3 at = CbFly(from, to, high, p), go = (CbFly(from, to, high, p + 0.01f) - CbFly(from, to, high, p - 0.01f)).normalized;
            if (glow)
            {
                VbPuff(at, R * 1.6f, VbGlowC.WithAlpha(0.34f));
                return;
            }
            Vector3 sx = new Vector3(-go.y, go.x, 0f), sy;
            sx = sx.sqrMagnitude < 1e-4f ? Vector3.right : sx.normalized;
            sy = Vector3.Cross(go, sx);
            float pull = 1f + 0.28f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, p * 1.3f)), out01 = VbS(p, 0f, 0.25f);
            CbBegin(at, false);
            CbLiquid(at, R, t * 2.5f + 3f, 0.55f, go, pull, 0.35f);
            for (int i = 0; i < 11; i++)  // it streams out behind
            {
                float g = i * 2.4f, off = R * (0.2f + 0.6f * VbRand(i + 2)), l = R * (1.5f + 1.3f * VbRand(i + 7)) * out01, root = 0.78f * Mathf.Sqrt(Mathf.Max(0f, R * R - off * off)) * pull, thick = R * (0.13f + 0.1f * VbRand(i + 12));
                Vector3 o = sx * (off * Mathf.Cos(g)) + sy * (off * Mathf.Sin(g));
                int k = i;
                CbTube(x => at - go * (root + l * x) + o * (1f - 0.45f * x) + Vector3.forward * (0.16f * l * x * x) + (sx * Mathf.Sin(x * 6f - t * 26f + k) + sy * Mathf.Cos(x * 5f - t * 22f + k)) * (0.13f * R * x),
                    x => thick * VbS(x, 0f, 0.2f) * Mathf.Pow(1f - x, 0.7f) * (1f + 0.12f * Mathf.Sin(x * 11f - t * 40f + k)) + 0.4f, 14, 7, VbMid);
            }
            CbArches(at, R, t * 2f + 3f, 4, 0.9f);
            CbEnd();
        }

        // --- On the floor -----------------------------------------------------------------------------------------------------------------

        /// One pool of it with a ragged, living edge, `r` px: dark at its rim, a wet light along one side.
        void CbPool(V2 c, float r, int seed, float t)
        {
            if (r < 1.5f)
                return;
            int n = r > 120f ? 144 : 72;
            for (int layer = 0; layer < 4; layer++)
            {
                float k = layer == 0 ? 1f + Mathf.Min(0.04f, 2f / r) : layer == 1 ? 1f : layer == 2 ? 1f - Mathf.Min(0.1f, 7f / r) : 0.72f;
                SetColor(layer == 0 ? VbFloorC.Mix(VbBlack, 0.7f) : layer == 1 ? VbFloorC.Mix(VbMid, 0.5f) : layer == 2 ? VbFloorC.Mix(VbBlack, 0.05f) : VbFloorC.Mix(VbBlack, 0.2f));
                V2 was = CbEdge(c, r * k, seed, t, 0f);
                for (int i = 1; i <= n; i++)
                {
                    V2 now = CbEdge(c, r * k, seed, t, MathX.Tau * i / n);
                    Tri(c, was, now);
                    was = now;
                }
            }
            for (int i = 0; i < 22; i++)  // the light on it
            {
                float g = MathX.Tau * (78 + i) / 144f, w = Mathf.Sin(MathX.Pi * (i + 0.5f) / 22f);
                Line(CbEdge(c, r * 0.88f, seed, t, g), CbEdge(c, r * 0.88f, seed, t, g + MathX.Tau / 144f), Mathf.Min(5f, 0.035f * r) * w, VbHot.Mix(VbPale, 0.35f).WithAlpha(0.55f));
            }
        }

        static V2 CbEdge(V2 c, float r, int seed, float t, float g)
        {
            float x = Mathf.Cos(g), y = Mathf.Sin(g);
            float e = 0.84f + 0.24f * (BwNoise(seed + 20f + 2.3f * x, seed * 0.7f + 20f + 2.3f * y) - 0.5f) + 0.2f * (BwNoise(seed + 20f + 6f * x, 20f + 6f * y) - 0.5f) + 0.01f * Mathf.Sin(5f * g + t * 2f);
            return c + new V2(x, y) * (r * e);
        }

        /// What the blast leaves, `a` s after it, `dry` 0 to 1: the pool, what was flung out past it, ripples and lights on it.
        void CbSplat(V2 c, float R, int seed, float a, float dry)
        {
            float wet = 1f - dry;
            Rgba ink = VbFloorC.Mix(VbMid, 0.1f);
            for (int i = 0; i < 28; i++)  // long drops of it, a bead at the end of each
            {
                float l = R * (0.7f + 0.27f * VbRand(i + 90 + seed)) * KnUp(a / 0.35f), w = (3.5f + 7f * VbRand(i + 92) * VbRand(i + 93)) * wet, foot = 0.5f * l;
                V2 d = V2.FromAngle(MathX.Tau * (i + 0.7f * VbRand(i + 91 + seed)) / 28f), o = d.Orthogonal(), p = c + d * foot, q = c + d * l;
                SetColor(ink);
                Tri(p - o * (w * 1.5f), p + o * (w * 1.5f), q + o * (w * 0.4f));
                Tri(p - o * (w * 1.5f), q + o * (w * 0.4f), q - o * (w * 0.4f));
                Circle(q, w * 0.95f, ink, 12);
                if (i % 3 != 1)
                    Circle(q + d * (w * (2.6f + 2f * VbRand(i + 94))), w * 0.45f, ink, 9);
            }
            CbPool(c, R * 0.72f * KnUp(a / 0.42f) * (0.6f + 0.4f * wet) * Mathf.Min(1f, wet * 3f), seed, a);
            for (int i = 0; i < 4; i++)  // ripples running out through it, never whole
            {
                float q = (a - 0.45f - i * 0.38f) / 1.3f;
                if (q <= 0f || q >= 1f)
                    continue;
                V2 was = V2.Zero;
                for (int j = 0; j <= 60; j++)
                {
                    float g = MathX.Tau * j / 60f, n = BwNoise(20f + 2f * Mathf.Cos(g) + 7f * i, 20f + 2f * Mathf.Sin(g) + a * 0.7f);
                    V2 now = c + V2.FromAngle(g) * (R * 0.56f * q * (0.94f + 0.12f * n));
                    if (j > 0)
                        Line(was, now, 3.2f * (1f - q), VbHot.WithAlpha(0.6f * (1f - q) * VbS(n, 0.38f, 0.62f)));
                    was = now;
                }
            }
            for (int i = 0; i < 9; i++)  // lights lying on it, drifting
            {
                float g = i * 2.4f + 0.05f * a, q = R * (0.12f + 0.4f * VbRand(i + 60 + seed)), l = R * (0.03f + 0.05f * VbRand(i + 61)), see = VbS(a, 0.5f, 1f) * wet * (0.16f + 0.1f * Mathf.Sin(a * 2f + i));
                V2 m = c + V2.FromAngle(g) * q;
                for (int j = 0; j < 6; j++)
                {
                    float u0 = j / 6f, u1 = (j + 1) / 6f;
                    Line(m + new V2(2f * l * (u0 - 0.5f), 0.5f * l * (u0 - 0.5f) * (u0 - 0.5f) * 4f), m + new V2(2f * l * (u1 - 0.5f), 0.5f * l * (u1 - 0.5f) * (u1 - 0.5f) * 4f), 0.012f * R * Mathf.Sin(MathX.Pi * (u0 + u1) * 0.5f), VbHot.WithAlpha(see));
                }
            }
        }

        /// Where it would land: a running rim, blood drawn in over the floor, the core.
        void CbMark(V2 at, float R, float t, float a)
        {
            R *= 0.94f + 0.06f * a;
            Circle(at, R, new Rgba(0.75f, 0.02f, 0.1f, 0.13f * a), 64);
            for (int w = 0; w < 3; w++)
            {
                float q = Mathf.Repeat(t * 0.55f + w / 3f, 1f);
                Arc(at, R * (1f - 0.5f * q), 2.4f, VbHot.WithAlpha(0.3f * a * Mathf.Sin(MathX.Pi * q)), 64);
            }
            const int n = 120;
            for (int i = 0; i < n; i++)
            {
                float g0 = MathX.Tau * i / n, g1 = MathX.Tau * (i + 1) / n, r0 = R + 3f * Mathf.Sin(g0 * 9f + t * 3f), r1 = R + 3f * Mathf.Sin(g1 * 9f + t * 3f), thick = 0.5f + 0.5f * Mathf.Sin(g0 * 6f - t * 4f);
                V2 p = at + V2.FromAngle(g0) * r0, q = at + V2.FromAngle(g1) * r1;
                thick = 3f + 3.4f * thick * thick;
                Line(p, q, thick + 2.4f, VbFloorC.Mix(VbBlack, 0.4f).WithAlpha(0.8f * a));
                Line(p, q, thick, VbHot.Mix(VbMid, 0.35f).WithAlpha(0.95f * a));
            }
            Arc(at, R * 0.5f, 2.5f, new Rgba(1f, 0.82f, 0.84f, 0.5f * a), 40);
        }

        // --- Solids of many faces, sorted far to near -------------------------------------------------------------------------------------

        struct CbQuad { public Vector3 A, B, C, D; public Color Ca, Cb, Cc, Cd; }
        static CbQuad[] cbQuads = new CbQuad[4096];
        static float[] cbKeys = new float[4096];
        static int[] cbOrder = new int[4096];
        int cbN;
        V2 cbMid;
        bool cbCut;

        /// `cut`: each face stands at its own depth in the arena (something big that others stand in), not all at the middle's.
        void CbBegin(Vector3 mid, bool cut)
        {
            cbN = 0;
            cbMid = VbXY(mid);
            cbCut = cut;
            EfBegin(cbMid, mid.z);
        }

        void CbPut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            if (cbN == cbQuads.Length)
            {
                Array.Resize(ref cbQuads, cbN * 2);
                Array.Resize(ref cbKeys, cbN * 2);
                Array.Resize(ref cbOrder, cbN * 2);
            }
            Vector3 m = (a + b + c + d) * 0.25f - CbV(cbMid, 0f);
            float far = Vector3.Dot(m, pvFwd);
            if (cbCut)
                far += 2000f * Mathf.FloorToInt((m.x * pvFwd.x + m.y * pvFwd.y) / EfSliceDeep);
            cbKeys[cbN] = -far;
            cbOrder[cbN] = cbN;
            cbQuads[cbN++] = new CbQuad { A = VbOver(a), B = VbOver(b), C = VbOver(c), D = VbOver(d), Ca = ca, Cb = cb, Cc = cc, Cd = cd };
        }

        void CbEnd()
        {
            Array.Sort(cbKeys, cbOrder, 0, cbN);
            if (!cbCut)
                EfSliceAt(cbMid);
            for (int i = 0; i < cbN; i++)
            {
                var q = cbQuads[cbOrder[i]];
                if (cbCut)
                    EfSliceAt(VbXY((q.A + q.B + q.C + q.D) * 0.25f));
                EfQuadCam(EfCam(q.A), EfCam(q.B), EfCam(q.C), EfCam(q.D), q.Ca, q.Cb, q.Cc, q.Cd);
            }
            EfEnd();
        }

        /// VbInk with a small sharp glint in place of its broad one: big shapes went white.
        Color CbInk(Vector3 n, Rgba deep, Rgba core, float soft, float glint)
        {
            Vector3 l = EfToLight.normalized, h = (l - pvFwd).normalized;
            float w = Mathf.Max(0f, Vector3.Dot(n, l)), s = Mathf.Max(0f, Vector3.Dot(n, h)), rim = 1f - Mathf.Clamp01(-Vector3.Dot(n, pvFwd)), s2 = s * s, s8 = s2 * s2 * s2 * s2;
            var ink = deep.Mix(core, Mathf.Clamp01(0.1f + w)).Mix(VbHot, Mathf.Clamp01(0.34f * rim * rim * rim + soft * s8));
            return EfInk(s < 0.94f ? ink : ink.Mix(VbPale, Mathf.Clamp01(glint * Mathf.Pow(s, 90f))));
        }

        const int CbTn = 50, CbTs = 12;
        static readonly Vector3[] cbTp = new Vector3[CbTn];
        static readonly Vector3[,] cbTv = new Vector3[CbTn, CbTs + 1], cbTd = new Vector3[CbTn, CbTs + 1];
        static readonly Color[,] cbTc = new Color[CbTn, CbTs + 1];
        static readonly float[] cbTr = new float[CbTn];

        /// A wet tube along `at` (0 to 1), `rad` px thick there, among the faces being put (CbBegin).
        void CbTube(Func<float, Vector3> at, Func<float, float> rad, int n, int sides, Rgba core)
        {
            for (int i = 0; i <= n; i++)
            {
                cbTp[i] = at(i / (float)n);
                cbTr[i] = Mathf.Max(0.05f, rad(i / (float)n));
            }
            Vector3 was = Vector3.zero;
            var unit = UnitCircle(sides);
            for (int i = 0; i <= n; i++)
            {
                int a = Mathf.Max(0, i - 1), b = Mathf.Min(n, i + 1);
                Vector3 d = cbTp[b] - cbTp[a];
                float far = d.magnitude;
                d = far < 1e-3f ? Vector3.forward : d * (1f / far);
                Vector3 q = i == 0 ? Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward) : was - d * Vector3.Dot(was, d);
                if (q.sqrMagnitude < 1e-6f)
                    q = Vector3.Cross(d, new Vector3(0f, 1f, 0.1f));
                was = q.normalized;
                Vector3 up = Vector3.Cross(d, was), lean = d * Mathf.Clamp((cbTr[a] - cbTr[b]) / Mathf.Max(0.5f, far), -3f, 3f);
                for (int j = 0; j <= sides; j++)
                {
                    Vector3 o = was * unit[j].X + up * unit[j].Y;
                    cbTv[i, j] = cbTp[i] + o * cbTr[i];
                    cbTd[i, j] = o = (o + lean).normalized;
                    cbTc[i, j] = CbInk(o, VbDeep, core, 0.3f, 0.7f);
                }
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 see = (cbTp[i] + cbTp[i + 1]) * 0.5f - pvCam;
                for (int j = 0; j < sides; j++)
                    if (Vector3.Dot(cbTd[i, j] + cbTd[i, j + 1] + cbTd[i + 1, j] + cbTd[i + 1, j + 1], see) < 0f)
                        CbPut(cbTv[i, j], cbTv[i, j + 1], cbTv[i + 1, j + 1], cbTv[i + 1, j], cbTc[i, j], cbTc[i, j + 1], cbTc[i + 1, j + 1], cbTc[i + 1, j]);
            }
        }

        /// A drop of it, `r` px, drawn out `tail` px the way `back`.
        void CbGob(Vector3 p, float r, Vector3 back, float tail, Rgba core) =>
            CbTube(x => p + back * (x < 0.5f ? -r * Mathf.Cos(MathX.Pi * x) : (r + tail) * (2f * x - 1f)), x => r * (x < 0.5f ? Mathf.Sin(MathX.Pi * x) : Mathf.Pow(Mathf.Cos(MathX.Pi * (x - 0.5f)), 1f + Mathf.Min(1f, 0.5f * tail / r))), 8, 8, core);

        // --- The ball ---------------------------------------------------------------------------------------------------------------------

        static Vector3 CbSag(Vector3 from, Vector3 to, int id, float t)
        {
            Vector3 d = to - from, side = new Vector3(-d.y, d.x, 0f).normalized;
            float s = id % 2 == 0 ? -1f : 1f, len = d.magnitude;
            return (from + to) * 0.5f + side * (s * len * 0.16f + 12f * Mathf.Sin(t * 5f + id)) + new Vector3(0f, 0f, 40f + 0.1f * len);
        }

        /// The artery out of someone: reaching, pumping, then drawn in after the last of it. `crowd` 0 to 2: how many there are, the plainer each.
        void CbArtery(CbTear e, Vector3 ball, float R, float el, int crowd, bool glow)
        {
            float a = el - e.Start, w = e.W, head = VbS(a, 0f, 0.3f), tail = VbS(a, 1.1f, 1.45f);
            if (head - tail < 0.01f || tail >= 1f)
                return;
            Vector3 from = CbV(e.At, 24f * w), mid = CbSag(from, ball, e.Id, el), end = ball + (mid - ball).normalized * (R * 0.86f), dir = (end - from).normalized, sx = new Vector3(-dir.y, dir.x, 0f).normalized, sy = Vector3.Cross(dir, sx);
            Func<float, Vector3> at = u => CbBez(from, mid, end, u) + (sx * Mathf.Sin(u * 11f - el * 9f + e.Id) + sy * Mathf.Cos(u * 8f - el * 7f)) * (5f * Mathf.Sin(MathX.Pi * u));
            if (glow)
            {
                for (int i = 1; i < 7; i++)
                    VbPuff(at(Mathf.Lerp(tail, head, i / 7f)), 15f * w, VbGlowC.WithAlpha(0.13f));
                return;
            }
            Func<float, float> rad = u =>
            {
                float r = 2.6f + 0.7f * Mathf.Sin(u * 23f - el * 18f);
                for (int i = 0; i < Game.HarvestDrops; i++)  // the lumps running up it
                {
                    float q = (a - 0.3f - i * 0.08f) / 0.5f;
                    if (q <= 0f || q >= 1f)
                        continue;
                    float d = (u - q * q * (3f - 2f * q)) / 0.032f;
                    r += 4.6f * Mathf.Exp(-d * d);
                }
                return r * w * Mathf.Min(1f, 0.25f + 8f * (head - u)) * Mathf.Min(1f, 0.25f + 6f * (u - tail));
            };
            CbTube(z => at(Mathf.Lerp(tail, head, z)), z => rad(Mathf.Lerp(tail, head, z)), crowd == 0 ? 44 : crowd == 1 ? 32 : 20, 7 - crowd, VbMid);
            for (int k = 0; k < 2 && crowd == 0 && !FxCalm; k++)  // two thin strands wound round it
            {
                float s = k * MathX.Pi;
                CbTube(z => { float u = Mathf.Lerp(tail, head, z), g = u * 19f - el * 11f + s; return at(u) + (sx * Mathf.Cos(g) + sy * Mathf.Sin(g)) * ((6f + 5f * Mathf.Sin(u * 7f + el * 3f)) * w); },
                    z => 1.2f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(z * 0.94f + 0.03f)), 28, 4, VbMid.Mix(VbHot, 0.4f));
            }
            if (head < 1f)
                CbGob(at(head), 7f * w, (at(head - 0.05f) - at(head)).normalized, 5f * w, VbMid.Mix(VbHot, 0.3f));
        }

        const int CbBu = 72, CbBv = 28;
        static readonly Vector3[,] cbBp = new Vector3[CbBu + 1, CbBv + 1];
        static readonly Color[,] cbBc = new Color[CbBu + 1, CbBv + 1];
        static readonly float[,] cbBk = new float[CbBu + 1, CbBv + 1];

        /// The ball of it: swollen and sunk by the currents running round it; drawn out `pull` times along `go`.
        void CbLiquid(Vector3 c, float R, float t, float heat, Vector3 go, float pull, float glint)
        {
            if (R < 2f)
                return;
            int nu = R < 45f || FxCalm ? CbBu / 2 : CbBu, nv = nu == CbBu ? CbBv : CbBv / 2;
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float h = MathX.Pi * j / nv, z = -Mathf.Cos(h), s = Mathf.Sin(h), g0 = MathX.Tau * (i % nu) / nu, g = g0 - 2.05f * z - 0.99f * t;  // (its columns run along the currents, or those come out in steps)
                    var d = new Vector3(s * Mathf.Cos(g), s * Mathf.Sin(g), z);
                    float w = 1.5f * z + t * 0.9f, cw = Mathf.Cos(w), sw = Mathf.Sin(w), x = d.x * cw - d.y * sw, y = d.x * sw + d.y * cw;
                    float big = BwNoise(20f + 1.5f * x + 0.5f * z, 20f + 1.5f * y + t * 0.9f), run = BwNoise(30f + 2.6f * x + 2.2f * z, 30f + 2.6f * y - t * 1.5f), fine = BwNoise((i % nu) * 32f / nu + 0.5f, 20f + 3.5f * z - t * 2.4f);
                    float ridge = 0.5f + 0.5f * Mathf.Sin(3f * g0 + 3.2f * (run - 0.5f) + 3f * (big - 0.5f));
                    ridge = Mathf.Lerp(0.5f, ridge * ridge * (3f - 2f * ridge), s);
                    cbBk[i, j] = 0.5f * ridge + 0.26f * run + 0.24f * Mathf.Lerp(0.5f, fine, s);
                    Vector3 o = d * (R * (1f + 0.26f * (big - 0.5f) + 0.12f * (ridge - 0.4f) + 0.03f * (fine - 0.5f) * s));
                    o += go * (Vector3.Dot(o, go) * (pull - 1f));
                    cbBp[i, j] = c + o;
                }
            Rgba deep = VbDeep.Mix(VbBlack, 0.4f);
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    Vector3 o = (cbBp[i, j] - c).normalized, n = Vector3.Cross(cbBp[(i + 1) % nu, j] - cbBp[(i + nu - 1) % nu, j], cbBp[i, Math.Min(nv, j + 1)] - cbBp[i, Math.Max(0, j - 1)]);
                    n = n.sqrMagnitude < 1e-3f ? o : n.normalized;
                    if (Vector3.Dot(n, o) < 0f)
                        n = -n;
                    float k = cbBk[i, j], crest = VbS(k, 0.25f, 0.75f);
                    Rgba col = VbDeep.Mix(VbMid, 0.12f + 0.88f * crest).Mix(VbHot, 0.5f * VbS(k, 0.6f, 0.9f) + 0.2f * heat * crest);
                    cbBc[i, j] = CbInk((n + o * 0.35f).normalized, deep, col, 0.14f, glint);
                }
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    Vector3 a = cbBp[i, j], b = cbBp[i + 1, j], e = cbBp[i + 1, j + 1], f = cbBp[i, j + 1], m = (a + b + e + f) * 0.25f, n = Vector3.Cross(e - a, f - b);
                    if (Vector3.Dot(n, m - c) < 0f)
                        n = -n;
                    if (Vector3.Dot(n, m - pvCam) < 0f)
                        CbPut(a, b, e, f, cbBc[i, j], cbBc[i + 1, j], cbBc[i + 1, j + 1], cbBc[i, j + 1]);
                }
        }

        /// Arches of it thrown off the ball and falling back in, and gobs going round it.
        void CbArches(Vector3 c, float R, float t, int n, float wild)
        {
            for (int i = 0; i < n; i++)
            {
                float cyc = t * (0.55f + 0.2f * VbRand(i + 5)) + VbRand(i + 9) * 5f, ph = cyc - Mathf.Floor(cyc);
                int s = Mathf.FloorToInt(cyc) * 16 + i;
                float g = MathX.Tau * VbRand(s + 40) + t * 0.7f, z = -0.35f + 1.2f * VbRand(s + 50), q = Mathf.Sqrt(Mathf.Max(0.05f, 1f - z * z)), high = (0.3f + 0.35f * VbRand(s + 60)) * wild * Mathf.Sin(MathX.Pi * ph), span = 0.9f + 0.7f * VbRand(s + 70);
                var a = new Vector3(q * Mathf.Cos(g), q * Mathf.Sin(g), z);
                var b = new Vector3(-Mathf.Sin(g), Mathf.Cos(g), 0.7f * (VbRand(s + 80) - 0.5f)).normalized;
                float from = VbS(ph, 0.45f, 1f), to = VbS(ph, 0f, 0.6f);
                if (to - from < 0.03f)
                    continue;
                CbTube(x => { float u = Mathf.Lerp(from, to, x), v = span * (u - 0.5f); return c + (a * Mathf.Cos(v) + b * Mathf.Sin(v)).normalized * (R * (0.94f + high * Mathf.Sin(MathX.Pi * u))); },
                    x => R * 0.07f * (0.6f + 0.4f * Mathf.Sin(x * 9f + t * 8f)) * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.08f + 0.84f * x)) + 0.8f, 16, 8, VbMid.Mix(VbHot, 0.12f));
            }
            for (int i = 0; i < (FxCalm ? 4 : 9); i++)
            {
                float g = i * 2.4f + t * (1.3f + 0.5f * VbRand(i + 3)), z = 1.3f * (VbRand(i + 4) - 0.45f), r = R * (1.2f + 0.16f * VbRand(i + 6) + 0.05f * Mathf.Sin(t * 3f + i)) / Mathf.Sqrt(1f + z * z);
                CbGob(c + new Vector3(Mathf.Cos(g), Mathf.Sin(g), z) * r, R * (0.035f + 0.045f * VbRand(i + 8)), new Vector3(Mathf.Sin(g), -Mathf.Cos(g), 0f), R * 0.1f, VbMid.Mix(VbHot, 0.1f));
            }
        }

        /// It can't hold it all: strings of it running off its underside to the floor.
        void CbStrings(Vector3 ball, float R, float t)
        {
            for (int i = 0; i < 7; i++)
            {
                float cyc = t * (0.8f + 0.5f * VbRand(i + 21)) + VbRand(i + 22), ph = cyc - Mathf.Floor(cyc), g = 2.4f * i + Mathf.Floor(cyc) * 1.7f, r = Mathf.Min(0.62f * R, CbPoolR * 0.7f) * VbRand(i + 23 + (int)cyc);
                var top = ball + new Vector3(r * Mathf.Cos(g), r * Mathf.Sin(g), -Mathf.Sqrt(Mathf.Max(0f, R * R - r * r)) * 0.9f);
                float fall = Mathf.Max(0f, top.z - 2f) * ph * ph;
                CbGob(top - new Vector3(0f, 0f, fall), 3.6f, Vector3.forward, Mathf.Min(fall, 24f), VbMid);
            }
        }

        // --- The blast --------------------------------------------------------------------------------------------------------------------

        const int CbSg = 192, CbSv = 10;
        static readonly Vector3[,] cbSp = new Vector3[CbSg + 1, CbSv + 1];
        static readonly Color[,] cbSc = new Color[CbSg + 1, CbSv + 1];
        static readonly float[] cbSh = new float[CbSg + 1];

        /// The faces of a ring laid out in cbSp (`n` round, `cbSh` how high each stands), `foot` as dark as the pool.
        void CbRing(int n, float t, float foot)
        {
            float k = (float)CbSg / n;
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= CbSv; j++)
                {
                    Vector3 p = cbSp[i, j], d = Vector3.Cross(cbSp[(i + 1) % n, j] - cbSp[(i + n - 1) % n, j], cbSp[i, Math.Min(CbSv, j + 1)] - cbSp[i, Math.Max(0, j - 1)]);
                    d = d.sqrMagnitude < 1e-4f ? Vector3.forward : d.normalized;
                    if (Vector3.Dot(d, p - pvCam) > 0f)
                        d = -d;
                    float v = j / (float)CbSv, s = 0.5f * BwNoise(i * k * 0.333f, v * 2.2f - t * 5f) + 0.5f * BwNoise(i * k * 0.667f, v * 3f - t * 8f);  // streaks running up it
                    Rgba col = VbMid.Mix(VbDeep, Mathf.Clamp01(2.1f - 3.7f * s + 0.35f * (1f - v))).Mix(VbHot, 0.5f * VbS(s, 0.6f, 0.8f) + 0.55f * VbS(v, 0.8f, 1f)).Mix(VbFloorC, foot * (1f - VbS(v, 0f, 0.35f)));
                    cbSc[i, j] = CbInk((d + new Vector3(0.8f * (s - 0.5f), 0.8f * (s - 0.5f), 0f)).normalized, VbDeep, col, 0.25f * VbS(v, 0.1f, 0.5f), 0.6f * VbS(v, 0.1f, 0.5f));
                }
            for (int i = 0; i < n; i++)
                if (cbSh[i] > 1.5f || cbSh[i + 1] > 1.5f)
                    for (int j = 0; j < CbSv; j++)
                        CbPut(cbSp[i, j], cbSp[i + 1, j], cbSp[i + 1, j + 1], cbSp[i, j + 1], cbSc[i, j], cbSc[i + 1, j], cbSc[i + 1, j + 1], cbSc[i, j + 1]);
        }

        /// The wave it rolls out as, curling over outward, to the edge of the blast, where it breaks up into tongues. `a`: s since it landed.
        void CbSurge(Vector3 c, float R, float a, bool glow)
        {
            float u = a / CbWave;
            if (u <= 0f || u >= 1f)
                return;
            float r = R * (0.16f + 0.84f * (1f - (1f - u) * (1f - u))), high = (50f + 0.13f * R) * VbS(u, 0f, 0.12f) * (1f - 0.5f * VbS(u, 0.3f, 0.85f)), curl = 0.35f + 0.9f * u, torn = VbS(u, 0.42f, 0.97f), t = vbT;
            if (glow)
            {
                for (int i = 0; i < 20; i++)
                    VbPuff(c + CbV(V2.FromAngle(i * MathX.Tau / 20f) * r, high * 0.6f), 30f, VbGlowC.WithAlpha(0.16f * (1f - u)));
                return;
            }
            int n = FxCalm ? CbSg / 2 : CbSg;
            float per = 64f / n, skirt = Mathf.Min(0.5f * r, 26f + 0.26f * R * u);
            for (int i = 0; i <= n; i++)
            {
                float g = MathX.Tau * (i % n) / n, x = Mathf.Cos(g), y = Mathf.Sin(g), jag = BwNoise((i % n) * per + 7f, 3f + t * 6f), whole = BwNoise(20f + 5f * x, 50f + 5f * y);
                float tongue = Mathf.Sqrt(Mathf.Clamp01((0.5f + whole - 1.3f * torn) / 0.5f)), h = high * tongue * (0.6f + 0.7f * BwNoise(20f + 4f * x, 20f + 4f * y + t * 1.5f) + 0.25f * (BwNoise(20f + 13f * x, 20f + 13f * y) - 0.5f)), off = r + 22f * (BwNoise(20f + 6f * x, 40f + 6f * y) - 0.5f) + 24f * torn * (whole - 0.5f);
                cbSh[i] = h;
                for (int j = 0; j <= CbSv; j++)
                {
                    float v = j / (float)CbSv, o, z;
                    if (v <= 0.5f)
                    {
                        float q = 2f * v;
                        o = -skirt * tongue * (1f - q);
                        z = h * q * q * (1.5f - 0.5f * q);
                    }
                    else
                    {
                        float lip = 2f * v - 1f, q = lip * (1.1f + 1.3f * curl), top = h * (1f + 1.5f * (jag - 0.42f) * lip);
                        o = 0.5f * top * Mathf.Sin(q);
                        z = top * (1f - 0.45f * (1f - Mathf.Cos(q)));
                    }
                    o += off + 26f * (jag - 0.5f) * v * v * tongue;
                    cbSp[i, j] = c + new Vector3(x * o, y * o, z);
                }
            }
            CbBegin(c + VbV(0f, 0f, 10f), true);
            CbRing(n, t, 0.85f);
            CbEnd();
            for (int i = 0; i < n; i++)  // spray off its lip
                if (cbSh[i] > 6f)
                    VbBall(cbSp[i, CbSv] + new Vector3(4f * Mathf.Sin(t * 21f + i), 4f * Mathf.Cos(t * 17f + i * 2f), 4f * VbRand(i + 33)), (1.6f + 4.4f * VbRand(i + 31) * VbRand(i + 32)) * (1f - 0.5f * u), VbMid.Mix(VbHot, 0.3f + 0.6f * VbRand(i + 34)));
        }

        /// The crown that stands up inside it: a thin wall of blood, drawn up into spikes that let go of their tips. `u`: 0 to 1 through it.
        void CbCrown(Vector3 c, float r, float high, float u, int seed, bool glow)
        {
            if (u <= 0f || u >= 1f)
                return;
            float h = high * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.6f)), rr = r * (0.4f + 0.7f * KnUp(u)), t = vbT;
            if (glow)
            {
                VbPuff(c + VbV(0f, 0f, h * 0.5f), r, VbGlowC.WithAlpha(0.3f * (1f - u)));
                return;
            }
            const int spikes = 16, per = 8, n = spikes * per;
            for (int i = 0; i <= n; i++)
            {
                int s = i / per % spikes;
                float f = (i % per) / (float)per, g = MathX.Tau * (i % n) / n, x = Mathf.Cos(g), y = Mathf.Sin(g), peak = Mathf.Pow(Mathf.Abs(2f * f - 1f), 2.2f);
                float tall = Mathf.Lerp(0.6f + 0.5f * VbRand(seed + s), 0.6f + 0.5f * VbRand(seed + (s + 1) % spikes), VbS(f, 0f, 1f)), top = h * tall * (0.5f + 0.5f * peak);
                cbSh[i] = top;
                for (int j = 0; j <= CbSv; j++)
                {
                    float v = j / (float)CbSv, o = rr + 0.5f * top * v * v - 14f * (1f - v) * (1f - v);
                    cbSp[i, j] = c + new Vector3(x * o, y * o, top * v * (1.25f - 0.25f * v));
                }
            }
            CbBegin(c + VbV(0f, 0f, 10f), true);
            CbRing(n, t, 0.6f);
            for (int s = 0; s < spikes; s++)
            {
                Vector3 f = cbSp[s * per, CbSv], d = new Vector3(0.55f * Mathf.Cos(MathX.Tau * s / spikes), 0.55f * Mathf.Sin(MathX.Tau * s / spikes), 1f);
                float j = VbRand(seed + s), l = h * (0.3f + 0.45f * j), w = 2.4f + 0.022f * r, free = 30f * VbS(u, 0.3f, 0.9f) * (0.5f + j);
                if (h < 4f)
                    continue;
                CbTube(v => f - d * 4f + d * (l * v), v => w * (1f - 0.75f * v), 5, 6, VbMid);
                CbGob(f + d * (l + 3f + free), w * (0.7f + 0.6f * j), d * -1f, 4f, VbMid.Mix(VbHot, 0.1f));
            }
            CbEnd();
        }

        /// The column that stands up in the middle after it, and drops its head.
        void CbColumn(Vector3 c, float high, float u, bool glow)
        {
            float h = high * Mathf.Sin(MathX.Pi * Mathf.Pow(Mathf.Clamp01(u), 0.7f)), t = vbT, k = VbS(h, 2f, 46f);
            if (h < 3f)
                return;
            if (glow)
            {
                VbPuff(c + VbV(0f, 0f, h * 0.7f), 34f, VbGlowC.WithAlpha(0.3f * k));
                return;
            }
            Func<float, Vector3> at = x => c + VbV(5f * x * Mathf.Sin(x * 6f + t * 9f), 5f * x * Mathf.Cos(x * 5f + t * 8f), h * x - 2f);
            CbBegin(c, true);
            CbTube(at, x => (0.17f * h * Mathf.Pow(1f - x, 3.2f) + 0.05f * high * (1f - 0.45f * u) * (1f - 0.3f * x)) * k * (1f + 0.14f * Mathf.Sin(x * 15f - t * 24f) * x), 18, 12, VbMid);
            CbGob(at(1f) + VbV(0f, 0f, 10f + 26f * VbS(u, 0.35f, 0.7f)), 0.075f * high * k, Vector3.forward * -1f, 0.1f * high * k, VbMid);
            CbEnd();
        }
    }
}
