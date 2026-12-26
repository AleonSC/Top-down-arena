using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Heart Flail's physics (Docs/HeartFlail.md): a heavy heart on a chain of light links, pulled by the hand. It knows only
    /// places, circles and walls (what a hit does is HeartFlail.cs's), so tests run it alone. Arena px and seconds; z is up.
    ///   - the hand goes where the arm wants it for this move (HandGoal) and always leads the heart round; the haft turns after the chain;
    ///   - the arm drives the heart (Drive): it winds up, strikes, spins, or lets it hang. HfFeel is how heavy that is;
    ///   - the chain's links are solved all at once (SolveChain), so a heavy heart can't stretch it; links lie on bodies and walls;
    ///   - the heart knocks against bodies, shields, walls and the floor as one weight against another (HeartHits): it slows;
    ///   - a chain bent round a regular foe catches it (CatchCheck) till it's yanked in or slips.
    /// Each step gives what happened (Events). The host's rig decides the hits; every other screen runs its own for the look, led
    /// by the host's heart (Follow).
    public sealed class HeartFlailRig
    {
        /// How heavy the heart is: against a Grunt's 1, how hard the arm drives it (px/s2), the speeds it is driven up to (px/s).
        public struct Feel { public double Mass, Push, Swing, Smash, Spin, SpinUp, Wind; }
        public static readonly Feel HfFeel = new Feel { Mass = 3.2, Push = 9500, Swing = 1200, Smash = 1750, Spin = 1450, SpinUp = 1.5, Wind = 0.26 };

        public const byte Still = 0, Wind = 1, Strike = 2, After = 3, Stuck = 4, Coast = 5, Held = 6, Yanking = 7;  // Phase

        public enum What : byte
        {
            Whoosh,    // a strike sets off (Speed 1: a Smash)
            Spun,      // it starts to spin
            Hit,       // the heart struck foe Id
            Clang,     // a shield stopped it
            Wall,      // it struck a wall at At
            Slam,      // a Smash came down at At
            Loose,     // the throw left the hand
            Landed,    // the throw came down at At
            Reel,      // it starts back
            Caught,    // the chain has foe Id
            Yank,      // it's being pulled in
            Arrived,   // it's at your feet
            Slipped,   // it got loose
        }

        public struct Event { public What Kind; public byte Mode; public int Id; public V2 At, Dir; public float Z, Speed; }

        /// Someone in reach, kept while their timers run.
        public sealed class Foe
        {
            public int Id;
            public bool Heavy, Guarded;     // never caught, hardly moved; a shield is between it and the heart
            public float H, Cool, Clang, Free;
            internal bool Seen, Touch;
            internal int Move;              // the last swing that struck them (one swing strikes each once)
            internal double X, Y, Vx, Vy, R, Mass;
        }

        public struct Wall { public double X, Y, HW, HH, C, S, H; public bool Round; }

        public const int N = 14;                                    // links (the last is the heart's shackle)
        public const double HeartR = 12.5, RestL = 40, FullL = 84;   // the heart's size; the chain let out at rest and swinging
        const double G = 900, Ring = 8.74, Shackle = 19.1, LinkR = 1.6, LinkMass = 0.03, Tau = Math.PI * 2, Top = 2600;
        const int Rate = 960, Rounds = 4;                           // steps a second, passes over the chain in each
        public const float HoldToSpin = 0.2f, Buffer = 0.4f, ComboGap = 0.9f;
        public const float CaughtTime = 1.6f, YankTime = 0.4f, FreeTime = 0.7f, StuckTime = 0.6f;
        public const float GlanceTime = 0.9f;                       // a swing that glanced off a boss or a Heavy: until the next can start

        // What it's doing (Game.HfRest ...), how long for, and which way round
        public byte Mode, Phase;
        public float T;
        public int Side = 1, SpinDir = 1, Combo;
        public int HeldId;                                          // who the chain has (0: nobody)
        public float ThrowSpeed;                                    // how fast the last throw left the hand
        public double Long = 1;                                     // extra projectiles: more chain
        public Func<V2, V2, V2> LandAt;                             // where a throw from one spot to another comes down (walls)
        public readonly List<Event> Events = new List<Event>();

        // The player
        double px, py, aim;
        V2 throwAt;
        // The chain's points (x, y, z each: the hand's ring, the links, the heart), a step ago, and at the last tick's start (the screen draws between)
        public readonly double[] P = new double[(N + 1) * 3], Was = new double[(N + 1) * 3];
        readonly double[] q = new double[(N + 1) * 3];
        double vx, vy, vz;                                          // the heart's
        public double HandX, HandY, HandZ, RodX = 0.6, RodY = 0.3, RodZ = -0.7;
        public double Speed, Load;                                  // the heart's speed; how hard it pulls you (about 0-1)
        double ax, ay, az, len = RestL, seg, jar = 9, hold, queued, idle = 9, stuck, unlatch, sleep;
        int grip, move;
        bool was, fromSpin, placed, glanced;
        readonly List<Foe> foes = new List<Foe>();
        readonly List<Wall> walls = new List<Wall>();
        Foe held;
        readonly double[] w = new double[N + 1], cA = new double[N], cB = new double[N], cC = new double[N], cL = new double[N], cD = new double[N * 3];

        const int I = N * 3;

        public HeartFlailRig()
        {
            for (int j = 1; j < N; j++) w[j] = 1 / LinkMass;  // (the hand's end doesn't give)
            w[N] = 1 / HfFeel.Mass;
        }

        public V2 Heart => new V2((float)P[I], (float)P[I + 1]);
        public float HeartZ => (float)P[I + 2];
        public V2 Vel => new V2((float)vx, (float)vy);
        public V2 At => new V2((float)px, (float)py);
        public V2 AtWas;                                            // where the player was at the last tick's start
        /// 0-1: how near a full spin it is.
        public float Power => (float)Clamp(Speed / HfFeel.Spin, 0, 1);
        public bool Asleep => sleep > 0.4;
        public bool Placed => placed;
        /// The heart is thrown, rooted or on its way back.
        public static bool Out(byte mode) => mode == Game.HfFly || mode == Game.HfRoot || mode == Game.HfReel;

        static double Clamp(double x, double a, double b) => x < a ? a : x > b ? b : x;
        static double Lim(double x, double m) => x < -m ? -m : x > m ? m : x;
        static double Mix(double a, double b, double k) => a + (b - a) * k;
        static double Smooth(double x, double a, double b) { x = Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        static double WrapPi(double a) { a = (a + Math.PI) % Tau; return a < 0 ? a + Math.PI : a - Math.PI; }

        void Say(What kind, int id, double x, double y, double z, double speed, double dx = 0, double dy = 0) =>
            Events.Add(new Event { Kind = kind, Mode = Mode, Id = id, At = new V2((float)x, (float)y), Z = (float)z, Speed = (float)speed, Dir = new V2((float)dx, (float)dy) });

        public void Go(byte mode, byte phase = Still) { Mode = mode; Phase = phase; T = 0f; sleep = 0; }

        /// Hanging at the player's side, still.
        public void Reset(V2 at, float aimAt)
        {
            px = at.X; py = at.Y; aim = aimAt;
            Go(Game.HfRest);
            vx = vy = vz = Speed = Load = 0; len = RestL; jar = idle = 9; hold = queued = stuck = unlatch = 0;
            was = false; Combo = 0; held = null; HeldId = 0; grip = 0; placed = true;
            foes.Clear(); walls.Clear(); Events.Clear();
            Local(7, 9.5, 15, out HandX, out HandY, out HandZ);
            RodX = 0.6; RodY = 0.3; RodZ = -0.7;
            Anchor();
            double a = aim + 2.05, hx = px + Math.Cos(a) * 27, hy = py + Math.Sin(a) * 27;
            for (int i = 0; i <= N; i++)
            {
                double k = i / (double)N;
                P[i * 3] = q[i * 3] = Mix(ax, hx, k); P[i * 3 + 1] = q[i * 3 + 1] = Mix(ay, hy, k); P[i * 3 + 2] = q[i * 3 + 2] = Mix(az, HeartR, k);
            }
            Array.Copy(P, Was, P.Length);
            AtWas = at;
        }

        // --- What's round it (each tick, before Step) -------------------------------------------------

        public void BeginFoes() { foreach (var f in foes) f.Seen = false; walls.Clear(); }

        public void AddFoe(int id, V2 at, float r, float h, float mass, bool heavy, bool guarded, float dt)
        {
            Foe f = null;
            foreach (var o in foes)
                if (o.Id == id) { f = o; break; }
            if (f == null)
            {
                f = new Foe { Id = id, X = at.X, Y = at.Y };
                foes.Add(f);
            }
            double slow = Math.Exp(-13 * dt);
            // (how it really moved, or the knock it was just given)
            double mx = Lim((at.X - f.X) / dt, 900), my = Lim((at.Y - f.Y) / dt, 900);
            f.Vx = Mix(f.Vx * slow, mx, 0.4); f.Vy = Mix(f.Vy * slow, my, 0.4);
            f.X = at.X; f.Y = at.Y; f.R = r; f.H = h; f.Mass = mass; f.Heavy = heavy; f.Guarded = guarded; f.Seen = true;
        }

        public void AddWall(Wall wall) => walls.Add(wall);

        /// Where foe `id` is on this screen; false: it isn't near.
        public Foe FoeOf(int id)
        {
            foreach (var f in foes)
                if (f.Id == id && f.Seen) return f;
            return null;
        }

        void EndFoes(float dt)
        {
            for (int i = foes.Count - 1; i >= 0; i--)
            {
                var f = foes[i];
                f.Cool = Math.Max(0f, f.Cool - dt); f.Clang = Math.Max(0f, f.Clang - dt); f.Free = Math.Max(0f, f.Free - dt);
                if (!f.Seen && f.Cool <= 0f && f.Free <= 0f)
                    foes.RemoveAt(i);
            }
            if (held != null && !held.Seen)
                LetGo(false);  // (it died, or was carried off)
        }

        // --- The trigger ------------------------------------------------------------------------------

        /// Each tick: a press winds up a Swing (every third a Smash), holding it on turns that into the Spin; while the chain has someone it yanks them.
        public void Trigger(float dt, bool fire)
        {
            bool press = fire && !was;
            was = fire;
            hold = fire ? hold + dt : 0;
            idle = Mode == Game.HfRest ? idle + dt : 0;
            queued = Math.Max(0, queued - dt);
            if (Out(Mode))
            {
                queued = 0;
                return;
            }
            if (Mode == Game.HfCaught)
            {
                if (press || (hold > HoldToSpin && T > 0.3f))
                    Yank();
                return;
            }
            if (press)
                queued = Buffer;
            if (!fire && Mode == Game.HfSpin)
                Go(Game.HfRest, Coast);
            bool ready = Mode == Game.HfRest || (Mode == Game.HfSwing && Phase == After && !(glanced && T < GlanceTime)) || (Mode == Game.HfSmash && Phase == Stuck && T > 0.16f);
            if (fire && hold > HoldToSpin && (ready || (Phase == Wind && Mode != Game.HfSpin)))
            {
                queued = 0;
                StartSpin();
            }
            else if (queued > 0 && ready)
            {
                queued = 0;
                StartSwing();
            }
        }

        double Rel() => WrapPi(Math.Atan2(P[I + 1] - py, P[I] - px) - aim);
        double Turning() => (P[I] - px) * vy - (P[I + 1] - py) * vx;

        void StartSwing()
        {
            if (idle > ComboGap)
                Combo = 0;
            move++;
            glanced = false;
            if (Combo == 2)
            {
                Combo = 0;
                Go(Game.HfSmash, Wind);
            }
            else
            {
                double rel = Rel();
                Side = Math.Abs(rel) < 0.45 ? -Side : rel > 0 ? -1 : 1;
                Combo++;
                Go(Game.HfSwing, Wind);
            }
        }

        void StartSpin()
        {
            double c = Turning();
            SpinDir = Math.Abs(c) > 4000 ? Math.Sign(c) : -Side;
            Combo = 0;
            Go(Game.HfSpin);
            Say(What.Spun, 0, P[I], P[I + 1], P[I + 2], 0);
        }

        /// Throw the heart at `at`: it goes round till it points there, then it's let go (sooner and faster out of a spin).
        public bool Throw(V2 at)
        {
            if (Out(Mode))
                return false;
            if (Mode == Game.HfCaught)
                LetGo(false);
            throwAt = at;
            fromSpin = Mode == Game.HfSpin && Speed > 600;
            if (Mode != Game.HfSpin)
            {
                double c = Turning();
                SpinDir = Math.Abs(c) > 6000 ? Math.Sign(c) : 1;
            }
            Combo = 0; queued = 0;
            Go(Game.HfFly, Wind);
            return true;
        }

        /// A rooted heart starts back.
        public void ReelIn()
        {
            if (Mode != Game.HfRoot)
                return;
            Go(Game.HfReel);
            Say(What.Reel, 0, P[I], P[I + 1], P[I + 2], 0);
        }

        void Yank()
        {
            if (Phase == Yanking || held == null)
                return;
            Phase = Yanking;
            T = 0f;
            queued = 0;
            Say(What.Yank, held.Id, held.X, held.Y, 20, 0);
        }

        // --- The hand ---------------------------------------------------------------------------------

        /// A spot `f` px ahead of the player, `r` to their right, `z` up.
        void Local(double f, double r, double z, out double x, out double y, out double zz)
        {
            double c = Math.Cos(aim), s = Math.Sin(aim);
            x = px + c * f - s * r; y = py + s * f + c * r; zz = z;
        }

        /// Where the arm wants the hand, from where the heart is.
        void HandGoal(out double x, out double y, out double z)
        {
            double rel = Rel(), a;
            switch (Mode)
            {
                case Game.HfSwing:
                    a = Clamp(rel + Side * (Phase == Wind ? -0.35 : 0.65), -1.45, 2.1);
                    Local(Math.Cos(a) * 18, Math.Sin(a) * 18 + 2.5, Mix(21, 32, Smooth(Math.Abs(rel), 1.0, 1.9)), out x, out y, out z);
                    return;
                case Game.HfSmash:
                {
                    if (Phase == Wind) { Local(-4, 9, 37, out x, out y, out z); return; }
                    if (Phase == Stuck) { Local(16, 5, 19, out x, out y, out z); return; }
                    double u = (P[I] - px) * Math.Cos(aim) + (P[I + 1] - py) * Math.Sin(aim), e = Math.Atan2(P[I + 2] - 40, u) - 0.5;
                    Local(Clamp(Math.Cos(e) * 15, -6, 18), 6, Clamp(36 + Math.Sin(e) * 9, 24, 45), out x, out y, out z);
                    return;
                }
                case Game.HfFly:
                    if (Phase != Wind) { Local(19, 4, 25, out x, out y, out z); return; }
                    goto case Game.HfSpin;
                case Game.HfSpin:
                    a = rel + SpinDir * 0.8;
                    Local(3 + Math.Cos(a) * 10, 4 + Math.Sin(a) * 10, 34, out x, out y, out z);
                    return;
                case Game.HfRoot: Local(13, 5, 21, out x, out y, out z); return;
                case Game.HfReel: Local(8 + 9 * (0.5 + 0.5 * Math.Sin(T * 22)), 7, 21, out x, out y, out z); return;
                case Game.HfCaught:
                    if (Phase == Yanking) Local(-3, 11, 22, out x, out y, out z);
                    else Local(15, 7, 22, out x, out y, out z);
                    return;
                default: Local(7, 9.5, 15, out x, out y, out z); return;
            }
        }

        void Anchor() { ax = HandX + RodX * Ring; ay = HandY + RodY * Ring; az = HandZ + RodZ * Ring; }

        void MoveHand(double h)
        {
            double gx, gy, gz;
            HandGoal(out gx, out gy, out gz);
            bool rest = Mode == Game.HfRest;
            double k = 1 - Math.Exp(-(rest ? 14 : 34) * h);
            HandX += (gx - HandX) * k; HandY += (gy - HandY) * k; HandZ += (gz - HandZ) * k;
            // the haft turns after the chain that pulls it, held a little up
            double dx = P[6] - HandX, dy = P[7] - HandY, dz = P[8] - HandZ, d = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9;
            dx /= d; dy /= d; dz = dz / d + (rest ? 0.1 : 0.45);
            double e = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9, j = 1 - Math.Exp(-22 * h);
            RodX += (dx / e - RodX) * j; RodY += (dy / e - RodY) * j; RodZ += (dz / e - RodZ) * j;
            double m = Math.Sqrt(RodX * RodX + RodY * RodY + RodZ * RodZ) + 1e-9;
            RodX /= m; RodY /= m; RodZ /= m;
            Anchor();
        }

        // --- The arm ----------------------------------------------------------------------------------

        double Arm() => jar < 0.14 ? (Mode == Game.HfSpin ? 1 : 0.3) : 1;  // (a hit jars the arm: for a moment it can't push the heart back up to speed)

        double Lift(double to, double most) => Lim((to - P[I + 2]) * 420 - vz * 34, most) + G;

        /// What the arm puts into the heart, as an acceleration.
        void Drive(double h, out double gx, out double gy, out double gz)
        {
            var F = HfFeel;
            double X = P[I] - px, Y = P[I + 1] - py, r = Math.Sqrt(X * X + Y * Y) + 1e-9, rel = WrapPi(Math.Atan2(Y, X) - aim);
            double nx = X / r, ny = Y / r, tx = -ny, ty = nx, vt = vx * tx + vy * ty, vr = vx * nx + vy * ny;
            double at = 0, ar = 0, up = 0, fx = 0, fy = 0;  // round you, out from you, up; and along the arena
            switch (Mode)
            {
                case Game.HfSwing:
                {
                    int d = Side;
                    double on = d * rel;  // how far through it is: 0 straight ahead
                    if (Phase == Wind)
                    {
                        if ((on < -1.25 && T > F.Wind * 0.6) || T > F.Wind * 2.2)
                        {
                            Phase = Strike; T = 0f;
                            Say(What.Whoosh, 0, P[I], P[I + 1], P[I + 2], 0);
                        }
                        else
                        {
                            double to = -1.75 - on;
                            if (to > Math.PI) to -= Tau;
                            at = Lim(d * to * r * 150 - vt * 16, F.Push); ar = Lim((62 * Long - r) * 160 - vr * 18, F.Push * 0.6); up = Lift(30, F.Push * 0.6);
                        }
                    }
                    if (Phase == Strike)
                    {
                        if (on > 0.95 && on < 2.6) { Phase = After; T = 0f; }
                        else if (grip >= 2) { if (T > 0.75f) { Phase = After; T = 0f; } }  // (the chain has caught on something: the whip does the rest)
                        else
                        {
                            at = Lim((d * F.Swing - vt) * 45, F.Push * Arm()); ar = Lim((104 * Long - r) * 60 - vr * 6, F.Push * 0.3);
                            up = Lift(Mix(17, 30, Smooth(Math.Abs(rel), 0.5, 1.7)), F.Push * 0.5);
                            if (T > 0.8f) { Phase = After; T = 0f; }
                        }
                    }
                    else if (Phase == After)
                    {
                        if (grip < 2) { at = -vt * 2.2; up = Lift(26, 9000) * (1 - Smooth(T, 0.12, 0.3)); }
                        if (T > (glanced ? GlanceTime : 0.3f)) Go(Game.HfRest, Coast);
                    }
                    break;
                }
                case Game.HfSmash:
                {
                    double c = Math.Cos(aim), s = Math.Sin(aim), u = X * c + Y * s, ww = -X * s + Y * c, vu = vx * c + vy * s, vw = -vx * s + vy * c;
                    if (Phase == Wind)
                    {
                        double to = Math.PI - Math.Abs(rel);
                        int sg = rel >= 0 ? 1 : -1;
                        if ((to < 0.5 && T > F.Wind * 0.8) || T > F.Wind * 2.6)
                        {
                            Phase = Strike; T = 0f;
                            Say(What.Whoosh, 0, P[I], P[I + 1], P[I + 2], 1);
                        }
                        else
                        {
                            at = Lim(sg * to * r * 150 - vt * 15, F.Push * 1.2); ar = Lim((58 - r) * 160 - vr * 18, F.Push * 0.6); up = Lift(20, F.Push * 0.6);
                        }
                    }
                    if (Phase == Strike)
                    {
                        double e = Math.Atan2(P[I + 2] - 42, u), tu = Math.Sin(e), tz = -Math.Cos(e), k = Lim((F.Smash - (vu * tu + vz * tz)) * 45, F.Push * 1.35), aw = Lim(-ww * 260 - vw * 26, F.Push);
                        fx = tu * k * c - aw * s; fy = tu * k * s + aw * c; up = tz * k;
                        if (T > 1f) Go(Game.HfRest, Coast);
                    }
                    else if (Phase == Stuck)
                    {
                        fx = -vx * 30; fy = -vy * 30;
                        if (T > 0.3f) Go(Game.HfRest, Coast);
                    }
                    break;
                }
                case Game.HfFly:
                    if (Phase == Wind) goto case Game.HfSpin;
                    break;
                case Game.HfSpin:
                {
                    bool quick = Mode == Game.HfFly && !fromSpin;
                    double top = quick ? 820 : F.Spin;
                    if (grip < 2)
                    {
                        at = Lim((SpinDir * top - vt) * 30, top / (quick ? 0.2 : F.SpinUp) * Arm());
                        up = quick ? Lift(32, 9000) : -vz * 7;
                    }
                    break;
                }
                case Game.HfRest:
                {
                    double k = Phase == Coast ? 3.2 : 1.2;
                    fx = -vx * k; fy = -vy * k;
                    if (Phase != Coast)  // (drawn in beside and behind you, slowly: its weight still drags)
                    {
                        double sx = px + Math.Cos(aim + 2.05) * 27 - P[I], sy = py + Math.Sin(aim + 2.05) * 27 - P[I + 1], l = Math.Sqrt(sx * sx + sy * sy) + 1e-9, m = Math.Min(l * 160, 2600);
                        fx += sx / l * m - vx * 9; fy += sy / l * m - vy * 9;
                    }
                    else if (T > 0.7f || Speed < 120)
                        Phase = Still;
                    break;
                }
            }
            gx = fx + tx * at + nx * ar; gy = fy + ty * at + ny * ar; gz = up;
        }

        // --- The chain --------------------------------------------------------------------------------

        /// Every link's length solved at once (a line of equations, each with its neighbours); only a taut link pulls.
        void SolveChain()
        {
            var p = P;
            for (int j = 0; j < N; j++)
            {
                int a = j * 3;
                double x = p[a + 3] - p[a], y = p[a + 4] - p[a + 1], z = p[a + 5] - p[a + 2], l = Math.Sqrt(x * x + y * y + z * z) + 1e-9, n = 1 / l;
                cD[a] = x * n; cD[a + 1] = y * n; cD[a + 2] = z * n;
                cC[j] = l - (j == N - 1 ? Shackle : seg);
            }
            for (int j = 0; j < N; j++)
            {
                if (cC[j] <= 0) { cA[j] = 1; cB[j] = 0; cL[j] = 0; continue; }
                int a = j * 3;
                double d = w[j] + w[j + 1] + 1e-7, r = cC[j];
                if (j > 0 && cC[j - 1] > 0)
                {
                    double off = -w[j] * (cD[a] * cD[a - 3] + cD[a + 1] * cD[a - 2] + cD[a + 2] * cD[a - 1]);
                    d -= off * cB[j - 1]; r -= off * cL[j - 1];
                }
                double next = j < N - 1 && cC[j + 1] > 0 ? -w[j + 1] * (cD[a] * cD[a + 3] + cD[a + 1] * cD[a + 4] + cD[a + 2] * cD[a + 5]) : 0;
                cA[j] = d; cB[j] = next / d; cL[j] = r / d;
            }
            for (int j = N - 2; j >= 0; j--)
                if (cC[j] > 0)
                    cL[j] -= cB[j] * cL[j + 1];
            for (int j = 0; j < N; j++)
            {
                double l = cL[j];
                if (l <= 0)
                    continue;
                int a = j * 3;
                double m = l * w[j], o = l * w[j + 1];
                p[a] += cD[a] * m; p[a + 1] += cD[a + 1] * m; p[a + 2] += cD[a + 2] * m;
                p[a + 3] -= cD[a] * o; p[a + 4] -= cD[a + 1] * o; p[a + 5] -= cD[a + 2] * o;
            }
        }

        void Drag(int a, double m) { q[a] += (P[a] - q[a]) * m; q[a + 1] += (P[a + 1] - q[a + 1]) * m; q[a + 2] += (P[a + 2] - q[a + 2]) * m; }

        /// Push one link out of the floor, the walls and the foes it may lie on; how many of them it leans on.
        int LinkHits(int i, bool onWalls, bool onFoes)
        {
            var p = P;
            int a = i * 3, on = 0;
            if (p[a + 2] < LinkR) { p[a + 2] = LinkR; q[a] += (p[a] - q[a]) * 0.12; q[a + 1] += (p[a + 1] - q[a + 1]) * 0.12; }
            if (onWalls)
                for (int k = 0; k < walls.Count; k++)
                    if (OutOf(walls[k], a, LinkR, out _, out _)) { Drag(a, 0.35); on = 1; }
            if (!onFoes)
                return on;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (!f.Seen || f.Heavy || f.Free > 0f)
                    continue;
                double x = p[a] - f.X, y = p[a + 1] - f.Y, r = f.R + LinkR, d2 = x * x + y * y;
                if (d2 >= r * r || p[a + 2] > f.H)
                    continue;
                double d = Math.Sqrt(d2) + 1e-9, m = (r - d) / d;
                p[a] += x * m; p[a + 1] += y * m;
                Drag(a, 0.55);
                on = 1; f.Touch = true;
            }
            return on;
        }

        /// Point `a` pushed out of a wall by the nearest side, if it's in it; the way out.
        bool OutOf(in Wall wall, int a, double r, out double nx, out double ny)
        {
            nx = ny = 0;
            if (P[a + 2] > wall.H + r)
                return false;
            double x = P[a] - wall.X, y = P[a + 1] - wall.Y;
            if (wall.Round)
            {
                double d2 = x * x + y * y, R = wall.HW + r;
                if (d2 >= R * R)
                    return false;
                double d = Math.Sqrt(d2) + 1e-9;
                nx = x / d; ny = y / d;
                P[a] = wall.X + nx * R; P[a + 1] = wall.Y + ny * R;
                return true;
            }
            double u = x * wall.C + y * wall.S, v = -x * wall.S + y * wall.C, eu = wall.HW + r, ev = wall.HH + r;
            if (Math.Abs(u) >= eu || Math.Abs(v) >= ev)
                return false;
            if (eu - Math.Abs(u) < ev - Math.Abs(v)) { double s = u < 0 ? -1 : 1; nx = s * wall.C; ny = s * wall.S; u = s * eu; }
            else { double s = v < 0 ? -1 : 1; nx = -s * wall.S; ny = s * wall.C; v = s * ev; }
            P[a] = wall.X + u * wall.C - v * wall.S; P[a + 1] = wall.Y + u * wall.S + v * wall.C;
            return true;
        }

        // --- The heart against things -----------------------------------------------------------------

        void HeartHits(double h, bool onWalls)
        {
            var p = P;
            bool smashing = Mode == Game.HfSmash && Phase == Strike, flying = Mode == Game.HfFly && Phase != Wind;
            if (p[I + 2] < HeartR)
            {
                double was_ = vz;
                p[I + 2] = q[I + 2] = HeartR;
                if (smashing && (was_ < -260 || T > 0.1f)) { Land(What.Slam, Game.HfSmash, Stuck); return; }
                if (flying && T > 0.05f) { Land(What.Landed, Game.HfRoot, Still); return; }
                if (vz < 0) vz = vz < -200 ? -vz * 0.22 : 0;
                double v = Math.Sqrt(vx * vx + vy * vy) + 1e-9, g = 1 - Math.Min(1, (Mode == Game.HfReel ? 0.5 : 1.0) * G * h / v * (Mode == Game.HfSpin ? 0.35 : 1));
                vx *= g; vy *= g;
            }
            if (onWalls)
                for (int k = 0; k < walls.Count; k++)
                {
                    double nx, ny, x0 = p[I], y0 = p[I + 1];
                    if (!OutOf(walls[k], I, HeartR, out nx, out ny))
                        continue;
                    q[I] += p[I] - x0; q[I + 1] += p[I + 1] - y0;
                    Bounce(nx, ny);
                }
            if (Mode == Game.HfRoot || Mode == Game.HfReel || smashing)
                return;  // (a Smash comes down through whoever is under it: its landing hits them)
            double wh = 1 / HfFeel.Mass;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (!f.Seen || f.Free > 0.35f || f == held)
                    continue;
                bool shield = f.Guarded;
                double r = f.R + (shield ? 9 : 0), R = HeartR + r, x = p[I] - f.X, y = p[I + 1] - f.Y, z = p[I + 2] - Clamp(p[I + 2], Math.Min(f.R, f.H * 0.5), Math.Max(f.H * 0.5, f.H - f.R));
                double d2 = x * x + y * y + z * z;
                if (d2 >= R * R)
                    continue;
                double d = Math.Sqrt(d2) + 1e-9, nx = x / d, ny = y / d, nz = z / d, rx = vx - f.Vx, ry = vy - f.Vy, vn = rx * nx + ry * ny + vz * nz, hit = Math.Sqrt(rx * rx + ry * ry + vz * vz);
                if (flying)  // (a throw goes on through whoever is in its way)
                {
                    if (f.Cool <= 0f) Struck(f, hit, 0.6f);
                    continue;
                }
                double M = shield ? f.Mass * 2.5 : f.Mass;
                if (shield && vn < -160 && f.Clang <= 0f)
                {
                    f.Clang = 0.3f; jar = 0;
                    Say(What.Clang, f.Id, p[I] - nx * 12, p[I + 1] - ny * 12, p[I + 2], -vn, -nx, -ny);
                    if (Mode == Game.HfSwing && Phase == Strike && vn < -350) { Phase = After; T = 0f; }  // (thrown back: that swing is over)
                }
                else if (!shield && f.Cool <= 0f && hit > 170 && vn < 0 && !(Mode == Game.HfSwing && f.Move == move))
                {
                    Struck(f, hit, Mode == Game.HfSpin ? 0.4f : 0.3f);
                    if (Mode == Game.HfSwing) f.Move = move;
                    if (f.Heavy && Mode == Game.HfSwing && Phase == Strike) { Phase = After; T = 0f; glanced = true; }  // (it glances off: that swing is over)
                    else if (f.Heavy && Mode == Game.HfSpin) SpinDir = -SpinDir;  // (and a spin comes back round the other way)
                }
                double push = R - d;
                p[I] += nx * push * 0.7; p[I + 1] += ny * push * 0.7; p[I + 2] += nz * push * 0.7;
                q[I] += nx * push * 0.7; q[I + 1] += ny * push * 0.7; q[I + 2] += nz * push * 0.7;
                if (vn < 0)
                {
                    double j = -(shield || f.Heavy ? 1.5 : Mode == Game.HfSpin ? 1.15 : 1.3) * vn / (wh + (Mode == Game.HfSpin && !f.Heavy ? 3 : 1) / M);
                    vx += nx * j * wh; vy += ny * j * wh; vz += nz * j * wh;
                    f.Vx -= nx * j / M; f.Vy -= ny * j / M;
                }
            }
        }

        /// The heart thrown back off a wall whose way out is (nx, ny).
        void Bounce(double nx, double ny)
        {
            double vn = vx * nx + vy * ny;
            if (vn >= 0)
                return;
            vx -= nx * 1.4 * vn; vy -= ny * 1.4 * vn;
            if (vn < -250)
            {
                jar = 0;
                Say(What.Wall, 0, P[I] - nx * HeartR, P[I + 1] - ny * HeartR, P[I + 2], -vn, nx, ny);
            }
        }

        void Struck(Foe f, double hit, float cool)
        {
            jar = 0;
            f.Cool = cool;
            double l = Math.Sqrt(vx * vx + vy * vy) + 1e-9;
            Say(What.Hit, f.Id, f.X, f.Y, P[I + 2], hit, vx / l, vy / l);
        }

        void Land(What kind, byte mode, byte phase)
        {
            double speed = Speed;
            Go(mode, phase);
            vx = vy = vz = 0;
            q[I] = P[I]; q[I + 1] = P[I + 1]; q[I + 2] = P[I + 2];
            Say(kind, 0, P[I], P[I + 1], P[I + 2], speed);
        }

        /// Let go of it: a flight to where it was thrown, timed to come down there.
        void Release()
        {
            V2 from = Heart, to = LandAt != null ? LandAt(from, throwAt) : throwAt;
            double dx = to.X - P[I], dy = to.Y - P[I + 1], d = Math.Sqrt(dx * dx + dy * dy) + 1e-9, sp = Math.Max(700, Speed), t = Clamp(d / sp, 0.1, 0.7);
            ThrowSpeed = (float)sp;
            vx = dx / t; vy = dy / t; vz = (HeartR - P[I + 2]) / t + G * t / 2;
            Go(Game.HfFly, Strike);
            Say(What.Loose, 0, P[I], P[I + 1], P[I + 2], sp);
        }

        // --- A tick -----------------------------------------------------------------------------------

        /// `dt` seconds with the player at `at` aiming at `aimAt`; `scale`: how much faster than usual they swing (fire rate).
        public void Step(float dt, V2 at, float aimAt, float scale = 1f)
        {
            Array.Copy(P, Was, P.Length);
            AtWas = At;
            double mx = at.X - px, my = at.Y - py;
            if (!placed || mx * mx + my * my > 200 * 200)
            {
                Reset(at, aimAt);
                return;
            }
            EndFoes(dt);
            // hanging still by someone standing still: nothing to work out
            if (Mode == Game.HfRest && Phase == Still && Speed < 14 && mx * mx + my * my < 0.0004 && Math.Abs(WrapPi(aimAt - aim)) < 0.004)
                sleep += dt;
            else
                sleep = 0;
            aim = aimAt;
            if (Asleep)
            {
                px = at.X; py = at.Y; Load = 0;
                return;
            }
            if (Out(Mode) && Phase != Wind)
                scale = 1f;
            double span = dt * scale;
            int n = Math.Max(1, (int)Math.Ceiling(span * Rate - 0.001));
            double h = span / n;
            bool caught = Mode == Game.HfCaught;
            for (int i = 0; i < n; i++)
            {
                px += mx / n; py += my / n;
                Sub(h, (float)(dt / n));
            }
            px = at.X; py = at.Y;
            if (caught && held == null && Mode == Game.HfCaught)
                Go(Game.HfRest, Coast);
        }

        void Sub(double h, float real)
        {
            T += (float)h; jar += h; unlatch = Math.Max(0, unlatch - h);
            var p = P;
            bool thrown = Out(Mode) && Phase != Wind, onWalls = !thrown && unlatch <= 0;
            double ox = p[I] - ax, oy = p[I + 1] - ay, oz = p[I + 2] - az, reach = Math.Sqrt(ox * ox + oy * oy + oz * oz), full = FullL * Long;
            if (thrown && Mode == Game.HfFly) len = Math.Max(len, reach * 1.02 + 6);
            else if (Mode == Game.HfRoot) len = Math.Max(full, Math.Min(len, reach * 1.05 + 4));
            else if (Mode == Game.HfReel) len = Math.Max(RestL + 10, len - (500 + 1100 * Smooth(T, 0, 0.25)) * h);
            else len += Clamp((Mode == Game.HfRest ? RestL : full) - len, -190 * h, 700 * h);
            seg = Math.Max(1, (len - Shackle) / (N - 1));
            w[N] = thrown && Mode != Game.HfReel ? 0 : 1 / HfFeel.Mass;  // (nothing holds a thrown heart back)
            MoveHand(h);
            double gx, gy, gz;
            Drive(h, out gx, out gy, out gz);
            // the links fall and drag on the air; the heart is driven
            double keep = Math.Exp(-3.5 * h), fall = G * h * h;
            for (int j = 1; j < N; j++)
            {
                int b = j * 3;
                double x = p[b], y = p[b + 1], z = p[b + 2];
                p[b] += (x - q[b]) * keep; p[b + 1] += (y - q[b + 1]) * keep; p[b + 2] += (z - q[b + 2]) * keep - fall;
                q[b] = x; q[b + 1] = y; q[b + 2] = z;
            }
            vx += gx * h; vy += gy * h; vz += (gz - G) * h;
            HeartHits(h, onWalls);
            q[I] = p[I]; q[I + 1] = p[I + 1]; q[I + 2] = p[I + 2];
            p[I] += vx * h; p[I + 1] += vy * h; p[I + 2] += vz * h;
            p[0] = q[0] = ax; p[1] = q[1] = ay; p[2] = q[2] = az;
            for (int k = 0; k < foes.Count; k++) foes[k].Touch = false;
            bool onFoes = unlatch <= 0 && !Out(Mode) && Mode != Game.HfSmash;
            grip = 0;
            for (int it = 0; it < Rounds; it++)
            {
                SolveChain();
                grip = 0;
                for (int j = 1; j < N; j++) grip += LinkHits(j, onWalls && Mode != Game.HfSmash, onFoes);
            }
            SolveChain();
            vx = (p[I] - q[I]) / h; vy = (p[I + 1] - q[I + 1]) / h; vz = (p[I + 2] - q[I + 2]) / h;
            double s = Math.Sqrt(vx * vx + vy * vy + vz * vz);
            if (s > Top) { double m = Top / s; vx *= m; vy *= m; vz *= m; s = Top; }
            Speed = s;
            double fx = p[I] - px, fy = p[I + 1] - py, far = Math.Sqrt(fx * fx + fy * fy) + 1e-9;
            Load += (s * s / Math.Max(1, far) * HfFeel.Mass / 26000 - Load) * Math.Min(1, h * 14);
            if (Mode == Game.HfRest && far < 21)  // (at rest it doesn't lie inside you)
            {
                double k = (21 - far) / far * 0.2;
                p[I] += fx * k; p[I + 1] += fy * k; q[I] += fx * k; q[I + 1] += fy * k;
            }
            if (Mode == Game.HfFly && Phase == Wind)
            {
                double dx = throwAt.X - p[I], dy = throwAt.Y - p[I + 1], d = Math.Sqrt(dx * dx + dy * dy) + 1e-9, v = Math.Sqrt(vx * vx + vy * vy) + 1e-9;
                if (((vx * dx + vy * dy) / (d * v) > 0.975 && v > (fromSpin ? 500 : 620)) || T > 1.1f)
                    Release();
            }
            else if (Mode == Game.HfFly && T > 1.2f)
                Land(What.Landed, Game.HfRoot, Still);
            else if (Mode == Game.HfReel && (reach < 58 || T > 1.6f))
                Go(Game.HfRest, Coast);
            CatchCheck(h);
            // caught behind something for too long: let it through
            stuck = Mode == Game.HfRest && reach > len + 14 ? stuck + h : 0;
            if (stuck > StuckTime) { unlatch = 0.8; stuck = 0; }
        }

        // --- The chain round someone ------------------------------------------------------------------

        /// Holding someone; or the chain bent about half a turn round a regular foe, which catches it.
        void CatchCheck(double h)
        {
            var p = P;
            if (held != null)
            {
                var f = held;
                double x = p[I] - f.X, y = p[I + 1] - f.Y, d = Math.Sqrt(x * x + y * y) + 1e-9, r = f.R + HeartR * 0.8, k = (d - r) * 900 / d;
                vx += (-x * k - (vx - f.Vx) * 30) * h; vy += (-y * k - (vy - f.Vy) * 30) * h; vz += ((17 - p[I + 2]) * 500 - vz * 30 + G) * h;
                if (Mode != Game.HfCaught) { LetGo(false); return; }
                if (Phase == Yanking)
                {
                    double ex = px - f.X, ey = py - f.Y;
                    if (ex * ex + ey * ey < 48 * 48 || T > YankTime)
                        LetGo(true);
                }
                else if (T > CaughtTime || (px - f.X) * (px - f.X) + (py - f.Y) * (py - f.Y) > (FullL * Long + 60) * (FullL * Long + 60))
                    LetGo(false);
                return;
            }
            if (grip < 2 || !((Mode == Game.HfSwing && Phase != Wind) || Mode == Game.HfSpin))
                return;
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (!f.Touch || f.Heavy || f.Free > 0f)
                    continue;
                double turn = 0, near = f.R + 9;
                for (int j = 1; j < N; j++)  // (how far the chain bends where it lies against them)
                {
                    int a = j * 3;
                    double x = p[a] - f.X, y = p[a + 1] - f.Y;
                    if (x * x + y * y > near * near)
                        continue;
                    double x0 = p[a] - p[a - 3], y0 = p[a + 1] - p[a - 2], x1 = p[a + 3] - p[a], y1 = p[a + 4] - p[a + 1];
                    turn += Math.Atan2(x0 * y1 - y0 * x1, x0 * x1 + y0 * y1);
                }
                double hx = p[I] - f.X, hy = p[I + 1] - f.Y, on = HeartR + f.R + 6;
                if (Math.Abs(turn) <= (hx * hx + hy * hy < on * on ? 1.6 : 2.5))
                    continue;
                Hold(f);
                Say(What.Caught, f.Id, f.X, f.Y, 20, Speed);
                return;
            }
        }

        void Hold(Foe f)
        {
            held = f; HeldId = f.Id; f.Cool = 0.3f; f.Free = 0f; Combo = 0; queued = 0;
            Go(Game.HfCaught, Held);
        }

        void LetGo(bool arrived)
        {
            var f = held;
            held = null; HeldId = 0;
            if (f == null)
                return;
            f.Free = FreeTime; f.Cool = 0.3f;
            Say(arrived ? What.Arrived : What.Slipped, f.Id, f.X, f.Y, 20, 900, px - f.X, py - f.Y);
            if (Mode == Game.HfCaught)
                Go(Game.HfRest, Coast);
        }

        // --- Another screen's ---------------------------------------------------------------------------

        /// The move the host has it in (every other screen): taken over as it is.
        public void Adopt(byte mode, byte phase, float t, int side, int heldId)
        {
            if (mode == Game.HfCaught && HeldId != heldId)
            {
                var f = FoeOf(heldId);
                if (f == null)
                    return;
                Hold(f);
            }
            else if (mode != Game.HfCaught && held != null) { held.Free = FreeTime; held = null; HeldId = 0; }
            Go(mode, phase);
            T = t;
            if (mode == Game.HfSpin || mode == Game.HfFly) SpinDir = side < 0 ? -1 : 1;
            else Side = side < 0 ? -1 : 1;
        }

        /// Draw the heart `k` (0-1) of the way to where the host has it, and its speed `kv` of the way to the host's.
        public void Lead(V2 to, float z, V2 vel, float k, float kv)
        {
            double dx = (to.X - P[I]) * k, dy = (to.Y - P[I + 1]) * k, dz = (z - P[I + 2]) * k;
            P[I] += dx; P[I + 1] += dy; P[I + 2] += dz; q[I] += dx; q[I + 1] += dy; q[I + 2] += dz;
            vx += (vel.X - vx) * kv; vy += (vel.Y - vy) * kv;
            if (dx * dx + dy * dy > 0.01) sleep = 0;
        }

        /// The arena's edge: the heart kept at `at`, thrown back off it.
        public void KeepAt(V2 at)
        {
            double dx = at.X - P[I], dy = at.Y - P[I + 1], d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.01)
                return;
            P[I] = at.X; P[I + 1] = at.Y; q[I] += dx; q[I + 1] += dy;
            if (!Out(Mode) || Phase == Wind)
                Bounce(dx / d, dy / d);
        }
    }
}
