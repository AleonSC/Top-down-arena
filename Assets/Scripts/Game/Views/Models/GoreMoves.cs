using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Gore Mortar in the 3D view (Core/GoreMortar.cs, Core/RedLeap.cs; picked from Docs/GoreMortarRework.md).
    ///   - The body's four moves are HemoClips.cs's (GoreGlob, GoreBone, GoreHeart, RedLeap), begun as FxKind.MortarWind and FxKind.RedLeap come in (GkSee), your own leap
    ///     as your own game begins it (GkOwnLeap). What he tears out of himself is drawn in his hand from the MortarWind.
    ///   - Each shell is drawn whole from the age of its FxKind.MortarShell: the mortar going off, the shell on its way, what it does where it lands (GkGlob, GkBone,
    ///     GkHeart). The leap is three effects: off the floor and over (GkLeapOff), the shot down (GkLeapShot), him landing (GkLeapDown).
    ///   - GkTick, once a frame, has your own felt (the picture held, the camera shaken), each moment once.
    /// Everything is where its effect says; where the mouth was as it went off is remembered (gkMouths).
    public partial class ArenaApp
    {
        static readonly Rgba GkWet = new Rgba(0.8f, 0.05f, 0.11f), GkDeep = new Rgba(0.33f, 0.012f, 0.05f), GkFoam = new Rgba(1f, 0.5f, 0.48f), GkFlesh = new Rgba(0.44f, 0.035f, 0.075f),
            GkMeat = new Rgba(0.64f, 0.075f, 0.11f), GkGum = new Rgba(0.28f, 0.015f, 0.05f), GkPale = new Rgba(0.95f, 0.89f, 0.76f), GkPaleOld = new Rgba(0.74f, 0.6f, 0.45f), GkEdge = new Rgba(0.95f, 0.2f, 0.22f, 0.7f);
        const int GkIds = 930000, GkSlots = 64, GkPer = 128;  // kept triangles: so many effects at once, so many models each
        const float GkLeapScale = 1.28f;  // the body clip's height off the floor to the arena's

        readonly Dictionary<Effect, Vector3> gkMouths = new Dictionary<Effect, Vector3>();  // where the mouth was as it went off
        readonly Dictionary<Effect, int> gkFelt = new Dictionary<Effect, int>();
        readonly List<Effect> gkGone = new List<Effect>();
        readonly List<Vector4> gkStains = new List<Vector4>();
        float gkT;      // the age of what's being drawn
        int gkSlot;     // which effect it is, for its models' ids

        static float GkBeat(float t, float at) { float u = t - at; return u < 0f || u > 0.3f ? 0f : Mathf.Sin(MathX.Pi * Mathf.Min(1f, u / 0.22f)) * (1f - u / 0.3f); }
        /// Up over `rise`, held, and down again over `fall`.
        static float GkUp(float age, float rise, float hold, float fall) => age < 0f ? 0f : age < rise ? OrbEase(age, 0f, rise) : 1f - OrbSoft(age, rise + hold, rise + hold + fall);
        static Vector3 GkV(V2 d, float z) => new Vector3(d.X, d.Y, z);
        static float GkSizeOf(Effect fx) => fx.Color.A * 400f;
        static int GkLeapPart(Effect fx) => Mathf.RoundToInt(fx.Radius) % 16;

        // --- What he does ----------------------------------------------------------------------------------------------------------

        /// HmSee: a press, and the leap (everyone's but your own, which GkOwnLeap has begun already).
        void GkSee(Effect fx)
        {
            if (fx.Kind == FxKind.RedLeap)
            {
                int id = Mathf.RoundToInt(fx.Radius) / 16;
                if (GkLeapPart(fx) == Game.RedLeapOff && id != game.MyId)
                    HmPlay(BlbOwner(id), HmMove.RedLeap, fx.T);
                return;
            }
            var p = BlbOwner((int)fx.Pos2.X);
            int step = (int)fx.Pos2.Y;
            if (step == GoreMotion.Broken)
                HmPlay(p, HmMove.None);  // (dropped for a parry)
            else
                HmPlay(p, HmMove.GoreGlob + step - 1, fx.T, GkPaceOf(fx));
        }

        static float GkPaceOf(Effect wind) => GoreMotion.Wind[Mathf.Clamp((int)wind.Pos2.Y, 1, 3) - 1] / Mathf.Max(0.03f, wind.Radius);

        /// HmWatch, with the mortar in hand: your own leap, by your own game's clock; cut short, it's over at once.
        void GkOwnLeap(Player p, HmBody b)
        {
            if (p.Id != game.MyId)
                return;
            float t = game.RedLeapNow;
            if (t >= 0f && b.Move != HmMove.RedLeap)
                HmPlay(p, HmMove.RedLeap, t);
            else if (t < 0f && b.Move == HmMove.RedLeap && KtClock - b.At < Game.RedLeapLand - 0.02f)
                b.Move = HmMove.None;
        }

        /// In the air on a Red Leap, in the 3D view.
        bool GkLeaps(Player p)
        {
            if (!Ef3D && !In3D || p.Weapon.Id != WeaponId.GoreMortar || !HmHas(p))
                return false;
            var b = HmBodyOf(p);
            return b.Move == HmMove.RedLeap && KtClock - b.At < Game.RedLeapRest;
        }

        // --- How your own feels -----------------------------------------------------------------------------------------------------

        struct GkBlow { public float At, Hold, Px; }
        static GkBlow GkB(float at, float hold, float px) => new GkBlow { At = at, Hold = hold, Px = px };
        static readonly GkBlow[][] GkBlows =
        {
            new[] { GkB(0f, 0.03f, 6f) }, new[] { GkB(0f, 0f, 5f), GkB(GoreMotion.BoneFall + 0.02f, 0.03f, 5f) },
            new[] { GkB(0f, 0f, 5f), GkB(GoreMotion.Beats[0], 0f, 3f), GkB(GoreMotion.Beats[1], 0f, 4f), GkB(GoreMotion.Burst, 0.1f, 13f) },
        };
        static readonly GkBlow[][] GkLeapBlows = { new[] { GkB(Game.RedLeapUp, 0.05f, 9f) }, new[] { GkB(Game.RedLeapHit - Game.RedLeapFire, 0.04f, 8f) }, new[] { GkB(0f, 0.1f, 14f) } };

        static float GkFlightOf(Effect fx, out int owner, out int step, out int bones)
        {
            Game.GoreUnpack(fx.Radius, out owner, out step, out bones);
            return GoreMotion.Flight(step, fx.Pos.DistanceTo(fx.Pos2));
        }

        /// Once a frame, after the effects have aged (Juice.cs).
        void GkTick()
        {
            foreach (var fx in FxOf(FxKind.MortarShell))
            {
                float land = GkFlightOf(fx, out int owner, out int step, out _);
                GkFeel(fx, owner, GkBlows[Mathf.Clamp(step - 1, 0, 2)], land, 3f + step * 0.5f);
            }
            foreach (var fx in FxOf(FxKind.RedLeap))
                GkFeel(fx, Mathf.RoundToInt(fx.Radius) / 16, GkLeapBlows[Mathf.Clamp(GkLeapPart(fx), 0, 2)], 0f, GkLeapPart(fx) == Game.RedLeapShotDown ? 4f : 0f);
            GkForget(gkFelt);
            GkForget(gkMouths);
        }

        void GkForget<T>(Dictionary<Effect, T> kept)
        {
            if (kept.Count < 24)
                return;
            gkGone.Clear();
            foreach (var fx in kept.Keys)
                if (fx.T >= fx.Dur || !game.Effects.Contains(fx))
                    gkGone.Add(fx);
            foreach (var fx in gkGone)
                kept.Remove(fx);
        }

        void GkFeel(Effect fx, int owner, GkBlow[] blows, float from, float shot)
        {
            gkFelt.TryGetValue(fx, out int was);
            bool mine = owner == game.MyId;
            if (was == 0)
            {
                if (mine && shot > 0f)
                    Rattle(shot * 0.6f);  // (the mortar going off)
                gkFelt[fx] = was = 1;
            }
            var me = game.Me;
            while (was <= blows.Length && fx.T >= from + blows[was - 1].At)
            {
                var b = blows[was - 1];
                gkFelt[fx] = ++was;
                if (mine && b.Hold > 0f)
                    OrbBlow(b.Hold, b.Px);  // ClipFeel.cs
                else if (mine)
                    Rattle(b.Px * 0.6f);
                else if (b.Hold >= 0.1f && me != null && trauma < 0.3f && me.Pos.DistanceTo(fx.Pos2) < 500f)
                    Shake(0.1f);
            }
        }

        // --- Drawn -----------------------------------------------------------------------------------------------------------------

        /// Over the arena (WorldRenderer.cs): everything the Gore Mortars have out.
        void DrawGore()
        {
            if (!Ef3D)
                return;
            gkSlot = 0;
            foreach (var fx in FxOf(FxKind.MortarWind))
                if (fx.T < fx.Dur && BlbOwner((int)fx.Pos2.X) is Player p && !p.Downed && p.Weapon.Id == WeaponId.GoreMortar)
                    GkLoads(fx, p);
            foreach (var fx in FxOf(FxKind.MortarShell))
            {
                if (fx.T >= fx.Dur)
                    continue;
                GkNext(fx.T);
                float land = GkFlightOf(fx, out int owner, out int step, out int bones), R = GkSizeOf(fx);
                Vector3 mouth = GkMouthOf(fx, owner, 0f);
                V2 way = (fx.Pos2 - fx.Pos).Normalized();
                if (step == GoreMotion.Bone)
                    GkBone(fx, mouth, way, land, R, bones);
                else if (step == GoreMotion.Heart)
                    GkHeart(fx, mouth, way, land, R);
                else
                    GkGlob(fx, mouth, way, land, R);
                GkFloor(fx.Pos2);
            }
            foreach (var fx in FxOf(FxKind.RedLeap))
            {
                if (fx.T >= fx.Dur)
                    continue;
                GkNext(fx.T);
                int owner = Mathf.RoundToInt(fx.Radius) / 16, part = GkLeapPart(fx);
                if (part == Game.RedLeapOff)
                    GkLeapOff(fx, owner);
                else if (part == Game.RedLeapShotDown)
                    GkLeapShot(fx, owner);
                else
                    GkLeapDown(fx.Pos, GkSizeOf(fx), fx.T);
                GkFloor(fx.Pos2);
            }
        }

        void GkNext(float t) { gkT = t; gkSlot = (gkSlot + 1) % GkSlots; }

        /// The mortar's mouth as it went off, `at` s into the effect; until then, where it is now.
        Vector3 GkMouthOf(Effect fx, int owner, float at)
        {
            if (gkMouths.TryGetValue(fx, out var m))
                return m;
            var p = BlbOwner(owner);
            m = p != null && HmHas(p) ? GkHand(p, 1, 19f) : Orb3(fx.Pos + (fx.Pos2 - fx.Pos).Normalized() * 24f, 30f);
            if (fx.T >= at)
                gkMouths[fx] = m;
            return m;
        }

        Vector3 GkHand(Player p, int s, float ahead) => HmHas(p) ? HmHand(p, HmBodyOf(p), s, ahead) : Orb3(p.Disp, 30f);

        /// Loading: what he tears out of himself, in his left hand on its way to the mortar; for your own, where it would land.
        void GkLoads(Effect fx, Player p)
        {
            int step = (int)fx.Pos2.Y;
            if (step == GoreMotion.Broken)
                return;
            foreach (var q in FxOf(FxKind.MortarWind))
                if (q != fx && q.T < fx.T && (int)q.Pos2.X == p.Id && (int)q.Pos2.Y == GoreMotion.Broken)
                    return;  // (dropped)
            float t = fx.T * GkPaceOf(fx);
            V2 ahead = V2.FromAngle(p.Aim), side = ahead.Orthogonal();
            GkNext(t);
            if (p.Id == game.MyId && fx.T < fx.Radius)
                GkMark(game.GoreSpot(p, p.AimAt), Game.GoreRadius(p, step), 0.8f * OrbLin(fx.T, 0f, 0.1f));
            if (step == GoreMotion.Bone && t < 0.26f)
            {
                Vector3 h = GkHand(p, -1, 2f);
                GkModel(2, h, 30f, () =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        m3Bias = i;
                        GkRib(new Vector3(0f, -5f + 4f * i, -7f), new Vector3(9f, -6f + 5f * i, 4f), new Vector3(2f, -6f + 6f * i, 17f), 2.1f, GkPale);
                    }
                }, 1f, 1f, GkPale);
                GkSpray(h, 30f, 70f, t - 0.04f, 14, 4000, ahead * 20f - side * 20f, 0.6f);
            }
            else if (step == GoreMotion.Heart && t < 0.32f)
            {
                Vector3 h = GkHand(p, -1, 3f);
                GkPump(1, h - new Vector3(0f, 0f, 2f), 0.8f, GkBeat(t, 0.08f) + GkBeat(t, 0.22f));
                GkSpray(h, 40f, 90f, t - 0.02f, 20, 4500, ahead * 20f - side * 16f, 0.7f);
                for (int i = 0; i < 3; i++)
                    GkRope(GkHand(p, -1, 0f), Orb3(p.Disp + ahead * 4f + side * (3f * i - 2f), 27f), 1.5f, -3f, 1f - OrbLin(t, 0.18f, 0.3f), i * 3);
            }
            GkFloor(p.Disp);
        }

        // --- The three shells ---

        void GkGlob(Effect fx, Vector3 mouth, V2 way, float land, float R)
        {
            float t = fx.T;
            GkMark(fx.Pos2, R * 1.05f, 1f - OrbLin(t, land - 0.08f, land));
            GkFire(mouth, t, way, 0.75f, 1f, 0);
            if (GkFlies(mouth, fx.Pos2, land, 58f, 6f, 14f, 0, out var at))
                GkModel(1, at, 34f, () => GkLump(14f, t * 9f, t, 0, 0));
            GkCrown(fx.Pos2, R * 1.09f, t - land, 10);
        }

        void GkBone(Effect fx, Vector3 mouth, V2 way, float pop, float R, int bones)
        {
            float t = fx.T, age = t - pop, high = GoreMotion.BoneHigh;
            GkMark(fx.Pos2, R * 1.1f, 1f - OrbLin(age, 0.1f, 0.18f));
            GkFire(mouth, t, way, 1.15f, 1f, 1);
            if (GkFlies(mouth, fx.Pos2, pop, 30f, high, 13f, 1, out var at))
                GkModel(3, at, 40f, () => GkLump(12f, t * 12f, t, 11, 3), 1f, 1f, GkPale);
            if (age < 0f)
                return;
            // it bursts up there...
            Vector3 m = Orb3(fx.Pos2, high);
            if (age < 0.3f)
            {
                float k = age / 0.3f;
                EfPuff(fx.Pos2, high, 44f * (1f - k), GkFoam.WithAlpha(0.9f * (1f - k)));
                for (int i = 0; i < 22 && k < 0.7f; i++)
                {
                    Vector3 d = GkBall(i, 22);
                    float far = 14f + 62f * OrbEase(k, 0f, 1f) * (0.6f + 0.6f * OrbRnd(i));
                    EfStick(m + d * far, m + d * (far * (0.35f + 0.6f * k)), 8f * (1f - k), 1f, GkWet, GkDeep);
                    EfBall(OrbXY(m + d * far), (m + d * far).z, 4.2f * (1f - k), GkWet, 7);
                }
            }
            GkMist(m, 50f, age, 12, 4100);
            GkSpray(m, 130f, 60f, age, 26, 4200, V2.Zero, 0.9f);
            // ...and it's bones that come down, and stand there a while
            float sink = OrbSoft(age, 1.26f, 1.7f);
            for (int i = 0; i < bones && age < 1.78f; i++)
            {
                float t1 = GoreMotion.BoneFall + GoreMotion.BoneEach * i, t0 = t1 - 0.15f, u = OrbLin(age, t0, t1);
                if (age < t0)
                    break;
                V2 f = Game.GoreBoneAt(i, bones, R);
                Vector3 a = Orb3(fx.Pos2 + f * 0.2f, high), b = GkV(fx.Pos2 + f, 0f), p = Vector3.Lerp(a, b, u * u), lean = (a - b).normalized;
                float shiver = age > t1 ? 2.4f * Mathf.Exp(-(age - t1) * 9f) * Mathf.Sin(age * 70f) : 0f;
                p.z -= 6f + 60f * sink;
                GkModel(10 + i, p, 60f, () =>
                {
                    Vector3 top = lean * 50f + new Vector3(shiver, 0f, 0f), x = Vector3.Cross(lean, Vector3.up).normalized;
                    MsSpike(lean * 15f, Vector3.zero, 3.9f, GkPale, 8);
                    MsLimb(lean * 14f, top, 3.9f, 3.1f, GkPale, 9);
                    m3Bias = 1f;
                    GkEgg(top + x * 2.8f, 4.3f, GkPale);
                    GkEgg(top - x * 2.8f, 4.3f, GkPale);
                    MsLimb(lean * 22f, lean * 26f, 4.4f, 4.3f, GkWet, 9);
                    MsLimb(lean * 39f, lean * 41f, 3.8f, 3.7f, GkPaleOld, 9);
                }, 1f, 1f, GkPale);
                if (u < 1f)
                    EfStick(p + lean * 46f, p + lean * 92f, 5f, 0.4f, GkWet.WithAlpha(0.7f), GkWet.WithAlpha(0f));
                GkSpray(b, 62f, 130f, age - t1, 7, 4300 + i * 9, V2.Zero, 0.7f);
                GkDust(b, 18f, age - t1);
            }
        }

        void GkHeart(Effect fx, Vector3 mouth, V2 way, float land, float R)
        {
            float t = fx.T, age = t - land;
            V2 c = fx.Pos2;
            GkMark(c, R * 0.98f, 1f - OrbLin(age, 0.56f, GoreMotion.Burst));
            GkFire(mouth, t, way, 0.7f, 1.4f, 2);
            if (GkFlies(mouth, c, land, 60f, 4f, 15f, 2, out var at))
                GkPump(2, at, 1.25f, GkBeat(t, 0.1f) + GkBeat(t, 0.24f));
            GkCrown(c, R * 0.42f, age, 50, 0.8f);
            if (age > 0f && age < GoreMotion.Burst)
            {
                float beat = GkBeat(age, GoreMotion.Beats[0]) + GkBeat(age, GoreMotion.Beats[1]), full = OrbSoft(age, 0.16f, GoreMotion.DrinkEnd), squash = Mathf.Max(0f, 1f - age / 0.12f);
                GkPump(3, Orb3(c, 1f), (1.9f + 0.9f * full) * (1f + 0.16f * beat) + 0.03f * full * Mathf.Sin(t * 90f), beat + squash);
                for (int i = 0; i < 13; i += 2)
                    GkRope(Orb3(c + Game.GoreBoneAt(i, 13, R * 0.68f), 5f), Orb3(c, 20f + 10f * full), 2.4f + 1.6f * full, 10f, OrbLin(age, 0.1f, 0.22f), i);
                foreach (float h in GoreMotion.Beats)
                    GkPulse(c, R * 1.02f, age - h);
            }
            if (age < GoreMotion.Burst)
                return;
            GkCrown(c, R * 1.08f, age - GoreMotion.Burst, 70, 1.5f);
            GkSpout(40, c, R * 0.31f, 108f * GkUp(age - GoreMotion.Burst, 0.1f, 0.14f, 0.3f), 5);
        }

        // --- The Red Leap ---

        /// He swells, the blast, the spout he rides and the blood that trails off him over the arc; the ring where he'll come down.
        void GkLeapOff(Effect fx, int owner)
        {
            float t = fx.T, up = Game.RedLeapUp, R = GkSizeOf(fx);
            var p = BlbOwner(owner);
            bool there = p != null && !p.Downed;
            V2 way = (fx.Pos2 - fx.Pos).Normalized(), foot = fx.Pos + way * 10f;
            if (t < up && there)
                GkSwell(GkHand(p, 1, 20f), OrbLin(t, 0.05f, 0.28f));
            GkFire(GkMouthOf(fx, owner, up), t - up, way, -1.4f, 1.3f, 0);
            GkCrown(foot, 78f, t - up, 12, 1.25f);
            GkCracks(foot, 50f, t - up);
            GkSpout(5, fx.Pos + way * 8f, 20f, 74f * GkUp(t - up, 0.16f, 0.06f, 0.34f), 9);
            GkMark(fx.Pos2, R * 0.95f, OrbLin(t, 0.5f, 0.65f) * (1f - OrbLin(t, Game.RedLeapLand - 0.07f, Game.RedLeapLand)));
            if (t < up + 0.02f || !there)
                return;
            var clip = HmClipOf(HmMove.RedLeap);
            V2 side = way.Orthogonal(), off = t < Game.RedLeapLand ? p.Disp - V2.Lerp(fx.Pos, fx.Pos2, Game.RedLeapAt(t)) : V2.Zero;  // (where he really is)
            Func<float, Vector3> path = q => Orb3(V2.Lerp(fx.Pos, fx.Pos2, Game.RedLeapAt(q)) + off, 14f + GkLeapScale * clip.C.At(KtUp, q, 0f));
            if (t < Game.RedLeapLand + 0.03f)
                for (int s = -1; s <= 1; s++)
                {
                    Vector3 q = path(t);
                    for (int i = 1; i <= 14; i++)
                    {
                        float b = t - 0.3f * i / 14f;
                        if (b < up)
                            break;
                        Vector3 v = path(b) + GkV(side * (s * (5f + i * 0.9f) + 3f * Mathf.Sin(i * 0.9f + t * 20f + s)), s * 3f);
                        float w = (s == 0 ? 11f : 7f) * (1f - i / 15f);
                        EfStick(q, v, w * 1.1f, w, GkDeep.Mix(GkWet, s == 0 ? 0.3f : 0.9f), GkDeep.Mix(GkWet, s == 0 ? 0.2f : 0.8f));
                        if (s != 0)
                            EfStick(q + new Vector3(0f, 0f, w * 0.3f), v + new Vector3(0f, 0f, w * 0.3f), w * 0.25f, w * 0.2f, GkFoam, GkFoam);
                        q = v;
                    }
                }
            for (int i = 0; i < 12; i++)
            {
                float b = up + 0.05f + 0.045f * i;
                GkSpray(path(b), 26f, 20f, t - b, 3, 7000 + i * 7, way * 70f, 0.75f);
            }
        }

        /// Straight down from the top of it, and what it does there: they're held, and dragged in.
        void GkLeapShot(Effect fx, int owner)
        {
            float t = fx.T, hit = Game.RedLeapHit - Game.RedLeapFire, u = OrbLin(t, 0f, hit), R = GkSizeOf(fx);
            Vector3 m = GkMouthOf(fx, owner, 0f), b = Orb3(fx.Pos2, 6f);
            V2 way = (fx.Pos2 - fx.Pos).Normalized();
            GkFire(m, t, way.IsZero ? new V2(1f, 0f) : way, -1.3f, 1f, 1);
            if (u < 1f)
            {
                Vector3 p = Vector3.Lerp(m, b, u * u);
                GkModel(3, p, 40f, () => GkLump(15f, t * 9f, t, 8, 2));
                EfStick(p, Vector3.Lerp(m, b, Mathf.Max(0f, u * u - 0.4f)), 20f, 2f, GkWet, GkDeep.WithAlpha(0.3f));
            }
            GkCrown(fx.Pos2, R * 0.71f, t - hit, 33, 1.1f);
            float held = t - hit;
            if (held < 0.02f || held > Game.RedLeapLand - Game.RedLeapHit)
                return;
            int k = 0;
            foreach (var e in game.Enemies.Values)
                if (k < 12 && e.StunT > 0f && e.Disp.DistanceTo(fx.Pos2) < R + e.Radius)
                    GkRope(Orb3(e.Disp, 14f), b, 3.2f, 8f, OrbLin(held, 0.02f, 0.09f), 3 * k++);
        }

        void GkLeapDown(V2 c, float R, float t)
        {
            float k = OrbLin(t, 0f, 0.4f), s = R / Game.RedLeapR;
            GkCrown(c, R * 1.13f, t, 54, 1.45f);
            GkCracks(c, R, t);
            GkShards(9, c, 62f * s, GkUp(t, 0.08f, 0.3f, 0.35f), 3);
            if (k < 1f)
                EfWave(c, 130f * s * OrbEase(k, 0f, 1f) + 16f, 64f * (1f - k), GkWet.Mix(GkFoam, 0.35f).WithAlpha(0.85f * (1f - k)), 54);
            for (int i = 0; i < 2; i++)
            {
                float q = OrbLin(t, 0.06f + 0.1f * i, 0.5f + 0.1f * i);
                if (q > 0f && q < 1f)
                    OrbHoop(Orb3(c, 3f), (40f + 110f * OrbEase(q, 0f, 1f)) * s, 0f, 0f, 4f * (1f - q), GkFoam.WithAlpha(0.9f * (1f - q)), 44);
            }
        }

        // --- Solid pieces ----------------------------------------------------------------------------------------------------------

        /// A solid thing at `at`, built round its own place (z up); below the floor is cut off.
        void GkModel(int id, Vector3 at, float tall, Action build, float size = 1f, float alpha = 1f, Rgba? edge = null)
        {
            V2 o = OrbXY(at);
            if (size < 0.03f || !PvModelBegin(o))
                return;
            MsBegin(o, 0f, size, edge ?? GkEdge, tall);
            m3Rise = at.z;
            mAlpha = alpha;
            msGloss = 0.75f;
            build();
            MsWhole();
            MsEnd(GkIds + gkSlot * GkPer + id % GkPer, 0f, 0);
            m3Bias = 0f;
            m3Rise = 0f;
            mAlpha = 1f;
            PvModelEnd();
            PvFloor();
        }

        static Vector3 GkBall(int i, int n)
        {
            float z = 1f - 2f * (i + 0.5f) / n, r = Mathf.Sqrt(1f - z * z), a = i * 2.39996f;
            return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
        }

        void GkEgg(Vector3 c, float r, Rgba col, float flat = 1f) => MsBlob(c, Vector3.right, Vector3.up, Vector3.forward, r, r, r * flat, col);

        /// A lump of gore r across, turned over by `turn`; bones stick out of it if it has any.
        void GkLump(float r, float turn, float t, int bones, int seed)
        {
            const int n = 15;
            MsPart(Vector3.zero, turn, 0f);
            GkEgg(Vector3.zero, r * 0.9f, GkFlesh);
            for (int i = 0; i < n; i++)
            {
                Vector3 d = GkBall(i, n), x = Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, x1 = x * Mathf.Cos(i) + Vector3.Cross(d, x) * Mathf.Sin(i);
                float w = 1f + 0.09f * Mathf.Sin(t * 11f + i * 1.9f + seed), q = 0.38f * (0.75f + 0.75f * OrbRnd(i + seed));
                m3Bias = 1f;
                MsBlob(d * (r * (0.94f - q * 0.5f) * w), x1, Vector3.Cross(d, x1), d, r * q * 1.5f, r * q * 0.8f, r * q * 0.8f, i % 5 == 0 ? GkWet : i % 5 == 1 ? GkMeat : i % 5 == 2 ? GkFlesh : i % 5 == 3 ? GkGum : GkDeep.Mix(GkWet, 0.5f));
            }
            for (int i = 0; i < 3; i++)  // (cords over it)
            {
                Vector3 a = GkBall(i * 3 + 1, 22), b = Vector3.Cross(a, GkBall(i * 5 + 2, 37)).normalized;
                int q = i;
                m3Bias = 2f;
                GkTube(u => (a * Mathf.Cos(u * 2.2f) + b * Mathf.Sin(u * 2.2f)) * (r * (1f + 0.03f * Mathf.Sin(u * 15f + q))), u => r * 0.05f * (0.3f + Mathf.Sin(MathX.Pi * u)), i % 2 == 0 ? GkMeat.Mix(GkFoam, 0.25f) : GkGum, 9, 6);
            }
            for (int i = 0; i < bones; i++)
            {
                Vector3 d = GkBall(i, bones), side = Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward).normalized;
                if (i % 2 == 1)
                    side = Vector3.Cross(d, side);
                float far = 1.35f + 0.4f * OrbRnd(i + seed + 2);
                m3Bias = 3f;
                GkRib(d * (r * 0.6f), d * (r * far) - side * (r * 0.16f), d * (r * far) + side * (r * 0.42f), r * 0.13f, i % 3 == 0 ? GkPaleOld : GkPale);
            }
            m3Bias = 0f;
            MsWhole();
        }

        /// His heart (the Blood Heart's model), `s` its size, squeezed by `sq`, its point at `at`.
        void GkPump(int id, Vector3 at, float s, float sq)
        {
            if (!MsThingBegin(FormThings + 870000 + gkSlot * GkPer + id, OrbXY(at), 1.2f, s, GkEdge, 34f, 0, 1f, 0f, at.z))
                return;
            if (BmAb("BloodHeart"))
                BmHeart(Game.HbBlood, sq, gkT);
            MsThingEnd();
        }

        /// One smooth skin along a way (0-1), `rad` its half width there, closed at both ends.
        void GkTube(Func<float, Vector3> way, Func<float, float> rad, Rgba col, int rings = 9, int sides = 8)
        {
            int n = MsN(sides), k = 0;
            Vector3 was = (way(0.02f) - way(0f)).normalized, u = Vector3.Cross(was, Mathf.Abs(was.z) > 0.9f ? Vector3.right : Vector3.forward).normalized;
            MsRing(ref k, n, way(0f) - was * (rad(0f) * 0.6f), u, Vector3.Cross(was, u), 0.01f, -was, 1f);
            for (int i = 0; i < rings; i++)
            {
                float q = i / (rings - 1f);
                Vector3 ax = (way(Mathf.Min(1f, q + 0.02f)) - way(Mathf.Max(0f, q - 0.02f))).normalized;
                u = (u - ax * Vector3.Dot(u, ax)).normalized;
                MsRing(ref k, n, way(q), u, Vector3.Cross(ax, u), Mathf.Max(0.02f, rad(q)), ax, 0f);
            }
            MsSkin(k, n, col, way(0.5f));
        }

        /// A curved bone from a by m to b, w thick at its foot, a point at its end.
        void GkRib(Vector3 a, Vector3 m, Vector3 b, float w, Rgba col, int n = 6) =>
            GkTube(u => a * ((1f - u) * (1f - u)) + m * (2f * u * (1f - u)) + b * (u * u), u => w * Mathf.Pow(1f - u, 0.62f), col, n + 3);

        /// A spout of blood out of the floor, h high: strands thrown up and out, each bending over to a torn point that lets its drops go.
        void GkSpout(int id, V2 c, float R, float h, int seed)
        {
            if (h < 3f)
                return;
            float t = gkT;
            const int n = 13;
            Func<int, float, Vector3> way = (j, u) =>
            {
                float a = j * 2.39996f + seed, far = R * (0.16f + 0.34f * OrbRnd(j + seed)), hi = h * (0.5f + 0.55f * OrbRnd(j + seed + 7)) * (j < 4 ? 1.12f : 0.84f),
                    fling = R * (j < 4 ? 0.5f : 1.15f) * (0.6f + 0.7f * OrbRnd(j + seed + 3)), tw = a + 0.9f * u + 0.16f * Mathf.Sin(u * 7f - t * 21f + j), r = far * (1f - 0.4f * u) + fling * u * u;
                return new Vector3(Mathf.Cos(tw) * r, Mathf.Sin(tw) * r, hi * (1.5f * u - 0.5f * u * u * u) - 4f);
            };
            GkModel(id, Orb3(c, 0.5f), Mathf.Max(40f, h), () =>
            {
                for (int j = 0; j < n; j++)
                {
                    int q = j;
                    float w = R * (j < 4 ? 0.25f : 0.17f);
                    GkTube(u => way(q, u), u => w * Mathf.Pow(1f - u, 0.75f) * (1f + 0.22f * Mathf.Sin(u * 17f - t * 30f + q)), j % 3 == 0 ? GkWet : j % 3 == 1 ? GkDeep.Mix(GkWet, 0.55f) : GkMeat, 11, 8);
                }
            });
            for (int j = 0; j < n; j++)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 v = way(j, 1f), o = (v - way(j, 0.9f)).normalized;
                    float ph = MathX.Fmod(t * 5f + OrbRnd(j + i * 9), 1f);
                    Vector3 p = v + o * (4f + 26f * (ph + i) / 3f);
                    EfBall(c + new V2(p.x, p.y), Mathf.Max(1f, p.z - 9f * ph * ph), (2.7f - 0.6f * i) * (1f - 0.4f * ph), GkWet, 8);
                }
        }

        /// Bones out of the floor in a ring, leaning out, `h` 0-1 how far up.
        void GkShards(int id, V2 c, float R, float h, int seed)
        {
            if (h < 0.05f)
                return;
            GkModel(id, GkV(c, -66f * (1f - h)), 66f, () =>
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 0.698f + seed + 0.3f * OrbRnd(i + seed + 4), hi = 30f + 38f * OrbRnd(i + seed), lean = 1.5f + 0.5f * OrbRnd(i + seed + 8), fat = 3.1f + 1.6f * OrbRnd(i + seed + 2);
                    Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.9f, 0f), w = new Vector3(-o.y, o.x, 0f) * (6f * (OrbRnd(i + seed + 6) - 0.5f)), foot = o * (R * 0.72f) - new Vector3(0f, 0f, 8f);
                    GkRib(foot, o * (R * lean) + new Vector3(0f, 0f, hi * 0.45f) + w, o * (R * (lean - 0.55f)) + new Vector3(0f, 0f, hi), fat, i % 3 == 0 ? GkPaleOld : GkPale);
                    m3Bias = 1f;
                    GkEgg(foot + new Vector3(0f, 0f, 7f), fat * 1.7f, GkDeep.Mix(GkWet, 0.4f), 0.6f);
                    m3Bias = 0f;
                }
            }, 1f, 1f, GkPale);
        }

        // --- Blood in the air and on the floor ------------------------------------------------------------------------------------

        /// Drops thrown out of `at`, `age` s ago: up and out, falling, each leaving a stain where it lands.
        void GkSpray(Vector3 at, float wide, float up, float age, int n, int seed, V2 way, float size = 1f)
        {
            const float g = 520f;
            if (!fxOn || age < 0f || age > 2.2f)
                return;
            for (int i = 0; i < n; i++)
            {
                float vz = up * (0.35f + 0.75f * OrbRnd(i + seed + 57)), s = size * (1.6f + 3f * OrbRnd(i + seed + 83));
                V2 d = V2.FromAngle(OrbRnd(i + seed) * MathX.Tau) * (wide * (0.25f + 0.85f * OrbRnd(i + seed + 31))) + way * (0.5f + 0.7f * OrbRnd(i + seed + 11));
                float land = (vz + Mathf.Sqrt(vz * vz + 2f * g * Mathf.Max(0f, at.z))) / g;
                if (age < land)
                {
                    Vector3 p = at + GkV(d, vz - 0.5f * g * age) * age, tail = GkV(d, vz - g * age) * 0.034f, hi = new Vector3(-0.3f * s, 0f, 0.5f * s);
                    if (tail.magnitude > s * 4f)
                        tail = tail.normalized * (s * 4f);
                    EfStick(p, p - tail, s * 1.7f, s * 0.4f, GkWet, GkDeep);
                    if (s > 1.9f)
                        EfBall(OrbXY(p), p.z, s * 0.95f, GkWet, 7);
                    EfStick(p + hi, p + hi - tail * 0.3f, s * 0.55f, 0.3f, GkFoam, GkFoam);
                    continue;
                }
                float k = age - land;
                V2 f = OrbXY(at) + d * land;
                if (k < 0.14f)
                {
                    float u = k / 0.14f;
                    for (int j = -1; j <= 1; j += 2)
                        EfStick(Orb3(f, 1f), Orb3(f + new V2(j * 2.5f * s * u, 0f), 4f * s * u * (1.6f - u)), s * 0.8f * (1f - u), 0.3f, GkWet, GkWet);
                }
                gkStains.Add(new Vector4(f.X, f.Y, s * 1.5f, Mathf.Clamp01(1.6f - k * 0.9f)));
            }
        }

        /// What this effect's drops have left, all at once, on the floor.
        void GkFloor(V2 c)
        {
            if (gkStains.Count == 0)
                return;
            EfBegin(c);
            EfDown();
            foreach (var q in gkStains)
            {
                var at = new V2(q.x, q.y);
                Ellipse(at, q.z * 1.25f, q.z * 0.95f, q.x, GkDeep.Mix(GkWet, 0.35f * q.w).WithAlpha(0.85f * q.w), 10);
                Circle(at + new V2(q.z * 1.6f * Mathf.Cos(q.x * 3f), q.z * 1.3f * Mathf.Sin(q.x * 3f)), q.z * 0.35f, GkDeep.Mix(GkWet, 0.35f).WithAlpha(0.8f * q.w), 6);
            }
            EfUp();
            EfEnd();
            gkStains.Clear();
        }

        void GkMist(Vector3 at, float r, float age, int n, int seed, float life = 0.6f)
        {
            if (!fxOn || age < 0f || age > life)
                return;
            float k = age / life;
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(OrbRnd(i + seed) * MathX.Tau) * (r * (0.3f + 0.75f * OrbRnd(i + seed + 20)) * OrbEase(k, 0f, 1f));
                EfPuff(OrbXY(at) + d, at.z + 4f + 30f * OrbRnd(i + seed + 40) * k, r * (0.2f + 0.26f * k), new Rgba(0.66f, 0.05f, 0.1f, 0.34f * (1f - k)));
            }
        }

        void GkDust(Vector3 at, float r, float age)
        {
            if (!fxOn || age < 0f || age > 0.35f)
                return;
            float k = age / 0.35f;
            for (int i = 0; i < 5; i++)
                EfPuff(OrbXY(at) + V2.FromAngle(i * 1.257f + at.x) * (r * OrbEase(k, 0f, 1f)), 4f + 5f * k, r * (0.3f + 0.2f * k), new Rgba(0.6f, 0.42f, 0.38f, 0.4f * (1f - k)));
        }

        /// A crown of blood standing up off the floor: a torn sheet, its points, the drops off them; streaks out over the floor.
        void GkCrown(V2 at, float R, float age, int seed, float high = 1f)
        {
            if (age < 0f || age > 2.2f)
                return;
            float k = OrbLin(age, 0f, 0.46f), e = OrbEase(age, 0f, 0.3f), f = 1f - OrbLin(age, 0.5f, 1.9f);
            EfBegin(at);
            EfDown();
            for (int i = 0; i < 26 && f > 0f; i++)
            {
                V2 d = V2.FromAngle((i + 0.7f * OrbRnd(i + seed)) * MathX.Tau / 26f), w = d.Orthogonal();
                float r0 = R * 0.3f, r1 = R * (0.62f + 0.62f * OrbRnd(i + seed + 9)) * e, wide = R * (0.035f + 0.05f * OrbRnd(i + seed + 19));
                if (r1 <= r0)
                    continue;
                var col = GkDeep.Mix(GkWet, 0.5f).WithAlpha(0.9f * f);
                Quad(at + d * r0 + w * wide, at + d * r1 + w * (wide * 0.5f), at + d * r1 - w * (wide * 0.5f), at + d * r0 - w * wide, col);
                Circle(at + d * r1, wide * 1.3f, col, 8);
            }
            if (k < 1f)
            {
                FanGradient(at, R * (0.5f + 0.6f * e), GkFoam.WithAlpha(0.6f * (1f - k)), GkWet.WithAlpha(0f), 40);
                Arc(at, R * 1.15f * e, 4f * (1f - k) + 0.5f, GkFoam.WithAlpha(0.6f * (1f - k)), 56);
            }
            EfUp();
            if (k < 1f)
                GkSheet(at, R, k, R * (0.3f + 0.4f * e), seed, high);
            EfEnd();
            GkMist(Orb3(at, 4f), R, age, 12, seed + 300, 0.7f);
            GkSpray(Orb3(at, 6f), R * 2.1f, 250f * Mathf.Sqrt(high), age, 34, seed + 100, V2.Zero, Mathf.Clamp(R / 80f, 0.7f, 1.25f));
        }

        /// The crown's torn sheet, `r` across: its folds dark and its lips wet, each tip pulled out into a strand that lets its drop go.
        void GkSheet(V2 at, float R, float k, float r, int seed, float high)
        {
            const int n = 54;
            float rise = Mathf.Sin(MathX.Pi * Mathf.Pow(k, 0.55f)), thin = 1f - OrbLin(k, 0.6f, 1f), al = 0.97f * (1f - OrbLin(k, 0.8f, 1f)), lean = 0.25f + 0.5f * k;
            Func<int, float> tall = j =>
            {
                float a = j * MathX.Tau / n, tear = 0.5f + 0.5f * Mathf.Cos(a * 11f + seed + 1.3f * Mathf.Sin(a * 2f + seed));
                return R * 0.5f * high * rise * (0.26f + 0.92f * tear * tear * tear * (0.65f + 0.5f * OrbRnd(j / 6 + seed))) * (0.8f - 0.3f * Mathf.Sin(a));
            };
            Func<int, float, Color> ink = (q, up) =>
            {
                float fold = 0.5f + 0.5f * Mathf.Sin(q * MathX.Tau * 15f / n + seed);
                return EfInk(GkDeep.Mix(GkWet, Mathf.Clamp01(0.12f + 0.55f * up + 0.35f * fold)).Mix(GkFoam, up > 0.9f ? 0.25f * fold : 0f).WithAlpha(al));
            };
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                V2 d0 = V2.FromAngle(i * MathX.Tau / n), d1 = V2.FromAngle(j * MathX.Tau / n);
                float h0 = tall(i), h1 = tall(j);
                Vector3 f0 = Orb3(at + d0 * r, 0.5f), f1 = Orb3(at + d1 * r, 0.5f), m0 = Orb3(at + d0 * (r + h0 * lean * 0.35f), h0 * 0.55f), m1 = Orb3(at + d1 * (r + h1 * lean * 0.35f), h1 * 0.55f),
                    t0 = Orb3(at + d0 * (r + h0 * lean * 1.1f), h0), t1 = Orb3(at + d1 * (r + h1 * lean * 1.1f), h1);
                EfSliceAt(OrbXY((f0 + f1) * 0.5f));
                EfQuadCam(EfCam(f0), EfCam(f1), EfCam(m1), EfCam(m0), ink(i, 0f), ink(j, 0f), ink(j, 0.5f), ink(i, 0.5f));
                EfQuadCam(EfCam(m0), EfCam(m1), EfCam(t1), EfCam(t0), ink(i, 0.5f), ink(j, 0.5f), ink(j, 1f), ink(i, 1f));
                if (h0 < tall((i + n - 1) % n) || h0 <= h1 || h0 <= R * 0.12f)
                    continue;
                Vector3 o = GkV(d0, 1.5f - 1.6f * k).normalized, tip = t0 + o * (h0 * (0.25f + 0.5f * k)), lit = new Vector3(-1f, 0f, 0.6f);
                var wet = GkWet.WithAlpha(al);
                EfStick(t0 - o * (h0 * 0.28f), t0 + o * (h0 * 0.1f), R * 0.1f * thin, R * 0.05f * thin, wet, wet);
                EfStick(t0, tip, R * 0.055f * thin, R * 0.018f, wet, wet);
                tip += o * (h0 * 0.35f * k);
                EfStick(tip, tip + o * (R * 0.06f), R * 0.06f, R * 0.02f, GkWet, GkWet);
                EfStick(t0 - o * (h0 * 0.2f) + lit, t0 + lit, R * 0.016f, 0.3f, GkFoam.WithAlpha(0.8f * al), GkFoam.WithAlpha(0.5f * al));
            }
        }

        /// The mortar going off: a cone of blood and a ring out of its mouth.
        void GkFire(Vector3 m, float age, V2 way, float tilt, float size, int seed)
        {
            if (age < 0f || age > 1.6f)
                return;
            Vector3 d = GkV(way * Mathf.Cos(tilt), Mathf.Sin(tilt));
            float k = age / 0.2f;
            if (k < 1f)
            {
                Vector3 f = m + d * 6f;
                EfPuff(OrbXY(f), f.z, 17f * size * (1f - 0.5f * k), GkFoam.WithAlpha(0.85f * (1f - k)));
                for (int j = 0; j < 11; j++)
                {
                    Vector3 q = (d + new Vector3(EfNoise(j * 3 + seed), EfNoise(j * 5 + seed), EfNoise(j * 7 + seed)) * 0.42f).normalized;
                    float a = 4f + 34f * OrbEase(k, 0f, 1f) * size * (0.5f + 0.7f * OrbRnd(j + seed));
                    EfStick(m + q * (a * 0.25f), m + q * a, 7f * size * (1f - k), 0.6f, GkWet, GkWet.Mix(GkFoam, 0.4f));
                }
                OrbHoop(m + d * (8f + 16f * k), (7f + 20f * OrbEase(k, 0f, 1f)) * size, way.Angle + MathX.Pi / 2f, MathX.Pi / 2f - tilt * 0.6f, 3.4f * (1f - k) + 0.3f, GkFoam.WithAlpha(0.9f * (1f - k)), 22);
            }
            GkMist(m, 24f * size, age, 7, seed * 17, 0.5f);
            GkSpray(m, 46f * size, 110f, age, 14, 700 + seed * 40, way * (150f * size * Mathf.Cos(tilt)), 0.62f);
        }

        /// A shell on its way from the mouth to `to`, `over` s of it: where it is now, its shadow and the drops it trails. False once it's there.
        bool GkFlies(Vector3 m, V2 to, float over, float apex, float z1, float r, int seed, out Vector3 at)
        {
            float u = OrbLin(gkT, 0f, over);
            Func<float, Vector3> way = q => GkV(V2.Lerp(OrbXY(m), to, q), Mathf.Lerp(m.z, z1, q) + 4f * apex * q * (1f - q));
            at = way(u);
            for (int j = 0; j < 16; j++)
            {
                float b = (j + 0.5f) / 16f * over, age = gkT - b;
                if (age >= 0f && age <= 0.9f)
                    GkSpray(way(b / over), 22f, 26f, age, 2, 2000 + seed * 90 + j * 5, (to - OrbXY(m)) * (0.25f / over), 0.6f);
            }
            if (gkT >= over)
                return false;
            V2 g = OrbXY(at);
            float hi = Mathf.Clamp01(at.z / 150f);
            EfBegin(g);
            EfDown();
            Ellipse(g, r * (1.25f - 0.4f * hi), r * (0.95f - 0.3f * hi), 0f, new Rgba(0f, 0f, 0f, 0.5f - 0.25f * hi), 16);
            EfUp();
            EfEnd();
            for (int j = 6; j > 0; j--)
            {
                float q = u - j * 0.014f / over;
                if (q > 0f)
                    EfStick(way(q), way(Mathf.Min(u, q + 0.016f / over)), r * 1.5f * (1f - j / 7.5f), r * 1.7f * (1f - (j - 1) / 7.5f), GkDeep.Mix(GkWet, 0.5f).WithAlpha(0.5f), GkWet.WithAlpha(0.6f));
            }
            return true;
        }

        /// The ring where something will land.
        void GkMark(V2 at, float R, float k)
        {
            if (k <= 0f)
                return;
            EfBegin(at);
            EfDown();
            for (int i = 0; i < 40; i += 2)
            {
                float a0 = i * MathX.Tau / 40f + juiceClock * 0.5f, a1 = a0 + 1.2f * MathX.Tau / 40f;
                Line(at + V2.FromAngle(a0) * R, at + V2.FromAngle(a1) * R, 2.4f, GkEdge.WithAlpha(0.75f * k));
            }
            FanGradient(at, R, GkWet.WithAlpha(0.03f * k), GkWet.WithAlpha(0.2f * k), 36);
            EfUp();
            EfEnd();
        }

        /// A rope of blood between two places, arched by `arch`, with a pulse running along it.
        void GkRope(Vector3 a, Vector3 b, float w, float arch, float al, int seed)
        {
            const int n = 12;
            if (al <= 0f)
                return;
            Vector3 q = a;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, fat = w * (1f + 0.55f * Mathf.Max(0f, Mathf.Sin(u * 12f - gkT * 14.4f + seed)));
                Vector3 p = Vector3.Lerp(a, b, u) + new Vector3(0f, 2.4f * Mathf.Sin(gkT * 13f + u * 8f + seed), arch * 4f * u * (1f - u) + 1.6f * Mathf.Sin(gkT * 17f + u * 11f + seed)), lit = new Vector3(0f, 0f, fat * 0.25f);
                EfStick(q, p, fat * 1.5f, fat * 1.5f, GkDeep.WithAlpha(al), GkDeep.WithAlpha(al));
                EfStick(q, p, fat, fat, GkWet.WithAlpha(al), GkWet.WithAlpha(al));
                EfStick(q + lit, p + lit, fat * 0.25f, fat * 0.25f, GkFoam.WithAlpha(0.8f * al), GkFoam.WithAlpha(0.8f * al));
                q = p;
            }
        }

        /// A ring drawn in to `at`.
        void GkPulse(V2 at, float R, float age)
        {
            if (age < 0f || age > 0.3f)
                return;
            float k = age / 0.3f, r = R * (1f - 0.8f * k);
            EfWave(at, r + 4f, 15f * Mathf.Sin(MathX.Pi * k) + 1.5f, GkDeep.Mix(GkWet, 0.75f).WithAlpha(0.8f * (1f - k * 0.5f)), 48, 0f, MathX.Tau, -0.5f);
            EfBegin(at);
            EfDown();
            for (int i = 0; i < 30; i++)
            {
                V2 d = V2.FromAngle((i + 0.6f * OrbRnd(i)) * MathX.Tau / 30f);
                float a = r * (0.9f + 0.3f * OrbRnd(i + 40)), b = a + R * (0.14f + 0.3f * OrbRnd(i + 80)) * (1f - k);
                Line(at + d * a, at + d * b, 2f + 2.6f * OrbRnd(i + 20), GkWet.Mix(GkFoam, 0.3f).WithAlpha(0.85f * (1f - k)));
            }
            EfUp();
            EfEnd();
        }

        /// The mortar filling: blood winding in to its mouth, the lump in it swelling.
        void GkSwell(Vector3 m, float k)
        {
            if (k <= 0f)
                return;
            float t = gkT;
            GkModel(90, m, 30f, () => GkLump(5f + 9f * k, t * 3f, t, 0, 7));
            for (int i = 0; i < 12; i++)
            {
                float u = MathX.Fmod(t * 2.4f + OrbRnd(i), 1f), a = i * 2.4f + u * 4f, r = 46f * (1f - u) * (1f - u) + 5f, a1 = a - 0.22f;
                Vector3 p = m + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.6f * r * Mathf.Sin(a * 1.7f)), q = m + new Vector3(Mathf.Cos(a1) * r * 1.25f, Mathf.Sin(a1) * r * 1.25f, 0.75f * r * Mathf.Sin(a1 * 1.7f));
                p.z = Mathf.Max(1f, p.z);
                q.z = Mathf.Max(1f, q.z);
                EfStick(p, q, 3.4f * u + 0.6f, 0.4f, GkWet, GkDeep);
            }
        }

        void GkCracks(V2 at, float R, float age)
        {
            float e = OrbEase(age, 0f, 0.14f), f = 1f - OrbLin(age, 0.8f, 1.3f);
            if (age < 0f || f <= 0f)
                return;
            EfBegin(at);
            EfDown();
            for (int i = 0; i < 11; i++)
            {
                float a = i * MathX.Tau / 11f + 0.3f * OrbRnd(i);
                V2 q = at;
                for (int j = 1; j <= 5; j++)
                {
                    a += 0.5f * (OrbRnd(i * 7 + j) - 0.5f);
                    V2 p = at + V2.FromAngle(a) * (R * 1.15f * e * j / 5f);
                    Line(q, p, 5.5f * (1f - j / 6.5f), new Rgba(0.05f, 0f, 0.01f, 0.9f * f));
                    q = p;
                }
            }
            EfUp();
            EfEnd();
        }
    }
}
