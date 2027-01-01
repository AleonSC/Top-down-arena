using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Wolf Whistle in the 3D view (rules: Core/WolfWhistle.cs, Core/MoonHowl.cs; what was picked: Docs/WolfWhistleRework.md). The body's moves are
    /// SummonerMoves.cs's (its SmKit); the wolves are AbilityBeasts.cs's (BmWolf) and WolfLook.cs's, which ask this file how high one is, how it leans,
    /// what its jaws do and whether it howls (HwLift, HwPitch, HwJaws, HwHowls).
    ///   - Whistling: the cone over the floor, hoops of sound running out it, and a paw over everyone marked (Game.PackMarks), one for each mark. Let go
    ///     (FxKind.WolfCall) the paws burn ember and a blast leaves your lips.
    ///   - A leap (FxKind.WolfPounce, HwTick): a puff where it took off, streaks along it, claws and sparks where it bites.
    ///   - Moon Howl (FxKind.MoonHowl): the moon up behind you, rings of sound out as far as they stun, and moonlight over you and the pack until it ends.
    /// With Visual effects off: the cone's edges, the paws, and a ring for the howl.
    public partial class ArenaApp
    {
        static readonly Rgba HwIvory = new Rgba(1f, 0.95f, 0.82f), HwMoon = Game.WhistleLight, HwEmber = Game.PounceLight, HwDust = new Rgba(0.62f, 0.66f, 0.74f);
        const float HwNipLife = 0.42f, HwTrail = 0.17f, HwLeapHigh = 36f, HwHuntHigh = 17f, HwLips = 37f;

        sealed class HwWolf
        {
            public Effect Now;  // its newest leap
            public bool Bit;
            public readonly List<OrbWas> Path = new List<OrbWas>();
        }
        struct HwNip { public V2 At; public float T, Ang, Size, High; public int Seed; public Rgba C; }

        readonly Dictionary<int, HwWolf> hwWolves = new Dictionary<int, HwWolf>();  // by the minion's id
        readonly List<HwNip> hwNips = new List<HwNip>();
        readonly Dictionary<int, int> hwOn = new Dictionary<int, int>();  // an enemy's id: marks drawn over it so far this frame
        readonly Dictionary<int, int> hwAll = new Dictionary<int, int>();
        float hwFeltAt = -9f;

        // --- What the wolves ask -------------------------------------------------------------------------------------------------

        /// The pack of someone with the whistle in hand (not Alpha Call's or Legion's: those have a clock).
        bool HwPack(Minion m, out Player p)
        {
            p = null;
            return !PwLone && m.Kind == MinionKind.Wolf && m.T < 0f && game.Players.TryGetValue(m.Owner, out p) && p.Weapon != null && p.Weapon.Id == WeaponId.WolfWhistle;
        }

        Effect HwLeapOf(Minion m) => !PwLone && hwWolves.TryGetValue(m.Id, out var w) ? w.Now : null;
        static bool HwHunts(Effect leap) => (int)leap.Radius % 2 == 1;

        /// How high it is, `later` s from now.
        float HwLift(Minion m, float later = 0f)
        {
            var fx = HwLeapOf(m);
            if (fx == null)
                return 0f;
            float way = Mathf.Max(0.05f, fx.Pos2.Y), u = (fx.T + later) / way, bite = HwHunts(fx) ? 9f : 12f;
            return u <= 0f ? 0f : u < 1f ? 4f * (HwHunts(fx) ? HwHuntHigh : HwLeapHigh) * u * (1f - u) + bite * u : bite * (1f - OrbLin(fx.T + later - way, 0f, 0.13f));
        }

        /// Nose up as it leaves the floor, down as it comes onto them.
        float HwPitch(Minion m) => HwLeapOf(m) == null ? 0f : -Mathf.Clamp((HwLift(m, 0.012f) - HwLift(m, -0.012f)) / 0.024f / 620f, -0.75f, 0.75f);

        /// A whistled pack bites when it leaps, not at whoever stands by it (MsBiteOf's guess), unless Alpha Call has set it loose.
        void HwJaws(Minion m, ref float jaw, ref float lunge)
        {
            if (!HwPack(m, out var p))
                return;
            var fx = HwLeapOf(m);
            if (fx == null && (m.Stacks > 0 || p.FrenzyT > 0f))
                return;
            jaw = lunge = 0f;
            if (fx == null)
                return;
            float a = fx.T - fx.Pos2.Y;
            if (a >= -0.2f && a < 0f)
                jaw = OrbSoft(a, -0.2f, -0.08f);
            else if (a >= 0f && a < 0.07f)
                jaw = 1f - a / 0.07f;
            if (a >= -0.1f && a < 0.2f)
                lunge = 8f * Mathf.Sin(MathX.Pi * (a + 0.1f) / 0.3f);
        }

        /// Its owner's newest Moon Howl.
        Effect HwHowlOf(Player p)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.MoonHowl))
                if ((int)fx.Pos2.X == p.Id && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        float HwHowls(Minion m)
        {
            if (!HwPack(m, out var p))
                return 0f;
            var fx = HwHowlOf(p);
            float late = 0.05f * (m.Id % 4);
            return fx == null ? 0f : OrbSoft(fx.T, Game.MoonHowlAt - 0.06f + late, Game.MoonHowlAt + 0.1f + late) * (1f - OrbSoft(fx.T, Game.MoonHunt - 0.14f, Game.MoonHunt));
        }

        /// Whether `p` is whistling now (a Moon Howl has the breath for it).
        bool HwWhistles(Player p)
        {
            var howl = HwHowlOf(p);
            return p.DrawT > 0f && !p.Downed && (howl == null || howl.T >= Game.MoonHunt);
        }

        // --- Once a frame, before they're drawn ----------------------------------------------------------------------------------

        void HwTick()
        {
            hwNips.RemoveAll(q => juiceClock - q.T > HwNipLife || q.T > juiceClock);
            if (!In3D)
            {
                hwWolves.Clear();
                return;
            }
            foreach (var fx in FxOf(FxKind.WolfPounce))
            {
                int id = (int)fx.Radius / 2;
                if (!game.Minions.ContainsKey(id))
                    continue;
                if (!hwWolves.TryGetValue(id, out var w))
                    hwWolves[id] = w = new HwWolf();
                if (w.Now != fx && (w.Now == null || fx.T < w.Now.T))
                {
                    w.Now = fx;
                    w.Bit = fx.T > fx.Pos2.Y + 0.1f;
                    w.Path.Clear();
                }
            }
            hwGone.Clear();
            foreach (var kv in hwWolves)
            {
                var w = kv.Value;
                if (!game.Minions.TryGetValue(kv.Key, out var m) || w.Now.T >= w.Now.Dur)
                {
                    hwGone.Add(kv.Key);
                    continue;
                }
                float way = w.Now.Pos2.Y;
                w.Path.RemoveAll(q => juiceClock - q.T > HwTrail + 0.06f);
                if (w.Now.T < way + 0.16f)
                    w.Path.Add(new OrbWas { P = Orb3(m.Disp, 13f + HwLift(m)), T = juiceClock });
                if (!w.Bit && w.Now.T >= way)
                {
                    w.Bit = true;
                    HwBit(m, w.Now);
                }
            }
            foreach (int id in hwGone)
                hwWolves.Remove(id);
        }
        readonly List<int> hwGone = new List<int>();

        void HwBit(Minion m, Effect fx)
        {
            bool hunts = HwHunts(fx), there = game.Enemies.TryGetValue((int)fx.Pos2.X, out var e);
            V2 at = there && e.Disp.CloserThan(m.Disp, e.Radius + 46f) ? e.Disp : m.Disp + V2.FromAngle(m.Aim) * 12f;
            if (there && e.Radius > 24f)
                at += (m.Disp - at).Normalized() * (e.Radius - 14f);
            hwNips.Add(new HwNip { At = at, T = juiceClock, Ang = m.Id % 2 == 0 ? 0.7f : 2.4f, Size = hunts ? 22f : 27f, High = 22f, Seed = m.Id * 13 % 89, C = hunts ? HwMoon : HwEmber });
            if (m.Owner != game.MyId || juiceClock - hwFeltAt < (hunts ? 0.12f : 0.03f))
                return;
            hwFeltAt = juiceClock;
            OrbBlow(hunts ? 0f : 0.018f, hunts ? 1.5f : 4f);  // (a pack landing together is a run of little knocks)
        }

        /// Juice's new-effects pass (EffectFeel).
        void HwFeel(Effect fx, Player me)
        {
            if (me == null || (int)fx.Pos2.X != game.MyId)
                return;
            if (fx.Kind == FxKind.WolfCall && fx.Radius > 0f)
                OrbBlow(0f, 3f);
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything of the Wolf Whistles' but the wolves.
        void DrawWolfWhistles(float t)
        {
            if (!Ef3D)
                return;
            hwOn.Clear(); hwAll.Clear();
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon == null || p.Weapon.Id != WeaponId.WolfWhistle)
                    continue;
                if (HwWhistles(p))
                    HwCone(p, t);
                foreach (int mark in game.PackMarks(p))
                {
                    hwAll.TryGetValue(System.Math.Abs(mark), out int n);
                    hwAll[System.Math.Abs(mark)] = n + 1;
                }
            }
            if (hwAll.Count > 0)
                foreach (var p in game.Players.Values)
                    if (p.Weapon != null && p.Weapon.Id == WeaponId.WolfWhistle)
                        foreach (int mark in game.PackMarks(p))
                            HwMarked(p, System.Math.Abs(mark), mark < 0, t);
            foreach (var fx in FxOf(FxKind.MoonHowl))
                if (game.Players.TryGetValue((int)fx.Pos2.X, out var who) && !who.Downed && HwHowlOf(who) == fx)
                    HwHowl(who, fx);
            if (!fxOn)
                return;
            foreach (var fx in FxOf(FxKind.WolfCall))
                if (game.Players.TryGetValue((int)fx.Pos2.X, out var who))
                    HwBlast(who.Disp, fx.Pos2.Y, fx.T - 0.05f, fx.Radius > 0f ? 170f : 70f, fx.Radius > 0f ? 52f : 20f, fx.Radius > 0f ? HwEmber : HwDust);
            foreach (var fx in FxOf(FxKind.WolfPounce))
                if (!HwHunts(fx))
                    HwPuffs(fx.Pos, fx.T, (int)fx.Radius * 11);
            foreach (var w in hwWolves.Values)
                if (w.Path.Count > 2)
                    HwStreaks(w.Path, HwHunts(w.Now) ? 12f : 11f, HwHunts(w.Now) ? HwMoon : HwEmber, 1f - OrbLin(w.Now.T - w.Now.Pos2.Y, 0.14f, 0.34f));
            foreach (var q in hwNips)
                HwClawed(q, juiceClock - q.T);
        }

        /// The whistle's cone over the floor, and its sound on the way out.
        void HwCone(Player p, float t)
        {
            float on = OrbSoft(p.DrawT, 0f, 0.1f) * (p.Id == game.MyId ? 1f : 0.55f), aim = p.Aim, half = Game.WhistleConeHalf(p), far = Game.WhistleReach(p) + p.Def.BodyR;
            V2 d = V2.FromAngle(aim), o = p.Disp + d * 18f;
            far -= 18f;
            EfBegin(o);
            EfDown();
            const int n = 12;
            if (fxOn)
                for (int i = 0; i < n; i++)
                {
                    float a0 = aim - half + half * 2f / n * i, a1 = a0 + half * 2f / n, e = 1f - Mathf.Abs(i - (n - 1) / 2f) / 7f;
                    VTri(o, HwMoon.WithAlpha(0.5f * on), o + V2.FromAngle(a0) * far, HwMoon.WithAlpha(0.12f * on * e), o + V2.FromAngle(a1) * far, HwMoon.WithAlpha(0.12f * on * e));
                }
            for (int s = -1; s <= 1; s += 2)
                Line(o, o + V2.FromAngle(aim + s * half) * far, 2f, HwMoon.WithAlpha(0.8f * on));
            EfUp();
            EfEnd();
            if (!fxOn)
                return;
            int hoops = FxCalm ? 3 : 6;
            for (int i = 0; i < hoops; i++)
            {
                float u = MathX.Fmod(t * 2.6f + i / (float)hoops, 1f);
                HwHoop(Orb3(p.Disp + d * (22f + (far - 10f) * u), HwLips - 1f - 8f * u), d, 5f + Mathf.Sin(half) * far * 0.86f * u, 3.2f * (1f - 0.6f * u), HwMoon.WithAlpha(0.85f * on * (1f - u) * Mathf.Min(1f, u * 8f)));
            }
        }

        /// One mark: a paw over who it's on (several sit side by side), a ring round its feet.
        void HwMarked(Player p, int id, bool called, float t)
        {
            if (!game.Enemies.TryGetValue(id, out var e))
                return;
            hwOn.TryGetValue(id, out int k);
            hwOn[id] = k + 1;
            int n = hwAll[id];
            float hot = 0f, age = 9f, a = p.Id == game.MyId ? 1f : 0.6f;
            if (called)
            {
                var call = CmFx(FxKind.WolfCall, p, 0);
                hot = call == null ? 1f : OrbLin(call.T, 0f, 0.09f);
            }
            else
                foreach (var fx in FxOf(FxKind.WolfMark))
                    if ((int)fx.Pos2.X == p.Id && (int)fx.Pos2.Y == id)
                        age = Mathf.Min(age, fx.T);
            float pop = 1f + (k == n - 1 ? 1.1f * (1f - OrbEase(age, 0f, 0.16f)) : 0f);
            Rgba c = HwMoon.Mix(HwEmber, hot);
            float high = 30f + 1.35f * Mathf.Min(e.Radius, 60f) + Game.AirHeight(e) + 2f * Mathf.Sin(t * 7f + id), size = n > 1 ? 0.86f : 1.15f;
            HwPaw(Orb3(e.Disp, high) + OrbFace(0f) * ((k - (n - 1) / 2f) * 20f), size * pop, c, a);
            if (k > 0)
                return;
            EfBegin(e.Disp);
            EfDown();
            Arc(e.Disp, (e.Radius + 5f) * (n > 1 ? 1f : pop), 2.4f, c.WithAlpha(0.9f * a), 30);
            EfUp();
            EfEnd();
        }

        void HwPaw(Vector3 o, float s, Rgba c, float a)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 1.5f : 1f;
                Rgba k = pass == 0 ? c.WithAlpha(0.3f * a) : c.Mix(Rgba.White, 0.35f).WithAlpha(a);
                OrbDisc(o, 5.2f * s * g, k, k, k);
                for (int i = -1; i <= 1; i++)
                    OrbDisc(o + OrbFace(MathX.Pi / 2f - i * 0.62f) * (8.6f * s), 2.5f * s * g, k, k, k);
            }
        }

        /// A hoop standing across `dir`, leaning back a little so it reads as one from the side: sound, on its way.
        void HwHoop(Vector3 p, V2 dir, float r, float w, Rgba c)
        {
            V2 s = dir.Orthogonal();
            Vector3 q = default(Vector3);
            const int n = 26;
            for (int i = 0; i <= n; i++)
            {
                float a = i * MathX.Tau / n;
                V2 f = s * (Mathf.Cos(a) * r) - dir * (Mathf.Sin(a) * r * 0.42f);
                Vector3 e = p + new Vector3(f.X, f.Y, Mathf.Sin(a) * r * 0.85f);
                e.z = Mathf.Max(0.6f, e.z);
                if (i > 0)
                    EfStick(q, e, w, w, c, c);
                q = e;
            }
        }

        /// The whistle blown: hoops of sound leaving the lips along `aim`, and a flash there.
        void HwBlast(V2 at, float aim, float g, float far, float size, Rgba c)
        {
            if (g < 0f || g > 0.5f)
                return;
            V2 d = V2.FromAngle(aim), o = at + d * 21f;
            for (int i = 0; i < 3; i++)
            {
                float a = (g - i * 0.055f) / 0.36f;
                if (a <= 0f || a >= 1f)
                    continue;
                float e = 1f - (1f - a) * (1f - a);
                HwHoop(Orb3(o + d * (far * e), HwLips - 8f * e), d, size * (0.22f + 0.78f * e), (3.6f - i * 0.6f) * (1f - a) + 0.5f, c.WithAlpha(0.95f * (1f - a)));
            }
            if (g >= 0.14f)
                return;
            float k = g / 0.14f;
            EfPuff(o, HwLips, 13f * (1f - k) * size / 30f + 2f, HwIvory.WithAlpha(0.9f * (1f - k)));
            for (int i = 0; i < 7; i++)
            {
                V2 u = V2.FromAngle(aim + (i - 3) * 0.2f);
                EfStick(Orb3(o + u * (8f + 26f * k), HwLips), Orb3(o + u * (15f + 46f * k), HwLips), 2.6f * (1f - k), 0.4f, HwIvory.WithAlpha(1f - k), c.WithAlpha(0f));
            }
        }

        /// Light where a wolf has just been: a few thin streaks along its flanks and back.
        void HwStreaks(List<OrbWas> path, float w, Rgba c, float a)
        {
            if (a <= 0f)
                return;
            int rows = FxCalm ? 3 : 5;
            for (int j = 0; j < rows; j++)
            {
                float off = (j - (rows - 1) / 2f) * 0.42f * w, high = (j % 2 == 0 ? 0.25f : -0.35f) * w, len = HwTrail * (0.62f + 0.38f * OrbRnd(j + 3)), b = w * (j == rows / 2 ? 0.26f : 0.15f);
                Vector3 q = default(Vector3);
                float qu = 0f;
                bool any = false;
                for (int i = path.Count - 1; i > 0; i--)
                {
                    float u = Mathf.Min(1f, (juiceClock - path[i].T) / len);
                    V2 s = OrbXY(path[i].P) - OrbXY(path[i - 1].P);
                    if (s.Length < 0.6f || u >= 1f)
                    {
                        any = false;
                        if (u >= 1f)
                            break;
                        continue;
                    }
                    s = s.Normalized().Orthogonal();
                    Vector3 p = path[i].P + new Vector3(s.X * off, s.Y * off, high);
                    p.z = Mathf.Max(1f, p.z);
                    if (any)
                        EfStick(q, p, b * (1f - qu), b * (1f - u), c.Mix(HwIvory, 0.45f * (1f - qu)).WithAlpha(0.7f * a * (1f - qu) * Mathf.Min(1f, 0.2f + u * 5f)), c.WithAlpha(0.7f * a * (1f - u)));
                    q = p; qu = u; any = true;
                }
            }
        }

        void HwPuffs(V2 at, float g, int seed)
        {
            if (g > 0.5f || g < 0f)
                return;
            float k = g / 0.5f;
            int n = FxCalm ? 4 : 7;
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(OrbRnd(i + seed) * MathX.Tau);
                EfPuff(at + d * (5f + 24f * OrbEase(k, 0f, 1f) * (0.5f + OrbRnd(i + seed + 9))), 3f + 9f * k, 3.5f + 5f * k, HwDust.WithAlpha(0.34f * (1f - k)));
            }
        }

        /// A bite: three claws raked across them in the plane that faces you, sparks and a flash.
        void HwClawed(HwNip q, float g)
        {
            Vector3 mid = Orb3(q.At, q.High);
            if (g < 0.34f)
            {
                float open = OrbEase(g, 0f, 0.07f), k = OrbLin(g, 0.06f, 0.34f);
                Vector3 o = mid + new Vector3(0f, 6f, 4f), u = OrbFace(q.Ang), v = OrbFace(q.Ang + MathX.Pi / 2f);
                const int n = 9;
                for (int j = -1; j <= 1; j++)
                {
                    Vector3 was = default(Vector3);
                    for (int i = 0; i <= n; i++)
                    {
                        float s = -1f + 2f * i / n;
                        if ((s + 1f) / 2f > open)
                            break;
                        Vector3 p = o + u * (s * q.Size * (1f - 0.14f * Mathf.Abs(j))) + v * (j * q.Size * 0.36f + q.Size * 0.3f * (1f - s * s));
                        float w = q.Size * 0.2f * (1f - s * s) * (1f - k) + 0.3f;
                        if (i > 0)
                        {
                            EfStick(was, p, w * 1.9f, w * 1.9f, q.C.WithAlpha(0.6f * (1f - k)), q.C.WithAlpha(0.6f * (1f - k)));
                            EfStick(was, p, w * 0.8f, w * 0.8f, Rgba.White.WithAlpha(1f - k), HwIvory.WithAlpha(1f - k));
                        }
                        was = p;
                    }
                }
            }
            float a = g / HwNipLife, e = OrbEase(a, 0f, 1f);
            int sparks = FxCalm ? 5 : 12;
            for (int i = 0; i < sparks && a < 1f; i++)
            {
                V2 d = V2.FromAngle(OrbRnd(i + q.Seed) * MathX.Tau);
                float far = 34f * (0.4f + 0.9f * OrbRnd(i + q.Seed + 20)), up = 34f * OrbRnd(i + q.Seed + 40), b = Mathf.Max(0f, e - 0.16f);
                EfStick(Orb3(q.At + d * (far * b), q.High + up * b * (1.6f - 1.7f * b)), Orb3(q.At + d * (far * e), q.High + up * e * (1.6f - 1.7f * e)), 0.5f, 2.8f * (1f - a), q.C.WithAlpha(0f), HwIvory.WithAlpha(1f - a));
            }
            if (g < 0.1f)
                EfPuff(q.At, q.High + 2f, 17f * (1f - g / 0.1f), HwIvory.WithAlpha(0.85f * (1f - g / 0.1f)));
        }

        // --- Moon Howl -----------------------------------------------------------------------------------------------------------

        void HwHowl(Player p, Effect fx)
        {
            float t = fx.T, R = fx.Radius, gone = 1f - OrbLin(t, fx.Dur - Game.MoonFade, fx.Dur), lit = OrbLin(t, Game.MoonHowlAt - 0.04f, Game.MoonHowlAt + 0.1f) * gone;
            V2 o = p.Disp;
            if (!fxOn)
            {
                float far = OrbLin(t, Game.MoonHowlAt, Game.MoonHowlAt + R / Game.MoonHowlWave);
                EfBegin(o); EfDown();
                if (far > 0f && t < Game.MoonHowlAt + 0.5f)
                    Arc(o, R * far, 3f, HwMoon.WithAlpha(0.8f * (1f - OrbLin(t, Game.MoonHowlAt + 0.25f, Game.MoonHowlAt + 0.5f))), 48);
                else if (lit > 0f)
                    Arc(o, 26f, 2f, HwMoon.WithAlpha(0.7f * lit), 30);
                EfUp(); EfEnd();
                return;
            }
            float up = OrbSoft(t, 0.12f, 0.52f), on = up * gone * (1f - 0.35f * OrbSoft(t, Game.MoonHunt, Game.MoonHunt + 0.5f));  // (it stands back once they hunt)
            if (on > 0f)
                HwMoonUp(Orb3(o + new V2(-6f, -104f), 14f + 46f * up), on);
            if (lit > 0f)
            {
                HwGlow(o, 210f, 0.3f * lit);
                HwMotes(o, 190f, 60f, 0.8f * lit, FxCalm ? 10 : 30);
                foreach (var m in game.Minions.Values)
                {
                    if (m.Owner != p.Id || m.Kind != MinionKind.Wolf || m.T >= 0f)
                        continue;
                    HwGlow(m.Disp, 30f, 0.5f * lit);
                    EfPuff(m.Disp, 14f + HwLift(m), 21f, HwMoon.WithAlpha(0.16f * lit));
                }
            }
            for (int h = 0; h < 3; h++)
            {
                float k = (t - Game.MoonHowlAt - 0.24f * h) / 0.5f, q = h == 0 ? 1f : 0.6f;
                if (k < 0f || k > 1f)
                    continue;
                float e = OrbEase(k, 0f, 1f), f = q * (1f - k);
                EfBegin(o);
                EfDown();
                Arc(o, R * e, 7f * (1f - k) + 1f, HwIvory.WithAlpha(f), 64);
                EfUp();
                EfWave(o, R * e, 52f * (1f - k) + 4f, HwMoon.WithAlpha(0.8f * f), 60);
                EfEnd();
                for (int j = 0; j < 3; j++)
                {
                    float z = OrbEase(k - 0.1f * j, 0f, 1f);
                    OrbHoop(Orb3(o, 44f + 80f * z), 10f + 34f * z, 0f, 0f, 2.6f * (1f - k), HwIvory.WithAlpha(f), 26);
                }
            }
        }

        void HwMoonUp(Vector3 o, float a)
        {
            HwDisc(o, 84f, HwMoon.WithAlpha(0.34f * a), HwMoon.WithAlpha(0f));
            HwDisc(o, 34f, new Rgba(0.74f, 0.82f, 0.95f, a), new Rgba(0.56f, 0.68f, 0.9f, a));
            var dark = new Rgba(0.42f, 0.53f, 0.76f, 0.8f * a);
            for (int i = 0; i < hwCraters.Length; i++)
                HwDisc(o + OrbFace(0f) * hwCraters[i].x + OrbFace(MathX.Pi / 2f) * hwCraters[i].y + new Vector3(0f, 0.8f, 0.6f), hwCraters[i].z, dark, dark);
        }
        static readonly Vector3[] hwCraters = { new Vector3(-12f, 9f, 7f), new Vector3(8f, 14f, 4.5f), new Vector3(12f, -6f, 8f), new Vector3(-6f, -12f, 5f), new Vector3(-21f, -5f, 3.5f) };

        void HwDisc(Vector3 p, float r, Rgba mid, Rgba rim)
        {
            EfSolidAt(OrbXY(p));
            Vector3 at = EfCam(p);
            Color a = EfInk(mid), b = EfInk(rim);
            int n = r > 20f ? 48 : 20;
            for (int i = 0; i < n; i++)
            {
                V2 u = V2.FromAngle(i * MathX.Tau / n) * r, v = V2.FromAngle((i + 1) * MathX.Tau / n) * r;
                EfTriCam(at, at + new Vector3(u.X, u.Y, 0f), at + new Vector3(v.X, v.Y, 0f), a, b, b);
            }
            EfSolidDone();
        }

        void HwGlow(V2 c, float r, float a)
        {
            EfBegin(c);
            EfDown();
            FanGradient(c, r, HwMoon.WithAlpha(a), HwMoon.WithAlpha(0f), 36);
            EfUp();
            EfEnd();
        }

        void HwMotes(V2 at, float R, float high, float a, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float u = MathX.Fmod(OrbRnd(i) + juiceClock * 0.7f, 1f);
                Vector3 p = Orb3(at + V2.FromAngle(OrbRnd(i + 20) * MathX.Tau) * (R * Mathf.Sqrt(OrbRnd(i + 40))), 3f + high * u), d = OrbFace(0f) * 1.8f;
                Rgba k = HwMoon.WithAlpha(a * Mathf.Sin(u * MathX.Pi));
                EfStick(p - d, p + d, 1.8f, 1.8f, k, k);
            }
        }
    }
}
