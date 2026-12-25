using System;
using System.Collections.Generic;

namespace Arena
{
    /// The auto camera's framing (Settings > Gameplay > Auto camera): how close the view is and how far it looks toward a boss. Plain
    /// math for one screen: nothing is sent, and the game never reads it. Each frame Game/AutoCameraView.cs says where you are and how the
    /// view stands (Begin), names the enemies about (Add), and takes Zoom and Slide after Step.
    ///   zoom    nobody about: Calm. A fight: the closest view, up to Fight (BossFight with a boss), with every enemy near you on the screen
    ///           and clear of the HUD (SideClear, TopClear, FootClear), never further out than the normal view (Wide). An enemy counts once
    ///           it's inside the normal view or just past it (Slack). It goes out at once and quickly (OutTime), and in only once there has been
    ///           room for FightWait seconds (CalmWait with nobody left), slowly (InTime), so it doesn't pump as enemies come and go.
    ///   slide   with a boss up, the view moves off you toward it (BossK of the way; between two bosses), never so far that you leave the
    ///           middle of the screen (YouAcross, YouDown of the way to its edge, the camera's own lean counted). A boss too far to be on
    ///           the screen with you isn't followed (ReachFade).
    ///   hand    the wheel takes over (Hand): your zoom holds for HandHold seconds, and for as long as it's calm.
    /// Lengths are arena units; "turned" is along the screen's own axes (x right, y down) however the camera is turned.
    public sealed class AutoCamera
    {
        public const float Calm = 1.5f, Fight = 1.3f, BossFight = 1.2f, Wide = 1f;
        public float Closer = 1f;  // times the first three: the 3D view's normal zoom is closer (CameraZoom.cs)
        public const float SideClear = 100f, TopClear = 120f, FootClear = 150f;  // screen units (the arena's at zoom 1)
        public const float Slack = 1.15f;
        public const float OutTime = 0.5f, InTime = 1f, SlideTime = 0.7f;
        public const float FightWait = 3f, CalmWait = 1.2f, InBand = 1.06f;  // (and only for this much more room)
        public const float HandHold = 5f;
        public const float BossK = 0.45f, YouAcross = 0.6f, YouDown = 0.5f, ReachFade = 1.3f;
        const float Jump = 200f;  // you moved this far in a frame: a teleport, the view cuts with you

        struct Foe
        {
            public V2 At;     // from you, turned
            public float R;
            public bool Boss;
        }

        /// The zoom to draw at, and how far the view's middle is off you (arena axes).
        public float Zoom { get; private set; } = Wide;
        public V2 Slide { get; private set; }
        /// The wheel has it.
        public bool ByHand { get; private set; }
        /// The closest view this frame's enemies leave room for.
        public float Fit { get; private set; } = Calm;

        readonly List<Foe> foes = new List<Foe>();
        V2 you, lo, hi, lean, toBoss, boxLo, boxHi;
        float ang, squash = 1f;
        bool held, hasYou, jumped;
        float goal = Wide, wait, handT, zoomV;
        V2 slideV;

        /// Start again at this zoom, looking at you (a new run, a view of its own, the setting switched on).
        public void Reset(float zoom)
        {
            Zoom = goal = zoom;
            Slide = slideV = V2.Zero;
            wait = handT = zoomV = 0f;
            ByHand = hasYou = false;
            foes.Clear();
        }

        /// The wheel turned: this zoom, until a fight goes on past HandHold.
        public void Hand(float zoom)
        {
            Zoom = goal = zoom;
            wait = zoomV = 0f;
            handT = HandHold;
            ByHand = true;
        }

        /// A new frame: you, the camera's turn, how much of a length up the screen still shows (1 from above, less tilted back), the box
        /// the view is held in (if any), and how far it already leans (turned, screen units).
        public void Begin(V2 at, float turn, float upSquash, bool hold, V2 boxFrom, V2 boxTo, V2 leaning)
        {
            jumped = hasYou && at.FartherThan(you, Jump);
            hasYou = true;
            you = at;
            ang = turn;
            squash = Math.Max(0.2f, upSquash);
            held = hold;
            lo = boxFrom;
            hi = boxTo;
            lean = leaning;
            foes.Clear();
        }

