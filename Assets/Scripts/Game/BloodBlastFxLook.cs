using System;
using System.Collections.Generic;
using UnityEngine;
using Mot = Arena.BlastMotion;

namespace Arena
{
    /// The Blood Blast in the 3D view (Docs/BloodBlastRework.md): what each of its moves puts in the arena. The solids: BloodBlastForge.cs; the poses:
    /// Views/Models/HemoClips.cs; the times: Core/BloodBlastMotion.cs; its stacks and the Blood Vortex: BloodBlastLook.cs.
    ///   - Each press (FxKind.BlastCut), Crimson Tide (BlastTide), hit (BlastHit) and gob of blood flying home (BlastDrink) is a VbShow: everything it will
    ///     draw, laid out when it starts (VbSee), by the time into the move.
    ///   - What is in his hands goes where his hands go (VbHeld), and only while his body is in that move. The rest stays where he was, and the way he faced, when it
    ///     came (its `Pin`): the show remembers his way there (VbWhere).
    ///   - VbDraw3D, both passes (from KtTrails); VbFloor, under everyone. VbTick runs the clocks, lets the drops go and shakes his own screen.
    /// A step the parry took back (or that his death did) stops: nothing that hadn't come yet does, and what was in his hands falls as drops.
    public partial class ArenaApp
    {
        struct VbDrop
        {
            public const float Pull = 780f;
            public float T, Pin, Far, Size, Land;  // from when, as of when it is placed (VbWhere), its frame's reach, px, s till the floor
            public Vector3 P, V;
            public bool Out;                       // it has left: P and V are the arena's
            public Vector3 At(float a) => new Vector3(P.x + V.x * a, P.y + V.y * a, P.z + V.z * a - 0.5f * Pull * a * a);
        }

        sealed class VbPart
        {
            public float A, B, Pin, Far;  // on from A to B; placed as of Pin (VbHand: with him; VbFree: in the arena's own frame)
            public Action<bool> Draw;
            public VbFrame At;
            public bool Placed;
        }

        const float VbHand = -2f, VbFree = -3f;

        sealed class VbShow
        {
            public int Owner, Salt, Seed;
            public HmMove Move;
            public KtClip Clip, Guard;
            public float At, Pace = 1f, Far = 1f, Unit = 1f, T, Last = -1f, End, Stop = 99f, Lands, Clock = -1f;
            public VbFrame Here;
            public readonly List<VbPart> Air = new List<VbPart>(), Floor = new List<VbPart>();
            public readonly List<Vector2> Shakes = new List<Vector2>();  // when, px
            public VbDrop[] Drops = new VbDrop[0];
            public int Dropped;
            public bool Water;  // not blood (VbDye)
            public readonly List<float> WayT = new List<float>();
            public readonly List<VbFrame> Way = new List<VbFrame>();
        }

        readonly List<VbShow> vbShows = new List<VbShow>();
        VbShow vbNew;            // the one being laid out
        float vbPin, vbReach;    // ... and where what is laid out now is placed

        // --- Laying one out (times are s into the move, places the move's own) ----------------------------------------------------

        float VbR(int a, int b) => VbRand(a * 131 + b * 17 + 5 + vbNew.Seed);
        float VbN(int a, int b) => 2f * VbR(a, b) - 1f;
        static Vector3 VbV(float x, float y, float z = 0f) => new Vector3(x, y, z);

        void VbAdd(List<VbPart> to, float a, float b, Action<bool> draw)
        {
            to.Add(new VbPart { A = a, B = b, Pin = vbPin, Far = vbReach, Draw = draw });
            vbNew.End = Mathf.Max(vbNew.End, b);
        }

        /// What is laid out from here on belongs on the floor as of `t` s, and reaches as far as the move does.
        void VbPlace(float t) { vbPin = t; vbReach = vbNew.Far; }
        /// ... goes with him.
        void VbHeld() { vbPin = VbHand; vbReach = 1f; }

        void VbDropAt(float t, Vector3 p, Vector3 v, float size)
        {
            var s = vbNew;
            if (FxCalm && s.Dropped % 3 != 0 && s.Seed % 3 != 1)
            {
                s.Seed++;
                return;
            }
            if (s.Dropped == s.Drops.Length)
                Array.Resize(ref s.Drops, Mathf.Max(64, s.Dropped * 2));
            float z = Mathf.Max(0f, p.z - 1f), land = (v.z + Mathf.Sqrt(Mathf.Max(0f, v.z * v.z + 2f * VbDrop.Pull * z))) / VbDrop.Pull;
            s.Drops[s.Dropped++] = new VbDrop { T = t, Pin = vbPin < -1f ? t : vbPin, Far = vbReach, P = p, V = v, Size = size, Land = land };
            s.End = Mathf.Max(s.End, t + land + 0.75f);
        }

