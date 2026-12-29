using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Storm Hammer's looks (Core/StormHammer.cs; Docs/Mockups/storm-hammer-throw.html, Thunderhead, and storm-hammer-slam.html,
    /// Pulse). The held hammer reads its pose from the owner's FxKind.HammerThrow effect (DrawStormHammerHeld, called from DrawHeld
    /// in CharacterModels.cs): it rises over the shoulder and swells, snaps forward and is gone from the hand as the projectile
    /// leaves, then re-forms; for the slam it is raised, driven into the floor ahead and left there before re-forming. (The 3D view: overhead in both
    /// hands, then down on its face where the shockwave starts, HammerSlamHeld,
    /// and standing there wherever its owner goes, DrawHammerPlanted; the throw is hauled over the shoulder and whipped over the top,
    /// HammerThrowHeld, and flies as the same model, HammerFlight.) The thrown
    /// hammer is Thunderhead (DrawStormHammer, WorldShots.cs: a big steel hammer with a storm cloud trail and forks to the floor).
    /// The slam's shockwave is Pulse (FxKind.HammerSlam: a bright ring crawling with forks over a disc of static, a flash, a crater
    /// that cools), drawn in three passes: DrawStormSlamFloor (the crater, under everything), DrawHammerSlamFx
    /// (chips) and DrawHammerGlow (additive).
    public partial class ArenaApp
    {
        static readonly Rgba HammerBlue = new Rgba(0.49f, 0.75f, 1f), HammerHot = new Rgba(0.91f, 0.96f, 1f);

        struct HammerPoseData { public float Ang, Scale, Vis, Charge; public int Mode; public float Age; }

        /// The held hammer's pose: from its owner's live HammerThrow effect, or at rest.
        HammerPoseData HammerPoseOf(Player p)
        {
            var q = new HammerPoseData { Ang = 0.25f, Scale = 1.35f, Vis = 1f, Charge = 0.12f + 0.06f * Mathf.Sin(mT * 9f), Mode = -1 };
            Effect fx = null;
            foreach (var e in FxOf(FxKind.HammerThrow))
                if (e.Kind == FxKind.HammerThrow && (int)e.Radius == p.Id && (fx == null || e.T < fx.T))
                    fx = e;
            if (fx == null)
                return q;
            float a = fx.T;
            q.Age = a;
            q.Mode = (int)fx.Pos2.X;
            q.Charge = 0.12f;
            if (q.Mode == 0)  // a throw
            {
                if (a < Game.HammerThrowRaise)
                {
                    float k = EaseOut3(a / Game.HammerThrowRaise);
                    q.Ang = Mathf.Lerp(0.25f, 2.7f, k); q.Scale = Mathf.Lerp(1.35f, 2f, k); q.Charge = 0.2f + 0.8f * k;
                }
                else if (a < Game.HammerThrowRelease)
                {
                    float u = Mathf.Clamp01((a - Game.HammerThrowRaise) / (Game.HammerThrowRelease - Game.HammerThrowRaise));
                    q.Ang = Mathf.Lerp(2.7f, 0f, u * u); q.Scale = 2f; q.Charge = 1f;
                }
                else if (a < Game.HammerThrowHide)
                    q.Vis = 0f;
                else if (a < Game.HammerThrowBack)
                    q.Vis = EaseOut3((a - Game.HammerThrowHide) / (Game.HammerThrowBack - Game.HammerThrowHide));
            }
            else  // a slam
            {
                if (a < Game.HammerSlamRaise)
                {
                    float k = EaseOut3(a / Game.HammerSlamRaise);
                    q.Ang = Mathf.Lerp(0.25f, 2.9f, k); q.Scale = Mathf.Lerp(1.35f, 2.2f, k); q.Charge = 0.2f + 0.8f * k;
                }
                else if (a < Game.HammerSlamWind)
                {
                    float u = Mathf.Clamp01((a - Game.HammerSlamRaise) / (Game.HammerSlamWind - Game.HammerSlamRaise));
                    q.Ang = Mathf.Lerp(2.9f, 0f, u * u * u); q.Scale = 2.2f; q.Charge = 1f;
                }
                else if (a < Game.HammerSlamHold)
                {
                    q.Ang = 0f; q.Scale = 2.2f; q.Charge = 0.15f + 0.65f * (1f - Mathf.Clamp01((a - Game.HammerSlamWind) / 0.9f));
                }
                else if (a < Game.HammerSlamBack)
                    q.Vis = EaseOut3((a - Game.HammerSlamHold) / (Game.HammerSlamBack - Game.HammerSlamHold));
            }
            return q;
        }

        /// Held at its rest stance (ReadyStance.cs)? A throw and a slam have holds of their own (HammerHeld), and end back in it.
        float HammerAtRest(HammerPoseData q) => q.Mode < 0 || !fxOn ? 1f : 0f;

        // The 3D view. A slam: raised overhead in both hands, then driven down so that the head's face stands on the floor where the shockwave starts.
        // A throw: hauled back over the right shoulder, whipped over the top and let go with the arms out ahead, tumbling from there.
        // Where it's held, in the model's frame (x ahead, y to the right, units off the floor):
        struct HammerHold
        {
            public Vector3 R, X, Y;            // the right hand; the haft's way; the way the face that strikes looks
            public float Span, Slide, Size;    // the left hand and the hammer's own middle, each that far up the haft from the right one; its size
        }

        static HammerHold HammerMix(HammerHold a, HammerHold b, float k)
        {
            Vector3 x = Vector3.Lerp(a.X, b.X, k).normalized, y = Vector3.Lerp(a.Y, b.Y, k);
            return new HammerHold { R = Vector3.Lerp(a.R, b.R, k), X = x, Y = (y - x * Vector3.Dot(x, y)).normalized,
                Span = Mathf.Lerp(a.Span, b.Span, k), Slide = Mathf.Lerp(a.Slide, b.Slide, k), Size = b.Size };
        }

        const float HammerSlamSize = 2.2f, HammerThrowSize = 2f;  // (as HammerPoseOf has them from the raise on)

        /// Down on the crater, in the frame of its owner as they stood at the impact.
        static HammerHold HammerLow(float u)
        {
            const float headAt = 16f, face = 14.2f, size = HammerSlamSize / MsHeroU;  // (in the hammer's own units: the head's middle up the haft, its faces out from it)
            Vector3 hand = new Vector3(-2f, 13f, 16f), to = new Vector3(Game.HammerSlamReach / u, 0f, face * size) - hand, down = to.normalized;
            return new HammerHold { R = hand, X = down, Y = Vector3.Cross(Vector3.up, down).normalized, Span = 17f, Slide = to.magnitude - headAt * size, Size = size };
        }

        static HammerHold HammerRest(float size)
        {
            var st = WpStances[WeaponId.StormHammer][0];
            Vector3 way = (st.L - st.R).normalized;
            return new HammerHold { R = st.R, X = way, Y = Vector3.Cross(Vector3.forward, way).normalized, Span = (st.L - st.R).magnitude, Slide = st.Slide, Size = size / MsHeroU };
        }

        static float HammerUnit(Player p) => p.Def.BodyR / 18f * MsHeroU;

        /// `p` is throwing or slamming it, in the 3D view.
        bool HammerMoves(Player p, out HammerPoseData q)
        {
            q = default(HammerPoseData);
            if (!fxOn || !WpReady || p == null || p.Weapon == null || p.Weapon.Id != WeaponId.StormHammer)
                return false;
            q = HammerPoseOf(p);
            return q.Mode >= 0;
        }

        /// The hammer in its hands through a throw or a slam.
        HammerHold HammerHeld(Player p, HammerPoseData q) => q.Mode == 1 ? HammerSlamHeld(p, q) : HammerThrowHeld(q);

        /// As it leaves the hands of a throw.
        static HammerHold HammerLetGo()
        {
            Vector3 way = new Vector3(0.72f, -0.12f, 0.68f).normalized;
            return new HammerHold { R = new Vector3(13f, 3f, 38f), X = way, Y = Vector3.Cross(Vector3.up, way).normalized, Span = 9f, Slide = 19f, Size = HammerThrowSize / MsHeroU };
        }

        /// A throw: hauled back, whipped over, and (its hands empty in between) back at rest as it re-forms.
        HammerHold HammerThrowHeld(HammerPoseData q)
        {
            if (q.Age >= Game.HammerThrowRelease)
                return HammerRest(q.Scale);
            Vector3 way = new Vector3(-0.75f, 0.1f, 0.65f).normalized;
            var back = new HammerHold { R = new Vector3(8f, 6f, 41f), X = way, Y = Vector3.Cross(Vector3.up, way).normalized, Span = 12f, Slide = 19f, Size = q.Scale / MsHeroU };
            if (q.Age < Game.HammerThrowRaise)
                return HammerMix(HammerRest(q.Scale), back, EaseOut3(q.Age / Game.HammerThrowRaise));
            float k = Mathf.Clamp01((q.Age - Game.HammerThrowRaise) / (Game.HammerThrowRelease - Game.HammerThrowRaise));
            return HammerMix(back, HammerLetGo(), k * k);
        }

        /// The hammer in its hands through a slam: up, down, and back at rest as it re-forms.
        HammerHold HammerSlamHeld(Player p, HammerPoseData q)
        {
            if (q.Age >= Game.HammerSlamHold)
                return HammerRest(q.Scale);
            Vector3 up = new Vector3(-0.34f, -0.27f, 0.9f).normalized;
            var high = new HammerHold { R = new Vector3(10f, 5f, 42f), X = up, Y = Vector3.Cross(Vector3.up, up).normalized, Span = 14.5f, Slide = 19f, Size = q.Scale / MsHeroU };
            if (q.Age < Game.HammerSlamRaise)
                return HammerMix(HammerRest(q.Scale), high, EaseOut3(q.Age / Game.HammerSlamRaise));
            float k = Mathf.Clamp01((q.Age - Game.HammerSlamRaise) / (Game.HammerSlamWind - Game.HammerSlamRaise));
            return HammerMix(high, HammerLow(HammerUnit(p)), k * k * k);
        }

        /// The crater of the slam `p` is in, once it has landed (its own: the one as old as it should be); null: not yet.
        Effect HammerCrater(HammerPoseData q)
        {
            Effect at = null;
            float since = q.Age - Game.HammerSlamWind;
            if (q.Mode != 1 || since < 0f)
                return null;
            foreach (var fx in FxOf(FxKind.HammerSlam))
                if (fx.Kind == FxKind.HammerSlam && (at == null || Mathf.Abs(fx.T - since) < Mathf.Abs(at.T - since)))
                    at = fx;
            return at;
        }

        /// It stands in its crater, out of its owner's hands (DrawHammerPlanted).
        static bool HammerPlanted(HammerPoseData q, Effect crater) => crater != null && q.Age < Game.HammerSlamHold;

        /// The figure's hands through a throw or a slam (PvFigureArms): on the haft, also where it stands in the floor for as long as it's in reach.
        void HammerHands(Player p)
        {
            if (!HammerMoves(p, out var q))
                return;
            if (q.Mode == 0 && q.Age >= Game.HammerThrowRelease)  // thrown: they follow through, empty, then close on the new one
            {
                HammerGrip(HammerLetGo(), 1f - Mathf.SmoothStep(0f, 1f, (q.Age - Game.HammerThrowRelease) / 0.14f));
                HammerGrip(HammerRest(q.Scale), Mathf.SmoothStep(0f, 1f, (q.Age - Game.HammerThrowHide + 0.1f) / 0.12f));
                return;
            }
            var crater = HammerCrater(q);
            if (crater == null)
            {
                HammerGrip(HammerHeld(p, q), 1f);
                return;
            }
            float u = HammerUnit(p);
            var low = HammerLow(u);
            V2 dir = (crater.Pos - crater.Pos2).Normalized(), side = new V2(-dir.Y, dir.X), f = V2.FromAngle(mAim), r = new V2(-f.Y, f.X);
            Vector3 was = low.R, at = KtArena(low.R, dir, side) * u, x = KtArena(low.X, dir, side);
            V2 to = crater.Pos2 + new V2(at.x, at.y) - mO;
            low.R = new Vector3((to.X * f.X + to.Y * f.Y) / u, (to.X * r.X + to.Y * r.Y) / u, low.R.z);
            low.X = new Vector3(x.x * f.X + x.y * f.Y, x.x * r.X + x.y * r.Y, x.z);
            // out of its reach (a dodge away): the hands come off it from where they last had it
            int key = unchecked(p.Id + pwSalt);
            if (!hammerGrips.TryGetValue(key, out var g))
                hammerGrips[key] = g = new HammerLeft();
            float k = 1f - Mathf.SmoothStep(0f, 1f, ((low.R - was).magnitude - 2f) / 14f), dt = KtClock - g.Clock;
            g.K = dt < 0f || dt > 0.25f || k > g.K ? k : Mathf.MoveTowards(g.K, k, dt / HammerLeave);
            g.Clock = KtClock;
            if (g.K <= k)
                g.Low = low;
            HammerGrip(g.Low, g.K);
            if (q.Age >= Game.HammerSlamHold)
                HammerGrip(HammerRest(q.Scale), Mathf.SmoothStep(0f, 1f, (q.Age - Game.HammerSlamHold) / 0.15f));
        }

        /// A slammed hammer's hold as it was last in reach, and how much of it is left.
        sealed class HammerLeft { public HammerHold Low; public float K, Clock = -99f; }
        readonly Dictionary<int, HammerLeft> hammerGrips = new Dictionary<int, HammerLeft>();
        const float HammerLeave = 0.14f;  // s

        void HammerGrip(HammerHold h, float k)
        {
            figR = Vector3.Lerp(figR, h.R, k); figL = Vector3.Lerp(figL, h.R + h.X * h.Span, k);
            heroRodR = Vector3.Lerp(heroRodR, h.X, k).normalized; heroRodL = Vector3.Lerp(heroRodL, h.X, k).normalized;
        }

        /// How far it's turned about its haft (WpItem.Roll).
        static float HammerRoll(HammerHold h)
        {
            Vector3 y = Vector3.Cross(Vector3.forward, h.X).normalized, z = Vector3.Cross(h.X, y);
            return Mathf.Atan2(Vector3.Dot(h.Y, z), Vector3.Dot(h.Y, y));
        }

        static Rgba HammerRunes(HammerPoseData q, float t) => HammerBlue.Mix(Rgba.White, 0.3f + 0.5f * q.Charge * (0.6f + 0.4f * Mathf.Sin(t * 40f))).WithAlpha(1f);

        /// The hammer that made this crater, standing in it wherever its owner goes, until it re-forms in their hands (the 3D view).
        void DrawHammerPlanted(Effect crater)
        {
            foreach (var p in game.Players.Values)
            {
                if (!HammerMoves(p, out var q) || HammerCrater(q) != crater || !HammerPlanted(q, crater))
                    continue;
                float u = HammerUnit(p);
                var h = HammerLow(u);
                V2 dir = (crater.Pos - crater.Pos2).Normalized(), side = new V2(-dir.Y, dir.X);
                Vector3 at = KtArena(h.R + h.X * h.Slide, dir, side) * u, x = KtArena(h.X, dir, side);
                V2 o = crater.Pos2 + new V2(at.x, at.y), way = new V2(x.x, x.y);
                WpLoose("StormHammer", o, way.Angle, at.z, 1f, u * h.Size, HammerRoll(h), x.z / way.Length, "StormRunes", 0f, MsHeroEdge(p.Def.Color), HammerRunes(q, game.AnimT));
                return;
            }
        }

        // A point of the hammer's own frame (the haft runs -20..16, the head sits at +16, 24 across), rotated and scaled.
        static void HamPt(float ang, float k, float x, float y, out float ox, out float oy)
        {
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
            ox = (x * c - y * s) * k; oy = (x * s + y * c) * k;
        }

        void HamRect(Rgba col, float ang, float k, float x0, float y0, float x1, float y1)
        {
            float ax, ay, bx, by, cx, cy, dx, dy;
            HamPt(ang, k, x0, y0, out ax, out ay); HamPt(ang, k, x1, y0, out bx, out by);
            HamPt(ang, k, x1, y1, out cx, out cy); HamPt(ang, k, x0, y1, out dx, out dy);
            MPoly(col, ax, ay, bx, by, cx, cy, dx, dy);
        }

        void HamLine(Rgba col, float ang, float k, float x0, float y0, float x1, float y1, float w)
        {
            float ax, ay, bx, by;
            HamPt(ang, k, x0, y0, out ax, out ay); HamPt(ang, k, x1, y1, out bx, out by);
            MLine(ax, ay, bx, by, w * k, col);
        }

        /// The Storm Hammer in the hand (grip at the frame's origin): the plain model with Visual effects off, otherwise the big
        /// Thunderhead hammer in whatever pose the throw or slam has it in.
        void DrawStormHammerHeld(Player p, float t)
        {
            if (!fxOn)
            {
                MLine(-6f, 0f, 22f, 0f, 3f, MWood); MRect(20f, -8f, 12f, 16f, Hx(0x7d8796)); MRect(26f, -8f, 3f, 16f, Hx(0xffe04a));
                return;
            }
            var q = HammerPoseOf(p);
            if (q.Vis < 0.02f)
                return;
            float keep = mAlpha;
            mAlpha *= q.Vis;
            float ang = q.Ang, k = q.Scale, ch = q.Charge;
            float hx, hy;
            HamPt(ang, k, 16f, 0f, out hx, out hy);
            if (ch > 0.15f)
                MCirc(hx, hy, 17f * k * 0.7f, HammerBlue.WithAlpha(0.16f * ch), 14);
            HamLine(Hx(0x4b3524), ang, k, -20f, 0f, 16f, 0f, 4.4f);                      // the haft
            HamLine(Hx(0x7a5a3c), ang, k, -20f, -0.4f, 16f, -0.4f, 2.4f);
            for (int i = 0; i < 4; i++) HamLine(Hx(0x2c2118), ang, k, -18f + i * 3f, -2.2f, -16.5f + i * 3f, 2.2f, 1f);  // grip wrap
            HamRect(Hx(0x3a4352), ang, k, 9f, -12f, 23f, 12f);                            // the head
            HamRect(Hx(0x707b90), ang, k, 9f, -12f, 23f, -4f);
            HamRect(Hx(0xa6b2c6), ang, k, 9f, -12f, 23f, -9.8f);
            HamRect(Hx(0x2a313d), ang, k, 7.5f, -13f, 10.5f, 13f);
            HamRect(Hx(0x2a313d), ang, k, 21.5f, -13f, 24.5f, 13f);
            HamRect(HammerBlue.WithAlpha(0.55f + 0.4f * ch), ang, k, 14f, -12f, 18f, 12f);  // the rune band
            HamRect(HammerHot.WithAlpha(0.55f + 0.4f * ch), ang, k, 15.4f, -12f, 16.6f, 12f);
            int n = 1 + Mathf.RoundToInt(ch * 3f), ft = Mathf.FloorToInt(t * 22f);        // sparks crawling over the head
            for (int i = 0; i < n; i++)
            {
                float sd = ft * 1.7f + i * 5.3f, side = Rand(sd) < 0.5f ? -1f : 1f;
                float sx, sy;
                HamPt(ang, k, 16f + (Rand(sd + 1f) - 0.5f) * 10f, side * 12f, out sx, out sy);
                float a2 = Rand(sd + 2f) * MathX.Tau, r2 = (8f + Rand(sd + 3f) * 12f) * k * 0.6f;
                MLine(sx, sy, sx + Mathf.Cos(a2) * r2, sy + Mathf.Sin(a2) * r2, 1.2f, HammerHot.WithAlpha(0.5f + 0.5f * ch));
            }
            if (q.Mode >= 0 && q.Vis < 1f)  // re-forming: sparks pulling in to the hand
                for (int i = 0; i < 8; i++)
                {
                    float a = i * MathX.Tau / 8f + Rand(i) * 1.2f, d = (1f - q.Vis) * (30f + Rand(i + 9f) * 20f);
                    MRect(Mathf.Cos(a) * d + 14f - 1.2f, Mathf.Sin(a) * d - 1.2f, 2.4f, 2.4f, HammerHot.WithAlpha(1f - q.Vis));
                }
            mAlpha = keep;
        }

        static float Rand(float s)
        {
            float v = Mathf.Sin(s * 127.1f + 311.7f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        // --- The thrown hammer: Thunderhead ------------------------------------------------------------------------

        V2 HamU(V2 o, V2 dir, V2 side, float k, float x, float y) => o + dir * (x * k) + side * (y * k);

        /// The thrown Storm Hammer: a big steel hammer (48 px across the head) tumbling end over end, a storm cloud dragging behind it
        /// and forks jumping to the floor, its head crackling.
        void DrawStormHammerThunder(Bullet b, Rgba c, float t)
        {
            float k = HammerThrowSize, spin = -(t * 11f + b.Id * 1.3f);
            V2 dir = V2.FromAngle(spin), side = dir.Orthogonal(), o = b.Pos - dir * 2f * k;
            V2 back = b.Vel.Length > 1f ? -b.Vel.Normalized() : new V2(-1f, 0f), across = back.Orthogonal();
            Circle(b.Pos + new V2(5f, 9f), 22f, new Rgba(0f, 0f, 0f, 0.26f), 16);       // its shadow on the floor
            var fly = default(HammerHold);
            V2 at = b.Pos;
            float z = 0f;
            bool solid = fxOn && WpReady && Pv3D;  // (the 3D view: its model, over the storm on the floor)
            if (solid)
            {
                fly = HammerFlight(b, back * -1f, out at, out z);
                V2 way = new V2(fly.X.x, fly.X.y);
                float up = Mathf.Max(0f, z + fly.X.z * 16f * k - b.Radius);
                PvShotUp(up);
                HammerSparks(b, at + way * (16f * k) - new V2(0f, up), way, new V2(fly.Y.x, fly.Y.y), k, t);
                PvFloor();
            }
            if (fxOn)
            {
                for (int i = 0; i < 9; i++)                                              // the storm it drags
                {
                    float sz = 13f + i * 2.4f + Rand(b.Id + i) * 6f;
                    V2 puff = b.Pos + back * (10f + i * 13f) + across * (Rand(b.Id * 3f + i * 1.7f) - 0.5f) * 16f;
                    Circle(puff, sz, new Rgba(0.27f, 0.35f, 0.59f, 0.3f * (1f - i / 9f)), 14);
                }
                int fn = Mathf.FloorToInt(t * 14f);
                for (int i = 0; i < 2; i++)                                              // forks off to the floor
                {
                    float sd = fn * 5f + i + b.Id, off = (Rand(sd) - 0.5f) * 90f;
                    DrawBolt(b.Pos + back * 4f, b.Pos + back * (34f + Rand(sd + 1f) * 40f) + across * (off + (off < 0f ? -24f : 24f)), 1.6f, c.Mix(HammerHot, 0.5f), (int)sd, 5);
                }
            }
            Circle(b.Pos, 44f, HammerBlue.WithAlpha(0.14f + 0.06f * Mathf.Sin(t * 40f + b.Id)), 22);  // its charge
            if (solid)
            {
                DrawHammerFlying(b, fly, at, z, t);
                return;
            }
            Line(HamU(o, dir, side, k, -20f, 0f), HamU(o, dir, side, k, 16f, 0f), 4.4f * k, new Rgba(0.29f, 0.21f, 0.14f));
            Line(HamU(o, dir, side, k, -20f, -0.4f), HamU(o, dir, side, k, 16f, -0.4f), 2.4f * k, new Rgba(0.48f, 0.35f, 0.24f));
            SetColor(new Rgba(0.23f, 0.26f, 0.32f));
            Quad(HamU(o, dir, side, k, 9f, -12f), HamU(o, dir, side, k, 23f, -12f), HamU(o, dir, side, k, 23f, 12f), HamU(o, dir, side, k, 9f, 12f));
            SetColor(new Rgba(0.44f, 0.48f, 0.56f));
            Quad(HamU(o, dir, side, k, 9f, -12f), HamU(o, dir, side, k, 23f, -12f), HamU(o, dir, side, k, 23f, -4f), HamU(o, dir, side, k, 9f, -4f));
            SetColor(new Rgba(0.16f, 0.19f, 0.24f));
            Quad(HamU(o, dir, side, k, 7.5f, -13f), HamU(o, dir, side, k, 10.5f, -13f), HamU(o, dir, side, k, 10.5f, 13f), HamU(o, dir, side, k, 7.5f, 13f));
            Quad(HamU(o, dir, side, k, 21.5f, -13f), HamU(o, dir, side, k, 24.5f, -13f), HamU(o, dir, side, k, 24.5f, 13f), HamU(o, dir, side, k, 21.5f, 13f));
            SetColor(HammerBlue.WithAlpha(0.95f));
            Quad(HamU(o, dir, side, k, 14f, -12f), HamU(o, dir, side, k, 18f, -12f), HamU(o, dir, side, k, 18f, 12f), HamU(o, dir, side, k, 14f, 12f));
            Line(HamU(o, dir, side, k, 16f, -12f), HamU(o, dir, side, k, 16f, 12f), 1.4f * k, HammerHot);
            V2 head = HamU(o, dir, side, k, 16f, 0f);
            HammerSparks(b, head, dir, side, k, t);
        }

        void HammerSparks(Bullet b, V2 head, V2 dir, V2 side, float k, float t)
        {
            for (int i = 0; i < 3; i++)                                                  // sparks off the head
            {
                float a = t * 23f + i * 2.1f + b.Id, sgn = i % 2 == 0 ? 1f : -1f;
                V2 s0 = head + side * (sgn * 12f * k) + dir * ((Rand(a) - 0.5f) * 10f * k);
                V2 s1 = s0 + V2.FromAngle(a) * 9f, s2 = s1 + V2.FromAngle(a + 1.2f) * 7f;
                Line(s0, s1, 1.4f, HammerHot.WithAlpha(0.9f));
                Line(s1, s2, 1.4f, HammerBlue.WithAlpha(0.9f));
            }
        }

        /// How the thrown hammer lies in the air (in the arena's axes), its middle at `at`, `z` px up: from the way it left the hands (HammerLetGo)
        /// into a spin the way the throw swung, dipping to its left.
        static HammerHold HammerFlight(Bullet b, V2 way, out V2 at, out float z)
        {
            const float high = 28f, dip = 0.38f;  // px off the floor; rad
            float age = Mathf.Max(0f, b.Life0 - b.Life), spin = -11f * age, c = Mathf.Cos(spin), s = Mathf.Sin(spin), k = Mathf.SmoothStep(0f, 1f, age / 0.14f);
            V2 right = new V2(-way.Y, way.X);
            Vector3 ahead = new Vector3(way.X, way.Y, 0f), aside = new Vector3(right.X * Mathf.Cos(dip), right.Y * Mathf.Cos(dip), Mathf.Sin(dip));
            var go = HammerLetGo();
            var h = HammerMix(new HammerHold { X = KtArena(go.X, way, right), Y = KtArena(go.Y, way, right) }, new HammerHold { X = ahead * c + aside * s, Y = ahead * s - aside * c }, k);
            at = b.Pos - new V2(h.X.x, h.X.y) * (2f * HammerThrowSize);
            z = Mathf.Lerp((go.R + go.X * go.Slide).z * MsHeroU, high, k);
            return h;
        }

        void DrawHammerFlying(Bullet b, HammerHold h, V2 at, float z, float t)
        {
            V2 flat = new V2(h.X.x, h.X.y);
            Rgba? edge = null;
            if (game.Players.TryGetValue(b.Owner, out var p))
                edge = MsHeroEdge(p.Def.Color);
            WpLoose("StormHammer", at, flat.Angle, z, 1f, HammerThrowSize, HammerRoll(h), h.X.z / Mathf.Max(0.01f, flat.Length), "StormRunes", 0f,
                edge, HammerBlue.Mix(Rgba.White, 0.55f + 0.25f * Mathf.Sin(t * 40f)).WithAlpha(1f));
        }

        // --- Pulse: the slam's shockwave ------------------------------------------------------------------------

        /// FxKind.HammerSlam's floor marks (the crater), drawn in the floor pass
        /// (WorldRenderer.DrawArenaContents) so players, enemies and props stand on them.
        void DrawStormSlamFloor()
        {
            foreach (var fx in FxOf(FxKind.HammerSlam))
                if (fx.Kind == FxKind.HammerSlam)
                    DrawStormSlamCrater(fx);
        }

        void DrawStormSlamCrater(Effect fx)
        {
            float a = fx.T, cool = Mathf.Clamp01(a / 2.2f), life = 1f - Mathf.Clamp01((a - 1.9f) / 0.5f);
            V2 c = fx.Pos;
            Circle(c, 38f, new Rgba(0.03f, 0.04f, 0.07f, (0.65f - 0.3f * cool) * life), 24);
        }

        /// FxKind.HammerSlam's solid layer over the world: the chips thrown up (the crater is DrawStormSlamFloor).
        void DrawHammerSlamFx(Effect fx)
        {
            if (!fxOn)
                return;
            DrawHammerPlanted(fx);
            float a = fx.T;
            V2 c = fx.Pos;
            for (int d = 0; d < 14 && a < 0.9f; d++)                                      // chips thrown up
            {
                float da = Rand(d) * MathX.Tau, sp = 70f + Rand(d + 3f) * 150f;
                V2 at = c + new V2(Mathf.Cos(da) * sp * a, Mathf.Sin(da) * sp * a * 0.6f - (190f * a - 250f * a * a) * 0.6f);
                Square(at, 4f, (Rand(d + 9f) < 0.5f ? HammerHot : HammerBlue).WithAlpha(1f - a / 0.9f));
            }
        }

        /// The additive layer of every Storm Hammer effect: the slam's flash, ring and forks; and the throw's release flash and
        /// the slam's wind-up (a dashed ring where the wave will reach, sparks drawing in to the crater spot).
        void DrawHammerGlow()
        {
            foreach (var fx in game.Effects)
            {
                if (fx.Kind == FxKind.HammerSlam)
                {
                    float a = fx.T, R = fx.Radius;
                    V2 c = fx.Pos;
                    float f = Mathf.Max(0f, 1f - a / 0.22f);
                    GlowDisc(c, 150f * f + 26f, HammerBlue, 0.55f * f);  // (toned down: the flash whited out the screen)
                    GlowDisc(c, 40f * f + 12f, HammerHot, 0.7f * f);
                    float wr = R * EaseOut3(Mathf.Clamp01(a / 0.5f)), wa = Mathf.Max(0f, 1f - a / 0.62f);
                    if (wa <= 0f || wr < 2f)
                        continue;
                    GlowDisc(c, wr * 0.9f, HammerBlue, 0.1f * wa);
                    Arc(c, wr, 10f * wa + 2f, HammerBlue.WithAlpha(0.3f * wa), 72);
                    Arc(c, wr, 6f * wa + 1.5f, HammerBlue.WithAlpha(0.95f * wa), 72);
                    Arc(c, wr * 0.97f, 2.4f, HammerHot.WithAlpha(wa), 72);
                    Arc(c, wr * 0.6f, 3f * wa, HammerBlue.WithAlpha(0.5f * wa), 56);
                    if (a < 0.7f && fxOn)  // forks crawling along the edge, in and out
                    {
                        int fn = Mathf.FloorToInt(a * 26f), cnt = 26;
                        for (int m = 0; m < cnt; m++)
                        {
                            float sd = fn * 31f + m, an = m * MathX.Tau / cnt + Rand(sd) * 0.2f, dir = Rand(sd + 3f) < 0.6f ? 1f : -1f, len = 12f + Rand(sd + 2f) * 22f;
                            V2 p0 = c + V2.FromAngle(an) * (wr + (Rand(sd + 1f) - 0.5f) * 10f);
                            DrawBolt(p0, p0 + V2.FromAngle(an + 0.05f * dir) * (dir * len), 1.2f, HammerBlue.WithAlpha(wa), (int)sd, 2);
                        }
                    }
                }
                else if (fx.Kind == FxKind.HammerThrow)
                {
                    Player p;
                    if (!game.Players.TryGetValue((int)fx.Radius, out p))
                        continue;
                    float a = fx.T;
                    V2 dir = V2.FromAngle(p.Aim);
                    if (fx.Pos2.X < 0.5f)  // the release: a flash and a ring of sparks at the hand
                    {
                        float f = 1f - (a - Game.HammerThrowRelease) / 0.2f;
                        if (f > 0f && a >= Game.HammerThrowRelease)
                        {
                            V2 hand = p.Disp + dir * 44f;
                            GlowDisc(hand, 70f * f + 18f, HammerBlue, 0.55f * f);
                            for (int m = 0; m < 8 && fxOn; m++)
                                Square(hand + V2.FromAngle(p.Aim - 0.8f + m * 0.23f) * ((1f - f) * 56f + 8f), 3f, HammerHot.WithAlpha(f));
                        }
                    }
                    else if (a < Game.HammerSlamWind)  // the slam's wind-up: where the wave will reach, and sparks drawn in to the crater spot
                    {
                        float wk = Mathf.Clamp01(a / Game.HammerSlamRaise);
                        V2 at = p.Disp + dir * Game.HammerSlamReach;
                        float R = Game.HammerSlamRadius;
                        for (int i = 0; i < 28; i++)
                        {
                            float a0 = i * MathX.Tau / 28f;
                            Arc(at, R, 1.5f, HammerBlue.WithAlpha(0.1f + 0.22f * wk), 4, a0, MathX.Tau / 56f);
                        }
                        Arc(at, 28f, 1.5f, HammerBlue.WithAlpha(0.22f + 0.4f * wk), 24);
                        for (int m = 0; m < 12 && fxOn; m++)
                        {
                            float ma = m * MathX.Tau / 12f + a * 1.5f, md = (1f - ((a * 1.3f + m / 12f) % 1f)) * 70f * (0.4f + 0.6f * wk) + 14f;
                            Square(at + new V2(Mathf.Cos(ma) * md, Mathf.Sin(ma) * md * 0.9f), 3f, HammerHot.WithAlpha(0.5f * wk));
                        }
                    }
                }
            }
        }
    }
}