        /// An enemy about. (In a held view, one by the box's edge can't have room round it: it counts as that far in.)
        public void Add(V2 at, float radius, bool boss)
        {
            if (held)
            {
                float m = Math.Max(SideClear, FootClear) + radius;
                at = new V2(Within(at.X, lo.X + m, hi.X - m), Within(at.Y, lo.Y + m, hi.Y - m));
            }
            foes.Add(new Foe { At = (at - you).Rotated(ang), R = radius, Boss = boss });
        }

        public void Step(float dt)
        {
            LookAtBosses();
            Fit = FitNow(out bool fight);
            if (ByHand)
            {
                handT = Math.Max(0f, handT - dt);
                ByHand = handT > 0f || !fight;
            }
            if (!ByHand)
            {
                if (Fit < goal)
                {
                    goal = Fit;
                    wait = 0f;
                }
                else if (Fit > goal * InBand)
                {
                    wait += dt;
                    if (wait >= (fight ? FightWait : CalmWait))
                    {
                        goal = Fit;
                        wait = 0f;
                    }
                }
                else
                    wait = 0f;
                float x = (float)Math.Log(Zoom), g = (float)Math.Log(goal);  // (in equal steps of size, not of number)
                Ease(ref x, ref zoomV, g, g < x ? OutTime : InTime, dt);
                Zoom = Math.Max(Wide, (float)Math.Exp(x));
            }
            V2 want = SlideAt(Zoom).Rotated(-ang);
            if (jumped)
            {
                Slide = want;
                slideV = V2.Zero;
            }
            else
                EaseSlide(want, dt);
        }

        /// The setting is off, or the run is ending: the view comes back to you.
        public void Home(float dt)
        {
            if (Slide.IsZero)
                return;
            EaseSlide(V2.Zero, dt);
            if (Slide.LengthSq < 0.25f)
                Slide = slideV = V2.Zero;
        }

        /// The middle of a view that looks at `want` but stays in the box lo..hi, held along the screen's own axes: at a quarter turn no
        /// further than the box's edges, in between no further than its corners, so whatever stands in the box can be on the screen.
        /// Along an axis the screen covers whole, the box is centred.
        public static V2 Hold(V2 want, V2 lo, V2 hi, float ang, float zoom)
        {
            V2 mid = (lo + hi) * 0.5f, size = hi - lo;
            float c = Math.Abs((float)Math.Cos(ang)), s = Math.Abs((float)Math.Sin(ang));
            float across = Math.Max(0f, (c * size.X + s * size.Y - Game.Width / zoom) * 0.5f), down = Math.Max(0f, (s * size.X + c * size.Y - Game.Height / zoom) * 0.5f);
            V2 d = (want - mid).Rotated(ang);
            return mid + d.Clamp(new V2(-across, -down), new V2(across, down)).Rotated(-ang);
        }

        // --- The frame ------------------------------------------------------------------------------------------------

        float HalfAcross => Game.Width / 2f;
        float HalfDown => Game.Height / 2f / squash;

        /// Where the bosses are from you (turned): the middle of them, each counting less the further it is past where it could be on the
        /// screen with you.
        void LookAtBosses()
        {
            V2 sum = V2.Zero;
            float all = 0f, most = 0f;
            foreach (var f in foes)
            {
                if (!f.Boss)
                    continue;
                float across = HalfAcross * (1f + YouAcross) - SideClear, down = HalfDown * (1f + YouDown) - (f.At.Y < 0f ? TopClear : FootClear) / squash;
                float off = Math.Max(Math.Abs(f.At.X) / across, Math.Abs(f.At.Y) / down);
                float t = MathX.Clamp01((off - 1f) / (ReachFade - 1f)), k = 1f - t * t * (3f - 2f * t);
                sum += f.At * k;
                all += k;
                most = Math.Max(most, k);
            }
            toBoss = all > 0f ? sum * (most / all) : V2.Zero;
        }