        /// Out of something struck, the way `dir`.
        void VbSpurt(float t, Vector3 p, Vector3 dir, int n, float speed)
        {
            dir = dir.normalized;
            int sd = (int)(t * 977f) + (int)(p.x * 3f) + (int)(p.y * 7f);
            for (int i = 0; i < n; i++)
                VbDropAt(t, p + VbV(3f * VbN(sd + i, 1), 3f * VbN(sd + i, 2), 3f * VbN(sd + i, 3)), (dir + VbV(0.55f * VbN(sd + i, 4), 0.55f * VbN(sd + i, 5), 0.45f * VbN(sd + i, 6))) * (speed * (0.35f + 0.65f * VbR(sd + i, 7))), 1.1f + 2.3f * VbR(sd + i, 8) * VbR(sd + i, 9));
        }

        /// Out of a spot, all round and up.
        void VbSpray(float t, Vector3 p, int n, float wide, float up)
        {
            int sd = (int)(t * 733f);
            for (int i = 0; i < n; i++)
            {
                float g = i * 2.4f + VbN(sd + i, 1), v = wide * (0.25f + 0.75f * VbR(sd + i, 2));
                VbDropAt(t, p + VbV(8f * VbN(sd + i, 3), 8f * VbN(sd + i, 4)), VbV(Mathf.Cos(g) * v, Mathf.Sin(g) * v, up * (0.3f + 0.7f * VbR(sd + i, 5))), 1.3f + 3.4f * VbR(sd + i, 6) * VbR(sd + i, 7));
            }
        }

        /// The torn sheet behind what hand `s` swings, from `near` to `far` along it.
        void VbTrail(float a, float b, int s, float near, float far, float life)
        {
            var show = vbNew;
            VbAdd(show.Air, a, b + life, glow =>
            {
                // (along the move as it is written, moved over to meet the blade where his hand really has it)
                Vector3 off = vbT < b && VbGrip(show, s, out var h, out _) ? h - VbHandAt(show, vbT, s) : Vector3.zero;
                VbSheet(x => VbHandAt(show, x, s) + VbWayAt(show, x, s) * near + off, x => VbHandAt(show, x, s) + VbWayAt(show, x, s) * far + off, a, b, life, glow);
            });
        }

        /// Drops flung off it along the swing.
        void VbFling(float a, float b, int s, float far, int n, float speed)
        {
            var show = vbNew;
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.Lerp(a, b, (i + VbR(i, 11)) / n);
                Vector3 p = VbHandAt(show, t, s) + VbWayAt(show, t, s) * (far * (0.55f + 0.45f * VbR(i, 12)));
                Vector3 v = (VbHandAt(show, t + 0.006f, s) + VbWayAt(show, t + 0.006f, s) * far - VbHandAt(show, t - 0.006f, s) - VbWayAt(show, t - 0.006f, s) * far).normalized;
                VbDropAt(t, p, v * (speed * (0.4f + 0.8f * VbR(i, 13))) + VbV(30f * VbN(i, 14), 30f * VbN(i, 15), 50f * VbR(i, 16)), 1.2f + 2.4f * VbR(i, 17) * VbR(i, 18));
            }
        }

        /// What was solid runs to drops, `along` px out from hand `s`.
        void VbMelt(float t, int s, float along, int n)
        {
            var show = vbNew;
            for (int i = 0; i < n; i++)
            {
                float x = t + 0.1f * VbR(i, 21);
                Vector3 p = VbHandAt(show, x, s) + VbWayAt(show, x, s) * along + VbV(16f * VbN(i, 22), 16f * VbN(i, 23), 7f * VbN(i, 24));
                p.z = Mathf.Max(3f, p.z);
                VbDropAt(x, p, VbV(26f * VbN(i, 25), 26f * VbN(i, 26), -30f - 70f * VbR(i, 27)), 0.9f + 2f * VbR(i, 28) * VbR(i, 29));
            }
        }

