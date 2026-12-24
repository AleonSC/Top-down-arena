using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Bone Guard, drawn (Core/BoneGuard.cs; mockup Docs/Mockups/bone-guard-melee.html):
    ///   - the femur club in your hands (the Summoner's model leaves its arms out while Visual effects are on): a knobbed femur
    ///     with bone spurs and a leather grip, held low at your side; each combo step (FxKind.BoneSwing) played from its age:
    ///     the Sweep and Backhand one-handed across the aim with a bone-white smear, the Crush raised two-handed over the
    ///     shoulder (foreshortened, its shadow far below) and brought down into cracks, dust and a shove wave;
    ///   - a Skeleton Guard (MinionKind.SkeletonGuard): a cracked skull with soul-lit eyes and a jaw, a ribcage round a soul spark, a
    ///     scapula buckler and a rib-blade it slashes with (Minion.Wind), walking feet, and one of three trims by its id (bare,
    ///     a rusted half-helm, a tattered hood); it claws up out of the floor as it arrives, a thin bar once hurt;
    ///   - the Bone Colossus (a Guard with Scale > 1.5): feet, a spiked spine and tail, a huge ribcage round a soul core, skull
    ///     pauldrons, bone arms with knuckled fists (the right one slams on Wind), a horned skull; it knits together out of a
    ///     bone vortex as it forms, its health bar always shown;
    ///   - the mark on an enemy (Enemy.BoneMarked): a turning teal rune ring and a small skull sigil over it;
    ///   - under a Bone Guard player: six charge segments filling toward the next skeleton (grey and capped while the squad is
    ///     full), skull pips behind for the squad and a bigger one for the Colossus;
    ///   - the effects: a skeleton rising (FxKind.BoneRise), falling apart (BoneCrumble), bones flying in and knitting
    ///     (BoneFuse), the Colossus's slam (BoneSlam).
    public partial class ArenaApp
    {
        static readonly Rgba OssuBone = new Rgba(0.93f, 0.89f, 0.8f), OssuBone2 = new Rgba(0.66f, 0.6f, 0.48f), OssuBone3 = new Rgba(0.44f, 0.39f, 0.31f),
            OssuDark = new Rgba(0.14f, 0.11f, 0.08f), OssuSock = new Rgba(0.1f, 0.08f, 0.06f), OssuSoul = new Rgba(0.62f, 0.95f, 0.84f),
            OssuSoulHot = new Rgba(0.85f, 1f, 0.95f), OssuRust = new Rgba(0.54f, 0.35f, 0.24f), OssuLeather = new Rgba(0.36f, 0.22f, 0.14f),
            OssuIron = new Rgba(0.33f, 0.31f, 0.3f), OssuCloth = new Rgba(0.2f, 0.17f, 0.2f), OssuTooth = new Rgba(1f, 0.98f, 0.92f);

        // --- The club ---------------------------------------------------------------

        struct ClubPose { public float Rel, Lift, Two; }  // Rel: the club's angle from the aim; Lift 0 (level) to 1 (raised overhead); Two: the off hand on the haft

        const float ClubRest = 0.95f;
        readonly Dictionary<int, float> clubRel = new Dictionary<int, float>();       // each player's club angle last frame (from the aim)
        readonly Dictionary<Effect, float> clubFrom = new Dictionary<Effect, float>(); // where each step's wind-up started

        /// A combo step's pose `c` seconds in (`from`: where the club was when it began).
        static ClubPose ClubPoseAt(int step, float c, float from)
        {
            int i = Mathf.Clamp(step, 1, 3) - 1;
            float dur = Game.BoneStepDur[i], u = c / dur;
            var o = new ClubPose();
            if (c >= dur)  // back to the ready
            {
                var end = ClubPoseAt(step, dur - 0.0001f, from);
                float r = ClubEase(Mathf.Clamp01((c - dur) / Game.BoneRecover));
                o.Rel = Mathf.Lerp(end.Rel, ClubRest, r);
                o.Lift = end.Lift * (1f - r);
                o.Two = end.Two * (1f - r);
                return o;
            }
            if (i == 2)  // the Crush: up over the right shoulder, then down
            {
                const float w = 0.45f, f = 0.62f;
                if (u < w)
                {
                    float k = ClubEase(u / w);
                    o.Rel = Mathf.Lerp(from, 2.3f, k);
                    o.Lift = k;
                    o.Two = k;
                }
                else if (u < f)
                {
                    float k = (u - w) / (f - w);
                    o.Rel = Mathf.Lerp(2.3f, 0.05f, k * k);
                    o.Lift = 1f - k * k;
                    o.Two = 1f;
                }
                else
                {
                    o.Rel = 0.05f;
                    o.Two = 1f;
                }
                return o;
            }
            float a0 = i == 0 ? 1.6f : -1.75f, a1 = i == 0 ? -1.45f : 1.5f, ww = i == 0 ? 0.25f : 0.2f, ff = 0.7f;
            if (u < ww)
                o.Rel = Mathf.Lerp(from, a0, ClubEase(u / ww));
            else if (u < ff)
            {
                float k = (u - ww) / (ff - ww);
                o.Rel = Mathf.Lerp(a0, a1, k * k * (3f - 2f * k));
            }
            else
                o.Rel = a1;
            return o;
        }

        static float ClubEase(float k) => 1f - (1f - k) * (1f - k) * (1f - k);

        /// This player's newest club step still playing (null: at rest).
        Effect BoneSwingOf(int id)
        {
            Effect best = null;
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.BoneSwing && fx.T < fx.Dur && Mathf.RoundToInt(fx.Radius) / 10 == id && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// The Bone Guard in your hands, held or swung (from the player loop, after the body; Visual effects on).
        void DrawBoneGuard(Player p, float t)
        {
            if (!fxOn || p.Weapon.Id != WeaponId.BoneGuard || p.Downed)
                return;
            var fx = BoneSwingOf(p.Id);
            float prev;
            if (!clubRel.TryGetValue(p.Id, out prev))
                prev = ClubRest;
            int step = 0;
            float aim = p.Aim, c = 0f;
            ClubPose pose;
            if (fx != null)
            {
                step = Mathf.Clamp(Mathf.RoundToInt(fx.Radius) % 10, 1, 3);
                c = fx.T;
                float dur = Game.BoneStepDur[step - 1], from;
                if (!clubFrom.TryGetValue(fx, out from))
                {
                    if (clubFrom.Count > 32)
                        clubFrom.Clear();
                    clubFrom[fx] = from = prev;
                }
                float swingAim = (fx.Pos2 - fx.Pos).Angle;
                aim = c < dur ? swingAim : swingAim + MathX.WrapPi(p.Aim - swingAim) * Mathf.Clamp01((c - dur) / Game.BoneRecover);
                pose = ClubPoseAt(step, c, from);
            }
            else
            {
                pose = new ClubPose { Rel = Mathf.Lerp(prev, ClubRest + 0.05f * Mathf.Sin(t * 2.1f + p.Id), 0.25f) };
            }
            clubRel[p.Id] = pose.Rel;
            V2 o = p.Disp;
            float ang = aim + pose.Rel, body = aim + Mathf.Clamp(pose.Rel * 0.3f, -0.55f, 0.55f);

            // the smear behind the head while it can hit, then the Crush's impact
            if (fx != null)
                DrawClubTrail(fx, o, step, c, aim, t);

            V2 dir = V2.FromAngle(ang);
            float len = 34f * (1f - 0.45f * pose.Lift), ws = 1f + 0.35f * pose.Lift;
            V2 hand = o + V2.FromAngle(body + 0.5f) * 5f + dir * (12f - 4f * pose.Lift);
            if (WpPose(o, 1f, "FemurClub", p))  // (the 3D view: Views/Models/WeaponBlender.cs)
            {
                V2 rest = o + V2.FromAngle(body - 0.75f) * 10f, onHaft = hand + dir * 7f * ws;
                wpZ += 16f * pose.Lift;
                WpAdd("FemurClub", hand, dir, ws, len / (34f * ws));
                wpHot = OssuSoul.WithAlpha(step == 3 ? 1f : 0.5f);
                WpAdd("FemurRunes", hand, dir, ws, len / (34f * ws));
                WpArms(hand, rest + (onHaft - rest) * Mathf.Clamp01(pose.Two), dir);
                WpDone();
                return;
            }
            // the club's shadow, far below it when raised
            V2 sh = new V2(3f + pose.Lift * 12f, 5f + pose.Lift * 18f);
            Line(hand + sh - dir * 5f, hand + sh + dir * len, 6f, new Rgba(0f, 0f, 0f, 0.22f - 0.08f * pose.Lift));
            Circle(hand + sh + dir * len, 6f, new Rgba(0f, 0f, 0f, 0.2f - 0.08f * pose.Lift), 10);

            // arms: the right holds the club; the left rests at the chest, or joins on the haft for the Crush
            V2 offRest = o + V2.FromAngle(body - 0.75f) * 10f, offGrip = hand + dir * 7f * ws;
            V2 handL = offRest + (offGrip - offRest) * Mathf.Clamp01(pose.Two);
            Rgba armc = p.Def.Color;
            for (int k = 0; k < 2; k++)
            {
                V2 s = o + V2.FromAngle(body + (k == 0 ? 1.45f : -1.45f)) * 11f, h = k == 0 ? hand : handL;
                V2 d = h - s, n = d.IsZero ? new V2(0f, 1f) : d.Normalized().Orthogonal();
                if (n.X * (s.X - o.X) + n.Y * (s.Y - o.Y) < 0f)
                    n = n * -1f;
                V2 elbow = (s + h) * 0.5f + n * Mathf.Max(0f, 6f - d.Length * 0.2f);
                Line(s, elbow, 7.6f, OssuDark);
                Line(elbow, h, 7.6f, OssuDark);
                Line(s, elbow, 5f, armc);
                Line(elbow, h, 5f, armc);
            }
            DrawFemurClub(hand, ang, len, ws, step == 3 ? 1f : 0f, t);
            foreach (var h in new[] { hand, handL })  // leather gloves
            {
                Circle(h, 5.2f, OssuDark, 12);
                Circle(h, 4f, OssuLeather, 12);
                Circle(h - new V2(1.1f, 1.4f), 1.3f, new Rgba(1f, 0.85f, 0.7f, 0.35f), 6);
            }
            for (int k = 0; k < 2; k++)  // the shoulders: a small skull pauldron on each
            {
                V2 s = o + V2.FromAngle(body + (k == 0 ? 1.45f : -1.45f)) * 11f;
                V2 f = V2.FromAngle(body);
                Circle(s, 5.6f, OssuDark, 12);
                Circle(s, 4.5f, OssuBone, 12);
                Circle(s + f * 1.6f + f.Orthogonal() * 1.3f, 1f, OssuSock, 6);
                Circle(s + f * 1.6f - f.Orthogonal() * 1.3f, 1f, OssuSock, 6);
            }
        }

        /// The femur club from the hand along `ang`: a leather grip, the shaft, two knobbed condyles and bone spurs.
        void DrawFemurClub(V2 hand, float ang, float len, float ws, float glow, float t)
        {
            V2 d = V2.FromAngle(ang), s = d.Orthogonal();
            V2 butt = hand - d * 5f, tip = hand + d * len;
            if (glow > 0f)
                Circle(tip, 11f * ws, OssuSoul.WithAlpha(0.14f * glow * (0.8f + 0.2f * Mathf.Sin(t * 12f))), 14);
            Line(butt, tip - d * 4f, 6.6f * ws, OssuDark);
            Line(butt, tip - d * 4f, 4.6f * ws, OssuBone);
            Line(butt + d * 6f - s * 1.1f * ws, tip - d * 6f - s * 1.1f * ws, 1.1f * ws, new Rgba(1f, 1f, 0.95f, 0.65f));  // its light edge
            Line(hand + d * (len * 0.55f) + s * 1.4f, hand + d * (len * 0.66f) + s * 0.2f, 0.9f * ws, OssuBone3);              // a crack
            Circle(butt, 3.4f * ws, OssuDark, 10);
            Circle(butt, 2.6f * ws, OssuBone2, 10);
            for (int k = 0; k < 4; k++)  // the leather wrap
            {
                V2 at = hand - d * 2f + d * (k * 2.2f);
                Line(at - s * 2.4f * ws, at + d * 1.4f + s * 2.4f * ws, 1.4f, OssuLeather);
            }
            foreach (float sd in new[] { -1f, 1f })  // the condyles
            {
                V2 k = tip + s * (sd * 2.9f * ws) + d * 0.5f;
                Circle(k, 5.2f * ws, OssuDark, 12);
            }
            foreach (float sd in new[] { -1f, 1f })
            {
                V2 k = tip + s * (sd * 2.9f * ws) + d * 0.5f;
                Circle(k, 4.2f * ws, OssuBone, 12);
                Circle(k - d * 1.2f - s * (sd * 1f), 1.5f * ws, new Rgba(1f, 1f, 0.96f, 0.6f), 8);
            }
            Line(tip - d * 1.5f, tip + d * 3.5f, 1f * ws, OssuBone3);  // the notch between them
            SetColor(OssuBone);  // spurs off the shaft
            foreach (var sp in new[] { new Vector3(0.62f, 1f, 3.6f), new Vector3(0.78f, -1f, 3.2f), new Vector3(0.48f, -1f, 2.6f) })
            {
                V2 b = hand + d * (len * sp.x), n = s * sp.y;
                Tri(b - d * 1.6f + n * 2f * ws, b + d * 1.6f + n * 2f * ws, b + n * (2f + sp.z) * ws + d * 1.2f);
            }
        }

        /// The smear of a swing (sampled back along its own pose) and, for the Crush, the impact.
        void DrawClubTrail(Effect fx, V2 o, int step, float c, float aim, float t)
        {
            int i = step - 1;
            float dur = Game.BoneStepDur[i], from;
            if (!clubFrom.TryGetValue(fx, out from))
                from = ClubRest;
            float u = c / dur;
            bool crush = step == 3;
            if (u > (crush ? 0.42f : 0.18f) && u < (crush ? 0.8f : 0.92f))
            {
                const int n = 10;
                V2 lastIn = default(V2), lastOut = default(V2);
                for (int k = 0; k <= n; k++)
                {
                    float ck = Mathf.Max(0f, c - k * 0.014f);
                    var ps = ClubPoseAt(step, ck, from);
                    float a = aim + ps.Rel, len = 34f * (1f - 0.45f * ps.Lift);
                    V2 dd = V2.FromAngle(a), inn = o + dd * 20f, outer = o + dd * (14f + len + 4f);
                    if (k > 0)
                    {
                        float al = (1f - k / (float)n) * 0.42f * Mathf.Clamp01((0.92f - u) * 6f);
                        SetColor((crush ? OssuSoul : OssuBone).WithAlpha(al));
                        Tri(lastIn, lastOut, outer);
                        Tri(lastIn, outer, inn);
                        if (k == 1)
                            Line(lastOut, outer, 2f, OssuTooth.WithAlpha(al * 2f));
                    }
                    lastIn = inn;
                    lastOut = outer;
                }
            }
            if (!crush)
                return;
            float land = dur * 0.62f, age = c - land;
            if (age < 0f || age > 0.55f)
                return;
            float k01 = age / 0.55f;
            V2 dir = V2.FromAngle(aim), at = o + dir * 48f;
            // the shove wave rolling out ahead
            float wr = 28f + 90f * ClubEase(k01);
            Arc(o, wr, 5f * (1f - k01), OssuBone.WithAlpha(0.55f * (1f - k01)), 20, aim - 0.8f, 1.6f);
            Arc(o, wr - 9f, 2f, OssuSoul.WithAlpha(0.45f * (1f - k01)), 20, aim - 0.65f, 1.3f);
            // dust
            for (int k = 0; k < 9; k++)
            {
                uint r = (uint)(fx.GetHashCode() + k * 977);
                float a = aim + (Rand01(ref r) - 0.5f) * 2.6f, dist = 6f + 26f * ClubEase(k01) * (0.6f + Rand01(ref r) * 0.6f);
                Circle(at + V2.FromAngle(a) * dist, 3f + 7f * k01, new Rgba(0.6f, 0.55f, 0.46f, 0.28f * (1f - k01)), 8);
            }
            // cracks in the floor
            float crack = Mathf.Clamp01(age / 0.08f), fade = 1f - Mathf.Clamp01((age - 0.25f) / 0.3f);
            for (int k = 0; k < 5; k++)
            {
                uint r = (uint)(fx.GetHashCode() * 31 + k * 131);
                float a = aim + (k - 2) * 0.55f + (Rand01(ref r) - 0.5f) * 0.3f, l1 = (10f + Rand01(ref r) * 8f) * crack, l2 = l1 * (1.4f + Rand01(ref r) * 0.5f);
                V2 p1 = at + V2.FromAngle(a) * l1, p2 = p1 + V2.FromAngle(a + (Rand01(ref r) - 0.5f) * 0.8f) * (l2 - l1);
                Line(at, p1, 2.2f, OssuDark.WithAlpha(0.7f * fade));
                Line(p1, p2, 1.4f, OssuDark.WithAlpha(0.6f * fade));
            }
            Circle(at, 10f * (1f - k01) + 4f, OssuSoulHot.WithAlpha(0.35f * (1f - k01)), 12);
            // bone chips thrown up
            for (int k = 0; k < 6; k++)
            {
                uint r = (uint)(fx.GetHashCode() * 7 + k * 53);
                float a = aim + (Rand01(ref r) - 0.5f) * 3f, sp = 30f + Rand01(ref r) * 40f, rot = Rand01(ref r) * 6f + age * 14f;
                V2 q = at + V2.FromAngle(a) * (sp * age * 2f) + new V2(0f, -30f * age + 60f * age * age);
                V2 e = V2.FromAngle(rot) * 2.2f;
                Line(q - e, q + e, 1.6f, OssuBone.WithAlpha(1f - k01));
            }
        }

        /// The Bone Guard held at rest with Visual effects off (the model's own hand frame; DrawHeld).
        void DrawHeldBoneGuard(Player p, float t, int hold)
        {
            MLine(-6f, 0f, 24f, 0f, 4.4f, MBone);
            MCirc(-6f, 0f, 2.6f, Hx(0xa8997a), 8);
            MCirc(27f, -3f, 4.2f, MBone, 10);
            MCirc(27f, 3f, 4f, MBone, 10);
            for (int k = 0; k < 3; k++)
                MLine(-2f + k * 2.2f, -2.4f, -0.6f + k * 2.2f, 2.4f, 1.2f, Hx(0x5c3824));
        }

        // --- The squad --------------------------------------------------------------

        class SkelView { public V2 Last; public float Seen = -1f, LastT, Phase, Run; }
        readonly Dictionary<int, SkelView> skelViews = new Dictionary<int, SkelView>();

        SkelView SkelViewOf(Minion m, float t)
        {
            SkelView v;
            if (!skelViews.TryGetValue(m.Id, out v))
            {
                if (skelViews.Count > 48)
                {
                    var gone = new List<int>();
                    foreach (var id in skelViews.Keys)
                        if (!game.Minions.ContainsKey(id))
                            gone.Add(id);
                    foreach (var id in gone)
                        skelViews.Remove(id);
                }
                skelViews[m.Id] = v = new SkelView { Last = m.Disp, Seen = t, LastT = t };
            }
            float dt = Mathf.Max(0f, t - v.LastT);
            if (dt > 0f)
            {
                float moved = (m.Disp - v.Last).Length, speed = dt > 0.0001f ? moved / dt : 0f;
                v.Run = Mathf.Lerp(v.Run, Mathf.Clamp01(speed / 120f), Mathf.Min(1f, dt * 10f));
                v.Phase += moved * 0.32f / Mathf.Max(1f, m.Scale * 0.6f);
                v.Last = m.Disp;
                v.LastT = t;
            }
            return v;
        }

        /// How long ago a rise (or the Colossus forming: FxKind.BoneFuse, Radius 2) began within `near` px of `at`; 99 for none.
        float BoneFxAge(FxKind kind, float radius, V2 at, float near)
        {
            float best = 99f;
            foreach (var fx in game.Effects)
                if (fx.Kind == kind && fx.T < fx.Dur && Mathf.Abs(fx.Radius - radius) < 0.5f && fx.Pos.CloserThan(at, near))
                    best = Mathf.Min(best, fx.T);
            return best;
        }

        /// A Skeleton Guard or the Bone Colossus (from the minion loop).
        void DrawSkeleton(Minion m, float t)
        {
            var v = SkelViewOf(m, t);
            if (Game.IsColossus(m))
            {
                DrawColossus(m, v, t);
                return;
            }
            float rise = Mathf.Clamp01(BoneFxAge(FxKind.BoneRise, 0f, m.Disp, 6f) / Game.SkelRise);
            bO = m.Disp;
            bDir = V2.FromAngle(m.Aim);
            bSide = new V2(-bDir.Y, bDir.X);
            if (rise < 1f && fxOn)  // the hole it claws out of
            {
                Circle(m.Disp, 13f * (1f - rise * 0.4f), new Rgba(0.05f, 0.04f, 0.03f, 0.6f * (1f - rise)), 14);
                Circle(m.Disp, 18f, OssuSoul.WithAlpha(0.12f * (1f - rise)), 16);
            }
            bS = Mathf.Lerp(0.55f, 1f, ClubEase(rise)) * 1.2f;
            bAlpha = Mathf.Clamp01(rise * 1.8f);
            float st = Mathf.Sin(v.Phase) * 3.2f * v.Run, w = m.Wind;
            BEll(-0.5f, 2.5f, 10f, 6.5f, 0f, new Rgba(0f, 0f, 0f, 0.28f));  // shadow
            if (!MsMinion(m, t, bAlpha, bS / 1.2f))
            {
                // feet and shins
                BEll(-1.5f + st, -4.2f, 2.6f, 1.6f, 0f, OssuBone2);
                BEll(-1.5f - st, 4.2f, 2.6f, 1.6f, 0f, OssuBone2);
                int trim = m.Id % 3;
                if (trim == 2)  // a tattered hood trailing behind
                {
                    BTri(OssuCloth, 4f, -5.2f, 4f, 5.2f, -9f + st * 0.3f, 0f);
                    BTri(OssuCloth, 0f, -5f, -7f, -3.4f + st * 0.2f, -5f, 0f);
                    BTri(OssuCloth, 0f, 5f, -7f, 3.4f - st * 0.2f, -5f, 0f);
                }
                // pelvis and spine
                BEll(-5.4f, 0f, 2.6f, 4.4f, 0f, OssuBone3);
                BEll(-5.2f, 0f, 1.6f, 3.2f, 0f, OssuBone2);
                BLine(-6.5f, 0f, 3.2f, 0f, 1.7f, OssuBone);
                for (int k = 0; k < 4; k++)
                    BCirc(-5f + k * 2.2f, 0f, 0.95f, OssuBone);
                // ribs, round a soul spark
                if (fxOn)
                    BCirc(-0.6f, 0f, 3.6f + 0.5f * Mathf.Sin(t * 6f + m.Id), OssuSoul.WithAlpha(0.35f));
                BCirc(-0.6f, 0f, 1.3f, OssuSoulHot);
                for (int k = 0; k < 4; k++)
                {
                    float bx = 2.2f - k * 1.9f, sp = 5.6f - k * 0.55f;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        BLine(bx, 0f, bx - 0.8f, sd * sp * 0.7f, 1.15f, OssuBone);
                        BLine(bx - 0.8f, sd * sp * 0.7f, bx - 3f, sd * sp, 1.05f, OssuBone);
                    }
                }
                // clavicle
                BLine(3f, -6.6f, 3.4f, 6.6f, 1.8f, OssuBone);
                // left arm: the scapula buckler
                float guard = Mathf.Sin(t * 1.7f + m.Id) * 0.4f - st * 0.15f;
                BLine(3f, -6.6f, 6.5f, -8.2f + guard, 1.4f, OssuBone2);
                BTri(OssuDark, 4.6f, -11.8f + guard, 11.2f, -8.3f + guard, 5.1f, -4.6f + guard);
                BTri(OssuBone2, 5.3f, -10.9f + guard, 10.2f, -8.2f + guard, 5.6f, -5.4f + guard);
                BLine(6f, -9.6f + guard, 9f, -8.1f + guard, 0.8f, OssuBone3);
                // right arm: the rib-blade, slashing across on Wind
                float bladeA = w > 0f ? Mathf.Lerp(1.4f, -1.2f, ClubEase(Mathf.Clamp01(w / 0.55f))) : 0.55f + st * 0.04f;
                float ca = Mathf.Cos(bladeA), sa = Mathf.Sin(bladeA);
                float hx = 3.4f + ca * 5.5f, hy = 6.6f + sa * 3.5f;
                BLine(3.4f, 6.6f, hx, hy, 1.4f, OssuBone2);
                BLine(hx - ca * 1.2f, hy - sa * 1.2f, hx + ca * 1.8f, hy + sa * 1.8f, 2f, OssuRust);
                float bx2 = hx + ca * 1.8f, by2 = hy + sa * 1.8f, ex = bx2 + ca * 13f, ey = by2 + sa * 13f;
                BTri(OssuDark, bx2 - sa * 1.7f, by2 + ca * 1.7f, bx2 + sa * 1.7f, by2 - ca * 1.7f, ex, ey);
                BTri(OssuBone, bx2 - sa * 1.1f, by2 + ca * 1.1f, bx2 + sa * 1.1f, by2 - ca * 1.1f, ex - ca * 1f, ey - sa * 1f);
                if (w > 0f && w < 0.75f && fxOn)  // the slash's arc
                {
                    float a0 = Mathf.Lerp(1.4f, -1.2f, ClubEase(Mathf.Clamp01((w - 0.12f) / 0.55f))), a1 = Mathf.Lerp(1.4f, -1.2f, ClubEase(Mathf.Clamp01(w / 0.55f)));
                    for (int k = 0; k < 4; k++)
                    {
                        float aa = Mathf.Lerp(a0, a1, k / 3f), ab = Mathf.Lerp(a0, a1, (k + 1) / 3f);
                        BLine(3.4f + Mathf.Cos(aa) * 19f, 6.6f + Mathf.Sin(aa) * 15f, 3.4f + Mathf.Cos(ab) * 19f, 6.6f + Mathf.Sin(ab) * 15f, 1.6f, OssuTooth.WithAlpha(0.6f * (1f - w)));
                    }
                }
                // skull
                BEll(5.6f, 0f, 5f, 5.4f, 0f, OssuDark);
                BEll(5.6f, 0f, 4.4f, 4.8f, 0f, OssuBone);
                BEll(9.4f, 0f, 1.7f, 2.7f, 0f, OssuBone2);  // the jaw
                for (int k = -1; k <= 1; k++)
                    BEll(10.4f, k * 1.2f, 0.55f, 0.45f, 0f, OssuTooth);
                BLine(3.1f, -3.6f, 4.5f, -1.7f, 0.7f, OssuBone3);  // a crack
                BLine(4.5f, -1.7f, 3.8f, -0.6f, 0.7f, OssuBone3);
                if (trim == 1)  // a rusted half-helm
                {
                    BEll(4.2f, 0f, 3.4f, 5.2f, 0f, OssuIron);
                    BLine(6.4f, -4.8f, 6.4f, 4.8f, 1.2f, OssuRust);
                    BCirc(4f, -3f, 0.6f, OssuRust);
                    BCirc(4f, 3f, 0.6f, OssuRust);
                }
                BEll(7.8f, -1.9f, 1.4f, 1.2f, 0f, OssuSock);
                BEll(7.8f, 1.9f, 1.4f, 1.2f, 0f, OssuSock);
                if (fxOn)
                {
                    BCirc(8.1f, -1.9f, 2.8f, OssuSoul.WithAlpha(0.3f));
                    BCirc(8.1f, 1.9f, 2.8f, OssuSoul.WithAlpha(0.3f));
                }
                BCirc(8.1f, -1.9f, 0.8f, OssuSoulHot);
                BCirc(8.1f, 1.9f, 0.8f, OssuSoulHot);
            }
            bAlpha = 1f;
            bS = 1f;
            if (m.GuardFrac < 0.995f && rise >= 1f)  // its health, once hurt
            {
                float f = Mathf.Clamp01(m.GuardFrac), bw = 22f;
                V2 bar = m.Disp + new V2(-bw / 2f, 15f);
                Line(bar, bar + new V2(bw, 0f), 3.4f, new Rgba(0f, 0f, 0f, 0.6f));
                if (f > 0f)
                    Line(bar, bar + new V2(bw * f, 0f), 3.4f, f > 0.35f ? OssuBone : new Rgba(1f, 0.38f, 0.38f));
            }
        }

        /// The Bone Colossus: drawn at Scale / ColossusScale (1 when it first forms; it grows as it's fed).
        void DrawColossus(Minion m, SkelView v, float t)
        {
            float age = BoneFxAge(FxKind.BoneFuse, 2f, m.Disp, 30f), form = fxOn ? Mathf.Clamp01((age - (Game.ColossusForm - 0.45f)) / 0.45f) : 1f;
            bO = m.Disp;
            bDir = V2.FromAngle(m.Aim);
            bSide = new V2(-bDir.Y, bDir.X);
            float k = m.Scale / Game.ColossusScale;
            if (form < 1f)  // the bones still swirling in
            {
                float sw = Mathf.Clamp01(age / Game.ColossusForm);
                Circle(m.Disp, 34f * k, OssuSoul.WithAlpha(0.18f * sw), 20);
                for (int i = 0; i < 18; i++)
                {
                    float a = i * 1.7f + age * (5f + i % 3), r = (10f + (i % 5) * 6f) * (1f - sw * 0.45f) * k;
                    V2 q = m.Disp + new V2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * r, e = V2.FromAngle(a * 2f) * 4f;
                    Line(q - e, q + e, 2.2f, (i % 3 == 0 ? OssuBone : OssuBone2).WithAlpha(sw * (1f - form)));
                }
                if (form <= 0f)
                    return;
            }
            bS = k * Mathf.Lerp(0.35f, 1f, ClubEase(form));
            bAlpha = Mathf.Clamp01(form * 1.5f);
            float st = Mathf.Sin(v.Phase * 0.7f) * 5f * v.Run, w = m.Wind;
            const float windFrac = Game.ColossusWind / (Game.ColossusWind + Game.ColossusFollow);
            BEll(-2f, 4f, 26f, 18f, 0f, new Rgba(0f, 0f, 0f, 0.32f));  // shadow
            if (!MsMinion(m, t, bAlpha, bS / k))
            {
                BEll(-5f + st, -10f, 5.4f, 3.4f, 0f, OssuBone2);  // feet
                BEll(-5f - st, 10f, 5.4f, 3.4f, 0f, OssuBone2);
                // tail and spine plates
                float tail = Mathf.Sin(t * 2.6f + m.Id) * 2.4f;
                BLine(-24f, tail, -14f, tail * 0.4f, 3f, OssuBone2);
                BLine(-14f, tail * 0.4f, -6f, 0f, 3.4f, OssuBone2);
                for (int i = 0; i < 4; i++)
                    BTri(OssuBone, -17f + i * 4f, -2.4f, -15f + i * 4f, -6.2f, -13f + i * 4f, -2.4f);
                BEll(-8f, 0f, 4.4f, 8f, 0f, OssuBone3);  // pelvis
                BEll(-8f, 0f, 3f, 6.4f, 0f, OssuBone2);
                // the soul core in the ribcage
                float pulse = 0.65f + 0.2f * Mathf.Sin(t * 5f + m.Id);
                if (fxOn)
                {
                    BCirc(0f, 0f, 16f, OssuSoul.WithAlpha(0.16f * pulse));
                    BCirc(0f, 0f, 9f, OssuSoul.WithAlpha(0.3f * pulse));
                }
                BCirc(0f, 0f, 3.6f + Mathf.Sin(t * 5f) * 0.6f, OssuSoulHot);
                for (int i = 0; i < 5; i++)
                {
                    float bx = 7f - i * 3.4f, sp = 12.5f - i * 1.1f;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        BLine(bx, 0f, bx - 1.5f, sd * sp * 0.65f, 3.2f, OssuDark);
                        BLine(bx - 1.5f, sd * sp * 0.65f, bx - 6f, sd * sp, 3f, OssuDark);
                        BLine(bx, 0f, bx - 1.5f, sd * sp * 0.65f, 2.2f, OssuBone);
                        BLine(bx - 1.5f, sd * sp * 0.65f, bx - 6f, sd * sp, 2f, OssuBone);
                    }
                }
                BLine(-8f, 0f, 9f, 0f, 3.2f, OssuBone);
                // arms and fists (the right one slams)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float reach;
                    if (sd > 0 && w > 0f)
                        reach = w < windFrac ? Mathf.Lerp(12f, 2f, ClubEase(w / windFrac)) : Mathf.Lerp(2f, 28f, ClubEase(Mathf.Clamp01((w - windFrac) / 0.25f)));
                    else
                        reach = 12f + sd * st * 0.4f;
                    float lift = sd > 0 && w > 0f && w < windFrac ? ClubEase(w / windFrac) : 0f;
                    float ex = 12f + reach, ey = sd * (19f - 3f * lift);
                    BLine(9f, sd * 17f, ex - 4f, ey, 5.4f, OssuDark);
                    BLine(9f, sd * 17f, ex - 4f, ey, 3.6f, OssuBone2);
                    BLine(9f, sd * 17f, (9f + ex - 4f) * 0.5f, (sd * 17f + ey) * 0.5f, 2f, OssuBone);
                    float fr = 5.6f * (1f + 0.35f * lift);
                    BCirc(ex, ey, fr + 1.2f, OssuDark);
                    BCirc(ex, ey, fr, OssuBone);
                    for (int j = 0; j < 3; j++)
                        BCirc(ex + 3.8f, ey - 3f + j * 3f, 1.5f, OssuBone2);
                }
                // skull pauldrons
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    BEll(8f, sd * 15f, 6.6f, 7.2f, 0f, OssuDark);
                    BEll(8f, sd * 15f, 5.6f, 6.4f, 0f, OssuBone2);
                    BCirc(9f, sd * 15f, 4.2f, OssuBone);
                    BCirc(11.2f, sd * 15f - 1.5f, 1f, OssuSock);
                    BCirc(11.2f, sd * 15f + 1.5f, 1f, OssuSock);
                    if (fxOn)
                        BCirc(11.4f, sd * 15f, 3f, OssuSoul.WithAlpha(0.25f));
                }
                // horned skull
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    BTri(OssuDark, 14.5f, sd * 5f, 2f, sd * 18f, 10.5f, sd * 8f);
                    BTri(OssuBone2, 14f, sd * 5.2f, 3.4f, sd * 17f, 11f, sd * 7.6f);
                }
                BEll(16f, 0f, 7.8f, 8.2f, 0f, OssuDark);
                BEll(16f, 0f, 7f, 7.4f, 0f, OssuBone);
                BEll(22.6f, 0f, 2.8f, 4.4f, 0f, OssuBone2);
                for (int j = -1; j <= 1; j++)
                    BEll(24.4f, j * 1.8f, 0.8f, 0.6f, 0f, OssuTooth);
                BLine(12f, -5f, 14.5f, -2f, 1f, OssuBone3);
                BEll(19.4f, -3f, 2.2f, 1.8f, 0f, OssuSock);
                BEll(19.4f, 3f, 2.2f, 1.8f, 0f, OssuSock);
                if (fxOn)
                {
                    BCirc(19.8f, -3f, 5.4f, OssuSoul.WithAlpha(0.35f));
                    BCirc(19.8f, 3f, 5.4f, OssuSoul.WithAlpha(0.35f));
                }
                BCirc(19.8f, -3f, 1.2f, OssuSoulHot);
                BCirc(19.8f, 3f, 1.2f, OssuSoulHot);
            }
            bAlpha = 1f;
            bS = 1f;
            if (form >= 1f)  // its health, always
            {
                PvOverMinion(m, 76f * k);
                float f = Mathf.Clamp01(m.GuardFrac), bw = 46f * k;
                V2 bar = m.Disp + new V2(-bw / 2f, -34f * k);
                Line(bar, bar + new V2(bw, 0f), 4.4f, new Rgba(0f, 0f, 0f, 0.65f));
                if (f > 0f)
                    Line(bar, bar + new V2(bw * f, 0f), 4.4f, f > 0.3f ? OssuSoul : new Rgba(1f, 0.38f, 0.38f));
            }
        }

        // --- Marks and the HUD ---------------------------------------------------------

        readonly Dictionary<int, Vector2> boneMarkSeen = new Dictionary<int, Vector2>();  // enemy id -> (when its mark showed, when it was last drawn)

        /// A Bone Guard mark on an enemy: a turning rune ring and a small skull sigil over it (popping in as it lands).
        void DrawBoneMark(Enemy e, V2 pos, float r, float t)
        {
            Vector2 sl;
            if (!boneMarkSeen.TryGetValue(e.Id, out sl) || t - sl.y > 0.3f)
            {
                if (boneMarkSeen.Count > 96)
                    boneMarkSeen.Clear();
                sl = new Vector2(t, t);
            }
            boneMarkSeen[e.Id] = new Vector2(sl.x, t);
            float seen = sl.x;
            float pk = Mathf.Clamp01((t - seen) / 0.15f), a = 0.55f + 0.45f * pk, pop = 1f + 0.5f * (1f - pk);
            float rr = (r + 6f) * pop, rot = t * 1.4f;
            for (int k = 0; k < 3; k++)
            {
                float s0 = rot + k * MathX.Tau / 3f;
                Arc(pos, rr, 1.6f, OssuSoul.WithAlpha(0.8f * a), 10, s0 + 0.2f, 1.5f);
                V2 d = V2.FromAngle(s0 + 1.95f);
                Line(pos + d * (rr - 3f), pos + d * (rr + 3f), 1.6f, OssuSoul.WithAlpha(0.8f * a));
            }
            V2 sk = pos + new V2(0f, -r - 13f + Mathf.Sin(t * 4f + e.Id) * 1.2f);
            if (fxOn)
                Circle(sk, 8f, OssuSoul.WithAlpha(0.18f * a), 12);
            Circle(sk, 3.8f, OssuSoul.WithAlpha(a), 12);
            Line(sk + new V2(-2.2f, 3f), sk + new V2(2.2f, 3f), 2.4f, OssuSoul.WithAlpha(a));
            Circle(sk + new V2(-1.35f, -0.2f), 0.95f, OssuSock.WithAlpha(a), 6);
            Circle(sk + new V2(1.35f, -0.2f), 0.95f, OssuSock.WithAlpha(a), 6);
        }

        /// Under a Bone Guard player: the charge toward the next skeleton, the squad's skull pips, and (yours) the fusion's
        /// cooldown is TankAltLook's ring.
        void DrawBoneHud(Player p)
        {
            if (p.Downed)
                return;
            int have = game.SkeletonsOf(p), max = Game.BoneSkelMax(p);
            bool colossus = false;
            foreach (var m in game.Minions.Values)
                if (m.Owner == p.Id && Game.IsColossus(m))
                    colossus = true;
            bool full = have >= max;
            float r = p.Def.BodyR + 12f;
            for (int i = 0; i < Game.BoneHitsPerSkel; i++)
            {
                float a0 = -MathX.Pi / 2f + i * MathX.Tau / Game.BoneHitsPerSkel + 0.08f, sw = MathX.Tau / Game.BoneHitsPerSkel - 0.16f;
                Rgba col = full ? new Rgba(0.6f, 0.64f, 0.68f, 0.35f) : i < p.BoneCharge ? OssuSoul.WithAlpha(0.9f) : OssuSoul.WithAlpha(0.14f);
                Arc(p.Disp, r, 2.6f, col, 8, a0, sw);
            }
            V2.Axes(p.Aim + MathX.Pi, out V2 back, out V2 side);
            int slots = Mathf.Max(max, have);
            float span = (slots - 1) * 11f + (colossus ? 16f : 0f);
            for (int i = 0; i < slots + (colossus ? 1 : 0); i++)
            {
                bool big = colossus && i == 0, on = big || (colossus ? i - 1 : i) < have;
                float off = big ? 0f : (colossus ? 16f : 0f) + (colossus ? i - 1 : i) * 11f;
                V2 c = p.Disp + back * (p.Def.BodyR + 14f) + side * (off - span / 2f);
                float s = big ? 1.45f : 1f;
                Rgba col = big ? OssuSoul : on ? OssuBone : new Rgba(1f, 1f, 1f, 0.16f);
                if (big && fxOn)
                    Circle(c, 7.5f, OssuSoul.WithAlpha(0.2f), 12);
                Circle(c, 3.2f * s, col, 10);
                Line(c + back * (2.6f * s) - side * (1.7f * s), c + back * (2.6f * s) + side * (1.7f * s), 2.2f * s, col);
                if (on)
                {
                    Circle(c - side * (1.2f * s) - back * (0.2f * s), 0.85f * s, OssuSock, 6);
                    Circle(c + side * (1.2f * s) - back * (0.2f * s), 0.85f * s, OssuSock, 6);
                }
            }
        }

        // --- Effects ------------------------------------------------------------------

        /// A Skeleton Guard clawing up out of the floor: cracks spreading, dirt thrown, a teal glow fading.
        void DrawBoneRiseFx(Effect fx, float f, float t)
        {
            float k = fx.T / fx.Dur, a = 1f - k;
            V2 at = fx.Pos;
            if (fxOn)
                Circle(at, 22f, OssuSoul.WithAlpha(0.25f * a), 16);
            for (int i = 0; i < 6; i++)
            {
                float ca = i * MathX.Tau / 6f + 0.3f, r = 15f * ClubEase(Mathf.Clamp01(fx.T / 0.25f));
                V2 p1 = at + V2.FromAngle(ca) * r, p2 = p1 + V2.FromAngle(ca + 0.4f) * r * 0.4f;
                Line(at, p1, 1.6f, OssuDark.WithAlpha(0.7f * a));
                Line(p1, p2, 1.1f, OssuSoul.WithAlpha(0.6f * a));
            }
            for (int i = 0; i < 9; i++)
            {
                float da = i * 0.7f, r = 6f + fx.T * 40f;
                V2 q = at + V2.FromAngle(da) * r + new V2(0f, -Mathf.Sin(Mathf.Clamp01(k * 1.4f) * MathX.Pi) * 7f);
                Circle(q, 1.5f, new Rgba(0.45f, 0.4f, 0.32f, a), 6);
            }
        }

        /// A skeleton (or the Colossus, Radius = its Scale) falling apart: its skull rolls, bones scatter and settle, then fade.
        void DrawBoneCrumbleFx(Effect fx, float f, float t)
        {
            float k = fx.T / fx.Dur, sc = Mathf.Max(1f, fx.Radius * 0.6f), fade = 1f - Mathf.Clamp01((k - 0.7f) / 0.3f);
            float face = (fx.Pos2 - fx.Pos).Angle;
            uint seed = (uint)(fx.Pos.X * 13f + fx.Pos.Y * 7f);
            int n = fx.Radius > 1.5f ? 16 : 9;
            if (fxOn && k < 0.3f)
                Circle(fx.Pos, 16f * sc, OssuSoul.WithAlpha(0.3f * (1f - k / 0.3f)), 14);
            for (int i = 0; i < n; i++)
            {
                uint r = seed + (uint)(i * 7919);
                float a = face + Rand01(ref r) * MathX.Tau, dist = (4f + Rand01(ref r) * 16f) * sc * ClubEase(Mathf.Clamp01(fx.T / 0.35f));
                float rot = a * 1.7f + (Rand01(ref r) - 0.5f) * 6f * Mathf.Clamp01(fx.T / 0.35f);
                V2 q = fx.Pos + V2.FromAngle(a) * dist + new V2(0f, -Mathf.Sin(Mathf.Clamp01(fx.T / 0.35f) * MathX.Pi) * 6f);
                if (i == 0)  // the skull
                {
                    Circle(q, 4.2f * sc, OssuDark.WithAlpha(fade), 10);
                    Circle(q, 3.6f * sc, OssuBone.WithAlpha(fade), 10);
                    V2 fd = V2.FromAngle(rot);
                    Circle(q + fd * 1.6f * sc + fd.Orthogonal() * 1.2f * sc, 0.9f * sc, OssuSock.WithAlpha(fade), 6);
                    Circle(q + fd * 1.6f * sc - fd.Orthogonal() * 1.2f * sc, 0.9f * sc, OssuSock.WithAlpha(fade), 6);
                    continue;
                }
                V2 e = V2.FromAngle(rot) * (2.4f + (i % 3)) * sc;
                Line(q - e, q + e, (i % 4 == 0 ? 2.4f : 1.6f) * sc, (i % 2 == 0 ? OssuBone : OssuBone2).WithAlpha(fade));
                if (i % 4 == 0)
                {
                    Circle(q - e, 1.4f * sc, OssuBone.WithAlpha(fade), 6);
                    Circle(q + e, 1.4f * sc, OssuBone.WithAlpha(fade), 6);
                }
            }
        }

        /// Ossuary Fusion: Radius 0, a skeleton's bones flying in an arc to the Colossus; 1 or 2, the knitting at that spot (a
        /// bone vortex and a ring; 2, where the Colossus forms, bigger).
        void DrawBoneFuseFx(Effect fx, float f, float t)
        {
            if (fx.Radius < 0.5f)
            {
                float k = Mathf.Clamp01(fx.T / fx.Dur);
                V2 d = fx.Pos2 - fx.Pos, side = d.IsZero ? new V2(0f, 1f) : d.Normalized().Orthogonal();
                for (int i = 0; i < 5; i++)
                {
                    float ki = Mathf.Clamp01(k * 1.3f - i * 0.07f), bend = Mathf.Sin(ki * MathX.Pi) * (14f + i * 3f) * (i % 2 == 0 ? 1f : -1f);
                    V2 q = fx.Pos + d * (ki * ki) + side * bend;
                    if (fxOn && i == 0)
                        Line(fx.Pos + d * Mathf.Max(0f, ki * ki - 0.15f), q, 3f, OssuSoul.WithAlpha(0.35f * (1f - k)));
                    V2 e = V2.FromAngle(t * 14f + i * 1.3f) * (i == 0 ? 0f : 3f);
                    if (i == 0)
                    {
                        Circle(q, 3.8f, OssuDark, 10);
                        Circle(q, 3.2f, OssuBone, 10);
                    }
                    else
                        Line(q - e, q + e, 1.8f, i % 2 == 0 ? OssuBone : OssuBone2);
                }
                return;
            }
            bool fresh = fx.Radius > 1.5f;
            float u = Mathf.Clamp01(fx.T / fx.Dur), size = fresh ? 1.2f : 0.9f;
            if (fxOn)
                Circle(fx.Pos, (40f - 18f * u) * size, OssuSoul.WithAlpha(0.22f * (1f - u)), 20);
            if (!fresh)  // the feed: a few bones spinning in, then a flash
                for (int i = 0; i < 10; i++)
                {
                    float a = i * 2.1f + fx.T * 7f, r = (30f - 24f * u) * size;
                    V2 q = fx.Pos + V2.FromAngle(a) * r, e = V2.FromAngle(a * 2f) * 3.4f;
                    Line(q - e, q + e, 2f, OssuBone.WithAlpha(1f - u));
                }
            float ring = Mathf.Clamp01((fx.T - Game.BoneFuseFly) / 0.5f);
            if (ring > 0f && ring < 1f)
            {
                Arc(fx.Pos, (24f + 46f * ClubEase(ring)) * size, 4f * (1f - ring), OssuSoul.WithAlpha(0.9f * (1f - ring)), 32);
                Arc(fx.Pos, (18f + 30f * ClubEase(ring)) * size, 2f, OssuBone.WithAlpha(0.6f * (1f - ring)), 28);
            }
        }

        /// The Colossus's fist landing: a ring of the slam's size, cracks, dust and bone chips.
        void DrawBoneSlamFx(Effect fx, float f, float t)
        {
            float k = fx.T / fx.Dur, a = 1f - k, R = fx.Radius;
            float face = (fx.Pos2 - fx.Pos).Angle;
            V2 at = fx.Pos;
            Arc(at, R * (0.4f + 0.6f * ClubEase(k)), 5f * a, OssuBone.WithAlpha(0.7f * a), 28);
            if (fxOn)
            {
                Circle(at, R * 0.6f * (1f - k * 0.5f), OssuSoul.WithAlpha(0.16f * a), 18);
                for (int i = 0; i < 8; i++)
                {
                    float da = face + i * 0.8f, r = R * 0.3f + R * 0.6f * ClubEase(k);
                    Circle(at + V2.FromAngle(da) * r, 3f + 6f * k, new Rgba(0.6f, 0.55f, 0.46f, 0.3f * a), 8);
                }
            }
            float fade = 1f - Mathf.Clamp01((k - 0.4f) / 0.6f);
            for (int i = 0; i < 7; i++)
            {
                uint r = (uint)(at.X * 3f + at.Y * 5f) + (uint)(i * 613);
                float ca = i * MathX.Tau / 7f + Rand01(ref r) * 0.5f, l1 = R * (0.35f + Rand01(ref r) * 0.25f) * Mathf.Clamp01(fx.T / 0.06f);
                V2 p1 = at + V2.FromAngle(ca) * l1, p2 = p1 + V2.FromAngle(ca + (Rand01(ref r) - 0.5f)) * l1 * 0.5f;
                Line(at, p1, 2.4f, OssuDark.WithAlpha(0.7f * fade));
                Line(p1, p2, 1.5f, OssuDark.WithAlpha(0.6f * fade));
            }
        }
    }
}
