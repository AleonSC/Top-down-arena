using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Blood Totem in the 3D view: Heartgrip (Docs/BloodTotemRework.md; the rules: Core/BloodTotem.cs; without its model: BloodTotemLook.cs).
    ///   - He drives a fist into the floor (HmMove.TotemPlant, HemoClips.cs): his blood runs over it to the spot, and a giant hand comes up there in a crown of blood, a heart
    ///     in its palm. Every HgEvery s it crushes the heart.
    ///   - A hand or more for everyone it holds (`Game.TotemGrips`), out of a puddle under them, with a vein over the floor back to the giant one; the loose ones sway and claw at
    ///     the air wherever there's floor in its reach.
    ///   - In its last second it opens and sinks. Burst by a 4th, it comes apart in blood.
    /// Times are s since it was planted (the zone's own clock). `HgTick` keeps what each totem and each held enemy is at; the floor: HgFloor, from DrawZone; the hands: HgHands,
    /// over the enemies; the light: HgGlow (HmDraw). What is thrown up is a VbShow's, as the Blood Blast's is (BloodBlastFxLook.cs).
    public partial class ArenaApp
    {
        const float HgDip = 0.12f,      // his fist is in the floor
            HgUp = 0.22f,               // the giant hand breaks out of it
            HgFirst = 0.56f,            // it crushes the heart the first time
            HgEvery = 0.9f,
            HgSize = 1.35f, HgHeart = 112f, HgAhead = 20f;  // the giant hand's size; its heart is this high, and this far toward you
        const int HgThings = 120000000;  // (their ids for MsThingBegin: + 32 a totem, 0 the giant hand, the loose ones after it; HgHeld: + an enemy's)
        const int HgHeld = 130000000, HgLoose = 12, HgMany = 14;

        sealed class HgTotem
        {
            public int Id, Salt;
            public V2 At;
            public bool Late;
            public float Age, Left, Reach, Clock, Pop = -1f;  // (Pop: when a 4th burst it)
            public readonly List<Vector3> Loose = new List<Vector3>();  // where there's floor for one: x, y, and how far out
        }

        sealed class HgHold
        {
            public int Id, Salt, Totem, Hands;
            public V2 At;
            public float R, Size, High, Since, Seen, Off = -1f, Left = 1f;  // since when, last held, and since when let go; how much of its totem is left
        }

        readonly Dictionary<int, HgTotem> hgTotems = new Dictionary<int, HgTotem>();
        readonly Dictionary<int, HgHold> hgHolds = new Dictionary<int, HgHold>();
        readonly List<Game.TotemGrip> hgGrips = new List<Game.TotemGrip>();
        readonly List<int> hgGone = new List<int>();
        float hgClock = -1f;
        int hgSalt;

        bool HgOn => AbThing("BloodTotem");

        // --- Its clock -------------------------------------------------------------------------------------------------------------------

        /// How hard it crushes the heart at `age`: 1 as it lands, gone in `life`.
        static float HgBeat(float age, float life = 0.5f)
        {
            float a = age < HgFirst ? 99f : Mathf.Repeat(age - HgFirst, HgEvery);
            return a >= life ? 0f : (1f - a / life) * (1f - a / life);
        }

        /// Its fingers opening for the next: 0 to 1.
        static float HgWind(float age) => age < HgFirst ? 0f : VbS(Mathf.Repeat(age - HgFirst, HgEvery), HgEvery - 0.3f, HgEvery - 0.04f);

        static int HgBeats(float age) => age < HgFirst ? 0 : 1 + (int)((age - HgFirst) / HgEvery);

        static float HgLast(HgTotem h) => VbS(h.Left, 0f, 0.9f);

        /// The way the giant hand's palm looks: to you, a little aside.
        V2 HgFace() => new V2(-pvFwd.x, -pvFwd.y).Normalized();

        /// Once a frame: the totems there are, who they hold, and what either throws up.
        void HgTick()
        {
            float now = KtClock;
            if (hgClock == now && hgSalt == pwSalt)
                return;
            hgClock = now;
            hgSalt = pwSalt;
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.BloodTotem)
                    continue;
                float age = z.Duration - z.T;
                int key = unchecked(z.Id + pwSalt);
                if (!hgTotems.TryGetValue(key, out var h) || h.At.DistanceTo(z.Pos) > 1f || age < h.Age - 1f)
                {
                    hgTotems[key] = h = new HgTotem { Id = z.Id, Salt = pwSalt, At = z.Pos, Age = Mathf.Min(age, 0f), Reach = z.Radius };
                    HgSpots(h);
                    if (age < 0.5f)
                        HgPlant(h, z.Owner, age);
                    else
                    {
                        h.Age = age;  // (we weren't there: it stands, and holds who it holds)
                        h.Late = true;
                    }
                }
                if (pwSalt == 0 && z.Owner == game.MyId && !FxCalm)
                {
                    if (h.Age < HgDip && age >= HgDip) Rattle(5f, 0.16f);
                    if (h.Age < HgUp && age >= HgUp) Rattle(9f, 0.24f);
                    if (h.Age < HgFirst && age >= HgFirst) Rattle(5f, 0.16f);
                }
                bool beat = HgBeats(age) > HgBeats(h.Age) && age - h.Age < 0.5f && z.T > 0.9f;
                h.Age = age;
                h.Left = z.T;
                h.Clock = now;
                if (beat)
                    HgCrush(h);
            }
            game.TotemGrips(hgGrips);
            foreach (var g in hgGrips)
            {
                int key = unchecked(g.Enemy.Id + pwSalt);
                if (!hgHolds.TryGetValue(key, out var k) || k.Off >= 0f)
                {
                    float r = g.Enemy.Radius, s = Mathf.Clamp(0.85f + (r - 13f) * 0.05f, 0.7f, 2.3f);
                    bool big = g.Enemy.Def.IsBoss || g.Enemy.Def.Heavy || r > 17f, late = hgTotems.TryGetValue(unchecked(g.Totem.Id + pwSalt), out var h) && h.Late;
                    hgHolds[key] = k = new HgHold
                    {
                        Id = g.Enemy.Id, Salt = pwSalt, R = r * 1.1f + 5f, Size = s, High = big ? Mathf.Min(46f, r * 1.05f) : 11f, Hands = g.Enemy.Def.IsBoss ? 4 : big ? 3 : hgGrips.Count > HgMany ? 1 : 2,
                        Since = now + (late ? -1f : 0.0006f * g.Dist), At = g.Enemy.Disp,
                    };
                    if (!late && g.Totem.T > 0.9f)
                        HgGrab(k, g.Dist);
                }
                k.Totem = g.Totem.Id;
                k.At = g.Enemy.Disp;
                k.Seen = now;
                k.Left = VbS(g.Totem.T, 0f, 0.9f);
            }
            foreach (var h in hgTotems.Values)
                h.Late = false;
            HgForget(now);
        }

        /// What isn't there any more: let go of, sunk, or burst.
        void HgForget(float now)
        {
            hgGone.Clear();
            foreach (var q in hgHolds)
            {
                var k = q.Value;
                if (k.Salt != pwSalt)
                    continue;
                if (k.Seen < now && k.Off < 0f)
                    k.Off = now;
                if (k.Off >= 0f && (now - k.Off > 0.24f || now < k.Off))
                    hgGone.Add(q.Key);
            }
            foreach (int id in hgGone)
                hgHolds.Remove(id);
            hgGone.Clear();
            foreach (var q in hgTotems)
            {
                var h = q.Value;
                if (h.Salt != pwSalt || h.Clock == now)
                    continue;
                if (h.Pop < 0f && h.Left > 0.15f && HgPopped(h.At))
                {
                    h.Pop = now;
                    HgBurst(h);
                }
                if (now - h.Clock > 0.4f || now < h.Clock)
                    hgGone.Add(q.Key);
            }
            foreach (int id in hgGone)
                hgTotems.Remove(id);
        }

        bool HgPopped(V2 at)
        {
            foreach (var fx in game.Effects)
                if (HgBoom(fx) && fx.Pos.DistanceTo(at) < 3f)
                    return true;
            return false;
        }

        /// The effects the game sends for a totem planted and a totem burst: this look has its own for both.
        bool HgBoom(Effect fx) => fx.Kind == FxKind.Boom && HgFx(fx, 46f);
        bool HgRing(Effect fx) => fx.Kind == FxKind.Ring && HgFx(fx, 40f);
        bool HgFx(Effect fx, float radius)
        {
            var c = Kits.Get(ZoneKind.BloodTotem).Color;
            return Mathf.Abs(fx.Radius - radius) < 0.5f && Mathf.Abs(fx.Color.R - c.R) + Mathf.Abs(fx.Color.G - c.G) + Mathf.Abs(fx.Color.B - c.B) < 0.02f && HgOn;
        }

        /// Where the loose hands come up: spread over its reach, wherever there's floor.
        void HgSpots(HgTotem h)
        {
            for (int i = 0; i < HgLoose; i++)
            {
                float g = i * 2.4f + 0.4f + h.Id, r = h.Reach * (0.38f + 0.52f * VbRand(h.Id * 31 + i));
                V2 at = h.At + V2.FromAngle(g) * r;
                if (game.BlizzardOpen(at))
                    h.Loose.Add(new Vector3(at.X, at.Y, r));
            }
        }

        // --- What is thrown up -----------------------------------------------------------------------------------------------------------

        /// A show of blood at `at`, `age` s in, laid out in a frame that looks to you (x toward you, y to its right, z up).
        void HgShow(V2 at, int seed, float age = 0f)
        {
            V2 f = HgFace();
            vbNew = new VbShow { Salt = pwSalt, At = KtClock - age, Seed = Math.Abs(seed % 997), Here = new VbFrame { O = at, F = f, S = -f.Orthogonal() } };
            VbPlace(0f);
            vbShows.Add(vbNew);
        }

        void HgPlant(HgTotem h, int owner, float age)
        {
            var p = BlbOwner(owner);
            if (p != null)  // his fist in the floor, and his blood on its way
            {
                V2 d = h.At - p.Disp, fist = p.Disp + (d.IsZero ? new V2(1f, 0f) : d.Normalized()) * 23f;
                HgShow(fist, h.Id * 13 + 3, age);
                VbAddCrown(HgDip, Vector3.zero, 15f, 30f);
                VbAddPool(HgDip - 0.02f, 0.85f, Vector3.zero, 20f);
                VbSpurt(HgDip, VbV(0f, 0f, 3f), Vector3.forward, 14, 170f);
                vbPin = VbFree;
                Vector3 a = new Vector3(fist.X, fist.Y, 0f), b = new Vector3(h.At.X, h.At.Y, 0f);
                VbAdd(vbNew.Floor, HgDip - 0.03f, 0.85f, glow => HgCreep(a, b, HgDip - 0.03f, HgUp));
            }
            HgShow(h.At, h.Id * 7, age);
            VbAddCrown(HgUp, Vector3.zero, 50f, 58f);
            VbSpray(HgUp, VbV(0f, 0f, 12f), 70, 170f, 290f);
            VbAddRipple(HgUp, Vector3.zero, 110f);
            VbAddFlash(HgUp, VbV(0f, 0f, 24f), 56f);
            for (int i = 0; i < 24; i++)  // it runs off the hand as it comes up
                VbDropAt(HgUp + 0.1f + 0.4f * VbR(i, 1), VbV(16f + 8f * VbN(i, 2), 24f * VbN(i, 3), 50f + 100f * VbR(i, 4)), VbV(16f * VbN(i, 5), 16f * VbN(i, 6), -10f), 1.3f + 2f * VbR(i, 7));
        }

        /// It crushes the heart: blood out between its fingers, then dripping; and out of the floor at every hand.
        void HgCrush(HgTotem h)
        {
            bool first = HgBeats(h.Age) == 1;
            HgShow(h.At, h.Id * 7 + HgBeats(h.Age) * 37);
            Vector3 c = VbV(HgAhead + 2f, 0f, HgHeart);
            VbSpray(0f, c, first ? 46 : 26, 130f, 120f);
            VbAddFlash(0f, c, first ? 46f : 34f);
            VbAddRipple(0f, Vector3.zero, first ? 96f : 76f);
            for (int i = 0; i < 16; i++)
                VbDropAt(0.4f * VbR(i, 3), VbV(HgAhead + 6f * VbN(i, 2), 9f * VbN(i, 1), 98f), VbV(12f * VbN(i, 5), 12f * VbN(i, 4), -20f), 1.5f + 2f * VbR(i, 6));
            int n = 0;
            foreach (var k in hgHolds.Values)
                if (k.Salt == pwSalt && k.Totem == h.Id && k.Off < 0f && n++ < HgMany)
                {
                    HgShow(k.At, k.Id * 11 + HgBeats(h.Age));
                    VbSpurt(0.05f, VbV(0f, 0f, 12f), Vector3.forward, 7, 160f);
                }
        }

        /// The hands come up round someone.
        void HgGrab(HgHold k, float dist)
        {
            HgShow(k.At, k.Id * 11 + 5);
            float t = 0.0006f * dist;
            VbAddCrown(t, Vector3.zero, 9f + 0.5f * k.R, 20f + 0.5f * k.R);
            VbSpurt(t + 0.03f, VbV(0f, 0f, 6f), Vector3.forward, 9, 180f);
        }

        void HgBurst(HgTotem h)
        {
            HgShow(h.At, h.Id * 7 + 501);
            VbAddCrown(0f, Vector3.zero, 46f, 74f);
            VbAddRipple(0f, Vector3.zero, 120f);
            VbAddFlash(0f, VbV(HgAhead, 0f, 70f), 40f);
            VbAddPool(0f, 1.1f, Vector3.zero, 56f);
            VbSpray(0f, VbV(0f, 0f, 20f), 40, 210f, 260f);
            for (int i = 0; i < 70; i++)  // all of the hand at once, from where it stood
            {
                float z = 14f + 150f * VbR(i, 1), g = i * 2.4f;
                VbDropAt(0.05f * VbR(i, 2), VbV(18f * Mathf.Cos(g), 26f * Mathf.Sin(g), z), VbV(150f * Mathf.Cos(g) * VbR(i, 3), 150f * Mathf.Sin(g) * VbR(i, 4), 90f * VbN(i, 5)), 1.6f + 3.2f * VbR(i, 6) * VbR(i, 7));
            }
        }

        // --- On the floor --------------------------------------------------------------------------------------------------------------

        /// Under a totem: how far it reaches, its pool and the time it has left, and a vein and a puddle for each hand.
        void HgFloor(Zone z)
        {
            HgTick();
            if (!hgTotems.TryGetValue(unchecked(z.Id + pwSalt), out var h))
                return;
            float t = h.Age, last = HgLast(h), beat = HgBeat(t) * last;
            HgEdge(h.At, h.Reach, t, beat, last);
            foreach (var k in hgHolds.Values)
            {
                if (k.Salt != pwSalt || k.Totem != h.Id)
                    continue;
                float s = HgGrown(k) * k.Left;
                HgVein(h.At, k.At, Mathf.Clamp01((KtClock - k.Since + 0.12f) / 0.12f), t, k.Id, beat, k.Off >= 0f ? Mathf.Min(1f, s) : last);
                HgPuddle(k.At, (k.R + 9f) * s, t, k.Id);
            }
            for (int i = 0; i < h.Loose.Count; i++)
                HgPuddle(VbXY(h.Loose[i]), 11f * HgLooseUp(h, i), t, i + 20);
            vbT = t;
            float pool = 54f * (0.55f + 0.45f * last);
            VbPool(new Vector3(h.At.X, h.At.Y, 0f), pool * KnUp(Mathf.Clamp01((t - HgUp + 0.06f) / 0.2f)), -9f, 1e6f);
            if (t > HgUp)
                IndRing(h.At, 63f, 2.4f, VbDeep.WithAlpha(0.7f * last), 1.8f, VbMid.Mix(VbHot, 0.35f).WithAlpha(0.9f * last), Mathf.Clamp01(h.Left / Mathf.Max(0.01f, z.Duration)), 48);
        }

        /// His blood on its way over the floor.
        void HgCreep(Vector3 a, Vector3 b, float from, float to)
        {
            float u = Mathf.Clamp01((vbT - from) / (to - from)), k = 1f - VbS(vbT, to + 0.15f, to + 0.55f);
            V2 p = VbXY(a), d = VbXY(b) - p;
            if (d.IsZero || k <= 0f)
                return;
            V2 side = d.Orthogonal().Normalized();
            for (int j = -1; j <= 1; j++)
            {
                V2 was = p;
                for (int i = 1; i <= 20; i++)
                {
                    float f = i / 20f;
                    if (f > u + 0.001f)
                        break;
                    V2 at = p + d * f + side * ((11f * j + 5f * Mathf.Sin(f * 9f + j * 2f)) * Mathf.Sin(MathX.Pi * f) + 20f * j * f * f);
                    Line(was, at, (j == 0 ? 8f : 4.6f) * k, VbFloorC.Mix(VbMid, 0.35f));
                    Line(was, at, (j == 0 ? 2.6f : 1.4f) * k, VbHot);
                    was = at;
                }
            }
        }

        /// How far it reaches: a wet line that rolls out from it, brighter at a beat.
        void HgEdge(V2 c, float far, float t, float beat, float last)
        {
            float from = HgUp + 0.04f;
            if (t < from || last <= 0f)
                return;
            float r = far * KnUp(Mathf.Clamp01((t - from) / 0.35f));
            const int N = 110;
            Rgba lo = VbFloorC.Mix(VbMid, 0.3f + 0.5f * beat).WithAlpha(0.85f * last), hi = VbHot.WithAlpha((0.45f + 0.5f * beat) * last);
            Circle(c, r, VbMid.WithAlpha((0.05f + 0.06f * beat) * last), 60);
            for (int pass = 0; pass < 2; pass++)
            {
                V2 was = default(V2);
                for (int i = 0; i <= N; i++)
                {
                    float g = MathX.Tau * (i % N) / N, w = 1f + 0.5f * Mathf.Sin(g * 9f + 1f) + 0.4f * Mathf.Sin(g * 23f - t * 1.4f);
                    V2 q = c + V2.FromAngle(g) * (r + 2.4f * Mathf.Sin(g * 13f) + 1.5f * Mathf.Sin(g * 31f));
                    if (i > 0)
                        Line(was, q, pass == 0 ? 3.4f + 2.2f * w : 1.1f + 0.5f * w, pass == 0 ? lo : hi);
                    was = q;
                }
            }
        }

        void HgPuddle(V2 o, float r, float t, int seed)
        {
            if (r < 1f)
                return;
            for (int ring = 0; ring < 2; ring++)
            {
                Rgba col = ring == 0 ? VbFloorC.Mix(VbBlack, 0.45f) : VbFloorC.Mix(VbMid, 0.2f);
                float e = ring == 0 ? 1.1f : 0.94f;
                Circle(o, r * 0.8f * e, col, 20);
                for (int i = 0; i < 7; i++)
                    Circle(o + V2.FromAngle(MathX.Tau * i / 7f + seed) * (r * (0.66f + 0.08f * Mathf.Sin(t * 3f + i * 2f))), r * (0.24f + 0.12f * VbRand(seed * 9 + i)) * e, col, 10);
            }
        }

        /// A vein from the giant hand to one it holds, each beat running out along it.
        void HgVein(V2 a, V2 b, float u, float t, int seed, float beat, float k)
        {
            if (u <= 0.02f || k <= 0.02f)
                return;
            V2 d = b - a, n = d.Orthogonal().Normalized();
            for (int pass = 0; pass < 2; pass++)
            {
                V2 was = a;
                for (int i = 1; i <= 26; i++)
                {
                    float f = i / 26f;
                    if (f > u + 0.001f)
                        break;
                    V2 at = a + d * f + n * ((9f * Mathf.Sin(f * 8f + seed * 2f) + 4f * Mathf.Sin(f * 19f + seed)) * Mathf.Sin(MathX.Pi * f));
                    float s = Mathf.Repeat(f * 1.5f - t / HgEvery * 1.35f + seed * 0.3f, 1f) - 0.5f, w = (5.4f - 2f * f) * (1f + 0.9f * Mathf.Exp(-60f * s * s)) * k;
                    Line(was, at, pass == 0 ? w + 2.4f * k : w * 0.42f, pass == 0 ? VbFloorC.Mix(VbMid, 0.25f) : VbHot.WithAlpha(0.55f + 0.4f * beat));
                    was = at;
                }
            }
        }

        // --- The hands -------------------------------------------------------------------------------------------------------------------

        /// How far the hands on someone are up: 1, a little over as they come, 0 once they have let go.
        float HgGrown(HgHold k) => VbSpring((KtClock - k.Since) / 0.2f) * (k.Off < 0f ? 1f : 1f - VbS(KtClock, k.Off, k.Off + 0.24f));

        float HgLooseUp(HgTotem h, int i)
        {
            float a = h.Age - HgFirst + 0.24f - 0.0012f * h.Loose[i].z;
            return a <= 0f ? 0f : VbSpring(a / 0.24f) * (1f - 0.35f * (0.5f + 0.5f * Mathf.Sin(h.Age * 1.1f + i * 1.9f))) * HgLast(h);
        }

        /// Every hand there is, over the enemies.
        void HgHands()
        {
            HgTick();
            foreach (var h in hgTotems.Values)
            {
                if (h.Salt != pwSalt || h.Clock != KtClock && h.Pop < 0f)
                    continue;
                HgGiant(h);
                if (h.Pop >= 0f)
                    continue;
                float sq = HgBeat(h.Age);
                for (int i = 0; i < h.Loose.Count; i++)
                    HgLooseOne(h, i, HgLooseUp(h, i), sq);
            }
            foreach (var k in hgHolds.Values)
                if (k.Salt == pwSalt)
                    HgHeldOne(k);
        }

        /// The giant hand, its palm to you: its fingers shut on the heart, and crush it at each beat.
        void HgGiant(HgTotem h)
        {
            float t = h.Age, last = HgLast(h), up = VbSpring((t - HgUp + 0.02f) / 0.26f) * last, sq = HgBeat(t) * last;
            if (h.Pop >= 0f)
                up *= 1f - VbS(KtClock, h.Pop, h.Pop + 0.1f);
            if (up < 0.03f)
                return;
            float shut = (VbS(t, HgFirst - 0.12f, HgFirst) * (0.50f - 0.14f * HgWind(t)) + 0.26f * sq) * last;
            if (!MsThingBegin(HgThings + h.Id % 100000 * 32, h.At, HgFace().Angle - 0.15f, HgSize, VbHot, 170f, (int)(t * 60f) & 0xfffff))
                return;
            if (BmAb("BloodTotem"))
            {
                float w = 0.55f + 0.45f * up, sway = 0.03f * Mathf.Sin(t * 1.3f + h.Id);
                AbPut("roots", Vector3.zero, Vector3.right * up, Vector3.up * up, Vector3.forward * up);
                var on = BmBone.Root.Turn(Vector3.zero, sway - 0.05f * sq, 0f, 0.6f * sway);
                AbPut("arm", on.O, on.X * w, on.Y * w, on.Z * up);
                var palm = BmBone.Along(on.At(V3(0f, 0f, 60f * up)), on.X * (-0.22f + 0.10f * sq) + on.Z, on.X);
                BmHang("palm", palm, 0f, up);
                bmHot = VbPale.WithAlpha(0.22f + 0.5f * sq);
                float thud = 1.45f + 0.14f * Mathf.Exp(-9f * Mathf.Repeat((t - HgFirst) / HgEvery + 0.5f, 1f)) - 0.34f * sq;
                BmHang("heart", new BmBone { O = palm.At(V3(24f, 0f, 19f) * up), X = on.X, Y = on.Y, Z = on.Z }, 1f, up * thud);
                bmHot = default(Rgba);
                for (int i = 0; i < 5; i++)
                    HgFinger(palm, i, shut, 0.06f * Mathf.Sin(t * 2.3f + i * 1.3f) * (1f - shut), up);
            }
            MsThingEnd();
        }

        static readonly float[] hgLong = { 0.92f, 1.05f, 1.02f, 0.84f, 0.95f };  // the fingers, and the thumb

        void HgFinger(BmBone palm, int i, float shut, float wag, float up)
        {
            bool thumb = i == 4;
            float s = hgLong[i], spread = (i - 1.5f) * 0.20f * (1f - 0.8f * shut), c = thumb ? 0.15f : 0.12f + 0.62f * shut;
            Vector3 root = palm.At((thumb ? V3(7f, -13f, 5f) : V3(19f, -10.5f + 7f * i, 0f)) * up);
            var b = thumb ? BmBone.Along(root, palm.X * 0.55f + palm.Y * Mathf.Lerp(-0.85f, -0.05f, shut) + palm.Z * Mathf.Lerp(0.35f, 0.85f, shut), palm.Y + palm.Z * 0.2f)
                : BmBone.Along(root, palm.X * Mathf.Cos(spread) + palm.Y * Mathf.Sin(spread), palm.Z);
            for (int j = 0; j < 3; j++)
            {
                float bend = j == 0 ? c : thumb ? 0.25f + 0.55f * shut : 0.22f + (j == 1 ? 0.86f : 0.66f) * shut;
                b = b.Turn(Vector3.zero, -bend - wag);
                BmHang(j == 0 ? "seg0" : j == 1 ? "seg1" : "seg2", b, 0f, s * up);
                b.O = b.At(V3((j == 0 ? 16f : 13f) * s * up, 0f, 0f));
            }
        }

        /// The hands on one it holds: from the floor round them, tugging.
        void HgHeldOne(HgHold k)
        {
            float up = HgGrown(k) * k.Left;
            if (up < 0.05f || !MsThingBegin(HgHeld + k.Id % 1000000, k.At, 0f, 1f, VbHot, 30f + k.R + k.High, FormPose(KtClock)))
                return;
            if (BmAb("BloodTotem"))
            {
                bool shut = KtClock - k.Since > 0.1f && k.Off < 0f;
                for (int j = 0; j < k.Hands; j++)
                {
                    float g = MathX.Tau * (j + 0.4f) / k.Hands + k.Id, high = k.Hands > 2 ? k.High : k.High + 6f * (j % 2);
                    Vector3 o = V3(Mathf.Cos(g), Mathf.Sin(g), 0f);
                    Vector3 wrist = o * (k.R * 0.78f) + Vector3.forward * ((high - 6f * k.Size + 1.5f * Mathf.Sin(KtClock * 9f + k.Id + j * 2f)) * up);
                    HgArm(o * (k.R + 5f * k.Size) - Vector3.forward * 3f, wrist, o, k.Size * (0.4f + 0.6f * up));
                    BmHang(shut ? "clench" : "grab", BmBone.Along(wrist, o * -0.55f + Vector3.forward * 0.84f, o * 0.84f + Vector3.forward * 0.55f), 0f, k.Size * up * 0.92f);
                }
            }
            MsThingEnd();
        }

        /// A loose one: swaying, clawing at the air.
        void HgLooseOne(HgTotem h, int i, float up, float sq)
        {
            if (up < 0.05f || !MsThingBegin(HgThings + h.Id % 100000 * 32 + 1 + i, VbXY(h.Loose[i]), i * 1.7f, 1f, VbHot, 40f, FormPose(KtClock)))
                return;
            if (BmAb("BloodTotem"))
            {
                float a = 0.35f * Mathf.Sin(h.Age * 2.1f + i), b = 0.3f * Mathf.Cos(h.Age * 1.7f + i * 2f);
                Vector3 wrist = V3(9f * a, 9f * b, 15f * up);
                HgArm(V3(0f, 0f, -3f), wrist, Vector3.right, 0.85f * (0.4f + 0.6f * up));
                BmHang(sq > 0.25f ? "clench" : "grab", BmBone.Along(wrist, V3(a, b, 1f), V3(1f, 0f, -a)), 0f, 0.8f * up);
            }
            MsThingEnd();
        }

        void HgArm(Vector3 from, Vector3 to, Vector3 bend, float thick)
        {
            Vector3 d = to - from;
            BmHang("limb", BmBone.Along(from, d, bend), 0f, thick, d.magnitude / (20f * thick));
        }

        /// The heart's light, in the glow's pass.
        void HgGlow()
        {
            if (hgTotems.Count == 0 || !HgOn)
                return;
            VbPlain();
            V2 f = HgFace();
            foreach (var h in hgTotems.Values)
            {
                if (h.Salt != pwSalt || h.Pop >= 0f || h.Age < HgUp + 0.1f)
                    continue;
                float sq = HgBeat(h.Age), up = HgLast(h);
                VbPuff(new Vector3(h.At.X + f.X * HgAhead, h.At.Y + f.Y * HgAhead, HgHeart * up), 24f + 26f * sq, VbGlowC.WithAlpha((0.16f + 0.34f * sq) * up));
            }
        }
    }
}
