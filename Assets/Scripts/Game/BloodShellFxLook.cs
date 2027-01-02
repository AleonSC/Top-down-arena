using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Blood Shell in the 3D view, "Maelstrom" (Docs/BloodShellRework.md): a wall of blood whipped up off the floor that whirls round him and his allies.
    ///   - A stopped shot is swallowed: the wall dents, and it goes dark and round with the current. The artery under it throbs (what it cost him) and blood
    ///     flies to each ally inside (what they got back).
    ///   - The less health he has left to spend (ShellReserve), the thinner and lower it runs, and the tighter it pulls.
    ///   - At a third of his health it rolls out as a wave; let go, it drains back into him.
    /// A BshShow is one shell on this screen, from FxKind.ShellPop and ShellHit (BshSee) and the replicated ShellOn (BshTick), so one that was up before this
    /// screen came is there too. BshDraw3D, both passes (from KtTrails); BshFloor, under everyone. The blood itself is the Blood Blast's (BloodBlastForge.cs),
    /// his body HemoClips.cs's. Not from above, and not with Visual effects off: BloodShellLook.cs.
    public partial class ArenaApp
    {
        const float BshRise = 0.44f, BshSink = 0.42f, BshWave = 0.5f, BshOver = 1.15f;  // s it takes to stand up, drain away, roll out; s till the floor is dry after that
        const float BshTall = 62f;                                                      // px
        const float BshCarry = 3.2f;                                                    // s a swallowed shot goes round before it's gone
        const int BshMostHits = 22, BshG = 72, BshV = 9;                                // swallowed shots at once; pieces round it and up it
        static readonly Rgba BshShot = new Rgba(1f, 0.3f, 0.4f);

        struct BshHit { public float T, G, Spin; }              // when, which way from him, how far it had whirled by then
        struct BshGive { public float T; public int To, Seed; }

        sealed class BshShow
        {
            public int Owner, Salt, Gives;
            public float Up, End = -1f, Clock = -1f, Seen, Spin, Left = 1f, Tight;
            public bool Burst;
            public V2 O;
            public readonly List<BshHit> Hits = new List<BshHit>();
            public readonly List<BshGive> Give = new List<BshGive>();
        }
        readonly List<BshShow> bshShows = new List<BshShow>();

        // The wall being drawn (BshSet): its spin, width, height, how far its top has fallen outward, the dents in it (way, depth).
        float bshSpin, bshWide, bshHigh, bshFlare, bshNow;
        readonly List<Vector2> bshDents = new List<Vector2>();
        readonly Vector3[,] bshP = new Vector3[BshG + 1, BshV + 1], bshCam = new Vector3[BshG + 1, BshV + 1];
        readonly Color[,] bshInk = new Color[BshG + 1, BshV + 1];

        static Vector3 BshAt(float g, float r, float z = 0f) => new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, z);
        static float BshTurn(float g) => Mathf.Repeat(g + MathX.Pi, MathX.Tau) - MathX.Pi;

        /// This shell is drawn here, not by BloodShellLook.cs.
        bool BshShown(Player p) => In3D && fxOn && p != null && !p.Downed;

        // --- What it goes by ------------------------------------------------------------------------------------------------------

        BshShow BshOf(int owner)
        {
            foreach (var s in bshShows)
                if (s.Owner == owner && s.Salt == pwSalt && s.End < 0f)
                    return s;
            return null;
        }

        BshShow BshOpen(Player p, float up)
        {
            var s = new BshShow { Owner = p.Id, Salt = pwSalt, Up = up, Seen = KtClock, O = p.Disp, Left = ShellReserve(p) };
            bshShows.Add(s);
            return s;
        }

        /// A new ShellPop or ShellHit (HmSee).
        void BshSee(Effect fx)
        {
            if (fx.Kind == FxKind.ShellPop)
            {
                var p = BlbOwner((int)fx.Pos2.X);
                if (p == null && fx.Pos2.Y == 2f)
                    return;
                var s = BshOf((int)fx.Pos2.X);
                if (fx.Pos2.Y == 2f)
                    (s ?? BshOpen(p, 0f)).Up = KtClock - fx.T;
                else if (s != null)
                    BshClose(s, fx.Pos2.Y == 1f, KtClock - fx.T);
                return;
            }
            BshShow near = null;  // (ShellHit: Pos = where, Pos2 = where its owner stood)
            float best = 60f;
            Player owner = null;
            foreach (var s in bshShows)
            {
                var p = s.Salt == pwSalt && s.End < 0f ? BlbOwner(s.Owner) : null;
                float d = p == null ? 99f : p.Pos.DistanceTo(fx.Pos2);
                if (d < best) { best = d; near = s; owner = p; }
            }
            if (near == null)
                return;
            V2 off = fx.Pos - fx.Pos2;
            float at = KtClock - fx.T;
            if (near.Hits.Count >= BshMostHits)
                near.Hits.RemoveAt(0);
            near.Hits.Add(new BshHit { T = at, G = Mathf.Atan2(off.Y, off.X), Spin = near.Spin });
            foreach (var q in game.Players.Values)
                if (q != owner && !q.Downed && q.Disp.DistanceTo(owner.Disp) < Game.ShellRadius && !near.Give.Exists(v => v.To == q.Id && at - v.T < 0.12f))
                    near.Give.Add(new BshGive { T = at + 0.06f, To = q.Id, Seed = ++near.Gives });
            if (owner.Id == game.MyId && pwSalt == 0 && !FxCalm)
                Rattle(1.3f, 0.16f);
        }

        void BshClose(BshShow s, bool burst, float at)
        {
            s.End = at;
            s.Burst = burst;
            if (burst && s.Owner == game.MyId && s.Salt == 0 && !FxCalm)
                Rattle(13f, 0.3f);
        }

        /// Once a frame: opens one for a shell this screen didn't see go up, closes one whose end it missed, and turns them all.
        void BshTick()
        {
            float now = KtClock;
            foreach (var p in game.Players.Values)
                if (p.ShellOn && !p.Downed && BshOf(p.Id) == null && !bshShows.Exists(q => q.Owner == p.Id && q.Salt == pwSalt && now - q.End < 0.2f))  // (the burst's effect can come before the state does)
                    BshOpen(p, now);
            for (int i = bshShows.Count - 1; i >= 0; i--)
            {
                var s = bshShows[i];
                if (s.Salt != pwSalt || s.Clock == now)
                    continue;
                float dt = s.Clock < 0f ? 0f : now - s.Clock, age = now - s.Up;
                s.Clock = now;
                if (dt < 0f || dt > 1f || s.End >= 0f && now - s.End > BshOver)  // (another match, or this screen was elsewhere)
                {
                    bshShows.RemoveAt(i);
                    continue;
                }
                var p = BlbOwner(s.Owner);
                if (s.End < 0f)
                {
                    if (p != null && p.ShellOn && !p.Downed)
                        s.Seen = now;
                    else if (now - s.Seen > 0.35f)
                        BshClose(s, false, now);
                    if (p != null)
                    {
                        s.O = p.Disp;
                        float left = ShellReserve(p);
                        s.Left += (left - s.Left) * (1f - Mathf.Exp(-9f * dt));
                        s.Tight += (1f - VbS(left, 0.02f, 0.2f) - s.Tight) * (1f - Mathf.Exp(-9f * dt));
                    }
                }
                else if (!s.Burst && p != null)
                    s.O = p.Disp;
                s.Spin += dt * (3.4f + 6.6f * Mathf.Exp(-3f * Mathf.Max(0f, age)) + 2.2f * s.Tight);
                s.Hits.RemoveAll(h => now - h.T > BshCarry);
                s.Give.RemoveAll(g => now - g.T > 0.7f);
            }
        }

        // --- The wall -------------------------------------------------------------------------------------------------------------

        /// Lays out the wall of `s` as it stands now: false if there's none to draw.
        bool BshSet(BshShow s, float now)
        {
            float age = now - s.Up, a = s.End < 0f ? -1f : now - s.End, up = VbS(age, 0f, BshRise);
            bshNow = now;
            bshSpin = s.Spin;
            bshWide = Game.ShellRadius * Mathf.Lerp(0.34f, 1f, KnUp(Mathf.Clamp01(age / (BshRise * 0.8f)))) * (1f - 0.07f * s.Tight);
            bshHigh = (BshTall - 16f * (1f - s.Left) + 12f * s.Tight) * up;
            bshFlare = 0f;
            if (a >= 0f && s.Burst)
            {
                float u = Mathf.Clamp01(a / BshWave);
                bshWide += 96f * (1f - (1f - u) * (1f - u));
                bshHigh *= 1.35f * (1f - u * u);
                bshFlare = 30f * (1f + u);
            }
            else if (a >= 0f)
            {
                float u = Mathf.Clamp01(a / BshSink);
                bshWide *= 1f - 0.78f * u * u;
                bshHigh *= 1f - u;
            }
            bshDents.Clear();
            foreach (var h in s.Hits)
            {
                float q = now - h.T;
                if (q >= 0f && q < 0.35f)
                    bshDents.Add(new Vector2(h.G + s.Spin - h.Spin, 15f * Mathf.Exp(-9f * q) * Mathf.Cos(q * 24f)));
            }
            return bshHigh > 1f;
        }

        /// A spot on it: `g` the way from him, `v` from its foot (0) to its crest (1).
        Vector3 BshWall(float g, float v)
        {
            float w = g - bshSpin - 1.1f * v;
            float tall = bshHigh * (0.84f + 0.13f * Mathf.Sin(3f * w) + 0.1f * Mathf.Sin(7f * w + 1f) + 0.07f * Mathf.Sin(13f * w + bshNow * 3f));
            float r = bshWide + 5f * Mathf.Sin(4f * w + 6f * v) * v + (bshFlare - 15f) * v * v;
            foreach (var d in bshDents)
            {
                float off = BshTurn(g - d.x);
                if (off > -0.45f && off < 0.45f)
                    r -= d.y * Mathf.Exp(-off * off * 42f);
            }
            return BshAt(g, r, tall * v);
        }

        void BshSkin(BshShow s, float up)
        {
            int G = FxCalm ? 44 : BshG, V = FxCalm ? 6 : BshV;
            float thin = Mathf.Lerp(0.5f, 0.9f, s.Left) + 0.15f * s.Tight;
            for (int i = 0; i <= G; i++)
                for (int j = 0; j <= V; j++)
                    bshP[i, j] = VbW(BshWall(MathX.Tau * i / G, j / (float)V));
            for (int i = 0; i <= G; i++)
            {
                float see = 1f - 0.34f * VbS(-Vector3.Dot(BshAt(MathX.Tau * i / G, 1f), pvFwd), 0f, 0.5f);  // (the side toward the camera: who stands behind it shows through)
                for (int j = 0; j <= V; j++)
                {
                    float v = j / (float)V, w = MathX.Tau * i / G - bshSpin - 1.1f * v;
                    Vector3 p = bshP[i, j];
                    Vector3 n = Vector3.Cross(bshP[i == G ? 1 : i + 1, j] - bshP[i == 0 ? G - 1 : i - 1, j], bshP[i, Mathf.Min(V, j + 1)] - bshP[i, Mathf.Max(0, j - 1)]).normalized;
                    if (Vector3.Dot(n, p - pvCam) > 0f)
                        n = -n;
                    float streak = 0.6f * Mathf.Sin(9f * w + 13f * v + 1.6f * Mathf.Sin(5f * w)) + 0.4f * Mathf.Sin(21f * w + 27f * v);
                    Rgba core = VbMid.Mix(VbDeep, Mathf.Clamp01(0.3f - 0.24f * streak + 0.3f * (1f - v))).Mix(VbHot, 0.55f * VbS(v, 0.65f, 1f) + 0.25f * Mathf.Max(0f, streak - 0.5f));
                    Color ink = VbInk((n + new Vector3(0.1f, 0.1f, 0.34f) * streak).normalized, VbDeep, core);
                    ink.a *= Mathf.Clamp01((0.97f - 0.5f * v * v + 0.26f * streak * v) * thin) * see;
                    bshCam[i, j] = EfCam(VbOver(p));
                    bshInk[i, j] = ink;
                }
            }
            int foam = FxCalm ? 0 : 2;
            for (int i = 0; i < G; i++)
            {
                float g = MathX.Tau * (i + 0.5f) / G;
                EfSliceAt(VbXY(bshP[i, V / 2]));
                bool back = Vector3.Dot(BshAt(g, 1f), pvFwd) > 0f;
                for (int q = 0; q < V; q++)
                {
                    int j = back ? V - 1 - q : q;
                    EfQuadCam(bshCam[i, j], bshCam[i + 1, j], bshCam[i + 1, j + 1], bshCam[i, j + 1], bshInk[i, j], bshInk[i + 1, j], bshInk[i + 1, j + 1], bshInk[i, j + 1]);
                }
                for (int q = 0; q < foam; q++)  // the froth on its crest
                {
                    int sd = i * 2 + q;
                    Vector3 f = BshWall(MathX.Tau * VbRand(sd) + bshSpin * (0.85f + 0.3f * VbRand(sd + 200)), 1f);
                    f.z += 3f * Mathf.Sin(bshNow * 17f + sd);
                    VbBall(f, (1.1f + 2.6f * VbRand(sd + 70) * VbRand(sd + 71)) * up * (0.55f + 0.45f * s.Left), VbHot.Mix(VbPale, 0.55f * VbRand(sd + 9)));
                }
            }
            for (int i = 0; i < 5; i++)  // thick streams winding up through it, fewer as it runs thin
            {
                if (i >= 5f * (0.35f + 0.65f * s.Left) + 0.4f)
                    break;
                float g0 = i * MathX.Tau / 5f + bshSpin * 1.15f, w = (5.2f - 1.8f * (i % 2)) * (0.45f + 0.55f * s.Left) * up;
                VbTube(u => { float g = g0 + 1.75f * u; return BshWall(g, 0.08f + 0.8f * u) + BshAt(g, 2.5f); },
                    u => w * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.03f + 0.94f * u)), 0.6f) * (1f + 0.16f * Mathf.Sin(u * 24f - bshNow * 20f)), 22, 7, VbDeep, VbMid.Mix(VbHot, 0.15f));
            }
        }

        /// The arms of blood between him and the wall: whipped out as it goes up, drawn back in as he lets it go.
        void BshArms(float from, float k, bool glow)
        {
            if (k <= 0.02f)
                return;
            float r = bshWide;
            for (int i = 0; i < 6; i++)
            {
                float g0 = i * MathX.Tau / 6f + from;
                if (glow)
                    VbPuff(BshAt(g0, r * 0.7f, 22f), 20f, VbGlowC.WithAlpha(0.2f * k));
                else
                    VbTube(u => BshAt(g0 - 1.9f * u, Mathf.Lerp(14f, r, u), 34f - 26f * u), u => 4.6f * k * (0.3f + u) * (1.05f - u * u), 14, 6, VbDeep, VbMid);
            }
        }

        /// A shot it swallowed, going dark and round with the current; thrown out with the wave.
        void BshCarried(BshShow s, BshHit h, float a, bool glow)
        {
            float q = bshNow - h.T;
            if (q < 0f || a > 0.6f)
                return;
            Vector3 spot = BshAt(h.G, Game.ShellRadius + 2f, 20f);
            VbFlash(spot, 24f, h.T, glow);
            float k = (1f - VbS(q, BshCarry - 0.7f, BshCarry)) * (a < 0f ? 1f : s.Burst ? 1f - VbS(a, 0.3f, 0.6f) : 1f - VbS(a, 0f, BshSink * 0.7f)), live = Mathf.Exp(-2f * q);
            if (k > 0.02f)
            {
                float fall = s.Burst && a > 0f ? 1f - 0.8f * Mathf.Clamp01(a / BshWave) : 1f;
                float g = h.G + s.Spin - h.Spin, r = bshWide + (s.Burst && a > 0f ? 40f * a : 2f - 3f * Mathf.Min(1f, q * 5f)), z = (20f + 13f * Mathf.Sin(q * 2.3f + h.G) * Mathf.Min(1f, q * 2f)) * fall;
                if (glow)
                    VbPuff(BshAt(g, r, z), 12f, BshShot.WithAlpha(0.6f * live * k));
                else
                {
                    VbTube(u => BshAt(g - 0.34f * u, r + 1.5f, z - 3f * u), u => 4.4f * (1f - u) * k + 0.1f, 6, 6, VbDeep, VbMid);
                    VbBall(BshAt(g, r + 2f, z), 5.2f * k, BshShot.Mix(VbDeep, 0.75f * (1f - live)));
                    if (live > 0.05f)
                        VbBall(BshAt(g, r + 3.5f, z + 1.5f), 2.5f * k * (0.4f + 0.6f * live), VbPale.Mix(BshShot, 0.5f * (1f - live)).Mix(VbMid, 1f - live));
                }
            }
            if (glow || q > 0.42f)
                return;
            int sd = (int)(h.G * 97f);
            for (int i = 0; i < (FxCalm ? 4 : 10); i++)  // the splash where it went in
            {
                float v = 40f + 100f * VbRand(sd + i * 3);
                Vector3 d = spot + BshAt(h.G + 1.3f * (VbRand(sd + i) - 0.5f) + 1.2f * q, v * q, (70f + 110f * VbRand(sd + i * 5)) * q - 380f * q * q);
                if (d.z > 1f)
                    VbBall(d, 2.6f * (1f - q * 1.6f), VbMid);
            }
        }

        /// Drops thrown off it as it bursts, falling.
        void BshSpray(float a, bool glow)
        {
            if (glow || a < 0f || a > 1f)
                return;
            for (int i = 0; i < (FxCalm ? 30 : 90); i++)
            {
                float g = i * 2.4f + VbRand(3 + i), r = Game.ShellRadius * 0.9f, out0 = 190f * (0.3f + 0.7f * VbRand(3 + i * 3)), h = 210f * (0.3f + 0.7f * VbRand(3 + i * 5)), z0 = 12f + 40f * VbRand(3 + i * 7), b = Mathf.Max(0f, a - 0.035f);
                Vector3 p = BshAt(g, r + out0 * a, z0 + h * a - 390f * a * a);
                if (p.z >= 1f)
                    VbBar(p, BshAt(g, r + out0 * b, z0 + h * b - 390f * b * b), 4.6f * (0.35f + 0.65f * VbRand(3 + i * 11)), 0.5f, VbMid.Mix(VbHot, 0.4f * VbRand(i)), VbDeep);
            }
        }

        // --- Drawn ----------------------------------------------------------------------------------------------------------------

        void BshDraw3D(bool glow)
        {
            if (!In3D || !fxOn || game == null)
                return;
            BshTick();
            if (bshShows.Count == 0)
                return;
            VbFrame was = vbIn;
            float wasT = vbT, wasFar = vbFar, now = KtClock;
            vbT = now;
            vbFar = 1f;
            foreach (var s in bshShows)
            {
                if (s.Salt != pwSalt)
                    continue;
                var here = VbFrame.Plain;
                here.O = s.O;
                vbIn = here;
                float age = now - s.Up, a = s.End < 0f ? -1f : now - s.End, up = VbS(age, 0f, BshRise);
                if (BshSet(s, now) && a < BshWave)
                {
                    EfBegin(s.O, 14f);
                    if (!glow)
                        BshSkin(s, up);
                    else
                        for (int i = 0; i < 18; i++)
                            VbPuff(BshWall(i * MathX.Tau / 18f, 0.8f), 20f, VbGlowC.WithAlpha((0.1f + 0.1f * s.Tight * (0.5f + 0.5f * Mathf.Sin(now * 21f))) * up));
                    EfEnd();
                }
                if (age < BshRise)
                    BshArms(9f * age, VbS(age, 0.02f, 0.14f) * (1f - VbS(age, BshRise * 0.55f, BshRise)), glow);
                if (a >= 0f && !s.Burst)
                    BshArms(s.Spin, VbS(a, 0f, 0.1f) * (1f - VbS(a, BshSink * 0.5f, BshSink)), glow);
                foreach (var h in s.Hits)
                    BshCarried(s, h, a, glow);
                if (s.Burst && a >= 0f)  // the wave it goes out as
                {
                    VbFlash(new Vector3(0f, 0f, 30f), 120f, s.End, glow);
                    VbRipple(Vector3.zero, 190f, s.End, glow);
                    VbRipple(Vector3.zero, 150f, s.End + 0.07f, glow);
                    VbCrown(Vector3.zero, 70f, 62f, s.End + 0.01f, glow);
                    vbIn = here;  // (the crown leaves it plain)
                    BshSpray(a, glow);
                }
                VbPlain();
                foreach (var v in s.Give)
                    if (game.Players.TryGetValue(v.To, out var q))
                        VbHome(new Vector3(s.O.X, s.O.Y, 30f), new Vector3(q.Disp.X, q.Disp.Y, 26f), v.T, v.T + 0.36f, v.Seed, glow);
            }
            vbIn = was;
            vbT = wasT;
            vbFar = wasFar;
        }

        /// On the floor, under everyone: the wet ring at the wall's foot (its real size from the first moment), the arteries that run out to it and feed it, the health
        /// left to spend round it, and what it leaves when it bursts.
        void BshFloor()
        {
            if (!In3D || !fxOn || game == null)
                return;
            BshTick();
            float now = KtClock, R = Game.ShellRadius;
            foreach (var s in bshShows)
            {
                if (s.Salt != pwSalt)
                    continue;
                float age = now - s.Up, a = s.End < 0f ? -1f : now - s.End, k = VbS(age, 0f, 0.16f) * (a < 0f ? 1f : 1f - VbS(a, 0.05f, s.Burst ? 0.5f : BshSink));
                V2 o = s.O;
                if (s.Burst && a >= 0f)
                    BshStain(o, a);
                if (k <= 0.01f)
                    continue;
                Circle(o, R, VbFloorC.Mix(VbBlack, 0.3f).WithAlpha(0.3f * k), 48);
                Arc(o, R + 2f, 15f * k, VbFloorC.Mix(VbBlack, 0.35f).WithAlpha(0.95f * k), 56);
                Arc(o, R + 1f, 9f * k, VbFloorC.Mix(VbMid, 0.25f).WithAlpha(0.95f * k), 56);
                float grow = Mathf.Clamp01(age / 0.3f) * k;
                for (int v = 0; v < 9; v++)
                {
                    float g = v * MathX.Tau / 9f + 0.2f, go = Mathf.Repeat(now * 1.5f + v * 0.37f, 1f), cost = -1f;
                    foreach (var h in s.Hits)  // (a stopped shot: the artery nearest it throbs, out from him)
                        if (now - h.T < 0.3f && Mathf.Abs(BshTurn(h.G - g)) < MathX.Pi / 9f)
                            cost = Mathf.Max(cost, (now - h.T) / 0.3f);
                    Vector3 way = new Vector3(g, v * 2f, grow);
                    V2 was = BshVein(o, way, 0f);
                    for (int i = 1; i <= 12; i++)
                    {
                        float u = i / 12f, w = (1.1f + 2.2f * u) * k;
                        V2 to = BshVein(o, way, u);
                        Line(was, to, w + 2f, VbDeep.Mix(VbBlack, 0.3f).WithAlpha(0.8f * k));
                        Line(was, to, w, VbMid.WithAlpha(0.95f * k));
                        was = to;
                    }
                    BshPulse(o, way, go, 3.4f * k, VbMid.Mix(VbHot, 0.8f).WithAlpha(0.95f * k));
                    if (cost >= 0f)
                        BshPulse(o, way, cost, 5.2f * k, VbHot.Mix(VbPale, 0.45f).WithAlpha(0.95f * k));
                }
                if (a < 0f)
                    IndRing(o, R + 15f, 1.5f, new Rgba(1f, 1f, 1f, 0.06f * k), 1.5f, new Rgba(1f, 0.29f, 0.39f, 0.6f * k), s.Left, 64);
            }
        }

        /// A spot `u` of the way along an artery: `way` its direction, its bend and how far out it has grown.
        static V2 BshVein(V2 o, Vector3 way, float u) => o + V2.FromAngle(way.x + 0.3f * Mathf.Sin(way.y + u * 5f) * u) * Mathf.Lerp(12f, Game.ShellRadius, u * way.z);

        /// A swelling on its way out along an artery.
        void BshPulse(V2 o, Vector3 way, float u, float r, Rgba c)
        {
            for (int i = -2; i <= 2; i++)
            {
                float at = u + 0.035f * i;
                if (at > 0f && at < 1f)
                    Circle(BshVein(o, way, at), r * (1f - 0.28f * Mathf.Abs(i)) * (0.5f + 0.5f * u), c, 9);
            }
        }

        /// The blood the burst threw on the floor, drying.
        void BshStain(V2 o, float a)
        {
            float dry = 1f - VbS(a, 0.45f, BshOver - 0.05f), u = KnUp(Mathf.Clamp01(a / 0.25f));
            if (dry <= 0.01f)
                return;
            for (int i = 0; i < 26; i++)
            {
                V2 d = V2.FromAngle(i * 2.4f), c = o + d * ((40f + 95f * VbRand(i + 5)) * (0.5f + 0.5f * u));
                float w = (5f + 11f * VbRand(i + 40)) * u * (0.5f + 0.5f * dry);
                Circle(c, w + 1.5f, VbFloorC.Mix(VbBlack, 0.4f).WithAlpha(dry), 16);
                Circle(c, w, VbFloorC.Mix(VbMid, 0.2f).WithAlpha(dry), 16);
                for (int j = 1; j <= 3; j++)  // (the tail it was thrown with)
                    Circle(c + d * (w * (0.55f + 0.5f * j)), w * (0.62f - 0.16f * j), VbFloorC.Mix(VbMid, 0.2f).WithAlpha(dry), 9);
            }
        }
    }
}
