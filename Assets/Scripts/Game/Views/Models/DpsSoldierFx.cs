using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The DPS Soldier's four abilities in the 3D view: what they throw up. Drawing only, each from what every screen gets (an effect, a zone, a gadget), over the
    /// plain looks in PoisonDartLook.cs, AirstrikeLook.cs, ClaymoreLook.cs and GadgetLook.cs, which still draw what lies on the floor.
    ///   - Poison Dart (VnDraw): a vial dart on a thick green trail with two threads wound round it, a crown of venom where it lands; a poisoned death is a geyser
    ///     with a skull of gas over it, and its globs haul slime after them.
    ///   - Tactical Vest (VestDraw): a gold burst, each gadget on a streak of its own colour, landing in a shaft of light that stays faintly over it.
    ///   - Airstrike and Claymore: StrikeFx.cs. DsFeel: the hit-stops and shakes of your own.
    /// Built from the Healer Soldier's pieces of light (HealerSoldierMoves.cs). Reduced effects halves the counts; with Visual effects off none of it draws.
    public partial class ArenaApp
    {
        bool DsOn => Ef3D && fxOn;

        int DsN(int n) => fxReduced ? (n + 1) / 2 : n;

        static int DsId(Effect fx) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(fx);

        void ClearDpsSoldierLooks()
        {
            vestSeen.Clear();
            vestGone.Clear();
            vestTook.Clear();
        }

        /// KtTrails; `glow`: the additive pass.
        void DsDraw(bool glow)
        {
            if (!fxOn)
                return;
            VnDraw(glow);
            AirDraw(glow);
            ClayDraw(glow);
            VestDraw(glow);
        }

        /// WorldRenderer, over the arena's contents: the dart in the air.
        void DsThings()
        {
            if (!fxOn || !MsThings)
                return;
            foreach (var fx in FxOf(FxKind.VenomDart))
            {
                float u = fx.T / Game.VenomDartFly;
                V2 d = fx.Pos2 - fx.Pos;
                if (u >= 1f || d.Length < 24f)
                    continue;
                Vector3 at = VnAt(fx, u);
                if (!MsThingBegin(KwId(), DzV(at), d.Angle, 1.5f, VenomGreen, 24f, Time.frameCount, 1f, 0f, at.z))
                    continue;
                msGloss = 0.9f;
                MsLimb(V3(-7f, 0f, 0f), V3(3f, 0f, 0f), 2.3f, 2.3f, VenomGreen, 10);  // the vial, its caps, the needle, the fins
                MsLimb(V3(3f, 0f, 0f), V3(5f, 0f, 0f), 2.5f, 1f, DartSteel, 9);
                MsLimb(V3(-8.6f, 0f, 0f), V3(-7f, 0f, 0f), 2.5f, 2.5f, DartSteel, 9);
                MsLimb(V3(5f, 0f, 0f), V3(14f, 0f, 0f), 0.7f, 0.2f, DartSteel, 6);
                for (int i = 0; i < 3; i++)
                {
                    float g = i * MathX.Tau / 3f + fx.T * 50f;
                    MsLimb(V3(-9f, 0f, 0f), V3(-15f, Mathf.Cos(g) * 5f, Mathf.Sin(g) * 5f), 1.2f, 0.5f, DartFletch, 5);
                }
                MsThingEnd();
            }
        }

        /// UpdateTankLooks, each frame: your own, felt as they land.
        void DsFeel()
        {
            var me = game.Me;
            if (me == null || me.Kit != Kit.Soldier || me.Role != Role.Dps)
                return;
            foreach (var fx in FxOf(FxKind.VenomDart))
                if (fx.Pos.CloserThan(me.Pos, 90f))
                    MdcBlow(DsId(fx), 0, fx.T - Game.VenomDartFly, 0.03f, 3f);
            foreach (var fx in FxOf(FxKind.VenomSpread))
                if (fx.Radius < 0.5f)
                    MdcBlow(DsId(fx), 0, fx.T, 0f, 3.5f);
            foreach (var fx in FxOf(FxKind.ClaymoreBlast))
                MdcBlow(DsId(fx), 0, fx.T, 0.05f, 9f);
            foreach (var fx in FxOf(FxKind.Ring))
                if (IsVestPop(fx) && fx.Pos.CloserThan(me.Pos, 60f))
                    MdcBlow(DsId(fx), 0, fx.T, 0.03f, 4f);
            foreach (var fx in FxOf(FxKind.Airstrike))
            {
                if (Mathf.FloorToInt(fx.Radius / 10000f) != me.Id)
                    continue;
                int n = Mathf.Min(40, Game.AirBombCount(fx.Pos.DistanceTo(fx.Pos2)));
                for (int i = 0; i < n; i++)
                    MdcBlow(DsId(fx), 1 + i, fx.T - Game.AirBombTime(i), 0f, 3.5f);
            }
        }

        // --- Poison Dart ----------------------------------------------------------------------------------------------------------

        static Vector3 VnAt(Effect fx, float u)
        {
            V2 d = fx.Pos2 - fx.Pos;
            float len = Mathf.Max(1f, d.Length);
            return Vector3.Lerp(Mdc3(fx.Pos + d * (Mathf.Min(18f, len * 0.4f) / len), 32f), Mdc3(fx.Pos2, 20f), u);
        }

        void VnDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.VenomDart))
                if (fx.T < 1f && fx.Pos.FartherThan(fx.Pos2, 2f))
                    VnDart(fx, glow);
            foreach (var fx in FxOf(FxKind.VenomSpread))
            {
                if (fx.Radius < 0.5f)
                    VnDeath(fx.Pos, fx.T, MdcSeed(fx.Pos), glow);
                if (fx.Pos.FartherThan(fx.Pos2, 2f))
                    VnGlob(fx, glow);
            }
        }

        void VnDart(Effect fx, bool glow)
        {
            float a = fx.T, head = Mathf.Clamp01(a / Game.VenomDartFly), tail = Mathf.Clamp01((a - 0.16f) / 0.26f), hit = a - Game.VenomDartFly;
            V2 d = fx.Pos2 - fx.Pos;
            float len = d.Length;
            Vector3 way = new Vector3(d.X / len, d.Y / len, 0f), side = new Vector3(-way.y, way.x, 0f);
            int seed = MdcSeed(fx.Pos2);
            MdcFlash(VnAt(fx, 0f), a * 1.4f, 20f, way, VenomGreen, glow);
            if (tail < 1f)
            {
                EfAir(26f);
                int n = Mathf.Clamp((int)(len * (head - tail) / 9f), 3, DsN(44));
                for (int k = glow ? 2 : 0; k < 4; k++)  // the trail and its bright heart, then the threads round it
                {
                    for (int i = 0; i <= n; i++)
                    {
                        float q = Mathf.Lerp(head, tail, i / (float)n), f = 1f - i / (float)n, old = Mathf.Max(0f, a - q * Game.VenomDartFly);
                        Vector3 p = VnAt(fx, q);
                        if (k >= 2)
                        {
                            float g = q * len * 0.07f + k * MathX.Pi - a * 9f, r = Mathf.Min(1f, old * 22f) * (6f + 20f * old);
                            p += side * (Mathf.Cos(g) * r) + Vector3.forward * (Mathf.Sin(g) * r);
                        }
                        mdcBand.Add(p);
                        mdcBandCol.Add((k == 0 ? VenomGreen : k == 1 ? VenomLime.Mix(Rgba.White, 0.5f) : VenomLime).WithAlpha((k == 0 ? 0.6f : 0.95f) * f));
                    }
                    MdcBand(k == 0 ? 17f : k == 1 ? 7f : 4f, k == 0 ? 3f : 1f);
                }
                if (glow)
                    EfPuff(DzV(VnAt(fx, head)), 22f, 24f, VenomGlow.WithAlpha(0.6f * (1f - tail)));
                else
                    for (int i = 0, m = DsN(12); i < m; i++)  // it drips
                    {
                        float q = (i + 0.5f) / m, old = a - q * Game.VenomDartFly;
                        Vector3 p = VnAt(fx, q) + side * (6f * EfNoise(seed + i));
                        p.z += (30f + 30f * EfNoise(seed + i * 3)) * old - 260f * old * old;
                        if (old > 0f && p.z > 1f)
                            EfBall(DzV(p), p.z, 2.6f, VenomLime, 7);
                    }
                EfEnd();
            }
            if (hit < 0f)
                return;
            MdcFlash(VnAt(fx, 1f), hit, 30f, way, VenomLime, glow);
            VnCrown(fx.Pos2, hit, 40f, 11, seed, glow);
            if (!glow)
                MdcSparks(VnAt(fx, 1f), hit, 0.45f, 14, 150f, 150f, VenomLime, seed, 3f);
        }

        /// Venom splashed up in a crown `r` px wide, a bead on each of its points.
        void VnCrown(V2 at, float a, float r, int n, int seed, bool glow)
        {
            float u = a / 0.55f;
            if (a < 0f || u >= 1f)
                return;
            EfBegin(at, 10f);
            if (glow)
            {
                EfPuff(at, 14f, r * 0.9f, VenomGlow.WithAlpha(0.55f * (1f - u) * (1f - u)));
                EfEnd();
                return;
            }
            n = DsN(n);
            EfWave(at, r * (0.25f + 0.95f * KnUp(u)), r * 0.5f * (1f - u) + 1f, VenomGreen.WithAlpha(0.85f * (1f - u)));
            for (int i = 0; i < n; i++)
            {
                float g = (i + 0.35f * EfNoise(seed + i)) * MathX.Tau / n, k = 0.85f + 0.25f * EfNoise(seed + i * 3), o = KnUp(u);
                V2 d = V2.FromAngle(g);
                Vector3 foot = Mdc3(at + d * (r * 0.5f * o), 1f + r * 0.6f * u * (1f - u)), tip = Mdc3(at + d * (r * k * (0.3f + 0.8f * o)), 3f + r * 3.6f * k * u * (1f - u));
                float w = (1f - u) * r * 0.16f;
                EfStick(foot, tip, w * 0.6f, w, VenomDeep.Mix(VenomGreen, 0.6f).WithAlpha(0.9f), VenomGreen);
                EfBall(DzV(tip), tip.z, w * 0.85f, VenomLime, 8);
            }
            EfEnd();
        }

        /// A poisoned enemy bursting: a geyser of venom, gas rolling up out of it, a skull in the gas.
        void VnDeath(V2 at, float a, int seed, bool glow)
        {
            if (a > 1.5f)
                return;
            MdcFlash(Mdc3(at, 20f), a, 46f, Vector3.right, VenomLime, glow);
            VnCrown(at, a * 0.85f, 68f, 15, seed, glow);
            MdcWave(at, 88f, a, VenomGreen, glow);
            if (!glow)
                MdcSparks(Mdc3(at, 16f), a, 0.7f, 18, 130f, 260f, VenomLime, seed, 3.4f);
            EfBegin(at, 40f);
            float u = Mathf.Clamp01(a / 1.3f), f = 1f - u;
            if (!glow && a < 0.4f)
                MdcShaft(at, 46f * (1f - a / 0.5f), 130f, VenomLime.WithAlpha(0.6f * (1f - a / 0.4f)));
            for (int i = 0, n = DsN(10); i < n && u < 1f; i++)
            {
                float o = KnUp(a / 0.9f), g = i * 2.4f + a * 0.8f;
                V2 p = at + V2.FromAngle(g) * (14f + 24f * o * (0.8f + 0.4f * EfNoise(seed + i)));
                EfPuff(p, 10f + 62f * o * (0.6f + 0.5f * EfNoise(seed + i * 5)), 11f + 15f * o, (glow ? VenomGlow : VenomDeep.Mix(VenomGreen, 0.45f)).WithAlpha((glow ? 0.12f : 0.3f) * f));
            }
            float s = a - 0.12f;
            if (s > 0f && s < 1.2f)
            {
                float pop = s < 0.16f ? 1.25f * KnUp(s / 0.16f) : 1f + 0.25f * Mathf.Clamp01(1f - (s - 0.16f) / 0.12f), fade = Mathf.Clamp01((1.2f - s) / 0.5f);
                Vector3 c = Mdc3(at, 52f + 34f * KnUp(s / 1.2f));
                if (glow)
                    EfPuff(at, c.z, 34f, VenomGlow.WithAlpha(0.4f * fade));
                else
                    VnSkull(c, 17f * pop * (1f + 0.25f * s), 0.1f * Mathf.Sin(s * 9f), Mathf.Clamp01(1f - s / 0.5f), 0.92f * fade);
            }
            EfEnd();
        }

        /// A skull of gas facing the camera, `s` about half as wide, leaning by `tilt`, its jaw `open`.
        void VnSkull(Vector3 c, float s, float tilt, float open, float a)
        {
            EfSolidAt(DzV(c));
            Vector3 m = EfCam(c), x = new Vector3(Mathf.Cos(tilt), Mathf.Sin(tilt), 0f) * s, y = new Vector3(-Mathf.Sin(tilt), Mathf.Cos(tilt), 0f) * s;
            if (PvSkull(m, x, y, open, a))  // (one square: Skull in View.shader has the same ovals)
            {
                EfSolidDone();
                return;
            }
            float jaw = -0.95f - 0.3f * open;
            Rgba bone = VenomLime.Mix(Rgba.White, 0.35f).WithAlpha(a), shade = VenomGreen.WithAlpha(a), hole = VenomDark.WithAlpha(a);
            VnOval(m, x, y, 0f, 0.2f, 1.16f, 1.06f, VenomDark.WithAlpha(0.5f * a), VenomDark.WithAlpha(0.2f * a));
            VnOval(m, x, y, 0f, jaw, 0.52f, 0.34f, shade, shade);
            VnOval(m, x, y, 0f, -0.62f, 0.6f, 0.34f, bone, shade);
            VnOval(m, x, y, 0f, 0.2f, 1.02f, 0.92f, bone, shade);
            VnOval(m, x, y, -0.41f, 0.02f, 0.29f, 0.33f, hole, hole);
            VnOval(m, x, y, 0.41f, 0.02f, 0.29f, 0.33f, hole, hole);
            VnOval(m, x, y, 0f, -0.38f, 0.11f, 0.16f, hole, hole);
            VnOval(m, x, y, -0.41f, 0f, 0.1f, 0.12f, VenomLime.WithAlpha(a), VenomGreen.WithAlpha(0f));
            VnOval(m, x, y, 0.41f, 0f, 0.1f, 0.12f, VenomLime.WithAlpha(a), VenomGreen.WithAlpha(0f));
            for (int i = -1; i <= 1; i++)  // between its teeth
                VnOval(m, x, y, i * 0.26f, -0.8f, 0.045f, 0.17f, hole, hole);
            EfSolidDone();
        }

        void VnOval(Vector3 m, Vector3 x, Vector3 y, float cx, float cy, float rx, float ry, Rgba mid, Rgba rim)
        {
            const int n = 16;
            var unit = UnitCircle(n);
            Vector3 c = m + x * cx + y * cy;
            Color a = EfInk(mid), b = EfInk(rim);
            for (int i = 0; i < n; i++)
                EfTriCam(c, c + x * (unit[i].X * rx) + y * (unit[i].Y * ry), c + x * (unit[i + 1].X * rx) + y * (unit[i + 1].Y * ry), a, b, b);
        }

        /// A glob lobbed onto the next one, hauling a string of slime after it, and its splash.
        void VnGlob(Effect fx, bool glow)
        {
            float a = fx.T, fly = a / Game.VenomGlobFly, high = 34f + 0.22f * fx.Pos.DistanceTo(fx.Pos2);
            System.Func<float, Vector3> at = q => Mdc3(V2.Lerp(fx.Pos, fx.Pos2, q), 20f + high * 4f * q * (1f - q));
            float head = Mathf.Clamp01(fly), tail = Mathf.Clamp01(fly * 1.35f - 0.55f);
            if (tail < 1f)
            {
                EfAir(30f);
                Vector3 p = at(head);
                if (glow)
                    EfPuff(DzV(p), p.z, 24f, VenomGlow.WithAlpha(0.5f));
                else
                {
                    for (int k = 0; k < 2; k++)
                    {
                        for (int i = 0; i <= 14; i++)
                        {
                            float q = Mathf.Lerp(head, tail, i / 14f);
                            Vector3 o = at(q);
                            o.z = Mathf.Max(1f, o.z - 50f * (head - q) * (head - q));
                            mdcBand.Add(o);
                            mdcBandCol.Add((k == 0 ? VenomGreen : VenomLime).WithAlpha((k == 0 ? 0.9f : 0.8f) * (1f - i / 14f)));
                        }
                        MdcBand(k == 0 ? 12f : 4f, k == 0 ? 2f : 0.5f);
                    }
                    if (fly < 1f)
                    {
                        float wob = 1f + 0.14f * Mathf.Sin(a * 44f + fx.Radius);
                        EfBall(DzV(p), p.z, 9f * wob, VenomGreen, 14);
                        EfBall(DzV(p), p.z + 3f, 4.2f / wob, VenomLime.Mix(Rgba.White, 0.4f), 9);
                    }
                }
                EfEnd();
            }
            float hit = a - Game.VenomGlobFly;
            MdcFlash(Mdc3(fx.Pos2, 20f), hit, 22f, Vector3.right, VenomLime, glow);
            VnCrown(fx.Pos2, hit * 1.2f, 34f, 9, MdcSeed(fx.Pos2), glow);
        }

        // --- Tactical Vest ----------------------------------------------------------------------------------------------------------

        sealed class VestThing { public float Born, Landed = -1f, Last; public V2 At; public Rgba Tone; }
        struct VestTake { public int Who; public float At; public Rgba Tone; }
        readonly Dictionary<int, VestThing> vestSeen = new Dictionary<int, VestThing>();
        readonly List<int> vestGone = new List<int>();
        readonly List<VestTake> vestTook = new List<VestTake>();
        static readonly Rgba[] VestScraps = { new Rgba(0.36f, 0.42f, 0.24f), new Rgba(0.25f, 0.28f, 0.19f), new Rgba(1f, 0.8f, 0.35f), new Rgba(0.75f, 0.78f, 0.8f) };

        static bool IsVestPop(Effect fx) => fx.Kind == FxKind.Ring && Mathf.Abs(fx.Radius - Game.VestRing) < 0.5f && SameRgb(fx.Color, Game.VestInk);

        void VestDraw(bool glow)
        {
            float now = juiceClock;
            if (!glow)
                VestTrack(now);
            foreach (var kv in vestSeen)
                VestThingDraw(kv.Key, kv.Value, now, glow);
            foreach (var k in vestTook)  // one picked up: its light winds up round whoever took it
                if (game.Players.TryGetValue(k.Who, out var p))
                {
                    MdcFlash(Mdc3(p.Disp, 30f), now - k.At, 26f, Vector3.right, k.Tone, glow);
                    if (!glow)
                        MdcSwirl(p.Disp, now - k.At, 0.6f, k.Tone.Mix(Rgba.White, 0.5f), k.Tone);
                }
            foreach (var v in vestPops)
                VestPop(v, now, glow);
        }

        struct VestBurst { public V2 At; public float Born; public int Id; }
        readonly List<VestBurst> vestPops = new List<VestBurst>();

        /// Each frame: the gadgets off a vest as they come, land and go.
        void VestTrack(float now)
        {
            vestPops.RemoveAll(v => now - v.Born > 1.6f || now < v.Born);
            foreach (var fx in FxOf(FxKind.Ring))
                if (IsVestPop(fx))
                {
                    int id = DsId(fx);
                    if (!vestPops.Exists(v => v.Id == id))
                        vestPops.Add(new VestBurst { At = fx.Pos, Born = now - fx.T, Id = id });
                }
            foreach (var g in game.Gadgets.Values)
            {
                if (g.Owner == 0 || !game.MinePickup(g.Owner))
                    continue;
                if (!vestSeen.TryGetValue(g.Id, out var s))
                {
                    if (!g.Flying || !vestPops.Exists(v => v.At.CloserThan(g.From, 30f) && now - v.Born < 0.4f))
                        continue;  // (only those a vest threw)
                    vestSeen[g.Id] = s = new VestThing { Born = now - g.FlyT, Tone = GadgetTone(g.Kind) };
                }
                s.Last = now; s.At = g.Disp;
                if (!g.Flying && s.Landed < 0f)
                    s.Landed = now;
            }
            vestTook.RemoveAll(k => now - k.At > 0.7f || now < k.At);
            vestGone.Clear();
            foreach (var kv in vestSeen)
                if (now != kv.Value.Last)
                    vestGone.Add(kv.Key);
            foreach (int id in vestGone)
            {
                var s = vestSeen[id];
                vestSeen.Remove(id);
                if (game.Me != null && !game.Me.Downed && game.Me.Pos.CloserThan(s.At, 50f))
                    vestTook.Add(new VestTake { Who = game.Me.Id, At = now, Tone = s.Tone });
            }
        }

        /// The cord pulled: a gold burst off the chest, straps and buckles flying.
        void VestPop(VestBurst v, float now, bool glow)
        {
            float a = now - v.Born;
            int seed = MdcSeed(v.At);
            MdcFlash(Mdc3(v.At, 28f), a, 48f, Vector3.right, Game.VestInk, glow);
            MdcWave(v.At, 84f, a, Game.VestInk, glow);
            if (glow)
                return;
            if (a < 0.35f)
            {
                EfBegin(v.At, 30f);
                MdcShaft(v.At, 44f * (1f - a / 0.45f), 110f, Game.VestInk.WithAlpha(0.55f * (1f - a / 0.35f)));
                EfEnd();
            }
            MdcSparks(Mdc3(v.At, 28f), a, 0.6f, 22, 190f, 210f, Game.VestInk, seed, 3f);
            MdcPaper(Mdc3(v.At, 26f), a, 74f, 46f, 18, seed + 9, 1.5f, VestScraps);
        }

        void VestThingDraw(int id, VestThing s, float now, bool glow)
        {
            if (!game.Gadgets.TryGetValue(id, out var g))
                return;
            float fly = Mathf.Clamp01(g.FlyT / Game.GadgetFlyTime), high = Mathf.Min(60f, 14f + g.From.DistanceTo(g.To) * 0.18f), land = s.Landed < 0f ? -1f : now - s.Landed;
            Rgba pale = s.Tone.Mix(Rgba.White, 0.55f);
            float tail = land < 0f ? Mathf.Max(0f, fly - 0.55f) : Mathf.Clamp01(0.45f + land * 3.2f);
            if (tail < 1f)  // the streak it flew on (the arc DrawGadgets has it on)
            {
                EfAir(30f);
                for (int k = 0; k < (glow ? 1 : 2); k++)
                {
                    for (int i = 0; i <= 14; i++)
                    {
                        float q = Mathf.Lerp(land < 0f ? fly : 1f, tail, i / 14f);
                        mdcBand.Add(Mdc3(V2.Lerp(g.From, g.To, q), 11f + high * Mathf.Sin(q * MathX.Pi)));
                        mdcBandCol.Add((k == 0 ? s.Tone : pale).WithAlpha((glow ? 0.4f : k == 0 ? 0.7f : 0.95f) * (1f - i / 14f)));
                    }
                    MdcBand(k == 0 ? 16f : 6f, 1f);
                }
                EfEnd();
            }
            if (land < 0f || Game.VestBlinkAlpha(g, game.AnimT) < 1f)
                return;
            MdcWave(g.Disp, 46f, land, s.Tone, glow);
            if (!glow)
                MdcSparks(Mdc3(g.Disp, 8f), land, 0.45f, 10, 110f, 150f, pale, id * 13, 2.6f);
            float pop = Mathf.Clamp01(1f - land / 0.5f), beat = 0.5f + 0.5f * Mathf.Sin(now * 3.2f + id);
            EfBegin(g.Disp, 20f);
            if (glow)
                EfPuff(g.Disp, 16f, 20f + 16f * pop, s.Tone.WithAlpha(0.24f + 0.08f * beat + 0.45f * pop * pop));
            else
            {
                MdcShaft(g.Disp, 24f + 18f * pop, 74f + 60f * pop, s.Tone.WithAlpha(0.42f + 0.1f * beat + 0.4f * pop));
                for (int i = 0, n = DsN(6); i < n; i++)  // motes going up it
                {
                    float u = Mathf.Repeat(now * 0.55f + i / (float)n, 1f);
                    V2 p = g.Disp + V2.FromAngle(i * 2.4f + now) * 10f;
                    EfPuff(p, 8f + 62f * u, 2.6f * (1f - 0.5f * u), pale.WithAlpha(0.9f * Mathf.Min(1f, 4f * u) * (1f - u)));
                }
            }
            EfEnd();
        }
    }
}