        /// Three gashes hung in the air from `p` to `q`, until they burst.
        void VbRake(float t, float pop, Vector3 p, Vector3 q)
        {
            var show = vbNew;
            for (int i = -1; i <= 1; i++)
            {
                Vector3 a = p + VbV(19f * i, 0f, 9f * i), b = q + VbV(19f * i, 0f, 9f * i);
                float from = t - 0.02f + 0.012f * (i + 1), w = 12f - 2f * Mathf.Abs(i);
                VbAdd(show.Air, from, pop + 0.07f, glow => VbGash(a, b, w, from, pop, glow));
                for (int j = 0; j < 8; j++)
                {
                    var at = Vector3.Lerp(a, b, (j + 0.5f) / 8f);
                    VbDropAt(from + 0.006f * j, at, (q - p).normalized * (130f * VbR(j, 31 + i)) + VbV(0f, 0f, 30f), 1.2f + 1.8f * VbR(j, 35 + i));
                    VbDropAt(pop, at, VbV(210f * VbN(j, 41 + i), 210f * VbN(j, 45 + i), 170f * VbR(j, 49 + i)), 0.9f + 2f * VbR(j, 53 + i) * VbR(j, 57 + i));
                }
            }
        }

        void VbAddFlash(float t, Vector3 p, float r) => VbAdd(vbNew.Air, t, t + 0.16f, glow => VbFlash(p, r, t, glow));
        void VbAddCrown(float t, Vector3 c, float r, float h) => VbAdd(vbNew.Air, t, t + 0.52f, glow => VbCrown(c, r, h, t, glow));
        void VbAddRipple(float t, Vector3 c, float r) => VbAdd(vbNew.Air, t, t + 0.42f, glow => VbRipple(c, r, t, glow));
        void VbAddPool(float a, float b, Vector3 c, float r) => VbAdd(vbNew.Floor, a, b, glow => VbPool(c, r, a, b));
        void VbShake(float t, float px) => vbNew.Shakes.Add(new Vector2(t, px));

        // --- The moves ----------------------------------------------------------------------------------------------------------------

        void VbHook()
        {
            var s = vbNew;
            const float a = 0.25f, b = 0.4f;
            VbHeld();
            VbAdd(s.Air, 0.04f, 0.6f, glow => { if (VbGrip(s, 1, out var h, out var w)) VbScythe(h, w, VbS(vbT, 0.04f, 0.19f) * (1f - VbS(vbT, 0.46f, 0.6f)) * s.Far, glow); });
            VbTrail(a, b + 0.02f, 1, 34f * s.Far, 84f * s.Far, 0.15f);
            VbFling(a, b, 1, 82f * s.Far, 34, 150f);
            VbMelt(0.5f, 1, 44f, 26);
        }

        void VbClaws()
        {
            var s = vbNew;
            const float one = Mot.RakeOne, two = Mot.RakeTwo, pop = Mot.RakePop;
            VbHeld();
            VbAdd(s.Air, 0.02f, pop, glow =>
            {
                float k = VbS(vbT, 0.02f, 0.12f) * (1f - VbS(vbT, 0.47f, 0.56f));
                for (int side = -1; side <= 1; side += 2)
                    if (VbGrip(s, side, out var h, out var w))
                        VbTalons(h, w, k, glow);
            });
            VbFling(one - 0.03f, one + 0.04f, 1, 40f, 16, 190f);
            VbFling(two - 0.03f, two + 0.04f, -1, 40f, 16, 190f);
            Vector3 c = VbV(112f, -2f, 32f);
            VbPlace(one);
            VbRake(one, pop, c + VbV(-40f, 50f, 2f), c + VbV(34f, -50f, 4f));
            VbPlace(two);
            VbRake(two, pop, c + VbV(-34f, -52f, 30f), c + VbV(40f, 44f, -22f));
            VbAddFlash(pop, c, 52f);
            VbSpray(pop, c, 46, 150f, 120f);
            VbShake(pop, 7f);
        }

