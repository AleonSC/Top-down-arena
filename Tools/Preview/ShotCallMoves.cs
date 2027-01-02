using System; using System.Collections.Generic; using System.Linq; using Arena; using UnityEngine;
// The Calling weapons' reworks themselves (ShotCallMock.cs is the stage they act on; Docs/CallingWeaponsRework.md says what each is). <weapon>-a and -b: a whole weapon each, its Fire and then its Alt; the
// shoulder mounts work by themselves and have no Alt.
namespace Arena
{
    public static partial class CallMoves
    {
        public static readonly Dictionary<string, CallingId> Calls = new Dictionary<string, CallingId> { ["siege"] = CallingId.SiegeCannon, ["slug"] = CallingId.SlugBreacher, ["flak"] = CallingId.FlakMount, ["defib"] = CallingId.DefibCannon, ["nano"] = CallingId.NanoSprayer, ["tether"] = CallingId.LifelineTether,
            ["spike"] = CallingId.Railspike, ["pod"] = CallingId.RocketPod, ["mini"] = CallingId.ShoulderMinigun };
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static Vector3 Dir(float a, float r = 1f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float In(float t, float a, float b) { float u = L(t, a, b); return u * u * u; }
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static Vector3 Mix(Vector3 a, Vector3 b, float u) => a + (b - a) * u;
        static bool On(float t, float a, float b) => t >= a && t < b;
        static float Ang(Vector3 v) => Mathf.Atan2(v.y, v.x);
        static Vector3 Arc(Vector3 a, Vector3 b, float u, float high) => Mix(a, b, u) + V(0f, 0f, high * 4f * u * (1f - u));
        static Vector3 Flat(Vector3 v) { v.z = 0f; return v; }
        static float N(int i) { float s = Mathf.Sin(i * 127.1f + 11.7f) * 43758.5453f; return s - Mathf.Floor(s); }  // 0..1
        static List<BarMock.Foe> Stand(CallMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new BarMock.Foe { Stand = V(xy[i], xy[i + 1]) }); return m.Foes; }

        /// A value through points in time (t, value, t, value, ...), at rest at each: strafing one way, then the other.
        static float Path(float t, params float[] p) { if (t <= p[0]) return p[1]; for (int i = 2; i < p.Length; i += 2) if (t < p[i]) return Mathf.Lerp(p[i - 1], p[i + 1], S(t, p[i - 2], p[i])); return p[p.Length - 1]; }
        /// Its own gun goes off at one of them while the shoulder gun works: the kick, five pellets, the one it meets.
        static void Volley(CallMock m, BarMock.Foe f, float t, Rgba col) { Vector3 to = Flat(f.At(t) - m.Base(t)); m.Shoot(t, 0.85f, col); m.Volleys.Add(new CallMock.Volley { T = t, Far = to.magnitude - 34f, Col = col }); m.Hurt(f, t + to.magnitude / 760f, to.normalized * 8f, 7f, 0.9f, 0f, 1f, 0.22f, 0.2f); }
        /// The gun swings from one target to the next, ahead of each shot.
        static Func<float, float> AimAt(CallMock m, List<BarMock.Foe> f, params float[] tk)
        {
            Func<int, float, float> deg = (i, t) => { Vector3 d = f[(int)tk[i + 1]].Stand - m.Base(t); return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; };
            return t => { if (t <= tk[0]) return deg(0, t); for (int i = 2; i < tk.Length; i += 2) if (t < tk[i]) return Mathf.Lerp(deg(i - 2, t), deg(i, t), S(t, tk[i - 2] + 0.1f, tk[i] - 0.05f)); return deg(tk.Length - 2, t); };
        }

