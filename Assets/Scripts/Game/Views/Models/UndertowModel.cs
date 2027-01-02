using System;
using UnityEngine;

namespace Arena
{
    /// The Air Cannon's Undertow (its Alt, the suction) in the 3D view: the gun turns itself into an intake (GnSuction: the vanes round its bell flip
    /// out to a wide mouth and a fan runs up the throat) and a whirl of air stands in the pull's cone (DrawUndertow3D), its far end the reach and its
    /// near end the bell: a clear skin, blades of air winding in, rings falling into the mouth, grit and dust torn off the floor.
    /// Drawing only: the pull is in Core/AirCannon.cs, its floor marks and its look from above in AirCannonLook.cs.
    public partial class ArenaApp
    {
        const float UnOpen = 0.2f, UnShut = 0.3f;  // s: the whirl reaching out, and falling back into the bell

        sealed class UnPull { public float On, Turn, Seen; }  // 0-1 how far it is up; the fan's turn, rad; when it was last worked out
        readonly System.Collections.Generic.Dictionary<int, UnPull> unPulls = new System.Collections.Generic.Dictionary<int, UnPull>();

        /// How far a player's suction is up now.
        UnPull UndertowOf(Player p)
        {
            UnPull k;
            float now = Time.unscaledTime;
            if (!unPulls.TryGetValue(p.Id, out k))
                unPulls[p.Id] = k = new UnPull { Seen = now };
            float dt = Mathf.Clamp(now - k.Seen, 0f, 0.1f);
            if (dt > 0f)
            {
                k.Seen = now;
                k.On = Mathf.MoveTowards(k.On, p.RepelPull && !p.Downed ? 1f : 0f, dt / (p.RepelPull ? UnOpen : UnShut));
                k.Turn = (k.Turn + dt * 26f * Mathf.Max(k.On, 0.8f * AcCharge(p))) % MathX.Tau;
            }
            return k;
        }

        // --- The gun ----------------------------------------------------------------------------------------------------------

        const int UnVanes = 8;

        /// The bell's vanes and its fan, in the gun's own frame (GnSoldier): folded back along the bell, or `open1` of the way open round the mouth (the suction, or a charge).
        void GnSuction(UnPull k, float open1, float t, Rgba hot)
        {
            float on = Mathf.SmoothStep(0f, 1f, open1), flap = Mathf.SmoothStep(0f, 1f, k.On);  // (only the suction flaps them)
            wpHot = hot;
            for (int i = 0; i < UnVanes; i++)
            {
                float a = MathX.Tau * (i + 0.5f) / UnVanes, open = Mathf.Lerp(213f, 38f, on) * MathX.Pi / 180f + 0.02f * flap * Mathf.Sin(t * 43f + i * 2.4f);
                Vector3 rad = gS * Mathf.Cos(a) + gU * Mathf.Sin(a);
                float c = Mathf.Cos(open), s = Mathf.Sin(open);
                GnSet("AirCannonVane", G(18f, 9.5f * Mathf.Cos(a), 2.2f + 9.5f * Mathf.Sin(a)), gF * c + rad * s, rad * c - gF * s, 1f);
            }
            if (on > 0.02f)
            {
                Vector3 up = gU * Mathf.Cos(k.Turn) + gS * Mathf.Sin(k.Turn);
                GnSet("AirCannonFan", G(Mathf.Lerp(11f, 16.8f, on), 0f, 2.2f), gF, up, Mathf.Lerp(0.5f, 1f, on));
            }
        }

        /// A Soldier gun's part at `at` (from G), pointing along `x`, its top toward `z`.
        void GnSet(string part, Vector3 at, Vector3 x, Vector3 z, float size)
        {
            var g = WpFind(part, Kit.Soldier);
            if (g == null)
                return;
            const float k = M3Scale / MsHeroU;
            float unit = mU;
            mU = unit / M3Scale * MsHeroU;
            BmPlace(at * k, x, z);
            bmScale = k * size;
            bmTint = wpTint; bmHot = wpHot;
            BmDraw(g.M.Part(g.Name, BmLevel), 1f, 0f);
            bmTint = Rgba.White; bmHot = default(Rgba);
            mU = unit;
        }

        // --- The whirl --------------------------------------------------------------------------------------------------------

        struct UnFunnel
        {
            public V2 C, Off;                        // the player; how far to the side of them the bell is held
            public float Aim, From, To, Half, Z, Mouth;  // the bell and the far end, px out; half the cone; the bell's height and how wide the mouth is
        }