        void VbWheels()
        {
            var s = vbNew;
            const float go = Mot.SawGo, end = Mot.SawEnd, r = Mot.SawR;
            for (int side = -1; side <= 1; side += 2)
            {
                int k = side;
                Func<float, Vector3> roll = x => { Mot.SawAt(x, k, out float ahead, out float right); return VbV(ahead, right, r * 0.86f); };
                vbPin = VbFree;
                VbAdd(s.Air, 0.06f, end + 0.02f, glow =>
                {
                    float x = vbT, off = VbS(x, go - 0.02f, go + 0.07f);
                    var from = VbWhere(s, Mathf.Min(x, go));
                    Vector3 at = from.At(roll(x), s.Far);
                    if (off < 1f)
                    {
                        if (!VbGrip(s, 1, out var hr, out _) || !VbGrip(s, -1, out var hl, out _))
                            return;
                        at = Vector3.Lerp(s.Here.At((hr + hl) * 0.5f + VbV(8f, k * 9f, 6f)), at, off);
                    }
                    Vector3 v = roll(x + 0.01f) - roll(x - 0.01f);
                    v.z = 0f;
                    v = Vector3.Lerp(Vector3.right, v.sqrMagnitude < 1e-4f ? Vector3.right : v.normalized, VbS(x, go, go + 0.1f)).normalized;
                    VbSaw(at, from.Way(v), r * VbS(x, 0.06f, 0.26f), x * 26f, x > go, glow);
                });
                VbPlace(go);
                VbAdd(s.Floor, go + 0.07f, end + 0.8f, glow => VbGroove(roll, go + 0.07f, end));
                for (int i = 0; i < 52; i++)
                {
                    float x = Mathf.Lerp(go + 0.05f, end, i / 52f);
                    Vector3 p = roll(x), back = roll(x - 0.01f) - roll(x + 0.01f);
                    back.z = 0f;
                    p.z = 5f;
                    VbDropAt(x, p, back.normalized * (70f + 130f * VbR(i, 1)) + VbV(40f * VbN(i, 2), 46f * VbN(i, 3), 110f + 130f * VbR(i, 4)), 1.3f + 2.2f * VbR(i, 5));
                }
            }
            Vector3 c = VbV(214f, 0f, 24f);
            VbAddFlash(end, c, 50f);
            VbAddCrown(end, VbV(214f, 0f), 30f, 46f);
            VbSpray(end, c, 54, 190f, 170f);
            VbShake(end, 7f);
        }

        void VbThorns()
        {
            var s = vbNew;
            const float at = Mot.BriarAt;
            VbPlace(at);
            VbShake(at, 6f);
            VbAddCrown(at, VbV(26f, 0f), 16f, 26f);
            for (int i = 0; i < Mot.BriarRanks; i++)
            {
                int n = i < 1 ? 2 : i < 3 ? 4 : 5;
                float from = Mot.BriarWhen(i), x0 = Mot.BriarX + Mot.BriarStep * i, wide = Mot.BriarWide(i), high = 36f + 9f * i;
                VbShake(from, 1.5f + 0.5f * i);
                for (int j = 0; j < n; j++)
                {
                    int sd = i * 11 + j;
                    float y = Mathf.Lerp(-wide, wide, j / (n - 1f)) - 3f + 5f * VbN(sd, 1), h = high * (0.8f + 0.35f * VbR(sd, 2)), born = from + 0.02f * VbR(sd, 6), die = 0.8f + 0.02f * i + 0.03f * VbR(sd, 7);
                    Vector3 foot = VbV(x0 + 9f * VbN(sd, 3), y), tip = foot + VbV(20f + 9f * VbN(sd, 4), 0.28f * y + 8f * VbN(sd, 5), h);
                    VbAdd(s.Air, born, die + 0.1f, glow => VbThorn(foot, tip, 3.6f + 0.055f * h, VbSpring((vbT - born) / 0.13f) * (1f - VbS(vbT, die, die + 0.1f)), glow));
                    VbAddPool(born, born + 0.9f, foot, 11f);
                    VbSpurt(born, foot + VbV(0f, 0f, 4f), VbV(0.3f, 0f, 1f), 5, 150f);
                    for (int k = 0; k < 7; k++)
                        VbDropAt(die, Vector3.Lerp(foot, tip, (k + 1f) / 8f), VbV(50f * VbN(sd, k), 50f * VbN(sd, k + 9), 40f * VbR(sd, k + 20)), 1.6f + 2f * VbR(sd, k + 30));
                }
            }
        }

