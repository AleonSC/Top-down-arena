using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Heart Flail's look (the "Lifeline Heart Flail" mockup, moved by its physics: Core/HeartFlailRig.cs): a dark red anatomical heart,
    /// aorta stubs and coronary veins, on a chain of vein links from your hand, beating at Player.HfBpm (a lub-dub swell on every beat):
    ///   - DrawHeartFlail (over the arena, every Heart Flail player): the hands, the haft, the chain's links and the heart where the rig has
    ///     them (HfViewOf, between two ticks), the spin's pulse ring, Open Heart's veins to the allies it heals,
    ///     the beat arc round your feet (gold when the next beat is a Cardiac Burst) and Open Heart's cooldown;
    ///   - DrawHeartWake (under it): the blood it leaves where it drags along the floor, and its trail when it's fast;
    ///   - FlailPull: how far your body leans against its pull (HeroBlender.cs);
    ///   - FxKind.HeartDrops: blood drops flying to who they heal; FxKind.HeartPulse (its Pos2.Y, Game.HfFxPulse ...): a heartbeat ring, the
    ///     heart landing, a Smash's cracks, a Rupture, sparks off a shield or a wall, a catch; FxKind.HeartBurst: the Cardiac Burst;
    ///   - DrawHeartGlow (the glow pass): the heart's glow swelling on each beat.
    public partial class ArenaApp
    {
        static readonly Rgba HfOutline = new Rgba(0.16f, 0.01f, 0.04f), HfVein = new Rgba(0.28f, 0.0f, 0.07f), HfIron = new Rgba(0.6f, 0.65f, 0.77f),
            HfVeinRed = new Rgba(0.72f, 0.13f, 0.23f);

        /// A flail as this screen draws it now: its points (the hand's ring, the links, the heart) in the arena and their height.
        class HfView
        {
            public float BeatAge = 9f, Fast, Clock;  // Fast: the heart's speed (px/s); Clock: this view's own time
            public int Beats = -1;
            public V2 Pos, Hand, Rod = new V2(1f, 0f);
            public float HandZ, RodZ;
            public readonly V2[] At = new V2[HeartFlailRig.N + 1];
            public readonly float[] Z = new float[HeartFlailRig.N + 1];
            public V2 Way = new V2(1f, 0f);          // the way the heart points, away from the chain
            public float WayZ;
            public readonly V2[] Trail = new V2[HfTrails];
            public readonly float[] TrailZ = new float[HfTrails], TrailAt = new float[HfTrails], TrailFast = new float[HfTrails];
            public int Trails;
            public readonly List<HfSmear> Smears = new List<HfSmear>();
        }
        struct HfSmear { public V2 A, B; public float At, Wide; }
        const int HfTrails = 20;
        const float HfTrailLife = 0.16f, HfSmearLife = 5f;
        readonly Dictionary<int, HfView> hfViews = new Dictionary<int, HfView>();

        /// The unit heart outline (the classic heart curve), apex at -y (it is turned to point away from the hand).
        static readonly V2[] HfShape = BuildHfShape();

        static V2[] BuildHfShape()
        {
            const int N = 28;
            var pts = new V2[N];
            for (int i = 0; i < N; i++)
            {
                float a = i * MathX.Tau / N;
                float s = Mathf.Sin(a), x = 16f * s * s * s, y = 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a);
                pts[i] = new V2(x / 17f, -(y + 2f) / 17f);  // about -1..1, the apex at y = -1
            }
            return pts;
        }

        /// The swell of one beat, `age` seconds after it: a lub and a smaller dub.
        static float HfPump(float age) => 0.22f * Mathf.Exp(-age * 11f) + (age > 0.14f ? 0.12f * Mathf.Exp(-(age - 0.14f) * 12f) : 0f);

        /// Where this screen draws the flail now: the rig's points between its last two ticks, moved with the body, and how far the heart has pumped.
        HfView HfViewOf(Player p)
        {
            HfView v;
            int key = unchecked(p.Id + pwSalt);  // (a menu preview's own)
            if (!hfViews.TryGetValue(key, out v))
                hfViews[key] = v = new HfView { Pos = p.Disp };
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            v.Clock += dt;
            if (p.HfBeats != v.Beats)
            {
                if (v.Beats >= 0)
                    v.BeatAge = 0f;
                v.Beats = p.HfBeats;
            }
            else
                v.BeatAge += dt;
            var rig = game.HfRigOf(p);
            float f = game.TickFrac;
            bool gone = HeartFlailRig.Out(rig.Mode) && rig.Phase != HeartFlailRig.Wind;
            V2 off = p.Disp - V2.Lerp(rig.AtWas, rig.At, f);
            for (int i = 0; i <= HeartFlailRig.N; i++)
            {
                double x = rig.Was[i * 3] + (rig.P[i * 3] - rig.Was[i * 3]) * f, y = rig.Was[i * 3 + 1] + (rig.P[i * 3 + 1] - rig.Was[i * 3 + 1]) * f, z = rig.Was[i * 3 + 2] + (rig.P[i * 3 + 2] - rig.Was[i * 3 + 2]) * f;
                float with = gone ? 1f - i / (float)HeartFlailRig.N : 1f;  // (a thrown heart stays where it is, whatever your body does)
                v.At[i] = new V2((float)x, (float)y) + off * with;
                v.Z[i] = (float)z;
            }
            V2 rod = new V2((float)rig.RodX, (float)rig.RodY);
            v.Rod = rod.Length > 0.05f ? rod.Normalized() : v.Rod;
            v.RodZ = Mathf.Clamp((float)rig.RodZ / Mathf.Max(0.12f, rod.Length), -5f, 5f);
            v.Hand = v.At[0] - rod * HfRing;
            v.HandZ = v.Z[0] - (float)rig.RodZ * HfRing;
            v.Pos = v.At[HeartFlailRig.N];
            V2 way = v.Pos - v.At[HeartFlailRig.N - 1];
            float flat = way.Length, k = 1f - Mathf.Exp(-dt * 30f);
            if (flat > 1.5f)
            {
                V2 to = V2.Lerp(v.Way, way * (1f / flat), k);
                v.Way = to.IsZero ? way.Normalized() : to.Normalized();
            }
            v.WayZ += (Mathf.Clamp((v.Z[HeartFlailRig.N] - v.Z[HeartFlailRig.N - 1]) / Mathf.Max(2f, flat), -4f, 4f) - v.WayZ) * k;
            v.Fast = (float)rig.Speed;
            if (v.Trails == 0 || v.Trail[(v.Trails - 1) % HfTrails].DistanceTo(v.Pos) > 3f)
            {
                int n = v.Trails++ % HfTrails;
                v.Trail[n] = v.Pos; v.TrailZ[n] = v.Z[HeartFlailRig.N]; v.TrailAt[n] = v.Clock; v.TrailFast[n] = v.Fast;
            }
            HfDrags(v);
            return v;
        }
        const float HfRing = 8.74f;  // (the haft's ring from the hand)

        /// The heart dragging along the floor leaves blood.
        void HfDrags(HfView v)
        {
            v.Smears.RemoveAll(m => v.Clock - m.At > HfSmearLife);
            if (v.Z[HeartFlailRig.N] > (float)HeartFlailRig.HeartR + 1.5f || v.Fast < 60f)
                return;
            int n = v.Smears.Count;
            V2 from = n > 0 && v.Clock - v.Smears[n - 1].At < 0.12f ? v.Smears[n - 1].B : v.Pos;
            if (n > 0 && from.DistanceTo(v.Pos) < 7f && v.Clock - v.Smears[n - 1].At < 0.12f)
                return;
            if (n < 40)
                v.Smears.Add(new HfSmear { A = from, B = v.Pos, At = v.Clock, Wide = 3f + 4f * Mathf.Clamp01(v.Fast / 700f) });
        }

        /// Under the flail, first each frame: the blood the heart left where it dragged, and its trail when it's fast.
        void DrawHeartWake(Player p)
        {
            if (p.Downed)
                return;
            var v = HfViewOf(p);
            foreach (var m in v.Smears)
            {
                float al = 0.5f * (1f - (v.Clock - m.At) / HfSmearLife);
                if (m.A.DistanceTo(m.B) > 1f)
                    Line(m.A, m.B, m.Wide, Game.HfDeep.WithAlpha(al));
                Circle(m.B, m.Wide * 0.5f, Game.HfDeep.WithAlpha(al * 0.8f), 6);
            }
            if (game.HfPutAway(p))
                return;
            const int cuts = 4;  // (a curve through the points it was at)
            for (int i = Mathf.Max(1, v.Trails - HfTrails + 2); i < v.Trails; i++)
            {
                int a = (i - 1) % HfTrails, b = i % HfTrails, before = (Mathf.Max(i - 2, 0)) % HfTrails, after = Mathf.Min(i + 1, v.Trails - 1) % HfTrails;
                float ageA = (v.Clock - v.TrailAt[a]) / HfTrailLife, ageB = (v.Clock - v.TrailAt[b]) / HfTrailLife, fast = Mathf.Clamp01((v.TrailFast[b] - 450f) / 700f);
                if (ageA >= 1f || fast <= 0f || v.Trail[a].DistanceTo(v.Trail[b]) > 90f)
                    continue;
                V2 pa = v.Trail[a], pb = v.Trail[b], ta = (pb - v.Trail[before]) * 0.5f, tb = (v.Trail[after] - pa) * 0.5f, from = pa;
                PvRaise(pa, (v.TrailZ[a] + v.TrailZ[b]) * 0.5f, 200f);
                for (int c = 1; c <= cuts; c++)
                {
                    float u = c / (float)cuts, uu = u * u, u3 = uu * u, k0 = 1f - Mathf.Lerp(ageA, ageB, u - 1f / cuts), k1 = 1f - Mathf.Lerp(ageA, ageB, u);
                    V2 to = pa * (2f * u3 - 3f * uu + 1f) + ta * (u3 - 2f * uu + u) + pb * (3f * uu - 2f * u3) + tb * (u3 - uu);
                    k0 = Mathf.Max(0f, k0) * fast; k1 = Mathf.Max(0f, k1) * fast;
                    Ribbon(from, to, 3f + 13f * k0, 3f + 13f * k1, Game.HfBlood.WithAlpha(0.75f * k0), Game.HfBlood.WithAlpha(0.75f * k1));
                    Ribbon(from, to, 1f + 4f * k0, 1f + 4f * k1, Game.HfPink.WithAlpha(0.8f * k0), Game.HfPink.WithAlpha(0.8f * k1));
                    from = to;
                }
            }
            PvFloor();
        }

        /// How hard a moving heart pulls this player, in the arena (0-1 long): they lean against it (HeroBlender.cs).
        V2 FlailPull(Player p)
        {
            HfView v;
            if (p.Weapon == null || p.Weapon.Id != WeaponId.HeartFlail || p.Downed || FxCalm || !hfViews.TryGetValue(unchecked(p.Id + pwSalt), out v))
                return V2.Zero;
            var rig = game.HfRigOf(p);
            float k = Mathf.Clamp01((float)rig.Load * 0.55f);
            if (rig.Mode == Game.HfCaught)
                k = rig.Phase == HeartFlailRig.Yanking ? 0.9f : 0.45f;
            else if (rig.Mode == Game.HfSmash)
                k *= 0.4f;
            V2 way = v.Pos - p.Disp;
            return way.Length < 5f ? V2.Zero : way.Normalized() * k;
        }

        /// Its own look holds it, both hands: the 3D view.
        bool HfDrawsArms(Player p) => WpReady && !p.Downed && HeroOf(p.Kit) != null && !game.HfPutAway(p);

        /// Over the arena: every Heart Flail player's chain and heart, and its reading.
        void DrawHeartFlail(Player p, float t)
        {
            HfView v;  // (as DrawHeartWake just put it)
            if (p.Downed || !hfViews.TryGetValue(unchecked(p.Id + pwSalt), out v))
                return;
            float bpmK = Mathf.Clamp01((p.HfBpm - Game.HfBpmMin) / (Game.HfBpmMax - Game.HfBpmMin));
            bool primed = p.HfBpm >= Game.HfBpmMax - 0.5f;
            var rig = game.HfRigOf(p);
            // the spin's healing ring (your own) and its blur
            if (p.HfMode == Game.HfSpin)
            {
                float sr = game.HfSpinROf(p);
                Arc(p.Disp, sr, 10f, Game.HfBlood.WithAlpha(0.1f * rig.Power), 40);
                if (p.Id == game.MyId)
                {
                    float pr = Game.HfPulseR * Game.AreaMult(p);
                    for (int i = 0; i < 24; i += 2)
                        Arc(p.Disp, pr, 1.4f, Game.HfGreen.WithAlpha(0.35f), 3, i * MathX.Tau / 24f + t * 0.4f, MathX.Tau / 24f);
                }
            }
            // Open Heart's veins
            if (p.HfMode == Game.HfRoot)
            {
                float vr = Game.HfVeinR * Game.AreaMult(p);
                for (int i = 0; i < 30; i += 2)
                    Arc(v.Pos, vr, 1.3f, Game.HfBlood.WithAlpha(0.3f), 3, i * MathX.Tau / 30f - t * 0.3f, MathX.Tau / 30f);
                int n = 0;
                foreach (var q in game.Players.Values)
                {
                    if (q.Id == p.Id || q.Downed || q.Disp.FartherThan(v.Pos, vr))
                        continue;
                    HfVeinTo(v.Pos, q.Disp, t, n++);
                }
            }
            // the haft, the chain's links and the heart, where the rig has them
            float size = 15f * (1f + HfPump(v.BeatAge));
            if (WpPose(p.Disp, 1f, "Heart", p))  // (the 3D view: Views/Models/WeaponBlender.cs)
            {
                float k = size / 11f, beat = v.BeatAge < 0.3f ? 1f - v.BeatAge / 0.3f : 0f, hands = MsHeldZ * p.Def.BodyR / 18f * MsHeroU;
                bool arms = HfDrawsArms(p);
                if (arms)
                {
                    wpZ = v.HandZ - hands; wpSlope = v.RodZ;
                    WpAdd("HeartGrip", v.Hand, v.Rod, 0.93f);
                    WpArm(1, v.Hand, v.Rod);
                    bool both = rig.Mode != Game.HfRest || rig.Phase == HeartFlailRig.Coast;
                    if (both)  // (two hands on it while it's swung; at rest the left one hangs)
                    {
                        float back = 5.5f / Mathf.Sqrt(1f + v.RodZ * v.RodZ);
                        wpZ -= v.RodZ * back;
                        WpArm(-1, v.Hand - v.Rod * back, v.Rod);
                    }
                    else
                    {
                        V2 fwd = V2.FromAngle(p.Aim), right = new V2(-fwd.Y, fwd.X);
                        wpZ = 13f - hands; wpSlope = -2f;
                        WpArm(-1, p.Disp - right * 13f + fwd * 3f, fwd);
                    }
                }
                wpTint = Rgba.White.Mix(new Rgba(1.4f, 1.15f, 1.1f), beat);
                HfLinks(v, hands);
                wpZ = v.Z[HeartFlailRig.N] - hands; wpSlope = v.WayZ; wpRoll = 0f;
                WpAdd("Heart", v.Pos, v.Way, k);
                wpHot = (primed ? Game.HfGold : Game.HfPink.Mix(Rgba.White, 0.5f * beat)).WithAlpha(1f);
                WpAdd("HeartGlow", v.Pos, v.Way, k);
                WpDone();
                WpFlush();
            }
            else
            {
                V2 dir = V2.FromAngle(p.Aim), shift = p.Disp + dir * 11f - dir.Orthogonal() * 8f - v.At[0];  // (from the model's own hand)
                V2 prev = v.At[0] + shift;
                for (int i = 1; i < HeartFlailRig.N; i++)
                {
                    V2 at = v.At[i] + shift * (1f - i / (float)HeartFlailRig.N) - new V2(0f, 0.3f * v.Z[i]);
                    HfLink(prev, at, i, v.BeatAge);
                    prev = at;
                }
                V2 c = v.Pos - new V2(0f, 0.3f * v.Z[HeartFlailRig.N]);
                HfLink(prev, c, 0, v.BeatAge);
                HfHeart(c, v.Way.Angle, size, primed, t);
            }
            // the beat round your feet: red filling to gold
            float a0 = MathX.Pi / 2f + 0.9f, sweep = MathX.Tau - 1.8f, fr = p.Def.BodyR + 6f;
            Arc(p.Disp, fr, 2.4f, new Rgba(0f, 0f, 0f, 0.35f), 24, a0, sweep);
            if (bpmK > 0.01f)
                Arc(p.Disp, fr, 2.4f, primed ? Game.HfGold.WithAlpha(0.7f + 0.3f * Mathf.Sin(t * 12f)) : Game.HfBlood.Mix(Game.HfGold, bpmK * bpmK).WithAlpha(0.85f), 24, a0, sweep * bpmK);
            // Open Heart's cooldown (your own)
            if (p.Id == game.MyId && p.HfCd > 0f)
            {
                float cd = Mathf.Clamp01(p.HfCd / Game.HfThrowCd);
                Arc(p.Disp, p.Def.BodyR + 11f, 2f, new Rgba(1f, 1f, 1f, 0.1f), 28);
                Arc(p.Disp, p.Def.BodyR + 11f, 2f, Game.HfPink.WithAlpha(0.6f), 28, -MathX.Pi / 2f, MathX.Tau * (1f - cd));
            }
        }

        /// The chain's links along the rig's points, HfLinkLen px each, every other one on its side.
        void HfLinks(HfView v, float hands)
        {
            const int ends = HeartFlailRig.N - 1;
            float whole = 0f;
            for (int i = 0; i < ends; i++)
                whole += HfSpan(v, i);
            int n = Mathf.Clamp(Mathf.RoundToInt(whole / HfLinkLen), 2, 44), seg = 0;
            float each = whole / n, gone = 0f, span = HfSpan(v, 0);
            V2 a = v.At[0];
            float az = v.Z[0];
            for (int k = 0; k < n; k++)
            {
                float to = each * (k + 1);
                while (seg < ends - 1 && gone + span < to)
                {
                    gone += span;
                    span = HfSpan(v, ++seg);
                }
                float u = Mathf.Clamp01((to - gone) / Mathf.Max(0.01f, span)), bz = Mathf.Lerp(v.Z[seg], v.Z[seg + 1], u);
                V2 b = V2.Lerp(v.At[seg], v.At[seg + 1], u), d = b - a;
                float flat = d.Length, len = Mathf.Sqrt(flat * flat + (bz - az) * (bz - az));
                V2 dir = flat > 0.05f ? d * (1f / flat) : v.Way;
                wpZ = (az + bz) * 0.5f - hands;
                wpSlope = Mathf.Clamp((bz - az) / Mathf.Max(0.05f, flat), -12f, 12f);
                wpRoll = k % 2 * 1.57f;
                WpAdd("VeinLink", (a + b) * 0.5f, dir, 0.85f, Mathf.Clamp(len / HfLinkLen, 0.5f, 1.6f));
                a = b; az = bz;
            }
        }
        const float HfLinkLen = 9f;

        static float HfSpan(HfView v, int i)
        {
            V2 d = v.At[i + 1] - v.At[i];
            float z = v.Z[i + 1] - v.Z[i];
            return Mathf.Sqrt(d.LengthSq + z * z);
        }

        /// One link of the flat view's chain: a dark vein with a red core and an iron ring, a pulse of blood running out to the heart after each beat.
        void HfLink(V2 a, V2 b, int i, float beatAge)
        {
            Line(a, b, 5f, HfOutline);
            bool lit = beatAge < 0.3f && Mathf.Abs(i / (float)HeartFlailRig.N - beatAge / 0.25f) < 0.12f;
            Line(a, b, 2.6f, lit ? Game.HfPink : (i % 2 == 0 ? HfVeinRed : Game.HfBlood));
            Circle(b, 1.4f, HfIron.WithAlpha(0.85f), 6);
        }

        /// One heart at `c`, its apex along `ang`, `s` px from middle to edge.
        void HfHeart(V2 c, float ang, float s, bool primed, float t)
        {
            float rot = ang - MathX.Pi / 2f;  // (turned so the apex points along `ang`, away from the hand)
            hfC = c; hfRot = rot + MathX.Pi; hfS = s;  // (the details: aorta at the top, between the lobes)
            // the aorta and its branches, behind the heart
            Line(HfPt(-0.18f, 0.45f), HfPt(-0.22f, 1.05f), 4.6f * s / 12f, HfOutline);
            Line(HfPt(0.2f, 0.4f), HfPt(0.26f, 1.15f), 5.4f * s / 12f, HfOutline);
            Line(HfPt(-0.18f, 0.45f), HfPt(-0.22f, 1.0f), 3f * s / 12f, Game.HfDeep);
            Line(HfPt(0.2f, 0.4f), HfPt(0.26f, 1.1f), 3.8f * s / 12f, new Rgba(0.72f, 0.13f, 0.23f));
            Circle(HfPt(0.26f, 1.12f), 1.6f * s / 12f, new Rgba(0.35f, 0.02f, 0.08f), 8);
            // the body: an outline, the muscle, then a lit upper lobe
            HfFill(c, rot, s * 1.12f, HfOutline);
            HfFill(c, rot, s, primed ? Game.HfDeep.Mix(Game.HfGold, 0.15f + 0.1f * Mathf.Sin(t * 12f)) : Game.HfDeep);
            HfFill(c + new V2(0.08f, -0.1f).Rotated(rot) * s, rot, s * 0.84f, Game.HfBlood);
            Circle(HfPt(-0.42f, 0.45f), 0.3f * s, Game.HfPink.WithAlpha(0.55f), 10);
            Circle(HfPt(-0.48f, 0.52f), 0.12f * s, new Rgba(1f, 0.85f, 0.88f, 0.75f), 8);
            // coronary veins
            Line(HfPt(0.02f, 0.62f), HfPt(-0.1f, 0.05f), 1.2f, HfVein.WithAlpha(0.8f));
            Line(HfPt(-0.1f, 0.05f), HfPt(0.05f, -0.6f), 1.2f, HfVein.WithAlpha(0.8f));
            Line(HfPt(-0.1f, 0.2f), HfPt(0.45f, 0.35f), 1f, HfVein.WithAlpha(0.7f));
            // the shackle where the chain meets it
            Arc(HfPt(0f, 1.05f) + (HfPt(0f, 1.05f) - c).Normalized() * 2f, 3f, 1.6f, HfIron, 10);
        }

        V2 hfC;
        float hfRot, hfS;
        V2 HfPt(float x, float y) => hfC + new V2(x, y).Rotated(hfRot) * hfS;  // a point on the heart HfHeart is drawing

        void HfFill(V2 c, float rot, float s, Rgba col)
        {
            SetColor(col);
            V2 prev = c + HfShape[HfShape.Length - 1].Rotated(rot) * s;
            for (int i = 0; i < HfShape.Length; i++)
            {
                V2 next = c + HfShape[i].Rotated(rot) * s;
                Tri(c, prev, next);
                prev = next;
            }
        }

        /// A vein from the rooted heart to an ally, blood beading along it toward them.
        void HfVeinTo(V2 a, V2 b, float t, int seed)
        {
            V2 d = b - a;
            if (d.IsZero)
                return;
            V2 side = d.Orthogonal().Normalized();
            V2 mid = (a + b) * 0.5f + side * (Mathf.Sin(t * 3f + seed) * 18f);
            V2 prev = a;
            const int N = 14;
            for (int i = 1; i <= N; i++)
            {
                float u = i / (float)N, w = 1f - u;
                V2 at = a * (w * w) + mid * (2f * w * u) + b * (u * u);
                Line(prev, at, 3.4f, HfOutline.WithAlpha(0.8f));
                Line(prev, at, 1.8f, Game.HfBlood);
                prev = at;
            }
            for (int k = 0; k < 3; k++)
            {
                float u = (t * 1.2f + k / 3f) % 1f, w = 1f - u;
                Circle(a * (w * w) + mid * (2f * w * u) + b * (u * u), 2.4f, Game.HfPink, 8);
            }
            Arc(b, 16f + 3f * Mathf.Sin(t * 8f), 1.6f, Game.HfGreen.WithAlpha(0.6f), 18);
        }

        /// FxKind.HeartDrops: drops squeezed out of the heart, flying to who they heal (Pos2 = target id, count; Radius = owner).
        void DrawHeartDrops(Effect fx)
        {
            int target = Mathf.RoundToInt(fx.Pos2.X), n = Mathf.Clamp(Mathf.RoundToInt(fx.Pos2.Y), 1, 12);
            Player to = null;
            bool homing = target >= 0 && game.Players.TryGetValue(target, out to);
            float u = Mathf.Clamp01(fx.T / Game.HfDropFlight), seed = fx.Pos.X * 0.31f + fx.Pos.Y * 0.77f;
            for (int i = 0; i < n; i++)
            {
                float a = i * MathX.Tau / n + TtHash(seed) * MathX.Tau;
                V2 burst = fx.Pos + V2.FromAngle(a) * (10f + 34f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.6f)));
                V2 at;
                float al;
                if (homing)
                {
                    float h = Game.HfEase(Mathf.Clamp01((u - 0.2f) / 0.8f));
                    at = V2.Lerp(burst, to.Disp, h);
                    al = fx.T > Game.HfDropFlight ? 1f - (fx.T - Game.HfDropFlight) / 0.15f : 1f;
                }
                else
                {
                    at = fx.Pos + V2.FromAngle(a) * (10f + 40f * u) + new V2(0f, 20f * u * u);
                    al = 1f - u;
                }
                if (al <= 0.01f)
                    continue;
                Circle(at, 3.4f, HfOutline.WithAlpha(0.8f * al), 8);
                Circle(at, 2.6f, Game.HfBlood.WithAlpha(al), 8);
                Circle(at + new V2(-0.8f, -0.8f), 1f, Game.HfPink.WithAlpha(al), 6);
            }
            if (homing && fx.T > Game.HfDropFlight)  // the heal blooming as they land
            {
                float q = (fx.T - Game.HfDropFlight) / 0.15f;
                Arc(to.Disp, to.Def.BodyR + 4f + 10f * q, 2f, Game.HfGreen.WithAlpha(0.8f * (1f - q)), 20);
            }
        }

        /// FxKind.HeartPulse, by its Pos2.Y: a heartbeat ring out to Radius, the heart landing, a Smash, a Rupture, sparks, a catch.
        void DrawHeartPulse(Effect fx)
        {
            float k = Mathf.Clamp01(fx.T / fx.Dur), r = fx.Radius * Game.HfEase(k), al = 1f - k, what = fx.Pos2.Y, seed = fx.Pos.X * 0.41f + fx.Pos.Y * 0.67f;
            if (what == Game.HfFxClang)
            {
                for (int i = 0; i < 9; i++)
                {
                    V2 d = V2.FromAngle(TtHash(seed + i) * MathX.Tau);
                    float far = fx.Radius * (0.5f + TtHash(seed + i * 2.3f)) * Game.HfEase(k);
                    Line(fx.Pos + d * far * 0.55f, fx.Pos + d * far, 1.8f * al + 0.4f, fx.Color.WithAlpha(al));
                }
                Circle(fx.Pos, 6f * al, Rgba.White.WithAlpha(0.8f * al), 10);
                return;
            }
            if (what == Game.HfFxCatch)  // (the chain snapping tight round someone)
            {
                Arc(fx.Pos, fx.Radius * (1.5f - 0.6f * Game.HfEase(k)), 3f * al + 0.6f, fx.Color.WithAlpha(0.9f * al), 28);
                Arc(fx.Pos, fx.Radius * (1.9f - 0.9f * Game.HfEase(k)), 1.4f, Game.HfBlood.WithAlpha(0.7f * al), 28);
                return;
            }
            bool slam = what == Game.HfFxSlam, rupture = what == Game.HfFxRupture, splat = what == Game.HfFxSplat;
            if (slam || rupture)  // (the floor cracks)
            {
                int n = rupture ? 11 : 8;
                float open = Game.HfEase(Mathf.Clamp01(k * 4f)), fade = Mathf.Clamp01((1f - k) * 2f);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + TtHash(seed + i * 1.7f) * 0.7f) * MathX.Tau / n, far = fx.Radius * (0.55f + 0.45f * TtHash(seed + i * 3.1f)) * open;
                    V2 at = fx.Pos + V2.FromAngle(a) * 6f;
                    for (int j = 1; j <= 3; j++)
                    {
                        V2 to = fx.Pos + V2.FromAngle(a + (TtHash(seed + i * 5.3f + j) - 0.5f) * 0.45f) * (far * j / 3f);
                        Line(at, to, (rupture ? 4.6f : 4f) - j, HfOutline.WithAlpha(0.85f * fade));
                        Line(at, to, 1.5f, Game.HfBlood.WithAlpha(0.8f * al));
                        at = to;
                    }
                }
            }
            Arc(fx.Pos, r, (rupture ? 9f : slam || splat ? 5f : 3f) * al + 1f, fx.Color.WithAlpha(0.8f * al), 36);
            Arc(fx.Pos, r * 0.86f, 1.4f, (rupture ? Game.HfPink : fx.Color).WithAlpha(0.35f * al), 30);
            if (!splat && !slam && !rupture)
                return;
            int drops = rupture ? 30 : 12;
            for (int i = 0; i < drops; i++)
            {
                float a = TtHash(seed + i) * MathX.Tau, d = fx.Radius * (0.3f + 0.7f * TtHash(seed + i * 2.3f)) * Game.HfEase(k * 1.6f), size = (rupture ? 2.4f : 1.6f) + 2.4f * TtHash(seed + i * 3.7f);
                V2 way = V2.FromAngle(a), at = fx.Pos + way * d;
                if (rupture)
                    Line(at - way * (18f * al), at, size * 0.9f, Game.HfBlood.WithAlpha(0.6f * al));
                Circle(at, size * (1f - 0.5f * k), Game.HfBlood.WithAlpha(0.9f * al), 6);
            }
        }

        /// FxKind.HeartBurst: the Cardiac Burst, a gold shock ring with a red echo and a heart flashing over you.
        void DrawHeartBurst(Effect fx)
        {
            float k = Mathf.Clamp01(fx.T / fx.Dur), r = fx.Radius * Game.HfEase(k * 1.3f), al = 1f - k;
            Arc(fx.Pos, r, 8f * al + 2f, Game.HfGold.WithAlpha(0.85f * al), 48);
            Arc(fx.Pos, r * 0.82f, 4f * al + 1f, Game.HfBlood.WithAlpha(0.7f * al), 44);
            Arc(fx.Pos, r * 0.6f, 2f, Game.HfPink.WithAlpha(0.4f * al), 36);
            if (k < 0.5f)
            {
                float hk = k / 0.5f;
                HfFill(fx.Pos + new V2(0f, -4f), MathX.Pi, 14f + 30f * hk, Game.HfGold.WithAlpha(0.35f * (1f - hk)));
            }
        }

        /// The glow pass: each heart glows, swelling on every beat; the burst flashes.
        void DrawHeartGlow()
        {
            foreach (var p in game.Players.Values)
            {
                HfView v;
                if (p.Weapon.Id != WeaponId.HeartFlail || p.Downed || !hfViews.TryGetValue(unchecked(p.Id + pwSalt), out v))
                    continue;
                bool primed = p.HfBpm >= Game.HfBpmMax - 0.5f;
                GlowDisc(v.Pos, 20f + 30f * HfPump(v.BeatAge), primed ? Game.HfGold : Game.HfBlood, 0.22f + 1.2f * HfPump(v.BeatAge));
            }
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.HeartBurst && fx.T < fx.Dur)
                    GlowDisc(fx.Pos, fx.Radius * 0.6f, Game.HfGold, 0.35f * (1f - fx.T / fx.Dur));
                else if (fx.Kind == FxKind.HeartPulse && fx.Pos2.Y == Game.HfFxRupture && fx.T < fx.Dur * 0.6f)
                    GlowDisc(fx.Pos, fx.Radius * 0.8f, Game.HfBlood, 0.6f * (1f - fx.T / (fx.Dur * 0.6f)));
        }

        /// In the hand: an iron grip with the chain's first ring (the heart and the chain are DrawHeartFlail's).
        void DrawHeldHeartFlail(Player p, float t, int hold)
        {
            MLine(-3f, 0f, 7f, 0f, 3.6f, Hx(0x2a3550));
            MLine(-2f, 0f, 6f, 0f, 2f, Hx(0x6b7893));
            MArc(9.5f, 0f, 2.6f, 0f, MathX.Tau, 1.4f, Hx(0x9aa7c4));
            MCirc(-3.5f, 0f, 1.8f, Hx(0xc4122e), 6);
        }
    }
}