        const float UnTall = 46f;   // px: half as high as it is at its far end
        const float UnTwist = 7.4f; // rad an air blade winds round on its way in

        /// A spot on the whirl: `u` from the mouth (0) to its far end (1), `ang` round it (0: its right side, a quarter turn: its top), `r` from its middle (0) to its skin (1).
        static Vector3 UnAt(ref UnFunnel f, float u, float ang, float r = 1f)
        {
            float d = Mathf.Lerp(f.From, f.To, u), wide = Mathf.Lerp(f.Mouth, f.To * f.Half, Mathf.Pow(u, 1.2f)), tall = Mathf.Lerp(f.Mouth, UnTall, Mathf.Pow(u, 0.9f));
            float z = Mathf.Lerp(f.Z, 30f, u) + tall * r * Mathf.Sin(ang);
            return EfV(RepulseAt(f.C, f.Off, f.Aim + Mathf.Min(f.Half * 1.2f, wide / d) * r * Mathf.Cos(ang), d), Mathf.Max(0.6f, z));
        }

        /// The whirl of `p`'s pull, `k.On` of the way out.
        void DrawUndertow3D(Player p, UnPull k, float reach, float half)
        {
            float t = Time.unscaledTime, on = EaseOut3(k.On);
            V2 dir = V2.FromAngle(p.Aim), right = new V2(-dir.Y, dir.X), at;
            var f = new UnFunnel { C = p.Disp, Aim = p.Aim, Half = half, Z = PvShotLift, From = p.Def.BodyR + 25f, Mouth = 15f };
            float gz;
            if (GunTipOf(p, 1, out at, out gz) && gz > 0f)
            {
                V2 rel = at - p.Disp;
                f.From = Mathf.Max(20f, rel.Dot(dir)) + 11f; f.Off = right * rel.Dot(right); f.Z = gz;
            }
            f.To = Mathf.Lerp(f.From + 12f, reach, on);
            int few = fxReduced ? 2 : 1;

            UnSkin(ref f, t, on);
            // The blades of air, winding in.
            int blades = fxReduced ? 3 : 6;
            for (int i = 0; i < blades; i++)
                UnBlade(ref f, MathX.Tau * i / blades + t * 5.5f, i % 2 == 0 ? 0.34f : 0.2f, (i % 2 == 0 ? 0.9f : 0.6f) * on);
            // Rings falling into the mouth, faster the nearer.
            for (int j = 0; j < 4; j += few)
            {
                float v = (t * 1.25f + j * 0.25f) % 1f, u = 1f - v * v;
                UnRing(ref f, u * 0.97f, 1.4f + 1.6f * u, PullPale.WithAlpha(0.55f * on * Mathf.Min(1f, v * 5f)));
            }
            // Grit going round and in, and the dust it leaves the floor in.
            for (int i = 0; i < 22; i += few)
            {
                float h = EfNoise(i * 31 + 7), h2 = EfNoise(i * 57 + 3), v = (t * (0.75f + 0.4f * Mathf.Abs(h)) + i * 0.381f) % 1f, u = 1f - v * v;
                Vector3 g = UnAt(ref f, u, i * 2.4f + t * 5.5f - UnTwist * (1f - u), 0.45f + 0.45f * Mathf.Abs(h2));
                EfShard(g, (2.2f + 2f * Mathf.Abs(h)) * (0.45f + 0.55f * u), i + t * 11f, new Rgba(0.72f, 0.66f, 0.86f, on * Mathf.Min(1f, v * 6f)), 0.55f, 0.5f);
            }
            for (int i = 0; i < 10; i += few)
            {
                float v = (t * 0.8f + i * 0.618f) % 1f, u = 1f - v * v, side = Mathf.Sin(i * 2.7f) * 0.8f;
                Vector3 g = UnAt(ref f, u, side > 0f ? -0.5f : MathX.Pi + 0.5f, Mathf.Abs(side));
                EfPuff(new V2(g.x, g.y), Mathf.Max(5f, g.z), 5f + 13f * u, new Rgba(0.66f, 0.58f, 0.86f, 0.2f * on * Mathf.Min(1f, 5f * v) * Mathf.Min(1f, 4f * u)));
            }
            // The mouth: the light in the bell.
            float throb = 0.75f + 0.25f * Mathf.Sin(t * 20f);
            V2 mouth = p.Disp + dir * (f.From - 9f) + f.Off;
            EfPuff(mouth, f.Z, 20f, PullViolet.WithAlpha(0.3f * throb * on));
            EfBall(mouth, f.Z, 3.6f * on, PullPale.WithAlpha(0.85f * throb * on), 10);
        }