        void VbMoonfall()
        {
            var s = vbNew;
            const float at = Mot.MoonAt;
            VbHeld();
            VbAdd(s.Air, 0.12f, 1.36f, glow => { if (VbGrip(s, 1, out var h, out var w)) VbMoon(h, w, VbSide(s), VbS(vbT, 0.12f, 0.42f) * (1f - VbS(vbT, 1.2f, 1.36f)) * s.Far, glow); });
            VbAdd(s.Air, 0.06f, 0.44f, glow => { if (VbGrip(s, 1, out var h, out var w)) VbDraw(h + w * 40f, 58f, (vbT - 0.06f) / 0.38f, glow); });
            VbTrail(0.48f, at + 0.01f, 1, 22f * s.Far, 122f * s.Far, 0.17f);
            VbFling(0.5f, at, 1, 112f * s.Far, 60, 110f);
            VbMelt(1.22f, 1, 62f, 40);
            VbPlace(at);
            VbShake(at, 16f);
            VbAddFlash(at, VbV(112f, 0f, 14f), 90f);
            VbAddRipple(at, VbV(112f, 0f), 138f);
            VbAddRipple(at + 0.06f, VbV(112f, 0f), 96f);
            VbAdd(s.Floor, at, at + 0.9f, glow => VbFloorWave(VbV(34f, 0f), VbV(232f, 0f), at));
            for (int i = 0; i < 10; i++)
                for (int e = -1; e <= 1; e += 2)
                {
                    float x = 52f + 19f * i, from = at + 0.012f * i, h = 54f + 46f * VbR(i, e + 5) * Mathf.Sin(0.4f + 0.28f * i), w = 6.5f + 3f * VbR(i, e + 8);
                    Vector3 foot = VbV(x, e * 3f), lean = VbV(6f, e * (26f + 10f * VbR(i, e + 2)));
                    VbAdd(s.Air, from, from + 0.5f, glow => VbGeyser(foot, lean, h, w, from, 0.5f, glow));
                }
            VbAddCrown(at + 0.01f, VbV(118f, 0f), 54f, 66f);
            VbSpray(at, VbV(118f, 0f, 8f), 90, 200f, 290f);
            VbAddPool(at, 1.9f, VbV(122f, 0f), 62f);
        }

        void VbRidden()
        {
            var s = vbNew;
            const float crash = Mot.TideCrash;
            Func<float, float> high = x => 74f * VbS(x, 0.28f, 0.62f) * (1f - Mathf.Pow(Mathf.Clamp01((x - crash + 0.1f) / 0.2f), 2f));
            VbPlace(0.1f);
            VbAddPool(0.1f, 0.7f, VbV(-4f, 0f), 54f);
            vbPin = VbFree;
            VbAdd(s.Air, 0.28f, crash + 0.12f, glow =>
            {
                vbIn = VbWhere(s, Mathf.Min(vbT, crash));
                vbFar = s.Far;
                VbTide(VbV(20f, 0f), high(vbT), 112f * VbS(vbT, 0.24f, 0.56f), VbS(vbT, 0.5f, 0.8f) + 0.5f * VbS(vbT, crash - 0.1f, crash + 0.08f), vbT, glow);
            });
            VbShake(0.4f, 5f);
            VbHeld();
            vbReach = s.Far;
            VbSpurt(0.3f, VbV(6f, 0f, 20f), Vector3.forward, 8, 90f);
            for (int i = 0; i < 130; i++)  // off its crest (each from where he is as it goes)
            {
                float x = Mathf.Lerp(0.46f, crash, i / 130f), u = VbN(i, 1);
                VbDropAt(x, VbV(34f - 26f * u * u, 104f * u, high(x) * Mathf.Sqrt(1f - 0.9f * u * u)), VbV(150f + 90f * VbR(i, 2), 40f * u, 10f + 70f * VbR(i, 3)), 1.4f + 2.4f * VbR(i, 4));
            }
            VbPlace(crash);
            Vector3 c = VbV(Mot.TideCrashX, 0f);
            VbShake(crash, 17f);
            VbAddFlash(crash, c + VbV(0f, 0f, 18f), 92f);
            for (int i = -2; i <= 2; i++)
                VbAddCrown(crash + 0.02f * Mathf.Abs(i), c + VbV(-5f * i * i, 40f * i), 30f, 66f - 9f * Mathf.Abs(i));
            VbAddRipple(crash, c, 150f);
            VbSpray(crash, c + VbV(0f, 0f, 10f), 110, 230f, 270f);
            VbAddPool(crash, 2.5f, c, 74f);
        }

        // --- What starts one ------------------------------------------------------------------------------------------------------------