        /// How far the view looks past you at this zoom (turned): toward the boss, with you kept in the middle of the screen.
        V2 SlideAt(float zoom) => new V2(
            Room(toBoss.X * BossK, lean.X / zoom, HalfAcross * YouAcross / zoom),
            Room(toBoss.Y * BossK, lean.Y / zoom, HalfDown * YouDown / zoom));

        /// As much of `s` as keeps it and the lean within `most` (never back the other way).
        static float Room(float s, float leaning, float most) =>
            s > 0f ? Math.Max(0f, Math.Min(s, most - leaning)) : s < 0f ? Math.Min(0f, Math.Max(s, -most - leaning)) : 0f;

        /// The view's middle at this zoom, from you (turned).
        V2 MiddleAt(float zoom)
        {
            V2 s = SlideAt(zoom);
            return held ? (Hold(you + s.Rotated(-ang), lo, hi, ang, zoom) - you).Rotated(ang) : s;
        }

        /// The closest zoom with everyone who counts on the screen.
        float FitNow(out bool fight)
        {
            V2 mid = MiddleAt(Wide);
            bool boss = false;
            fight = false;
            foreach (var f in foes)
            {
                if (Math.Abs(f.At.X - mid.X) - f.R > HalfAcross * Slack || Math.Abs(f.At.Y - mid.Y) - f.R > HalfDown * Slack)
                    continue;
                V2 a = f.At - new V2(f.R, f.R), b = f.At + new V2(f.R, f.R);
                boxLo = fight ? new V2(Math.Min(boxLo.X, a.X), Math.Min(boxLo.Y, a.Y)) : a;
                boxHi = fight ? new V2(Math.Max(boxHi.X, b.X), Math.Max(boxHi.Y, b.Y)) : b;
                fight = true;
                boss |= f.Boss;
            }
            if (!fight)
                return Calm * Closer;
            float near = (boss ? BossFight : Fight) * Closer, far = Wide;
            if (Fits(near))
                return near;
            for (int i = 0; i < 9; i++)
            {
                float z = (near + far) * 0.5f;
                if (Fits(z)) far = z; else near = z;
            }
            return far;
        }

        bool Fits(float zoom)
        {
            V2 m = MiddleAt(zoom);
            float across = (Game.Width / 2f - SideClear) / zoom, up = (Game.Height / 2f - TopClear) / (zoom * squash), down = (Game.Height / 2f - FootClear) / (zoom * squash);
            return boxHi.X - m.X <= across && m.X - boxLo.X <= across && m.Y - boxLo.Y <= up && boxHi.Y - m.Y <= down;
        }

        // --- Easing ---------------------------------------------------------------------------------------------------

        void EaseSlide(V2 want, float dt)
        {
            float x = Slide.X, y = Slide.Y, vx = slideV.X, vy = slideV.Y;
            Ease(ref x, ref vx, want.X, SlideTime, dt);
            Ease(ref y, ref vy, want.Y, SlideTime, dt);
            Slide = new V2(x, y);
            slideV = new V2(vx, vy);
        }

        /// A critically damped spring: starts and stops smoothly, about there after 2 x `time`, the same at any frame rate.
        static void Ease(ref float v, ref float speed, float to, float time, float dt)
        {
            float w = 2f / time, x = v - to, e = (float)Math.Exp(-w * dt), k = (speed + w * x) * dt;
            speed = (speed - w * k) * e;
            v = to + (x + k) * e;
        }

        static float Within(float v, float from, float to) => from > to ? (from + to) * 0.5f : Math.Max(from, Math.Min(to, v));
    }
}