        /// Its clear skin: hardly there from above, thicker down its sides, bands of shade turning with the blades.
        void UnSkin(ref UnFunnel f, float t, float on)
        {
            int cols = fxReduced ? 8 : 16;
            const int rows = 10;
            const float a0 = -0.3f, a1 = MathX.Pi + 0.3f;
            for (int j = rows - 1; j >= 0; j--)
            {
                float u0 = (float)j / rows, u1 = (j + 1f) / rows;
                for (int i = 0; i < cols; i++)
                {
                    float p0 = Mathf.Lerp(a0, a1, (float)i / cols), p1 = Mathf.Lerp(a0, a1, (i + 1f) / cols);
                    Vector3 a = UnAt(ref f, u0, p0), b = UnAt(ref f, u1, p0), c = UnAt(ref f, u1, p1), d = UnAt(ref f, u0, p1);
                    EfSolidAt(new V2((a.x + c.x) * 0.5f, (a.y + c.y) * 0.5f));
                    EfQuadCam(EfCam(a), EfCam(b), EfCam(c), EfCam(d), UnInk(u0, p0, t, on), UnInk(u1, p0, t, on), UnInk(u1, p1, t, on), UnInk(u0, p1, t, on));
                    EfSolidDone();
                }
            }
        }

        static Color UnInk(float u, float ang, float t, float on)
        {
            float side = Mathf.Cos(ang), band = 0.5f + 0.5f * Mathf.Sin(3f * (ang - t * 5.5f + UnTwist * (1f - u)));
            float a = (0.03f + 0.15f * side * side + 0.07f * band) * Mathf.Min(1f, (1f - u) * 6f + 0.15f) * Mathf.Min(1f, u * 9f + 0.1f) * (1f + 0.8f * (1f - u));
            return EfInk(PullDeep.Mix(PullViolet, band).WithAlpha(a * on));
        }

        /// One blade of air: a band on the skin from the far end to the mouth, bright along the edge it leads with.
        void UnBlade(ref UnFunnel f, float phase, float wide, float a)
        {
            int n = fxReduced ? 14 : 26;
            Vector3 p0 = default(Vector3), m0 = p0, q0 = p0;
            Color ce = default(Color), cm = ce, cq = ce;
            for (int i = 0; i <= n; i++)
            {
                float u = 1f - (float)i / n, ang = phase - UnTwist * (1f - u), w = wide * (0.5f + 0.5f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.12f + 0.75f * (1f - u))));
                float lit = Mathf.Sin(ang), ink = a * Mathf.Clamp01((1f - u) * 5f) * Mathf.Min(1f, u * 9f + 0.25f) * (lit > 0f ? 1f : Mathf.Max(0.15f, 1f + 1.3f * lit));  // (its underside, by the floor, fainter)
                Vector3 p1 = EfCam(UnAt(ref f, u, ang)), m1 = EfCam(UnAt(ref f, u, ang - w * 0.35f)), q1 = EfCam(UnAt(ref f, u, ang - w * 2.2f, 0.97f));
                Color ne = EfInk(PullPale.WithAlpha(ink)), nm = EfInk(PullViolet.WithAlpha(ink * 0.7f)), nq = EfInk(PullDeep.WithAlpha(0f));
                if (i > 0)
                {
                    Vector3 mid = UnAt(ref f, u, ang);
                    EfSolidAt(new V2(mid.x, mid.y));
                    EfQuadCam(p0, p1, m1, m0, ce, ne, nm, cm);
                    EfQuadCam(m0, m1, q1, q0, cm, nm, nq, cq);
                    EfSolidDone();
                }
                p0 = p1; m0 = m1; q0 = q1; ce = ne; cm = nm; cq = nq;
            }
        }

        void UnRing(ref UnFunnel f, float u, float w, Rgba ink)
        {
            int n = fxReduced ? 12 : 22;
            Vector3 p = UnAt(ref f, u, -0.3f);
            for (int i = 1; i <= n; i++)
            {
                float v = (float)i / n;
                Vector3 q = UnAt(ref f, u, Mathf.Lerp(-0.3f, MathX.Pi + 0.3f, v));
                EfStick(p, q, w, w, ink, ink);
                p = q;
            }
        }
    }
}
