using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The ground rippling where a weapon's slam or an Orbital Laser lands (`GrSlam`: which ones). The arena is a program (Views/Arena/ArenaGlitch.cs), so one ring of its
    /// floor turns to the hologram under it (dark, thin lines, lit squares) and runs out past the blow's reach like a shockwave, dying away from there, the
    /// floor whole again behind it. In the 3D view the squares heave as it passes. In the walls' colour: the coming boss's faction's (`Ink`, LayoutLook.cs).
    /// Drawing only.
    public partial class ArenaApp
    {
        const float GrCell = 12f, GrHeave = 18f;  // a square of the floor; how high the ring lifts it (less for a small slam)
        const int GrLine = 3;                     // the hologram's lines: every third square (ArHalf)
        const float GrRun = 0.75f, GrStill = 0.9f;  // seconds to run out; how long the still ring of Reduced effects fades
        const float GrPast = 1.7f;                // how far it runs, in the blow's reaches: at full strength to its reach, dying away past it
        const float GrPastWave = 1.15f;           // the Storm Hammer's: its own shockwave is already the reach

        /// A wave running out. It outlives the effect that started it (some last a quarter of a second), so it keeps its own age.
        sealed class GrWave { public Effect Fx; public V2 At; public float Reach, Past, Age, High; }
        readonly List<GrWave> grWaves = new List<GrWave>();
        Game grGame;
        float grClock;

        static readonly FxKind[] GrKinds =
        {
            FxKind.BlastCut, FxKind.BoneSlam, FxKind.BumbleBurst, FxKind.Excalibur, FxKind.FrostBurst, FxKind.HammerSlam, FxKind.HeartPulse, FxKind.Jab, FxKind.KatanaBurst, FxKind.KnuckleSlam,
            FxKind.NunStep, FxKind.OrbitalLaser, FxKind.Ring, FxKind.StaffStep, FxKind.StoneSlam, FxKind.TessenStep, FxKind.TitanSlam, FxKind.VgStep, FxKind.WyvernSlam,
        };

        /// On the floor, under everyone (DrawArenaContents).
        void DrawGroundRipples()
        {
            if (grGame != game)
            {
                grGame = game;
                grWaves.Clear();
                grClock = game.AnimT;
            }
            float dt = Mathf.Clamp(game.AnimT - grClock, 0f, 0.1f), life = FxCalm ? GrStill : GrRun;
            grClock = game.AnimT;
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
            grWaves.RemoveAll(w => w.Age >= life);
            foreach (var w in grWaves)
                GroundRipple(w);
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
                case FxKind.StoneSlam:     // Stonespear (Pos2.X below 1: its wind-up)
                    return fx.Pos2.X >= 1f;
                case FxKind.TitanSlam:     // Golem Staff: the Golem's slams and Rally (the Titan's, an ultimate, reach further)
                    return fx.Pos2.X == 0f && reach < GrGolem;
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
                case FxKind.BlastCut:      // Blood Blast: Sanguine Cleave
                {
                    if (code % 10 != 5)
                        return false;
                    game.Players.TryGetValue(code / 10, out owner);
                    at = (owner != null ? owner.Disp : fx.Pos) + (fx.Pos2 - fx.Pos);
                    reach = Game.BlastCleaveRadius * fx.Pos2.DistanceTo(fx.Pos) / Game.BlastReach[4];
                    age -= Game.BlastDelay[4];
                    return true;
                }
                default:
                    return false;
            }
        }
        const float GrOrbital = 1.9f;  // how much higher the Orbital Laser's ring heaves than a weapon's
        const float GrGolem = 150f;  // the Golem reaches 61, its Rally 100; the Titan 190

        /// How far into the ring a place `d` from the blow is: 0 at its back, 1 at its front; below 0: not in it.
        static float GrAt(float d, GrWave w, bool calm)
        {
            float k = calm ? 1f : w.Age / GrRun, front = calm ? w.Reach : w.Reach * w.Past * k * (1.5f - 0.5f * k);
            float wide = Mathf.Clamp(w.Reach * 0.4f, 40f, 60f) * (1f - 0.55f * k * k);
            return d <= front && d > front - wide ? (d - front + wide) / wide : -1f;
        }

        /// Its strength, 1 to the blow's reach, then dying away.
        static float GrStrength(float age) => 1f - ArSmooth(0.45f, 1f, age / GrRun);

        void GroundRipple(GrWave w)
        {
            bool calm = FxCalm;
            V2 at = w.At;
            float age = w.Age;
            bool lifts = pvProject && !calm;  // (Reduced effects: a still ring, fading)
            Rgba ink = Ink.WithAlpha(1f), dark = new Rgba(0.03f, 0.045f, 0.06f).Mix(ink, 0.05f), lit = dark.Mix(ink, 0.24f), side = dark.Mix(ink, 0.18f), fringe = ink.Mix(GgPink, 0.7f);
            int n = Mathf.CeilToInt(w.Reach * (calm ? 1f : w.Past) / GrCell), cx = Mathf.FloorToInt(at.X / GrCell), cy = Mathf.FloorToInt(at.Y / GrCell), beat = calm ? 0 : (int)(age * 8f);
            for (int y = cy - n; y <= cy + n; y++)  // (far to near: a lifted square covers those behind it)
                for (int x = cx - n; x <= cx + n; x++)
                {
                    float u = GrOf(x, y, w, calm);
                    if (u < 0f)
                        continue;
                    float x0 = x * GrCell, y0 = y * GrCell, z = lifts ? GrLift(u, w) : 0f, fade = calm ? 1f - age / GrStill : GrStrength(age);
                    int bx = Mathf.FloorToInt(x / (float)GrLine), by = Mathf.FloorToInt(y / (float)GrLine);
                    bool on = Hash01(bx * 73 + by * 419 + beat * 13, 5) < 0.24f;
                    GrRect(x0, y0, GrCell, GrCell, z, (on ? lit : dark).WithAlpha(0.97f * fade));
                    if (x == bx * GrLine) GrRect(x0, y0, 1.3f, GrCell, z, ink.WithAlpha(0.42f * fade));
                    if (y == by * GrLine) GrRect(x0, y0, GrCell, 1.3f, z, ink.WithAlpha(0.42f * fade));
                    if (u > 0.72f && !calm)  // the front lights up as it comes
                        GrRect(x0, y0, GrCell, GrCell, z, ink.Mix(Rgba.White, 0.3f).WithAlpha(0.55f * fade * (u - 0.72f) / 0.28f));

                    // Its edges, where it ends.
                    var edge = ink.WithAlpha(0.85f * fade);
                    if (GrOf(x, y - 1, w, calm) < 0f) GrRect(x0, y0, GrCell, 1.7f, z, edge);
                    if (GrOf(x - 1, y, w, calm) < 0f) GrRect(x0, y0, 1.7f, GrCell, z, edge);
                    if (GrOf(x + 1, y, w, calm) < 0f) GrRect(x0 + GrCell - 1.7f, y0, 1.7f, GrCell, z, edge);
                    float v = GrOf(x, y + 1, w, calm);
                    if (v < 0f) GrRect(x0, y0 + GrCell - 1.7f, GrCell, 1.7f, z, edge);

                    // Lifted over the square nearer you: its side, like the hologram's walls.
                    float low = v < 0f ? 0f : GrLift(v, w);
                    if (!lifts || z - low < 0.4f)
                        continue;
                    V2 p = new V2(x0, y0 + GrCell), q = new V2(x0 + GrCell, y0 + GrCell);
                    PvWallQuad(p, q, low, z, side.WithAlpha(fade).ToColor());
                    if (z - low > 4f)
                        PvWallQuad(p, q, z - 3.6f, z - 2.4f, fringe.WithAlpha(0.5f * fade).ToColor());
                    PvWallQuad(p, q, Mathf.Max(low, z - 1.4f), z, ink.WithAlpha((v < 0f ? 0.9f : 0.5f) * fade).ToColor());
                }
        }

        /// GrAt for a square of the floor; none over a pit or a trap.
        float GrOf(int x, int y, GrWave w, bool calm)
        {
            V2 mid = new V2((x + 0.5f) * GrCell, (y + 0.5f) * GrCell);
            float u = GrAt((mid - w.At).Length, w, calm);
            return u >= 0f && FloorTileOnHole(mid.X, mid.Y, GrCell * 0.5f) ? -1f : u;
        }

        static float GrLift(float u, GrWave w) => GrHeave * w.High * Mathf.Clamp(w.Reach / 120f, 0.6f, 1f) * GrStrength(w.Age) * Mathf.Sin(u * Mathf.PI);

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
