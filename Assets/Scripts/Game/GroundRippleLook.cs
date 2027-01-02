using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The ground rippling where a weapon's slam or an Orbital Laser lands (`GrSlam`: which ones). The arena is a program (Views/Arena/ArenaGlitch.cs), so one ring of its
    /// floor turns to the hologram under it (dark, thin lines, lit squares) and runs out past the blow's reach like a shockwave, dying away from there, the
    /// floor whole again behind it. In the 3D view the squares heave as it passes. In the walls' colour: the coming boss's faction's (`Ink`, LayoutLook.cs).
    /// Nothing cracks the floor: a look whose blow lands on it asks for a ring (`GrRing`), one down a line (`GrLane`, `GrPatch`), or rings for as long as
    /// something works on the floor or warns of a blow (`GrHeld`, `GrHeldLane`). Drawing only.
    public partial class ArenaApp
    {
        const float GrCell = 12f, GrHeave = 18f;  // a square of the floor; how high the ring lifts it (less for a small slam)
        const int GrLine = 3;                     // the hologram's lines: every third square (ArHalf)
        const float GrRun = 0.75f, GrStill = 0.9f;  // seconds to run out; how long the still ring of Reduced effects fades
        const float GrPast = 1.7f;                // how far it runs, in the blow's reaches: at full strength to its reach, dying away past it
        const float GrPastWave = 1.15f;           // the Storm Hammer's: its own shockwave is already the reach

        /// A wave running out. It outlives the effect that started it (some last a quarter of a second), so it keeps its own age.
        /// `Half` over 0: down a line `Way` from `At`, that far to each side. `Seen`: when a look last asked for it (the held ones go once none does);
        /// `Asked`: where (a look whose owner walks on asks from a bit further each time; the ring stays where it began).
        sealed class GrWave { public Effect Fx; public GrShape Shape; public V2 At, Way, Asked; public float Reach, Past, Age, High, Half, On = 1f, Run = GrRun, Seen; }
        enum GrShape { Ring, Patch, Held }
        const float GrLaneRun = 0.5f, GrLanePast = 1.15f, GrPatchRun = 0.34f;  // s a ring takes down a line, how far past its end; s a piece of a line heaves
        const float GrHeldEvery = 46f, GrHeldSpeed = 105f;                     // the held ones: px from one ring to the next, px a second
        const float GrNear = 12f;                                              // px apart two looks asking are still the same blow
        const int GrMost = 40;                                                 // rings at once
        readonly List<GrWave> grWaves = new List<GrWave>(), grHeld = new List<GrWave>();
        Game grGame;
        float grClock;

        static readonly FxKind[] GrKinds =
        {
            FxKind.BlastCut, FxKind.BlastTide, FxKind.BoneSlam, FxKind.BumbleBurst, FxKind.Excalibur, FxKind.FrostBurst, FxKind.HammerSlam, FxKind.HeartPulse, FxKind.Jab, FxKind.KatanaBurst, FxKind.KnuckleSlam,
            FxKind.NunStep, FxKind.OrbitalLaser, FxKind.Ring, FxKind.ShellPop, FxKind.StaffStep, FxKind.StoneSlam, FxKind.TessenStep, FxKind.TitanSlam, FxKind.VgStep, FxKind.WyvernSlam,
        };

        /// On the floor, under everyone (DrawArenaContents).
        void DrawGroundRipples()
        {
            if (grGame != game)
            {
                grGame = game;
                grWaves.Clear();
                grHeld.Clear();
                grClock = game.AnimT;
            }
            float dt = Mathf.Clamp(game.AnimT - grClock, 0f, 0.1f), life = FxCalm ? GrStill : GrRun, last = grClock;
            grClock = game.AnimT;
            if (last != grClock)
                grHeld.RemoveAll(w => w.Seen < last);  // (nothing has asked for it since the last frame)
            foreach (var w in grWaves)
                w.Age += dt;
            foreach (var kind in GrKinds)
                foreach (var fx in FxOf(kind))
                {
                    V2 at;
                    float reach, age;
                    if (fx.Kind != kind || !GrSlam(fx, out at, out reach, out age) || age < 0f || age >= life)
                        continue;
                    GrWave w = null;
                    foreach (var o in grWaves)
                        if (o.Fx == fx)
                            w = o;
                    if (w == null)
                        grWaves.Add(w = new GrWave { Fx = fx, At = at, Reach = reach, Past = kind == FxKind.HammerSlam ? GrPastWave : GrPast, High = kind == FxKind.OrbitalLaser ? GrOrbital : 1f });
                    w.Age = age;
                }
            grWaves.RemoveAll(w => w.Age >= GrLife(w));
            foreach (var w in grWaves)
                GroundRipple(w);
            foreach (var w in grHeld)
            {
                w.Age = game.AnimT;
                GroundRipple(w);
            }
        }

        float GrLife(GrWave w) => FxCalm ? GrStill : w.Run;

        /// A blow landed on the floor at `at`, `reach` px round, `age` s ago (below 0: not yet). Ask every frame, or once: the ring then runs out by itself.
        void GrRing(V2 at, float reach, float age, float high = 1f) => GrNote(new GrWave { At = at, Reach = reach, Past = GrPast, Age = age, High = high });

        /// ... along the line from `a` to `b`, `half` px to each side: the ring runs down it in `run` s.
        void GrLane(V2 a, V2 b, float half, float age, float high = 1f, float run = GrLaneRun) =>
            GrNote(new GrWave { At = a, Way = (b - a).Normalized(), Reach = a.DistanceTo(b), Past = GrLanePast, Age = age, High = high, Half = half, Run = run });

        /// ... a piece of a longer, bent line: all of it heaves at once, so the pieces going one after another make the ring.
        void GrPatch(V2 a, V2 b, float half, float age, float high = 1f) =>
            GrNote(new GrWave { Shape = GrShape.Patch, At = a, Way = (b - a).Normalized(), Reach = a.DistanceTo(b), Past = 1f, Age = age, High = high, Half = half, Run = GrPatchRun });

        /// Rings running out from `at`, one after another, for as long as it's asked for every frame. `on`: how strong, 0 to 1.
        void GrHeld(V2 at, float reach, float on, float high = 0.5f) => GrHold(new GrWave { At = at, Reach = reach, On = on, High = high });

        /// ... down the line from `at`, the floor between them the hologram too. `high` 0: it lies still.
        void GrHeldLane(V2 at, float ang, float len, float half, float on, float high = 0.5f) => GrHold(new GrWave { At = at, Way = V2.FromAngle(ang), Reach = len, Half = half, On = on, High = high });

        static bool GrSame(GrWave a, GrWave b, float near) => a.Fx == null && a.Shape == b.Shape && a.Asked.DistanceTo(b.At) < near && Mathf.Abs(a.Half - b.Half) < 1f && a.Way.DistanceTo(b.Way) < 0.1f;

        void GrNote(GrWave w)
        {
            if (grGame != game || w.Age < 0f || w.Age >= GrLife(w) || w.Reach < 1f)
                return;
            w.Asked = w.At;
            foreach (var o in grWaves)
                if (GrSame(o, w, GrNear) && Mathf.Abs(o.Reach - w.Reach) < 6f && Mathf.Abs(o.Age - w.Age) < 0.2f)
                {
                    o.Age = w.Age;
                    o.Asked = w.At;
                    return;
                }
            if (grWaves.Count < GrMost)
                grWaves.Add(w);
        }

        void GrHold(GrWave w)
        {
            if (grGame != game || w.On <= 0.02f || w.Reach < 1f)
                return;
            w.Shape = GrShape.Held;
            w.Past = 1f;
            w.Age = w.Seen = game.AnimT;
            w.Asked = w.At;
            int i = grHeld.FindIndex(o => GrSame(o, w, GrNear));
            if (i >= 0)
                grHeld[i] = w;
            else if (grHeld.Count < GrMost)
                grHeld.Add(w);
        }

        /// A weapon's slam: where it lands, how far it reaches and how long ago it landed (below 0: still coming down). False: not a slam on the ground.
        /// One wave a slam: the aftershocks of extra projectiles don't start their own.
        bool GrSlam(Effect fx, out V2 at, out float reach, out float age)
        {
            at = fx.Pos;
            reach = fx.Radius;
            age = fx.T;
            int code = Mathf.RoundToInt(fx.Radius);  // (a step's effect: who and which step)
            V2 dir = (fx.Pos2 - fx.Pos).Normalized();
            Player owner;
            switch (fx.Kind)
            {
                case FxKind.KatanaBurst:   // Momentum Burst
                case FxKind.KnuckleSlam:   // Arc Knuckles: Meteor Hammer, Counter Hammer
                case FxKind.HammerSlam:    // Storm Hammer: Charged Slam, Skyfall
                case FxKind.WyvernSlam:    // Wyvern Staff: Wyrm Slam
                case FxKind.BumbleBurst:   // Bumble Remote: Swarm Burst
                case FxKind.BoneSlam:      // Bone Guard: the Bone Colossus
                    return true;
                case FxKind.ShellPop:      // Blood Shell: the burst
                    reach = 190f;
                    return fx.Pos2.Y == 1f;
                case FxKind.StoneSlam:     // Stonespear (Pos2.X below 1: its wind-up)
                    return fx.Pos2.X >= 1f;
                case FxKind.TitanSlam:     // Golem Staff: the Golem's slams and Rally; the Titan's and the Stone Colossus's, and it standing up
                    code = Mathf.RoundToInt(fx.Pos2.X);
                    return code == 0 || code == 1 || code == Game.TitanEarth || code == Game.TitanEarth + 1;
                case FxKind.Excalibur:     // the Chop, and the sword driven in at the end
                    code = ExkCode(fx);
                    at = ExkChop(code) ? fx.Pos2 : ExkPlanted(fx);
                    reach = ExkChop(code) ? ExkCraterOf(fx) : 92f;
                    return ExkChop(code) || code == Game.ExcFxTake;
                case FxKind.OrbitalLaser:  // the strike: its ring leaves the floor corrupted behind it (Views/Arena/OrbitalCorrupt.cs)
                    reach = OrbR(fx);
                    age -= Game.OrbHitT;
                    return !FxCalm;  // (Reduced effects: only what it leaves)
                case FxKind.HeartPulse:    // Heart Flail: Smash
                    return fx.Pos2.Y == Game.HfFxSlam;
                case FxKind.FrostBurst:    // Frost Lance: Shatterquake (Radius 4 marks it; Winterfall throws up snow instead)
                    reach = 100f;
                    return code == 4;
                case FxKind.Ring:          // Twin Blades: Moonfall; Greatsword: the Crater
                    return reach > 60f && SameRgb(fx.Color, Game.TwinMoon) || reach > 60f && SameRgb(fx.Color, Game.GreatRingColor);
                case FxKind.Jab:           // Warhammer: the Slam
                {
                    if (!IsHammerSlam(fx))
                        return false;
                    at = fx.Pos2;
                    var seen = MeleeOwnerOf(fx, HammerLasts, false, 0.5f);  // (as DrawHammerFloor)
                    return seen == null || fx.Pos2.DistanceTo(fx.Pos) <= Game.HammerCentre(seen.BaseReach) + 1f;
                }
                case FxKind.StaffStep:     // Quarterstaff: Lantern Slam
                    if (code % 10 != QuarterstaffMotion.Slam)
                        return false;
                    game.Players.TryGetValue(code / 10, out owner);
                    at = (owner != null ? owner.Disp : fx.Pos) + dir * (Game.StaffSlamAt * (owner != null ? Game.StaffFar(owner) : 1f));
                    reach = owner != null ? game.SlamRadiusOf(owner) : Game.StaffSlamRadius;
                    age -= StaffAgeAt(fx, QuarterstaffMotion.Of(QuarterstaffMotion.Slam), QuarterstaffMotion.Of(QuarterstaffMotion.Slam).Land);
                    return true;
                case FxKind.TessenStep:    // Twin Tessen: the Lotus
                    if (code % 10 != TessenMotion.Lotus || !ttViews.TryGetValue(code / 10, out var tessen))
                        return false;
                    var lotus = tessen.Presses.Find(b => b.M.Step == TessenMotion.Lotus && Mathf.Abs(KtClock - b.At - fx.T) < 0.1f);
                    if (lotus == null || lotus.Stop < TessenMotion.LoAt)
                        return false;
                    at = lotus.O + dir * (TessenMotion.LoX * lotus.Far);
                    reach = TessenMotion.LoReach * lotus.Wide;
                    age -= TessenMotion.LoAt;
                    return true;
                case FxKind.NunStep:       // Nunchaku: Hammerfall and the Rotor's landing
                {
                    if (!NunchakuMotion.IsChange(code % 100))
                        return false;
                    game.Players.TryGetValue(code / 100, out owner);
                    var land = NunchakuMotion.StepOf(code % 100).Hits[0];
                    at = (owner != null ? owner.Disp : fx.Pos) + dir * land.Ahead;
                    reach = land.Reach;
                    age -= land.At;
                    return true;
                }
                case FxKind.BlastCut:      // Blood Blast: Blood Moon, and where the Crimson Tide breaks
                case FxKind.BlastTide:
                {
                    if (!VbGround(fx, out at, out reach, out float lands))
                        return false;
                    age -= lands;
                    return true;
                }
                default:
                    return false;
            }
        }
        const float GrOrbital = 1.9f;  // how much higher the Orbital Laser's ring heaves than a weapon's

        /// How far into the ring a place `p` off where it started is: 0 at its back, 1 at its front; below 0: not in it.
        static float GrAt(V2 p, GrWave w, bool calm)
        {
            float d = p.Length, far = w.Reach * w.Past;
            if (w.Half > 0f)
            {
                d = p.X * w.Way.X + p.Y * w.Way.Y;
                if (d < 0f || d > far || Mathf.Abs(p.X * w.Way.Y - p.Y * w.Way.X) > w.Half)
                    return -1f;
                if (calm && w.Shape != GrShape.Held)
                    return d <= w.Reach ? 0.5f : -1f;  // (all of the line)
            }
            if (w.Shape == GrShape.Patch)
                return Mathf.Clamp01(1f - w.Age / w.Run);
            if (w.Shape == GrShape.Held)
            {
                if (d > far)
                    return -1f;
                float q = 2f * Mathf.Repeat((d - (calm || w.High <= 0f ? 0f : w.Age * GrHeldSpeed)) / GrHeldEvery, 1f) - 1f;
                return q >= 0f ? w.High <= 0f ? 0f : q : w.Half > 0f ? 0f : -1f;
            }
            float k = calm ? 1f : w.Age / w.Run, front = calm ? w.Reach : far * k * (1.5f - 0.5f * k);
            float wide = Mathf.Clamp(w.Reach * 0.4f, 40f, 60f) * (1f - 0.55f * k * k);
            return d <= front && d > front - wide ? (d - front + wide) / wide : -1f;
        }

        /// Its strength, 1 to the blow's reach, then dying away.
        static float GrStrength(GrWave w) => w.Shape == GrShape.Held ? w.On : 1f - ArSmooth(0.45f, 1f, w.Age / w.Run);

        void GroundRipple(GrWave w)
        {
            bool calm = FxCalm;
            V2 at = w.At;
            float age = w.Age;
            bool lifts = pvProject && !calm;  // (Reduced effects: a still ring, fading)
            Rgba ink = Ink.WithAlpha(1f), dark = new Rgba(0.03f, 0.045f, 0.06f).Mix(ink, 0.05f), lit = dark.Mix(ink, 0.24f), side = dark.Mix(ink, 0.18f), fringe = ink.Mix(GgPink, 0.7f);
            float far = w.Reach * (calm ? 1f : w.Past), fade = w.Shape != GrShape.Held && calm ? 1f - age / GrStill : GrStrength(w);
            V2 end = at + w.Way * far, pad = w.Half > 0f ? new V2(w.Half, w.Half) : new V2(far, far);
            int x0i = Mathf.FloorToInt((Mathf.Min(at.X, end.X) - pad.X) / GrCell), x1i = Mathf.FloorToInt((Mathf.Max(at.X, end.X) + pad.X) / GrCell);
            int y0i = Mathf.FloorToInt((Mathf.Min(at.Y, end.Y) - pad.Y) / GrCell), y1i = Mathf.FloorToInt((Mathf.Max(at.Y, end.Y) + pad.Y) / GrCell), beat = calm ? 0 : (int)(MathX.Fmod(age, 600f) * 8f);
            for (int y = y0i; y <= y1i; y++)  // (far to near: a lifted square covers those behind it)
            {
                int xa = x0i, xb = x1i;
                if (w.Half > 0f && Mathf.Abs(w.Way.Y) > 0.05f)  // (a slanting line crosses only a few of a row's squares)
                {
                    float m = at.X + ((y + 0.5f) * GrCell - at.Y) * w.Way.X / w.Way.Y, h = w.Half / Mathf.Abs(w.Way.Y);
                    xa = Mathf.Max(xa, Mathf.FloorToInt((m - h) / GrCell));
                    xb = Mathf.Min(xb, Mathf.FloorToInt((m + h) / GrCell));
                }
                for (int x = xa; x <= xb; x++)
                {
                    float u = GrOf(x, y, w, calm);
                    if (u < 0f)
                        continue;
                    float x0 = x * GrCell, y0 = y * GrCell, z = lifts ? GrLift(u, w) : 0f;
                    int bx = Mathf.FloorToInt(x / (float)GrLine), by = Mathf.FloorToInt(y / (float)GrLine);
                    bool on = Hash01(bx * 73 + by * 419 + beat * 13, 5) < 0.24f;
                    Rgba tile = (on ? lit : dark).WithAlpha(0.97f * fade), line = ink.WithAlpha(0.42f * fade);
                    if (u > 0.72f && !calm)  // the front lights up as it comes (mixed in here: no square of its own over each)
                    {
                        Rgba hot = ink.Mix(Rgba.White, 0.3f);
                        float k = 0.55f * fade * (u - 0.72f) / 0.28f;
                        tile = GrOver(tile, hot, k);
                        line = line.Mix(hot, k).WithAlpha(line.A);
                    }
                    GrRect(x0, y0, GrCell, GrCell, z, tile);
                    if (x == bx * GrLine) GrRect(x0, y0, 1.3f, GrCell, z, line);
                    if (y == by * GrLine) GrRect(x0, y0, GrCell, 1.3f, z, line);

                    // Its edges, where it ends.
                    var edge = ink.WithAlpha(0.85f * fade);
                    if (GrOut(x, y - 1, w, calm)) GrRect(x0, y0, GrCell, 1.7f, z, edge);
                    if (GrOut(x - 1, y, w, calm)) GrRect(x0, y0, 1.7f, GrCell, z, edge);
                    if (GrOut(x + 1, y, w, calm)) GrRect(x0 + GrCell - 1.7f, y0, 1.7f, GrCell, z, edge);
                    float v = GrOf(x, y + 1, w, calm);
                    if (v < 0f && GrOut(x, y + 1, w, calm)) GrRect(x0, y0 + GrCell - 1.7f, GrCell, 1.7f, z, edge);

                    // Lifted over the square nearer you: its side, like the hologram's walls.
                    float low = v < 0f ? 0f : GrLift(v, w);
                    if (!lifts || z - low < 0.4f)
                        continue;
                    V2 p = new V2(x0, y0 + GrCell), q = new V2(x0 + GrCell, y0 + GrCell);
                    float rim = (v < 0f ? 0.9f : 0.5f) * fade;
                    if (z - low <= 1.4f)  // (no higher than its lit rim: one piece)
                    {
                        PvWallQuad(p, q, low, z, GrOver(side.WithAlpha(fade), ink, rim).ToColor());
                        continue;
                    }
                    PvWallQuad(p, q, low, z, side.WithAlpha(fade).ToColor());
                    if (z - low > 4f)
                        PvWallQuad(p, q, z - 3.6f, z - 2.4f, fringe.WithAlpha(0.5f * fade).ToColor());
                    PvWallQuad(p, q, z - 1.4f, z, ink.WithAlpha(rim).ToColor());
                }
            }
        }

        /// `top`, `a` strong, laid over `under`: the one colour that looks the same.
        static Rgba GrOver(Rgba under, Rgba top, float a)
        {
            float all = a + under.A * (1f - a);
            return under.Mix(top, all <= 0f ? 0f : a / all).WithAlpha(all);
        }

        /// GrAt for a square of the floor; none over a pit or a trap.
        float GrOf(int x, int y, GrWave w, bool calm)
        {
            V2 mid = new V2((x + 0.5f) * GrCell, (y + 0.5f) * GrCell);
            float u = GrAt(mid - w.At, w, calm);
            return u >= 0f && FloorTileOnHole(mid.X, mid.Y, GrCell * 0.5f) ? -1f : u;
        }

        /// Is it past the ring's edge there? (A piece of a line has none at its ends: the next piece goes on from it.)
        bool GrOut(int x, int y, GrWave w, bool calm)
        {
            if (w.Shape != GrShape.Patch)
                return GrOf(x, y, w, calm) < 0f;
            V2 p = new V2((x + 0.5f) * GrCell, (y + 0.5f) * GrCell) - w.At;
            return Mathf.Abs(p.X * w.Way.Y - p.Y * w.Way.X) > w.Half;
        }

        static float GrLift(float u, GrWave w) => GrHeave * w.High * (w.Half > 0f ? Mathf.Clamp(w.Half / 30f, 0.5f, 1f) : Mathf.Clamp(w.Reach / 120f, 0.6f, 1f) * Mathf.Min(1f, w.Reach / 45f)) * GrStrength(w) * Mathf.Sin(u * Mathf.PI);

        /// A flat box on the floor, or lifted `z` off it.
        void GrRect(float x, float y, float w, float h, float z, Rgba c)
        {
            if (z > 0f)
                ArFlat(x, y, x + w, y + h, z, c.ToColor());
            else
                FillRect(x, y, w, h, c);
        }
    }
}