        /// A new effect (HmSee): a press, a Tide, a hit, blood on its way home.
        void VbSee(Effect fx)
        {
            if (!In3D || !fxOn || fx.Kind != FxKind.BlastCut && fx.Kind != FxKind.BlastTide && fx.Kind != FxKind.BlastHit && fx.Kind != FxKind.BlastDrink)
                return;
            V2 to = fx.Pos2 - fx.Pos;
            var s = vbNew = new VbShow { Salt = pwSalt, At = KtClock - fx.T, Seed = (int)Mathf.Abs((int)(fx.Pos.X * 3f) + (int)(fx.Pos.Y * 7f)) % 997 };
            if (fx.Kind == FxKind.BlastHit)
            {
                s.Here = new VbFrame { O = fx.Pos, F = to.IsZero ? new V2(1f, 0f) : to.Normalized() };
                s.Here.S = -s.Here.F.Orthogonal();
                VbPlace(0f);
                VbAddFlash(0f, VbV(-4f, 0f, 26f), 24f * fx.Radius);
                VbSpurt(0f, VbV(0f, 0f, 24f), VbV(1f, 0f, 0.7f), Mathf.RoundToInt(10f * fx.Radius), 210f);
            }
            else if (fx.Kind == FxKind.BlastDrink)
            {
                int id = Mathf.RoundToInt(fx.Pos2.X), seed = Mathf.RoundToInt(fx.Pos2.Y);
                float from = fx.Radius, there = from + Game.BlastDrinkTime;
                Vector3 at = new Vector3(fx.Pos.X, fx.Pos.Y, 24f);
                vbPin = VbFree;
                vbReach = 1f;
                VbAdd(s.Air, from, there + 0.26f, glow =>
                {
                    var p = BlbOwner(id);
                    if (p != null)
                        VbHome(at, new Vector3(p.Disp.X, p.Disp.Y, 30f), from, there, seed, glow);
                });
            }
            else
            {
                bool tide = fx.Kind == FxKind.BlastTide;
                int code = Mathf.RoundToInt(fx.Radius), step = tide ? 0 : code % 10;
                var p = BlbOwner(tide ? code : code / 10);
                var m = Mot.Of(step);
                if (p == null || !tide && m == null)
                    return;
                s.Owner = p.Id;
                s.Move = tide ? HmMove.TideRide : HmMove.BlastHook + step - 1;
                s.Clip = HmClipOf(s.Move).C;
                s.Guard = HmGuardOf(WeaponId.BloodBlast);
                s.Unit = p.Def.BodyR / 18f * MsHeroU;
                s.Far = to.Length / (tide ? 100f : m.Reach);
                s.Pace = tide ? 1f : m.Dur / Mathf.Max(0.08f, fx.Dur - Game.BlastFxTail);
                s.At = KtClock - fx.T;
                s.Lands = tide ? 0f : m.Lands;
                HmPlay(p, s.Move, fx.T, s.Pace);
                switch (step)
                {
                    case Mot.Hook: VbHook(); break;
                    case Mot.Talons: VbClaws(); break;
                    case Mot.Saws: VbWheels(); break;
                    case Mot.Briar: VbThorns(); break;
                    case Mot.Moon: VbMoonfall(); break;
                    default: VbRidden(); break;
                }
            }
            vbShows.Add(s);
        }

        // --- Where things are ----------------------------------------------------------------------------------------------------------

        static readonly float[] vbKeys = new float[KtN];

        /// Hand `s` (1 his right, -1 his left) as the move is written, `t` s into it, and the way it points: in his own frame.
        static Vector3 VbHandAt(VbShow show, float t, int s)
        {
            VbPoseAt(show, t);
            return KtAt(vbKeys, V2.Zero, 0f, show.Unit, KtV(vbKeys, s > 0 ? KtHand : KtLeft));
        }

        static Vector3 VbWayAt(VbShow show, float t, int s)
        {
            VbPoseAt(show, t);
            int k = s > 0 ? KtBlade : TmBlade;
            return KtTurn(vbKeys, KtWay(vbKeys[k], vbKeys[k + 1]));
        }

        static void VbPoseAt(VbShow show, float t)
        {
            for (int k = 0; k < KtN; k++)
                vbKeys[k] = show.Clip.At(k, t, show.Guard.At(k, 0f, 0f));
        }