        // The guard: a big gun at the hip, both hands on it. A channel a clip leaves out, or starts late, begins from here.
        static readonly string[] Guard = { "h 0 7 9 21", "b 0 0 0", "g 0 1", "l 0 13 -10 25", "w 0 24", "n 0 6", "c 0 3", "R 0 -10 9 0", "L 0 10 -8 0" };
        static ArenaApp.KtClip Body(string s)
        {
            var parts = s.Split('|').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            foreach (var g in Guard) { int k = parts.FindIndex(x => x[0] == g[0]); if (k < 0) parts.Add(g); else if (!parts[k].Substring(1).TrimStart().StartsWith("0 ")) parts[k] = g + "," + parts[k].Substring(1).Trim(); }
            return new ArenaApp.KtClip(string.Join("|", parts.ToArray()));
        }

        public static CallMock Of(string id)
        {
            string gun = id.Substring(0, id.IndexOf('-')), look = id.Substring(id.IndexOf('-') + 1); CallMock m = look == "today" ? Today(gun) : Make(gun, look == "a"); m.Done(); return m;
        }
        static CallMock Today(string gun)
        {
            var m = new CallMock { Len = 3.4f, Body = Body("") }; if (gun == "nano") { Stand(m, 110f, -20f, 130f, 30f, 150f, -2f); m.Look = t => V(70f, -8f); } else Stand(m, 190f, -2f, 232f, -42f, 240f, 40f, 290f, 2f);
            if (gun == "defib" || gun == "nano" || gun == "tether") { m.Allies.Add(new CallMock.Ally { Stand = gun == "nano" ? V(88f, 4f) : V(104f, gun == "tether" ? -56f : 4f) }); } if (gun == "flak" || gun == "mini" || gun == "tether") m.Look = t => V(100f, -8f); return m;
        }
        static CallMock Make(string gun, bool a)
        {
            switch (gun) { case "siege": return a ? SiegeA() : SiegeB(); case "slug": return a ? SlugA() : SlugB(); case "flak": return a ? FlakA() : FlakB(); case "defib": return a ? DefibA() : DefibB(); case "nano": return a ? NanoA() : NanoB(); case "tether": return a ? TetherA() : TetherB(); case "spike": return a ? SpikeA() : SpikeB(); case "pod": return a ? PodA() : PodB(); case "mini": return a ? MiniA() : MiniB(); default: throw new Exception("no such weapon: " + gun); }
        }