        HmBody VbBody(VbShow s)
        {
            var p = BlbOwner(s.Owner);
            if (p == null || !HmPosed(p) || s.T > s.Stop)
                return null;
            var b = HmBodyOf(p);
            return b.Move == s.Move && Mathf.Abs(b.At - s.At) < 0.03f ? b : null;
        }

        /// Where his hand really is and the way it points, in his own frame: false once his body has left the move.
        bool VbGrip(VbShow s, int side, out Vector3 h, out Vector3 w)
        {
            h = w = Vector3.zero;
            var b = VbBody(s);
            if (b == null)
                return false;
            var v = b.K.Now;
            int k = side > 0 ? KtBlade : TmBlade;
            h = KtAt(v, V2.Zero, 0f, s.Unit, KtV(v, side > 0 ? KtHand : KtLeft));
            w = KtTurn(v, KtWay(v[k], v[k + 1]));
            return true;
        }

        /// To the right of his turning body.
        Vector3 VbSide(VbShow s)
        {
            var b = VbBody(s);
            return b == null ? Vector3.up : KtTurn(b.K.Now, Vector3.up);
        }

        /// Where he was and the way he faced `t` s into the move (now, if that is still to come).
        static VbFrame VbWhere(VbShow s, float t)
        {
            int n = s.WayT.Count;
            if (n == 0 || t >= s.WayT[n - 1])
                return s.Here;
            int i = s.WayT.BinarySearch(t);
            if (i < 0)
                i = ~i;
            if (i == 0)
                return s.Way[0];
            VbFrame a = s.Way[i - 1], b = s.Way[i];
            float u = (t - s.WayT[i - 1]) / Mathf.Max(1e-4f, s.WayT[i] - s.WayT[i - 1]);
            b.O = V2.Lerp(a.O, b.O, u);
            return b;
        }

        // --- Every frame ------------------------------------------------------------------------------------------------------------------

        void VbTick()
        {
            float now = KtClock;
            for (int i = vbShows.Count - 1; i >= 0; i--)
            {
                var s = vbShows[i];
                if (s.Salt != pwSalt || s.Clock == now)
                    continue;
                bool first = s.Clock < 0f;
                s.Clock = now;
                s.T = (now - s.At) * s.Pace;
                if (s.T > s.End + 0.1f || s.T < -0.1f)
                {
                    vbShows.RemoveAt(i);
                    continue;
                }
                var p = s.Owner == 0 ? null : BlbOwner(s.Owner);
                if (s.Owner != 0 && s.Stop > 90f)
                {
                    bool gone = p == null || p.Downed, away = gone || p.Weapon.Id != WeaponId.BloodBlast;  // (as the host ends it: TickBlastRuns, TickTide)
                    if (gone || (s.Move == HmMove.TideRide ? s.T < Mot.TideCrash && (away || p.StunT > 0f) : s.T < s.Lands && (away || p.Parrying || p.ParryActive)))
                        VbStop(s, p);
                }
                if (p != null)
                {
                    s.Here.O = p.Disp;
                    KtAxes(p.Aim, out s.Here.F, out s.Here.S);
                    s.WayT.Add(s.T);
                    s.Way.Add(s.Here);
                }
                for (int k = 0; k < s.Dropped; k++)
                {
                    var d = s.Drops[k];
                    if (d.Out || d.T > s.T)
                        continue;
                    var at = VbWhere(s, d.Pin);
                    d.P = at.At(d.P, d.Far);
                    d.V = at.Way(d.V);
                    d.Out = true;
                    s.Drops[k] = d;
                }
                if (!first && s.Owner == game.MyId && s.Salt == 0 && !FxCalm)
                    foreach (var k in s.Shakes)
                        if (k.x > s.Last && k.x <= s.T && k.x < s.Stop)
                            Rattle(k.y, 0.22f);
                s.Last = s.T;
            }
        }

        /// The move goes no further: what hadn't come doesn't, and what he held falls.
        void VbStop(VbShow s, Player p)
        {
            bool held = VbGrip(s, 1, out var h, out var w);
            s.Stop = s.T;
            for (int k = 0; k < s.Dropped; k++)
                if (!s.Drops[k].Out)
                    s.Drops[k].T = 999f;
            if (!held)
                return;
            vbNew = s;
            VbHeld();
            for (int i = 0; i < 18; i++)
                VbDropAt(s.T, h + w * (70f * VbR(i, 61)), VbV(40f * VbN(i, 62), 40f * VbN(i, 63), 30f * VbN(i, 64)), 1f + 2f * VbR(i, 65));
            HmPlay(p, HmMove.None, 0f, 1f);
        }

        bool VbBegin(VbShow s, VbPart part)
        {
            if (s.T < part.A || s.T >= part.B || part.A > s.Stop || s.T > s.Stop && part.Pin < -1f)
                return false;
            vbT = s.T;
            vbFar = part.Far;
            if (part.Pin == VbHand)
                vbIn = s.Here;
            else if (part.Pin == VbFree)
                VbPlain();
            else
            {
                if (!part.Placed)
                {
                    part.At = VbWhere(s, part.Pin);
                    part.Placed = s.T >= part.Pin;
                }
                vbIn = part.At;
            }
            return true;
        }

        /// The blood in the air, in both passes (from HmDraw).
        void VbDraw3D(bool glow)
        {
            if (vbShows.Count == 0)
                return;
            VbTick();
            foreach (var s in vbShows)
            {
                if (s.Salt != pwSalt)
                    continue;
                VbDye(s.Water);
                foreach (var part in s.Air)
                    if (VbBegin(s, part))
                        part.Draw(glow);
                if (!glow && s.Dropped > 0)
                    VbDrops(s);
            }
            VbDye(false);
            VbPlain();
        }

        void VbDrops(VbShow s)
        {
            EfAir(20f);
            for (int i = 0; i < s.Dropped; i++)
            {
                var d = s.Drops[i];
                float a = s.T - d.T;
                if (!d.Out || a < 0f || a >= d.Land || a > 1.3f)
                    continue;
                Vector3 p = VbOver(d.At(a)), q = VbOver(d.At(Mathf.Max(0f, a - 0.05f)));
                if ((p - q).magnitude > d.Size * 1.6f)
                    EfBar(p, q, d.Size * 1.75f, d.Size * 0.15f, VbMid, VbMid.Mix(VbDeep, 0.6f));
                EfBall(VbXY(p), p.z, d.Size * 0.92f, VbMid, 7);
                if (d.Size > 2f)
                    EfBall(VbXY(p), p.z + d.Size * 0.35f, d.Size * 0.28f, VbPale, 5);
            }
            EfEnd();
        }

        /// What it leaves on the floor, under everyone.
        void VbFloor()
        {
            if (vbShows.Count == 0 || !In3D)
                return;
            VbTick();
            foreach (var s in vbShows)
            {
                if (s.Salt != pwSalt)
                    continue;
                VbDye(s.Water);
                foreach (var part in s.Floor)
                    if (VbBegin(s, part))
                        part.Draw(false);
                for (int i = 0; i < s.Dropped; i++)  // the drops' stains
                {
                    var d = s.Drops[i];
                    float a = s.T - d.T - d.Land;
                    if (!d.Out || a < 0f || a > 0.75f || d.Size < 1.5f)
                        continue;
                    Circle(VbXY(d.At(d.Land)), d.Size * 1.25f * Mathf.Min(1f, 0.5f + a / 0.05f) * (1f - VbS(a, 0.35f, 0.75f)), VbFloorC, 9);
                }
            }
            VbDye(false);
            VbPlain();
        }

        /// The floor ripple under Blood Moon and where the Tide breaks (GroundRippleLook.cs): where, how far, and when it lands on the effect's clock.
        bool VbGround(Effect fx, out V2 at, out float reach, out float lands)
        {
            bool tide = fx.Kind == FxKind.BlastTide;
            at = fx.Pos;
            reach = lands = 0f;
            int id = Mathf.RoundToInt(fx.Radius);
            if (!tide && id % 10 != Mot.Moon)
                return false;
            id = tide ? id : id / 10;
            var move = tide ? HmMove.TideRide : HmMove.BlastMoon;
            var s = vbShows.Find(q => q.Owner == id && q.Move == move && q.Salt == pwSalt && Mathf.Abs(KtClock - q.At - fx.T) < 0.1f);
            float when = tide ? Mot.TideCrash : Mot.MoonAt;
            if (s == null || s.Stop < when)
                return false;
            at = VbXY(VbWhere(s, when).At(VbV(tide ? Mot.TideCrashX : 112f, 0f), s.Far));
            reach = (tide ? Mot.TideCrashR : 120f) * s.Far;
            lands = when / s.Pace;
            return true;
        }
    }
}