        // ---- Siege Cannon A: Kickback, and the Human Cannonball ----
        static CallMock SiegeA()
        {
            const float s1 = 0.3f, hit1 = 0.52f, s2 = 1.02f, hit2 = 1.26f, plant = 1.74f, dive = 2.0f, fire = 2.26f, land = 2.82f, grab = 3.3f; Vector3 pot = V(26f, 2f), down = V(262f, 0f);
            var m = new CallMock { Gun = "SiegeCannon", Tip = 38f, Len = 3.95f, Zoom = 2.3f };
            m.Body = Body("h .26 5 10 20,.42 9 8 24,.78 8 9 22,1.3 7 9 21,1.5 8 10 30,1.72 15 3 15,1.84 8 9 25,1.94 14 6 44,2.0 16 5 50,2.3 14 5 30,2.74 14 9 30,2.82 12 12 6,3.0 12 12 6,3.16 10 13 30,3.3 8 9 26,3.5 7 9 21|b .26 0 -4,.42 0 2,.78 0 0,1.5 0 30,1.72 0 62,3.3 0 20,3.42 0 0|g 1.72 1,1.82 0,3.3 0,3.44 1|l 1.72 14 -8 26,1.84 8 -9 25,1.94 15 -6 44,2.0 17 -5 50,2.3 14 -5 30,2.74 14 -9 30,2.82 10 -18 20,3.0 9 -18 20,3.16 12 -9 34,3.3 14 -6 27"
                + "|y .3 0,.34 8,.76 -352,.84 -360,2.0 -360,2.01 0|u .5 0,1.84 0,1.95 26,2.0 30,2.1 10,2.25 10,2.3 30,2.54 96,2.68 74,2.82 0|p 1.84 0,2.0 105,2.24 105,2.3 60,2.62 410,2.78 372,2.82 360,3.9 360|c .26 7,.34 2,.5 8,.8 5,1.02 7,1.3 3,1.6 4,1.72 12,1.8 10,1.9 0,2.24 0,2.3 12,2.66 13,2.74 2,2.82 15,3.0 14,3.2 3|n .26 12,.34 -6,.5 10,.8 4,1.72 32,1.9 4,2.0 0,2.3 40,2.66 48,2.82 36,3.0 32,3.2 0,3.5 6|w .5 30,1.72 10,2.0 0,2.82 -20,3.2 0,3.5 24"
                + "|R .3 -10 9 0,.42 -8 11 2,.6 -4 11 3,.78 -12 9 0,1.84 -10 9 0,2.0 -7 5 4,2.66 -2 6 9,2.78 -10 8 3,2.82 -13 9 0,3.1 -13 9 0,3.3 -10 9 0|L .3 10 -8 0,.42 12 -9 4,.6 10 -10 1,.8 10 -8 0,1.84 10 -8 0,2.0 -5 -5 2,2.66 0 -6 8,2.82 11 -9 0");
            m.Base = t => t < fire ? V(-16f * Out(t, s1, 0.62f) + 4f * S(t, 0.66f, 0.9f) - 14f * Out(t, s2, s2 + 0.3f) + 26f * S(t, 1.4f, 1.7f) + 4f * S(t, dive - 0.16f, dive) * 0f, 0f) + pot * (0.9f * S(t, dive - 0.16f, dive)) : Mix(pot, down, L(t, fire, land));
            m.Hidden = t => On(t, dive, fire + 0.03f); m.Bare = t => On(t, plant + 0.06f, grab); m.Look = t => V(112f + 30f * S(t, 2.2f, 2.8f), -12f);
            var f = Stand(m, 34f, 44f, 10f, -48f, 196f, -18f, 214f, 22f, 250f, -46f, 282f, 34f, 300f, -8f);
            m.Shoot(s1, 1.6f); m.Shoot(s2, 1.6f); m.Hurt(f[0], 0.44f, V(38f, 62f), 44f, 1.4f, 0.05f, 5f); m.Hurt(f[1], 0.64f, V(-20f, -66f), 44f, 1.4f, 0.05f, 5f);
            m.Blast(hit1, V(200f, 0f), 62f, 26f, 30f, 0.05f, 7f, 74f); m.Blast(hit2, V(250f, -4f), 62f, 18f, 34f, 0.05f, 8f, 78f); m.Slam(plant, pot, 34f, 0.02f, 4f); m.Blast(land, down, 124f, 92f, 62f, 0.13f, 15f, 132f, null, 1f); m.Slam(land + 0.001f, down, 96f, 0f, 0f);
            Func<float, Vector3> potAt = t => t < fire ? pot + V(0f, 0f, 14f) : Arc(pot + V(0f, 0f, 16f), down + V(6f, 8f, 30f), L(t, fire + 0.12f, grab), 62f), potWay = t => { float g = t < fire ? 1.05f - 0.08f * Mathf.Sin(t * 60f) * S(t, 2.05f, fire) : 1.05f + 12.9f * L(t, fire, grab); return V(Mathf.Cos(g), 0f, Mathf.Sin(g)); };
            Func<float, Vector3> me = t => m.Base(t) + V(0f, 0f, 24f + 96f * Mathf.Sin(MathX.Pi * L(t, fire, land)));
            m.Fx = (x, t, glow) =>
            {
                Vector3 mz = V(46f, 9f, 23f); foreach (var sh in new[] { new[] { s1, hit1, 200f, 0f }, new[] { s2, hit2, 250f, -4f } }) { Vector3 from = V(40f, 7f, 24f), to = V(sh[2], sh[3], 10f); Func<float, Vector3> fly = s => Arc(from, to, L(s, sh[0], sh[1]), 9f); if (!glow) x.XwTrail(fly, t, sh[0], sh[1], 0.5f, 9f, ArenaApp.XwSmokeC); x.XwStreak(fly, t, sh[0], sh[1], 0.1f, 15f, ArenaApp.XwFire, glow); if (On(t, sh[0], sh[1])) x.XwBall(fly(t), 9.5f, t * 30f, 0.6f, glow); }
                // the cannon swung right round by its own kick: the arc its barrel leaves
                if (On(t, 0.34f, 0.92f)) for (int i = 0; i < 14; i++) { float s0 = t - i * 0.011f, s1_ = s0 - 0.011f; if (s1_ < 0.34f || s0 > 0.8f) continue; float k = 1f - i / 14f; x.XwSlice(ArenaApp.XwGun(s0, 12f), ArenaApp.XwGun(s0, 40f), ArenaApp.XwGun(s1_, 12f), ArenaApp.XwGun(s1_, 40f), ArenaApp.XwAmber, k, glow); }
                if (On(t, plant + 0.06f, grab) && !glow) x.XwLoose("SiegeCannon", potAt(t) - potWay(t) * 12f, potWay(t), 0f, 1.12f);
                if (On(t, dive + 0.02f, fire)) { Vector3 fuse = pot + V(-6f, 4f, 15f); x.XwLight(fuse, 16f, ArenaApp.XwAmber, 0.9f, glow); if (!glow) for (int i = 0; i < 3; i++) x.XwSparks(fuse, 2f, 2.5f, 7, 130f, MathX.Fmod(t + i * 0.05f, 0.15f), 0.15f, ArenaApp.XwAmber, i * 9 + (int)(t / 0.15f), 120f); }
                if (t >= fire) x.XwBlow(pot + V(16f, 0f, 44f), V(0.6f, 0f, 0.8f), 3.2f, ArenaApp.XwAmber, t - fire, 91, glow);
                if (!glow) x.XwTrail(me, t, fire, land, 0.55f, 15f, ArenaApp.XwSmokeC, 0.4f); x.XwStreak(me, t, fire, land, 0.16f, 30f, ArenaApp.XwFire, glow, 12);
            };
            m.Floor = (x, t) => { float u = S(t, fire, fire + 0.1f) * (1f - S(t, land - 0.05f, land)); if (u > 0f) { x.XwDisc(down, 124f, ArenaApp.XwFire.WithAlpha(0.07f * u)); x.XwRing(down, 124f, 1.8f, ArenaApp.XwAmber.WithAlpha(0.7f * u)); x.XwRing(down, 124f * (1f - L(t, fire, land)) + 8f, 2.4f, ArenaApp.XwW.WithAlpha(0.8f * u)); } };
            return m;
        }
    }
    public partial class ArenaApp
    {
        public void XwBlow(Vector3 at, Vector3 way, float k, Rgba col, float a, int seed, bool glow) => XwBlast(at, way.normalized, k, col, a, seed, glow);
        /// A slice of the air a swing passes through: from its root to its tip, now and a moment ago.
        public void XwSlice(Vector3 in0, Vector3 tip0, Vector3 in1, Vector3 tip1, Rgba col, float k, bool glow) { in0 = Xw(in0); in1 = Xw(in1); tip0 = Xw(tip0); tip1 = Xw(tip1); EfBegin(Xw2(tip0), tip0.z); if (glow) TmStrip(in0, in1, tip1, tip0, col.WithAlpha(0f), col.WithAlpha(0f), col.WithAlpha(0.3f * k), col.WithAlpha(0.3f * k)); else { TmStrip(in0, in1, tip1, tip0, col.WithAlpha(0.03f * k), col.WithAlpha(0.03f * k), col.WithAlpha(0.6f * k), col.WithAlpha(0.6f * k)); TmStrip(Vector3.Lerp(in0, tip0, 0.88f), Vector3.Lerp(in1, tip1, 0.88f), tip1, tip0, XwW.WithAlpha(0.2f * k), XwW.WithAlpha(0.2f * k), XwW.WithAlpha(0.9f * k), XwW.WithAlpha(0.9f * k)); } EfEnd(); }
    }
}
